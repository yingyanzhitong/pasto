namespace Pasto.Windows;

internal readonly record struct PdfTextPosition(int Page, int Offset);

internal readonly record struct PdfTextRange(PdfTextPosition Start, PdfTextPosition End)
{
    internal static PdfTextRange Between(PdfTextPosition anchor, PdfTextPosition active) =>
        anchor.Page < active.Page || anchor.Page == active.Page && anchor.Offset <= active.Offset
            ? new(anchor, active) : new(active, anchor);

    internal (int Start, int End) Slice(int page, int glyphCount)
    {
        if (page < Start.Page || page > End.Page) return (0, 0);
        var start = page == Start.Page ? Math.Min(Start.Offset, glyphCount) : 0;
        var end = page == End.Page ? Math.Min(End.Offset, glyphCount) : glyphCount;
        return (start, end);
    }
}
