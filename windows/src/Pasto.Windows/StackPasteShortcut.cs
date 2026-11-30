using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace Pasto.Windows;

internal sealed class StackPasteShortcut : IDisposable
{
    internal static readonly UIntPtr PasteInputMarker = new(0x504153544f564b59ul);
    private readonly NativeMethods.KeyboardHook _callback;
    private readonly Dispatcher _ui;
    private readonly Action<StackPasteGesture> _paste;
    private readonly Action _unavailable;
    private readonly TaskCompletionSource<Dispatcher> _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private volatile bool _disposed;
    private volatile bool _hasItems;
    private StackPasteGesture? _pressedTarget;

    internal StackPasteShortcut(Dispatcher ui, Action<StackPasteGesture> paste, Action unavailable)
    {
        _ui = ui;
        _paste = paste;
        _unavailable = unavailable;
        _callback = HandleKey;
        new Thread(Run) { IsBackground = true, Name = "Pasto Stack shortcuts" }.Start();
    }

    internal bool HasItems { set => _hasItems = value; }

    private void Run()
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        const int keyboardLowLevel = 13;
        var hook = NativeMethods.SetWindowsHookEx(keyboardLowLevel, _callback, NativeMethods.GetModuleHandle(null), 0);
        _ready.SetResult(dispatcher);
        if (hook == IntPtr.Zero)
        {
            _ = _ui.InvokeAsync(() => { if (!_disposed) _unavailable(); }, DispatcherPriority.Input);
            return;
        }
        try
        {
            if (!_disposed) Dispatcher.Run();
        }
        finally { NativeMethods.UnhookWindowsHookEx(hook); }
    }

    private IntPtr HandleKey(int code, UIntPtr wParam, IntPtr lParam)
    {
        const int keyV = 0x56;
        const uint up = 0x80;
        if (code == 0 && (_hasItems || _pressedTarget is not null) && Marshal.ReadInt32(lParam) == keyV)
        {
            var key = Marshal.PtrToStructure<NativeMethods.LowLevelKey>(lParam);
            if (key.ExtraInfo != PasteInputMarker)
            {
                if ((key.Flags & up) != 0)
                {
                    if (_pressedTarget is { } captured)
                    {
                        _pressedTarget = null;
                        if (_hasItems && !_disposed)
                            _ = _ui.InvokeAsync(() => _paste(captured), DispatcherPriority.Input);
                        return new IntPtr(1);
                    }
                }
                else if (_pressedTarget is not null) return new IntPtr(1);
                else if (_hasItems && !_disposed && NativeMethods.IsKeyDown(0x11) &&
                    !NativeMethods.IsKeyDown(0x10) && !NativeMethods.IsKeyDown(0x12) &&
                    !NativeMethods.IsKeyDown(0x5B) && !NativeMethods.IsKeyDown(0x5C))
                {
                    var window = NativeMethods.GetForegroundWindow();
                    var thread = NativeMethods.GetWindowThreadProcessId(window, out var process);
                    if (thread != 0 && process != Environment.ProcessId && window != NativeMethods.GetShellWindow())
                    {
                        _pressedTarget = new StackPasteGesture(
                            new PasteTarget(window, thread, process, PasteTarget.ReadFocus(window, thread)), key.Time);
                        return new IntPtr(1);
                    }
                }
            }
        }
        return NativeMethods.CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
    }

    public void Dispose()
    {
        _disposed = true;
        _hasItems = false;
        if (_ready.Task.IsCompletedSuccessfully)
            _ready.Task.Result.BeginInvokeShutdown(DispatcherPriority.Send);
    }
}
