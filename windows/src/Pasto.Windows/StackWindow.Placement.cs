using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Forms = System.Windows.Forms;

namespace Pasto.Windows;

internal sealed partial class StackWindow
{
    private const uint PositionWithoutActivation = 0x0004 | 0x0010;
    private const uint MoveWithoutActivation = PositionWithoutActivation | 0x0001;
    private IntPtr _stackHandle;
    private (NativeMethods.ScreenPoint Pointer, NativeMethods.Rect Bounds, double ThresholdX, double ThresholdY, int Button)? _drag;
    private NativeMethods.ScreenPoint? _lastDragPoint;

    internal event Action<StackPlacement>? PlacementChanged;

    internal void ShowOnMonitor(IntPtr target, StackPlacement? saved = null)
    {
        _stackHandle = new WindowInteropHelper(this).EnsureHandle();
        const int extendedStyle = -20;
        const long noActivate = 0x08000000;
        var style = NativeMethods.GetWindowLongPtr(_stackHandle, extendedStyle).ToInt64();
        NativeMethods.SetWindowLongPtr(_stackHandle, extendedStyle, new IntPtr(style | noActivate));

        var restored = saved is null ? null : Forms.Screen.AllScreens.FirstOrDefault(screen =>
            string.Equals(screen.DeviceName, saved.Display, StringComparison.OrdinalIgnoreCase));
        var display = restored ?? (target == IntPtr.Zero ? Forms.Screen.PrimaryScreen : Forms.Screen.FromHandle(target));
        if (display is not null)
        {
            var area = display.WorkingArea;
            if (Forms.Screen.FromHandle(_stackHandle).DeviceName != display.DeviceName)
                NativeMethods.SetWindowPos(_stackHandle, IntPtr.Zero, area.Left, area.Top, 0, 0, MoveWithoutActivation);
            var scale = WindowScale();
            var size = new System.Drawing.Size((int)Math.Round(Width * scale), (int)Math.Round(Height * scale));
            var point = StackPlacement.Resolve(area, size, scale, restored is null ? null : saved);
            NativeMethods.SetWindowPos(_stackHandle, IntPtr.Zero, point.X, point.Y, size.Width, size.Height, PositionWithoutActivation);
        }
        Show();
    }

    private double WindowScale()
    {
        var dpi = NativeMethods.GetDpiForWindow(_stackHandle);
        return dpi == 0 ? 1 : dpi / 96.0;
    }

    private void BeginStackDrag(object sender, MouseButtonEventArgs args)
    {
        if (_drag is not null || args.ChangedButton != MouseButton.Left || IsStackControl(args.OriginalSource as DependencyObject) ||
            !NativeMethods.GetCursorPos(out var pointer) || !NativeMethods.GetWindowRect(_stackHandle, out var bounds)) return;
        var scale = WindowScale();
        // GetAsyncKeyState reports physical buttons and WPF reports the logical primary button.
        const int swapButtons = 23;
        var primaryButton = NativeMethods.GetSystemMetrics(swapButtons) != 0 ? 0x02 : 0x01;
        _drag = (pointer, bounds, SystemParameters.MinimumHorizontalDragDistance * scale,
            SystemParameters.MinimumVerticalDragDistance * scale, primaryButton);
        CompositionTarget.Rendering += TrackStackDrag;
    }

    private static bool IsStackControl(DependencyObject? child)
    {
        for (var node = child; node is not null; node = node is Visual
            ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node))
            if (node is ButtonBase or ScrollBar) return true;
        return false;
    }

    private void TrackStackDragOnMouseMove(object sender, MouseEventArgs args) => TrackStackDrag(sender, args);

    private void TrackStackDrag(object? sender, EventArgs args)
    {
        if (_drag is not { } start) return;
        if (!NativeMethods.IsKeyDown(start.Button))
        {
            FinishDrag();
            return;
        }
        MoveWithPointer();
    }

    private void MoveWithPointer()
    {
        if (_drag is not { } start || !NativeMethods.GetCursorPos(out var cursor)) return;
        if (_lastDragPoint is { } last && cursor.X == last.X && cursor.Y == last.Y) return;
        var x = cursor.X - start.Pointer.X;
        var y = cursor.Y - start.Pointer.Y;
        if (_lastDragPoint is null && Math.Abs(x) < start.ThresholdX && Math.Abs(y) < start.ThresholdY) return;
        if (NativeMethods.SetWindowPos(_stackHandle, IntPtr.Zero, start.Bounds.Left + x, start.Bounds.Top + y, 0, 0, MoveWithoutActivation))
            _lastDragPoint = cursor;
    }

    private void CompleteStackDrag(object sender, MouseButtonEventArgs args) => FinishDrag();

    private void FinishDrag()
    {
        if (_lastDragPoint is null)
        {
            StopDrag();
            return;
        }
        MoveWithPointer();
        StopDrag();
        if (!NativeMethods.GetWindowRect(_stackHandle, out var bounds)) return;
        var display = Forms.Screen.FromHandle(_stackHandle);
        var area = display.WorkingArea;
        var scale = WindowScale();
        PlacementChanged?.Invoke(new StackPlacement(display.DeviceName,
            (bounds.Left - area.Left) / scale, (bounds.Top - area.Top) / scale));
    }

    private void StopDrag()
    {
        CompositionTarget.Rendering -= TrackStackDrag;
        _drag = null;
        _lastDragPoint = null;
    }
}
