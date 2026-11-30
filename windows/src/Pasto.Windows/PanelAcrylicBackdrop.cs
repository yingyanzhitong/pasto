using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace Pasto.Windows;

internal sealed class PanelAcrylicBackdrop : IAsyncDisposable
{
    private const uint NoActivate = 0x0010;
    private const uint NoZOrder = 0x0004;
    private const uint HideWindow = 0x0080;
    private const uint ShowWindow = 0x0040;
    private readonly HwndSource _source = new(new HwndSourceParameters("Pasto Acrylic")
    {
        WindowStyle = unchecked((int)0x80000000), // WS_POPUP
        ExtendedWindowStyle = 0x080000A0, // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_TRANSPARENT
        Width = 1,
        Height = 1
    });
    private (int Width, int Height, uint Dpi, double Radius)? _regionSize;
    private NativeMethods.Rect _preparedBounds;
    private RegionPoint[] _regionPoints = [];
    private int _regionOffset = -1;
    private bool? _dark;
    private PanelHostComposition? _composition;

    internal PanelAcrylicBackdrop(bool calibrated)
    {
        IsCalibrated = calibrated;
        _source.AddHook(HitTest);
        _source.CompositionTarget.BackgroundColor = Colors.Transparent;
    }

    internal IntPtr Handle => _source.Handle;
    internal bool Visible { get; private set; }
    internal bool IsCalibrated { get; }
    internal bool IsPrepared => _composition is not null;
    internal bool HasPlacement => _preparedBounds.Right > _preparedBounds.Left;
    internal void InvalidatePlacement() => _preparedBounds = default;

    internal async Task<bool> PrepareBehindAsync(IntPtr panel, bool dark, double radius, double slideOffset)
    {
        if (!TryPlaceBehind(panel, radius, slideOffset, out var shapeChanged)) return false;

        if (IsCalibrated)
        {
            _composition ??= await PanelHostComposition.AttachAsync(Handle);
            _composition.UseCalibratedBackdrop(dark);
            return true;
        }

        if (_dark != dark && SetDwmAttribute(20, dark ? 1 : 0) < 0) return false;
        if (_dark is null)
        {
            SetDwmAttribute(33, 1); // The panel path supplies its own corner shape.
            SetDwmAttribute(34, unchecked((int)0xFFFFFFFE)); // DWMWA_COLOR_NONE
        }
        if (_dark is null || shapeChanged)
        {
            // Apply the compositor attributes after positioning the hidden, clipped native window.
            var frame = new Margins(-1, -1, -1, -1);
            if (DwmExtendFrameIntoClientArea(Handle, ref frame) < 0 || SetDwmAttribute(38, 3) < 0)
                return false; // DWMWA_SYSTEMBACKDROP_TYPE = DWMSBT_TRANSIENTWINDOW
        }
        _dark = dark;
        return true;
    }

    internal bool TryPlaceBehind(IntPtr panel, double radius, double slideOffset) =>
        TryPlaceBehind(panel, radius, slideOffset, out _);

    private bool TryPlaceBehind(IntPtr panel, double radius, double slideOffset, out bool shapeChanged)
    {
        shapeChanged = false;
        if (!NativeMethods.GetWindowRect(panel, out var bounds)) return false;
        var width = bounds.Right - bounds.Left;
        var height = bounds.Bottom - bounds.Top;
        var dpi = NativeMethods.GetDpiForWindow(panel);
        if (width <= 0 || height <= 0 || dpi == 0) return false;
        var shape = (width, height, dpi, radius);
        shapeChanged = _regionSize != shape;
        if (shapeChanged && !IsCalibrated) Hide();
        if ((_preparedBounds.Left != bounds.Left || _preparedBounds.Top != bounds.Top ||
             _preparedBounds.Right != bounds.Right || _preparedBounds.Bottom != bounds.Bottom) &&
            !NativeMethods.SetWindowPos(Handle, IntPtr.Zero, bounds.Left, bounds.Top, width, height, NoActivate | NoZOrder))
            return false;

        if (shapeChanged)
        {
            ResizeRegionPoints(width, height, dpi, radius);
            _regionSize = shape;
            _regionOffset = -1;
        }
        if (!TrySetSlideOffset(slideOffset)) return false;
        _preparedBounds = bounds;
        return true;
    }

