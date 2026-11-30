using System.Runtime.InteropServices;
using System.Text;

namespace Pasto.Windows;

internal readonly record struct PasteTarget(IntPtr Window, uint Thread, uint Process, IntPtr Focus)
{
    internal bool IsValid => Window != IntPtr.Zero && NativeMethods.IsWindow(Window) &&
        NativeMethods.GetWindowThreadProcessId(Window, out var process) == Thread && process == Process;

    internal bool HasFocus => NativeMethods.GetForegroundWindow() == Window &&
        (Focus == IntPtr.Zero || Focus == ReadFocus(Window, Thread));

    internal static IntPtr ReadFocus(IntPtr window, uint thread)
    {
        var info = new NativeMethods.GuiThreadInfo { Size = Marshal.SizeOf<NativeMethods.GuiThreadInfo>() };
        if (!NativeMethods.GetGUIThreadInfo(thread, ref info)) return IntPtr.Zero;
        return info.Focus == window || NativeMethods.IsChild(window, info.Focus) ? info.Focus : IntPtr.Zero;
    }
}

internal sealed class PasteTargetTracker : IDisposable
{
    private readonly NativeMethods.WinEvent _callback;
    private readonly IntPtr _foregroundHook;
    private readonly IntPtr _focusHook;
    private PasteTarget _last;

    internal event Action? ForegroundOrFocusChanged;
    internal uint? LastForegroundChange { get; private set; }

    internal PasteTargetTracker()
    {
        const uint foreground = 0x0003;
        const uint objectFocus = 0x8005;
        const uint skipOwnProcess = 0x0002; // Out-of-context, delivered on the UI thread.
        _callback = (_, type, _, _, _, _, time) =>
        {
            if (type == foreground) LastForegroundChange = time;
            RememberCurrent();
            ForegroundOrFocusChanged?.Invoke();
        };
        _foregroundHook = NativeMethods.SetWinEventHook(foreground, foreground, IntPtr.Zero, _callback, 0, 0, 0);
        _focusHook = NativeMethods.SetWinEventHook(objectFocus, objectFocus, IntPtr.Zero, _callback, 0, 0, skipOwnProcess);
        RememberCurrent();
    }

    internal PasteTarget Capture()
    {
        RememberCurrent();
        return _last.IsValid ? _last : default;
    }

    private void RememberCurrent()
    {
        var window = NativeMethods.GetForegroundWindow();
        var thread = NativeMethods.GetWindowThreadProcessId(window, out var process);
        if (thread == 0 || process == Environment.ProcessId || window == NativeMethods.GetShellWindow()) return;
        var name = new StringBuilder(128);
        NativeMethods.GetClassName(window, name, name.Capacity);
        if (name.ToString() is "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "WorkerW" or "Progman" or
            "NotifyIconOverflowWindow" or "TopLevelWindowForOverflowXamlIsland") return;

        var focus = PasteTarget.ReadFocus(window, thread);
        if (focus != IntPtr.Zero || _last.Window != window || _last.Thread != thread || _last.Process != process)
            _last = new PasteTarget(window, thread, process, focus);
    }

    public void Dispose()
    {
        if (_foregroundHook != IntPtr.Zero) NativeMethods.UnhookWinEvent(_foregroundHook);
        if (_focusHook != IntPtr.Zero) NativeMethods.UnhookWinEvent(_focusHook);
    }
}
