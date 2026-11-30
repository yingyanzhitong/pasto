using System.Windows;
using System.Windows.Media;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed class PdfPageSelection : FrameworkElement
{
    private static readonly Brush Highlight = (Brush)new SolidColorBrush(Color.FromArgb(80, 0, 122, 255)).GetAsFrozen();
    private int _start;
    private int _end;
    internal PdfPageText Text { get; private set; } = PdfPageText.Empty;
    internal string SelectedText => Text.Copy(_start, _end);

    internal void SetText(PdfPageText text)
    {
        Text = text;
        SetRange(0, 0);
    }

    internal void SetRange(int anchor, int active)
    {
        var start = Math.Min(anchor, active);
        var end = Math.Max(anchor, active);
        if (_start == start && _end == end) return;
        (_start, _end) = (start, end);
        InvalidateVisual();
    }

    internal int Hit(Point point, bool nearest)
    {
        var best = double.PositiveInfinity;
        var nearestIndex = -1;
        var glyphs = Text.Glyphs;
        for (var index = 0; index < glyphs.Count; index++)
        {
            var rect = Position(glyphs[index]);
            if (rect.Contains(point)) return index;
            var dx = Math.Max(0, Math.Max(rect.Left - point.X, point.X - rect.Right));
            var dy = Math.Max(0, Math.Max(rect.Top - point.Y, point.Y - rect.Bottom));
            if (!nearest && (dx > 1.5 || dy > 2)) continue;
            var distance = dx * dx + 4 * dy * dy;
            if (distance >= best) continue;
            (best, nearestIndex) = (distance, index);
        }
        return nearestIndex;
    }

    internal int Caret(Point point, int index)
    {
        var rect = Position(Text.Glyphs[index]);
        return point.X < rect.Left + rect.Width / 2 ? index : index + 1;
    }

    internal (int Start, int End) WordRange(int index)
    {
        var glyphs = Text.Glyphs;
        var (start, end) = (index, index + 1);
        while (start > 0 && glyphs[start - 1].Word == glyphs[index].Word) start--;
        while (end < glyphs.Count && glyphs[end].Word == glyphs[index].Word) end++;
        return (start, end);
    }

    protected override void OnRender(DrawingContext drawing)
    {
        base.OnRender(drawing);
        var glyphs = Text.Glyphs;
        var line = Rect.Empty;
        for (var index = _start; index < _end; index++)
        {
            line.Union(Position(glyphs[index]));
            if (index + 1 < _end && glyphs[index].Line == glyphs[index + 1].Line) continue;
            line.Inflate(0, 1);
            drawing.DrawRectangle(Highlight, null, line);
            line = Rect.Empty;
        }
    }

    private Rect Position(ImageTextGlyph glyph)
    {
        var bounds = glyph.Bounds;
        return new Rect(bounds.X * ActualWidth, bounds.Y * ActualHeight, bounds.Width * ActualWidth, bounds.Height * ActualHeight);
    }
}
