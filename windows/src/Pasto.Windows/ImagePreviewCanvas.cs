using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed partial class ImagePreviewCanvas : FrameworkElement
{
    private readonly ImagePreviewViewport _viewport = new();
    private Point? _drag;
    private Func<CancellationToken, Task<BitmapSource?>>? _readFullSize;
    private CancellationTokenSource? _fullSizeRead;

    public ImagePreviewCanvas()
    {
        ClipToBounds = true;
        IsManipulationEnabled = true;
        AutomationProperties.SetName(this, "图片预览");
        SizeChanged += (_, args) =>
        {
            _viewport.Resize(args.NewSize.Width, args.NewSize.Height);
            InvalidateVisual();
        };
        Unloaded += (_, _) => _fullSizeRead?.Cancel();
    }

    internal BitmapSource? Source { get; private set; }
    internal Size ImageSize { get; private set; }
    internal ImagePreviewFrame ImageBounds => _viewport.Frame;
    internal int QuarterTurns => _viewport.QuarterTurns;

    internal void ShowImage(BitmapSource bitmap, Size size, Func<CancellationToken, Task<BitmapSource?>>? readFullSize = null)
    {
        _fullSizeRead?.Cancel();
        _fullSizeRead = null;
        _readFullSize = readFullSize;
        Source = bitmap;
        ImageSize = size;
        _viewport.SetImage(size.Width, size.Height);
        InvalidateVisual();
    }

    internal void Rotate(int quarterTurns)
    {
        _viewport.Rotate(quarterTurns);
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawing)
    {
        base.OnRender(drawing);
        drawing.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        var frame = _viewport.Frame;
        if (Source is not { } bitmap || frame.Width <= 0 || frame.Height <= 0) return;
        var center = new Point(frame.X + frame.Width / 2, frame.Y + frame.Height / 2);
        var rotated = (_viewport.QuarterTurns & 1) != 0;
        var width = rotated ? frame.Height : frame.Width;
        var height = rotated ? frame.Width : frame.Height;
        if (_viewport.QuarterTurns != 0)
            drawing.PushTransform(new RotateTransform(_viewport.QuarterTurns * 90, center.X, center.Y));
        drawing.DrawImage(bitmap, new Rect(center.X - width / 2, center.Y - height / 2, width, height));
        if (_viewport.QuarterTurns != 0) drawing.Pop();
        DrawImageText(drawing);
    }

    protected override void OnPreviewMouseWheel(MouseWheelEventArgs args)
    {
        var delta = args.Delta / 120.0;
        if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)
        {
            ApplyZoom(Math.Pow(1.2, delta), args.GetPosition(this));
            args.Handled = true;
        }
        else if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? _viewport.CanPanX : _viewport.CanPanY)
        {
            if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0) Pan(delta * 48, 0);
            else Pan(0, delta * 48);
            args.Handled = true;
        }
        base.OnPreviewMouseWheel(args);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs args)
    {
        base.OnMouseLeftButtonDown(args);
        if (HandleTextMouseDown(args)) return;
        if (args.StylusDevice is not null || (!_viewport.CanPanX && !_viewport.CanPanY) || !CaptureMouse()) return;
        _drag = args.GetPosition(this);
        Cursor = Cursors.SizeAll;
        args.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs args)
    {
        base.OnMouseMove(args);
        if (HandleTextMouseMove(args)) return;
        if (_drag is not { } previous) return;
        var point = args.GetPosition(this);
        _drag = point;
        Pan(point.X - previous.X, point.Y - previous.Y);
        args.Handled = true;
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs args)
    {
        base.OnMouseLeftButtonUp(args);
        if (ReleaseTextSelection(args)) return;
        if (_drag is null) return;
        ReleaseMouseCapture();
        args.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs args)
    {
        base.OnLostMouseCapture(args);
        _pressedTarget = null;
        _selectingText = false;
        _drag = null;
        ClearValue(CursorProperty);
    }

    protected override void OnManipulationStarting(ManipulationStartingEventArgs args)
    {
        base.OnManipulationStarting(args);
        args.ManipulationContainer = this;
        args.Mode = ManipulationModes.Scale | ManipulationModes.Translate;
        args.Handled = true;
    }

    protected override void OnManipulationDelta(ManipulationDeltaEventArgs args)
    {
        base.OnManipulationDelta(args);
        var delta = args.DeltaManipulation;
        var scale = Math.Sqrt(delta.Scale.X * delta.Scale.Y);
        ApplyZoom(scale, args.ManipulationOrigin);
        Pan(delta.Translation.X, delta.Translation.Y);
        args.Handled = true;
    }

    private void ApplyZoom(double factor, Point anchor)
    {
        if (!_viewport.Zoom(factor, anchor.X, anchor.Y)) return;
        InvalidateVisual();
        if (_readFullSize is null || _fullSizeRead is not null || Source is not { } image) return;
        var dpi = VisualTreeHelper.GetDpi(this);
        if (_viewport.Scale * ImageSize.Width * dpi.DpiScaleX > image.PixelWidth ||
            _viewport.Scale * ImageSize.Height * dpi.DpiScaleY > image.PixelHeight)
            _ = ImproveResolutionAsync(_readFullSize);
    }

    private void Pan(double x, double y)
    {
        if (_viewport.Pan(x, y)) InvalidateVisual();
    }

    private async Task ImproveResolutionAsync(Func<CancellationToken, Task<BitmapSource?>> read)
    {
        using var cancellation = new CancellationTokenSource();
        _fullSizeRead = cancellation;
        try
        {
            var bitmap = await read(cancellation.Token);
            if (cancellation.IsCancellationRequested || bitmap is null) return;
            Source = bitmap;
            _readFullSize = null;
            InvalidateVisual();
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
            FileFormatException or ArgumentException or NotSupportedException or Microsoft.Data.Sqlite.SqliteException)
        {
            if (ReferenceEquals(_fullSizeRead, cancellation)) _readFullSize = null;
        }
        finally
        {
            if (ReferenceEquals(_fullSizeRead, cancellation)) _fullSizeRead = null;
        }
    }

    internal static Task<BitmapSource?> ReadFullSizeAsync(byte[] data, CancellationToken token) => Task.Run(() =>
    {
        using var stream = new MemoryStream(data, writable: false);
        return FileCardPreview.ReadBitmap(stream, int.MaxValue, out _, 32_000_000);
    }, token);
}
