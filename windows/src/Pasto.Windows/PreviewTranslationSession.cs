using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace Pasto.Windows;

internal sealed class PreviewTranslationSession(Func<ProcessStartInfo>? createStartInfo = null) : IDisposable
{
    internal const int MaxTextLength = 16_000;
    private readonly SemaphoreSlim _requests = new(1);
    private readonly object _gate = new();
    private Process? _worker;
    private bool _disposed;

    internal Task<string> TranslateAsync(string source, string target, string text, CancellationToken cancellationToken) =>
        Task.Run(async () =>
        {
            await _requests.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                var worker = GetWorker();
                using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                deadline.CancelAfter(TimeSpan.FromSeconds(30));
                var token = deadline.Token;
                var request = JsonSerializer.Serialize(new { source, target, text });
                await worker.StandardInput.WriteLineAsync(request.AsMemory(), token).ConfigureAwait(false);
                await worker.StandardInput.FlushAsync(token).ConfigureAwait(false);
                var line = await worker.StandardOutput.ReadLineAsync(token).ConfigureAwait(false);
                if (line is null) throw new IOException("Translation process ended before responding.");
                using var response = JsonDocument.Parse(line);
                if (response.RootElement.TryGetProperty("text", out var reply) && reply.ValueKind == JsonValueKind.String)
                    return reply.GetString()!;
                throw new IOException("Translation process could not translate this text.");
            }
            catch (Exception error) when (error is IOException or InvalidOperationException or Win32Exception or
                UnauthorizedAccessException or JsonException or OperationCanceledException)
            {
                ResetWorker();
                if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
                throw new IOException("Unable to complete the translation.", error);
            }
            finally { _requests.Release(); }
        }, cancellationToken);

    private Process GetWorker()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_worker is { HasExited: false }) return _worker;
            CloseWorker();
            var start = createStartInfo?.Invoke() ?? CreateStartInfo();
            start.UseShellExecute = false;
            start.CreateNoWindow = true;
            start.RedirectStandardInput = true;
            start.RedirectStandardOutput = true;
            start.RedirectStandardError = true;
            start.StandardInputEncoding = new UTF8Encoding(false);
            start.StandardOutputEncoding = Encoding.UTF8;
            _worker = Process.Start(start) ?? throw new IOException("Translation process did not start.");
            _worker.BeginErrorReadLine();
            return _worker;
        }
    }

    private static ProcessStartInfo CreateStartInfo()
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "translation");
        var start = new ProcessStartInfo(Path.Combine(directory, "python", "python.exe"))
        {
            WorkingDirectory = directory
        };
        start.ArgumentList.Add("-B");
        start.ArgumentList.Add(Path.Combine(directory, "worker.py"));
        start.ArgumentList.Add(Path.Combine(directory, "models"));
        return start;
    }

    private void ResetWorker()
    {
        lock (_gate) CloseWorker();
    }

    private void CloseWorker()
    {
        var worker = _worker;
        _worker = null;
        if (worker is null) return;
        try { if (!worker.HasExited) worker.Kill(); }
        catch (Exception error) when (error is InvalidOperationException or Win32Exception) { }
        finally { worker.Dispose(); }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            CloseWorker();
        }
    }
}
