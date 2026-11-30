using System.Runtime.InteropServices;
using System.Threading.Channels;
using Microsoft.CSharp.RuntimeBinder;

namespace Pasto.Windows;

internal interface IPreviewSpeechVoice : IDisposable
{
    void Start(string text);
    void Stop();
    bool IsComplete { get; }
}

internal sealed class PreviewSpeechSession(Func<IPreviewSpeechVoice>? createVoice = null) : IDisposable
{
    private sealed record Request(string? Text, Action? ReportUnavailable);

    private readonly object _gate = new();
    private readonly Channel<Request> _requests = Channel.CreateBounded<Request>(new BoundedChannelOptions(1)
    {
        SingleReader = true,
        FullMode = BoundedChannelFullMode.DropOldest
    });
    private Request? _current;
    private bool _started;
    private bool _disposed;

    internal bool IsSpeaking => Volatile.Read(ref _current) is not null;

    internal void Start(string text, Action? reportUnavailable = null)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        lock (_gate)
        {
            if (_disposed) return;
            var request = new Request(text, reportUnavailable);
            Volatile.Write(ref _current, request);
            _requests.Writer.TryWrite(request);
            if (_started) return;
            _started = true;
            _ = Task.Run(RunAsync);
        }
    }

    internal void Stop()
    {
        lock (_gate)
        {
            if (_current is null) return;
            Volatile.Write(ref _current, null);
            _requests.Writer.TryWrite(new Request(null, null));
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            Volatile.Write(ref _current, null);
            _requests.Writer.TryComplete();
        }
    }

    private async Task RunAsync()
    {
        IPreviewSpeechVoice? voice = null;
        try
        {
            await foreach (var request in _requests.Reader.ReadAllAsync().ConfigureAwait(false))
            {
                try
                {
                    if (request.Text is null)
                    {
                        voice?.Stop();
                        continue;
                    }
                    if (!ReferenceEquals(Volatile.Read(ref _current), request)) continue;
                    voice ??= createVoice?.Invoke() ?? new SapiPreviewSpeechVoice();
                    if (!ReferenceEquals(Volatile.Read(ref _current), request)) continue;
                    voice.Start(request.Text);
                    while (ReferenceEquals(Volatile.Read(ref _current), request) && !voice.IsComplete)
                        await Task.Delay(25).ConfigureAwait(false);
                    Complete(request);
                }
                catch (Exception error) when (IsSpeechUnavailable(error))
                {
                    ReleaseVoice(voice);
                    voice = null;
                    if (Complete(request)) request.ReportUnavailable?.Invoke();
                }
            }
        }
        finally { ReleaseVoice(voice); }
    }

    private bool Complete(Request request) =>
        ReferenceEquals(Interlocked.CompareExchange(ref _current, null, request), request);

    private static void ReleaseVoice(IPreviewSpeechVoice? voice)
    {
        if (voice is null) return;
        try { voice.Dispose(); }
        catch (Exception error) when (IsSpeechUnavailable(error)) { }
    }

    private static bool IsSpeechUnavailable(Exception error) =>
        error is COMException or InvalidComObjectException or RuntimeBinderException or InvalidOperationException or
            NotSupportedException or TypeLoadException;
}

internal sealed class SapiPreviewSpeechVoice : IPreviewSpeechVoice
{
    private const int Async = 1;
    private const int Purge = 2;
    private const int PlainText = 16;
    private readonly object _voice = Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpVoice", throwOnError: true)!)
        ?? throw new InvalidOperationException("Windows Speech API voice is unavailable.");

    public void Start(string text) => ((dynamic)_voice).Speak(text, Async | Purge | PlainText);

    public void Stop() => ((dynamic)_voice).Speak("", Async | Purge | PlainText);

    public bool IsComplete => ((dynamic)_voice).WaitUntilDone(0);

    public void Dispose()
    {
        try { Stop(); }
        finally { Marshal.FinalReleaseComObject(_voice); }
    }
}
