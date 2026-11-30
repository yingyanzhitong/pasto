using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Pasto.Core;

public sealed record ImageTextGlyph(int Line, int Word, string Text, ImagePreviewFrame Bounds)
{
    public ImagePreviewFrame InFrame(ImagePreviewFrame image) =>
        new(image.X + image.Width * Bounds.X, image.Y + image.Height * Bounds.Y,
            image.Width * Bounds.Width, image.Height * Bounds.Height);
}

public sealed class ImageTextLayout
{
    public static ImageTextLayout Empty { get; } = new([]);
    public IReadOnlyList<ImageTextGlyph> Glyphs { get; }
    public IReadOnlyList<ImageTextTarget> Targets { get; }
    private ImageTextLayout(IReadOnlyList<ImageTextGlyph> glyphs, double imageAspect = 1)
    {
        Glyphs = glyphs;
        Targets = ImageTextTarget.Find(glyphs, imageAspect);
    }

    public static ImageTextLayout ReadHocr(string text, int imageWidth, int imageHeight)
    {
        if (imageWidth <= 0 || imageHeight <= 0 || string.IsNullOrWhiteSpace(text)) return Empty;
        using var source = new StringReader(text);
        using var reader = XmlReader.Create(source, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Ignore, XmlResolver = null, MaxCharactersInDocument = 16_000_000
        });
        var document = XDocument.Load(reader);
        var lines = new Dictionary<XElement, int>();
        var glyphs = new List<ImageTextGlyph>();
        var wordIndex = 0;
        foreach (var word in document.Descendants().Where(element => HasClass(element, "ocrx_word")))
        {
            var line = word.Ancestors().FirstOrDefault(IsLine) ?? word.Parent ?? word;
            if (!lines.TryGetValue(line, out var lineIndex)) lines.Add(line, lineIndex = lines.Count);
            var symbols = word.Descendants().Where(element => HasClass(element, "ocrx_cinfo") &&
                HasBox(element, "x_bboxes")).ToArray();
            if (symbols.Length == 0)
            {
                if (ReadBox(word, "bbox") is { } bounds)
                    AddFallbackGlyphs(glyphs, lineIndex, wordIndex, word.Value.Trim(), bounds);
            }
            else
            {
                var wordBox = ReadBox(word, "bbox");
                for (var index = 0; index < symbols.Length; index++)
                {
                    var symbol = symbols[index];
                    var bounds = ReadBox(symbol, "x_bboxes");
                    if (bounds is null && wordBox is { } wordBounds)
                    {
                        var width = wordBounds.Width / symbols.Length;
                        bounds = wordBounds with { X = wordBounds.X + index * width, Width = width };
                    }
                    if (bounds is not null && !string.IsNullOrWhiteSpace(symbol.Value))
                        glyphs.Add(new(lineIndex, wordIndex, symbol.Value, bounds.Value));
                }
            }
            wordIndex++;
        }

        // OCR can assign a symbol the box of its enclosing word. Bound its right edge
        // at the next visible glyph so it does not cover subsequent text on the same line.
        for (var index = 0; index + 1 < glyphs.Count; index++)
        {
            var glyph = glyphs[index];
            var next = glyphs[index + 1];
            if (glyph.Line == next.Line && glyph.Bounds.X < next.Bounds.X &&
                glyph.Bounds.X + glyph.Bounds.Width > next.Bounds.X)
                glyphs[index] = glyph with { Bounds = glyph.Bounds with { Width = next.Bounds.X - glyph.Bounds.X } };
        }
        return new ImageTextLayout(glyphs, (double)imageWidth / imageHeight);

        ImagePreviewFrame? ReadBox(XElement element, string key)
        {
            var property = BoxProperty(element, key);
            if (property is null) return null;
            var fields = property.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length != 5 || !Number(fields[1], out var x) || !Number(fields[2], out var y) ||
                !Number(fields[3], out var right) || !Number(fields[4], out var bottom)) return null;
            x = Math.Clamp(x, 0, imageWidth);
            y = Math.Clamp(y, 0, imageHeight);
            right = Math.Clamp(right, 0, imageWidth);
            bottom = Math.Clamp(bottom, 0, imageHeight);
            return right > x && bottom > y
                ? new ImagePreviewFrame((double)x / imageWidth, (double)y / imageHeight,
                    (double)(right - x) / imageWidth, (double)(bottom - y) / imageHeight)
                : null;
        }

        static bool Number(string value, out int number) =>
            int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number);
    }

    public string Selection(int anchor, int active)
    {
        var first = Math.Min(anchor, active);
        var end = Math.Max(anchor, active);
        if (first < 0 || first == end || end > Glyphs.Count) return "";
        var result = new StringBuilder(Glyphs[first].Text);
        for (var index = first + 1; index < end; index++)
        {
            var previous = Glyphs[index - 1];
            var glyph = Glyphs[index];
            if (glyph.Line != previous.Line) result.AppendLine();
            else if (glyph.Word != previous.Word && (!IsHan(previous.Text[^1]) || !IsHan(glyph.Text[0])))
                result.Append(' ');
            result.Append(glyph.Text);
        }
        return result.ToString();

        static bool IsHan(char ch) => ch is >= '\u3400' and <= '\u9fff';
    }

    public (int Start, int End) WordRange(int anchor, int active)
    {
        var start = Math.Min(anchor, active);
        var end = Math.Max(anchor, active) + 1;
        var firstWord = Glyphs[start].Word;
        var lastWord = Glyphs[end - 1].Word;
        while (start > 0 && Glyphs[start - 1].Word == firstWord) start--;
        while (end < Glyphs.Count && Glyphs[end].Word == lastWord) end++;
        return (start, end);
    }

    private static void AddFallbackGlyphs(List<ImageTextGlyph> output, int line, int word, string value, ImagePreviewFrame bounds)
    {
        var starts = StringInfo.ParseCombiningCharacters(value);
        if (starts.Length == 0) return;
        var width = bounds.Width / starts.Length;
        for (var index = 0; index < starts.Length; index++)
        {
            var end = index + 1 < starts.Length ? starts[index + 1] : value.Length;
            output.Add(new(line, word, value[starts[index]..end],
                bounds with { X = bounds.X + index * width, Width = width }));
        }
    }

    private static bool IsLine(XElement element) => (string?)element.Attribute("class") is
        "ocr_line" or "ocrx_line" or "ocr_caption" or "ocr_header" or "ocr_textfloat";

    private static bool HasClass(XElement element, string expected) => (string?)element.Attribute("class") == expected;

    private static bool HasBox(XElement element, string key) => BoxProperty(element, key) is not null;

    private static string? BoxProperty(XElement element, string key) =>
        ((string?)element.Attribute("title"))?.Split(';', StringSplitOptions.TrimEntries)
            .FirstOrDefault(value => value.StartsWith(key + " ", StringComparison.Ordinal));
}