    private void ResizeRegionPoints(int width, int height, uint dpi, double radius)
    {
        if (_regionSize is not { } previous || previous.Width != width || previous.Dpi != dpi ||
            previous.Radius != radius || !ContinuousRoundedRectangle.HasIndependentCorners(
                width * 96.0 / dpi, (Math.Min(height, previous.Height) - 2) * 96.0 / dpi, radius))
        {
            _regionPoints = PanelRegionPoints(width, height, dpi, radius);
            return;
        }

        var midpoint = (int)Math.Round(previous.Height / 2.0);
        var nextMidpoint = (int)Math.Round(height / 2.0);
        var heightChange = height - previous.Height;
        for (var index = 0; index < _regionPoints.Length; index++)
        {
            var point = _regionPoints[index];
            if (point.Y > midpoint) _regionPoints[index] = point with { Y = point.Y + heightChange };
            else if (point.Y == midpoint) _regionPoints[index] = point with { Y = nextMidpoint };
        }
    }

    internal bool ShowPreparedBehind(IntPtr panel, double slideOffset)
    {
        if (!HasPlacement || !TrySetSlideOffset(slideOffset)) return false;
        if (Visible) return true;
        var bounds = _preparedBounds;
        Visible = NativeMethods.SetWindowPos(Handle, panel, bounds.Left, bounds.Top,
            bounds.Right - bounds.Left, bounds.Bottom - bounds.Top, NoActivate | ShowWindow);
        return Visible;
    }

    internal bool TrySetSlideOffset(double slideOffset)
    {
        if (_regionSize is not { } shape) return false;
        var offset = Math.Clamp((int)Math.Round(slideOffset * shape.Dpi / 96.0), 0, shape.Height);
        if (offset == _regionOffset) return true;
        var region = CreatePolygonRgn(_regionPoints, _regionPoints.Length, 1);
        if (region == IntPtr.Zero) return false;
        // Leave the compositor and desktop sampling fixed. Only the visible window region moves.
        if ((offset == 0 || OffsetRgn(region, 0, offset) != 0) && SetWindowRgn(Handle, region, Visible) != 0)
        {
            _regionOffset = offset;
            return true;
        }
        DeleteObject(region);
        return false;
    }

    private static RegionPoint[] PanelRegionPoints(int width, int height, uint dpi, double radius)
    {
        var scale = dpi / 96.0;
        var path = ContinuousRoundedRectangle.For(new Size(width / scale, height / scale), radius)
            .GetFlattenedPathGeometry(0.25 / scale, ToleranceType.Absolute).Figures[0];
        var points = new List<RegionPoint> { ToPixel(path.StartPoint, scale) };
        foreach (var segment in path.Segments)
        {
            if (segment is LineSegment line) points.Add(ToPixel(line.Point, scale));
            else if (segment is PolyLineSegment polyline)
                foreach (var point in polyline.Points) points.Add(ToPixel(point, scale));
        }
        return points.ToArray();
    }

    internal void Hide()
    {
        if (!Visible) return;
        NativeMethods.SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, NoActivate | HideWindow | 0x0007);
        Visible = false;
    }

    public async ValueTask DisposeAsync()
    {
        Hide();
        try
        {
            if (_composition is not null) await _composition.DisposeAsync();
        }
        finally { _source.Dispose(); }
    }

    private int SetDwmAttribute(uint attribute, int value) => DwmSetWindowAttribute(Handle, attribute, ref value, sizeof(int));

    private static RegionPoint ToPixel(Point point, double scale) =>
        new((int)Math.Round(point.X * scale), (int)Math.Round(point.Y * scale));

    private static IntPtr HitTest(IntPtr window, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message != 0x0084) return IntPtr.Zero; // WM_NCHITTEST
        handled = true;
        return new IntPtr(-1); // HTTRANSPARENT
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct Margins(int Left, int Right, int Top, int Bottom);
    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct RegionPoint(int X, int Y);
    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr window, ref Margins margins);
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, uint attribute, ref int value, int size);
    [DllImport("gdi32.dll")]
    private static extern IntPtr CreatePolygonRgn([In] RegionPoint[] points, int count, int fillMode);
    [DllImport("gdi32.dll")]
    private static extern int OffsetRgn(IntPtr region, int x, int y);
    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr handle);
    [DllImport("user32.dll")]
    private static extern int SetWindowRgn(IntPtr window, IntPtr region, bool redraw);
}
