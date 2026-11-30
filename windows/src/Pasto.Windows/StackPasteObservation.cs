using System.Windows;

namespace Pasto.Windows;

internal sealed class StackPasteObservation(StackPasteGesture gesture) : IDisposable
{
    private readonly TaskCompletionSource _read = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly CancellationTokenSource _cancellation = new();
    private volatile bool _armed;
    internal StackPasteGesture Gesture { get; } = gesture;
    internal DataObject? Transfer { get; private set; }
    internal bool Received => _read.Task.IsCompletedSuccessfully;
    internal bool Cancelled => _cancellation.IsCancellationRequested;
    internal bool Sent { get; set; }
    internal CancellationToken Token => _cancellation.Token;

    internal DataObject Observe(DataObject source) => Transfer = new DataObject(new ObservedData(source, this));
    internal void Arm() => _armed = true;
    internal void Disarm() => _armed = false;
    internal void Cancel()
    {
        Disarm();
        _cancellation.Cancel();
    }

    public void Dispose() => _cancellation.Dispose();

    internal async Task WaitForReadAsync()
    {
        await Task.WhenAny(_read.Task, Task.Delay(650, Token));
    }

    private void OnRead(string format, object? data)
    {
        if (!_armed || data is null || _read.Task.IsCompleted ||
            format != DataFormats.UnicodeText && format != DataFormats.Text && format != DataFormats.OemText &&
            format != DataFormats.StringFormat && format != DataFormats.Html && format != DataFormats.Rtf &&
            format != DataFormats.FileDrop && format != DataFormats.Bitmap && format != DataFormats.Dib) return;
        var target = Gesture.Target;
        if (!target.HasFocus) return;
        var reader = NativeMethods.GetOpenClipboardWindow();
        if (reader != IntPtr.Zero)
        {
            NativeMethods.GetWindowThreadProcessId(reader, out var process);
            if (process != target.Process) return;
        }
        _read.TrySetResult();
    }

    private sealed class ObservedData(DataObject source, StackPasteObservation observation) : IDataObject
    {
        public object? GetData(string format, bool autoConvert)
        {
            var value = source.GetData(format, autoConvert);
            observation.OnRead(format, value);
            return value;
        }
        public object? GetData(string format) => GetData(format, autoConvert: true);
        public object? GetData(Type format) => GetData(format.FullName ?? format.Name);
        public bool GetDataPresent(string format, bool autoConvert) => source.GetDataPresent(format, autoConvert);
        public bool GetDataPresent(string format) => source.GetDataPresent(format);
        public bool GetDataPresent(Type format) => source.GetDataPresent(format);
        public string[] GetFormats(bool autoConvert) => source.GetFormats(autoConvert);
        public string[] GetFormats() => source.GetFormats();
        public void SetData(string format, object data, bool autoConvert) => source.SetData(format, data, autoConvert);
        public void SetData(string format, object data) => source.SetData(format, data);
        public void SetData(Type format, object data) => source.SetData(format, data);
        public void SetData(object data) => source.SetData(data);
    }
}
