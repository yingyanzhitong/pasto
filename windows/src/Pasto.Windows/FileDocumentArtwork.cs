using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Pasto.Windows;

internal static class FileDocumentArtwork
{
    internal static DrawingImage EmptyCard { get; } = DrawPaper(new Size(93, 124), 28);
    internal static DrawingImage StackedCard { get; } = Stack(EmptyCard, 8, 7);
    private static readonly Lazy<DrawingImage> PreviewStack = new(() =>
        Stack(DrawPaper(new Size(88, 114), 32, detailed: true), 8, 9));
    private static readonly Lazy<DrawingImage> PreviewDocument = new(() =>
        DrawPaper(new Size(164, 220), 66, detailed: true, ruled: true));
    internal static DrawingImage StackedPreview => PreviewStack.Value;
    internal static DrawingImage UnavailablePreview => PreviewDocument.Value;

    internal static DrawingImage PdfCard(BitmapSource bitmap)
    {
        var scale = 110d / Math.Max(bitmap.PixelWidth, bitmap.PixelHeight);
        return DrawPaper(new Size(scale * bitmap.PixelWidth, scale * bitmap.PixelHeight), 23, bitmap);
    }

    private static DrawingImage Stack(DrawingImage paper, double horizontalOffset, double verticalOffset)
    {
        var width = paper.Width;
        var height = paper.Height;
        var drawing = new DrawingGroup();
        using (var context = drawing.Open())
        {
            context.DrawImage(paper, new Rect(0, verticalOffset, width, height));
            context.DrawImage(paper, new Rect(horizontalOffset, 0, width, height));
        }
        var image = new DrawingImage(drawing);
        image.Freeze();
        return image;
    }

    private static DrawingImage DrawPaper(Size size, double foldLimit, BitmapSource? page = null, bool detailed = false, bool ruled = false)
    {
        var bounds = new Rect(size);
        var foldSize = Math.Min(Math.Min(size.Width, size.Height) * (detailed ? 0.40 : 0.32), foldLimit);
        var outline = new StreamGeometry();
        using (var path = outline.Open())
        {
            path.BeginFigure(default, true, true);
            path.LineTo(new Point(size.Width - foldSize, 0), false, false);
            path.LineTo(new Point(size.Width, foldSize), false, false);
            path.LineTo(new Point(size.Width, size.Height), false, false);
            path.LineTo(new Point(0, size.Height), false, false);
        }
        var drawing = new DrawingGroup();
        using (var context = drawing.Open())
        {
            var radius = detailed ? 7 : 4;
            if (detailed)
            {
                context.PushTransform(new TranslateTransform(0, 2));
                for (var thickness = 6; thickness >= 2; thickness -= 2)
                {
                    var shadow = new SolidColorBrush(Color.FromArgb((byte)(21 - thickness * 2), 0, 0, 0));
                    context.DrawGeometry(null, new Pen(shadow, thickness) { LineJoin = PenLineJoin.Round }, outline);
                }
                context.Pop();
            }
            context.PushClip(new RectangleGeometry(bounds, radius, radius));
            if (page is null)
                context.DrawGeometry(new LinearGradientBrush(Color.FromRgb(231, 231, 231), Brushes.White.Color, 45), null, outline);
            else
                context.DrawImage(page, bounds);
            var fold = new StreamGeometry();
            using (var path = fold.Open())
            {
                path.BeginFigure(new Point(size.Width - foldSize, 0), true, true);
                path.LineTo(new Point(size.Width, foldSize), false, false);
                path.LineTo(new Point(size.Width - foldSize + 4, foldSize), false, false);
                path.QuadraticBezierTo(new Point(size.Width - foldSize, foldSize), new Point(size.Width - foldSize, Math.Max(0, foldSize - 4)), false, false);
            }
            if (detailed)
            {
                context.PushTransform(new TranslateTransform(0, 2));
                context.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromArgb(30, 0, 0, 0)), 4)
                    { LineJoin = PenLineJoin.Round }, fold);
                context.Pop();
            }
            context.DrawGeometry(new LinearGradientBrush(Brushes.White.Color, Color.FromRgb(218, 218, 218), 50),
                new Pen(new SolidColorBrush(Color.FromArgb(36, 0, 0, 0)), 0.7), fold);
            if (ruled) DrawDocumentLines(context, size, foldSize);
            context.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromArgb(50, 0, 0, 0)), 1),
                page is null ? outline : new RectangleGeometry(bounds, radius, radius));
            context.Pop();
        }
        var thumbnail = new DrawingImage(drawing);
        thumbnail.Freeze();
        return thumbnail;
    }

    private static void DrawDocumentLines(DrawingContext context, Size size, double foldSize)
    {
        // This texture indicates a document without drawing the actual file content.
        var ink = new Pen(new SolidColorBrush(Color.FromRgb(123, 123, 123)), 1)
            { DashStyle = new DashStyle([2, 1.1, 3.2, 1.4, 1.2, 1.3], 0) };
        double y = 22;
        foreach (var lines in new[] { 4, 4, 3, 5, 4, 3 })
        {
            for (var line = 0; line < lines; line++)
            {
                var rightEdge = y <= foldSize ? size.Width - foldSize - 8 : size.Width - 16;
                var lineEnd = line == lines - 1 ? rightEdge - 27 : rightEdge - line * 2;
                context.DrawLine(ink, new Point(17, y), new Point(lineEnd, y));
                y += 6;
            }
            y += 6;
        }
    }
}
