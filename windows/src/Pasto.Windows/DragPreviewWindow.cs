using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Pasto.Windows;

internal sealed class DragPreviewWindow : Window
{
    private readonly Vector _anchor;
    private readonly IntPtr _handle;
    private int? _left;
    private int? _top;

    private DragPreviewWindow(Window owner, Size size, Vector anchor)
    {
        Owner = owner;
        Width = size.Width;
        Height = size.Height;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        AllowsTransparency = true;
        IsHitTestVisible = false;
        Background = Brushes.Transparent;
        _anchor = anchor;
        _handle = new WindowInteropHelper(this).EnsureHandle();
    }

    internal static DragPreviewWindow? ShowFor(Window owner, FrameworkElement source, Point anchor, bool showDuringCapture,
        IReadOnlyList<FrameworkElement>? additionalCards = null, bool diagonal = false)
    {
        var size = source.RenderSize;
        if (size.Width <= 0 || size.Height <= 0 || !NativeMethods.GetCursorPos(out var cursor)) return null;
        var visual = (Visual)source;
        if (additionalCards is { Count: > 0 })
        {
            var padding = Math.Ceiling(Math.Max(size.Width, size.Height) * 0.12) + 24;
            visual = DrawCards(source, additionalCards, padding, diagonal);
            size = new Size(size.Width + padding * 2, size.Height + padding * 2);
            anchor.Offset(padding, padding);
        }
        var dpi = VisualTreeHelper.GetDpi(source);
        var scale = Math.Min(Math.Max(dpi.DpiScaleX, dpi.DpiScaleY), 512 / Math.Max(size.Width, size.Height));
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(size.Width * scale), (int)Math.Ceiling(size.Height * scale),
            96 * scale, 96 * scale, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        var preview = new DragPreviewWindow(owner, size, (Vector)anchor);
        const int extendedStyle = -20;
        const int noActivateAndTransparent = 0x08000000 | 0x20;
        var current = NativeMethods.GetWindowLongPtr(preview._handle, extendedStyle);
        NativeMethods.SetWindowLongPtr(preview._handle, extendedStyle, new IntPtr(current.ToInt64() | noActivateAndTransparent));
        if ((NativeMethods.GetWindowLongPtr(preview._handle, extendedStyle).ToInt64() & noActivateAndTransparent) != noActivateAndTransparent ||
            (!showDuringCapture && !NativeMethods.SetWindowDisplayAffinity(preview._handle, 0x11u)))
        {
            preview.Close();
            return null;
        }
        preview.Content = new Image { Source = bitmap, Opacity = additionalCards is null ? 0.8 : 1, Stretch = Stretch.Fill };
        preview.MoveTo(cursor);
        preview.Show();
        return preview;
    }

    private static DrawingVisual DrawCards(FrameworkElement source, IReadOnlyList<FrameworkElement> additionalCards,
        double padding, bool diagonal)
    {
        var visual = new DrawingVisual();
        using var drawing = visual.RenderOpen();
        for (var index = additionalCards.Count - 1; index >= 0; index--)
        {
            var offset = (index + 1) * 7;
            var direction = (index & 1) == 0 ? 1 : -1;
            var rect = new Rect(new Point(padding + (diagonal ? offset : direction * offset), padding + offset), source.RenderSize);
            if (!diagonal) drawing.PushTransform(new RotateTransform(direction * 6, rect.X + rect.Width / 2, rect.Y + rect.Height / 2));
            DrawCard(additionalCards[index], rect);
            if (!diagonal) drawing.Pop();
        }
        DrawCard(source, new Rect(new Point(padding, padding), source.RenderSize));
        return visual;

        void DrawCard(FrameworkElement card, Rect rect) => drawing.DrawRectangle(new VisualBrush(card)
        {
            AutoLayoutContent = false,
            ViewboxUnits = BrushMappingMode.Absolute,
            Viewbox = new Rect(card.RenderSize),
            Stretch = Stretch.Fill
        }, null, rect);
    }

    internal void MoveTo(NativeMethods.ScreenPoint cursor)
    {
        var scale = NativeMethods.GetDpiForWindow(_handle) / 96.0;
        var left = cursor.X - (int)Math.Round(_anchor.X * scale);
        var top = cursor.Y - (int)Math.Round(_anchor.Y * scale);
        if (left == _left && top == _top) return;
        _left = left;
        _top = top;
        NativeMethods.SetWindowPos(_handle, IntPtr.Zero, left, top, 0, 0, 0x0001 | 0x0004 | 0x0010);
    }
}
