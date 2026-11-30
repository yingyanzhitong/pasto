using System.Text;
using Pasto.Core;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.PageSegmenter;
using UglyToad.PdfPig.DocumentLayoutAnalysis.ReadingOrderDetector;

namespace Pasto.Windows;

internal sealed class PdfPageText(ImageTextGlyph[] glyphs)
{
    internal static PdfPageText Empty { get; } = new([]);
    internal IReadOnlyList<ImageTextGlyph> Glyphs => glyphs;

    internal static PdfPageText Read(PdfDocument document, int pageIndex, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var page = document.GetPage(pageIndex + 1);
        if (page.Letters.Count == 0 || page.Width <= 0 || page.Height <= 0) return Empty;
        var words = page.GetWords().ToArray();
        token.ThrowIfCancellationRequested();
        var blocks = DocstrumBoundingBoxes.Instance.GetBlocks(words);
        var lines = UnsupervisedReadingOrderDetector.Instance.Get(blocks).SelectMany(block => block.TextLines);
        var glyphs = new List<ImageTextGlyph>(page.Letters.Count);
        var lineIndex = 0;
        var wordIndex = 0;
        foreach (var line in lines)
        {
            token.ThrowIfCancellationRequested();
            foreach (var word in line.Words)
            {
                foreach (var letter in word.Letters)
                {
                    var box = letter.BoundingBox;
                    var left = Math.Clamp(box.Left / page.Width, 0, 1);
                    var right = Math.Clamp(box.Right / page.Width, 0, 1);
                    var top = Math.Clamp(1 - box.Top / page.Height, 0, 1);
                    var bottom = Math.Clamp(1 - box.Bottom / page.Height, 0, 1);
                    if (right > left && bottom > top && !string.IsNullOrWhiteSpace(letter.Value))
                        glyphs.Add(new(lineIndex, wordIndex, letter.Value, new(left, top, right - left, bottom - top)));
                }
                wordIndex++;
            }
            lineIndex++;
        }
        return new PdfPageText(glyphs.ToArray());
    }

    internal string Copy(int start, int end)
    {
        if (start == end) return "";
        var text = new StringBuilder(glyphs[start].Text);
        for (var index = start + 1; index < end; index++)
        {
            var (previous, current) = (glyphs[index - 1], glyphs[index]);
            if (current.Line != previous.Line) text.AppendLine();
            else if (current.Word != previous.Word && (!IsHan(previous.Text[^1]) || !IsHan(current.Text[0])))
                text.Append(' ');
            text.Append(current.Text);
        }
        return text.ToString();

        static bool IsHan(char value) => value is >= '\u3400' and <= '\u9fff';
    }
}
