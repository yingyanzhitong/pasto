using System.Globalization;

namespace Pasto.Windows;

internal readonly record struct TextPreviewMetrics(int Characters, int Words, int Lines)
{
    internal static TextPreviewMetrics Count(string text, CancellationToken token = default)
    {
        var words = 0;
        var lines = text.Length == 0 ? 0 : 1;
        var inWord = false;
        for (var index = 0; index < text.Length; index++)
        {
            if ((index & 0x3fff) == 0) token.ThrowIfCancellationRequested();
            var character = text[index];
            // Foundation separates words at horizontal whitespace, and counts CR and LF separately.
            var separator = character is ' ' or '\t' or '\u200B' ||
                character > '\u007f' && char.GetUnicodeCategory(character) == UnicodeCategory.SpaceSeparator;
            if (!separator && !inWord) words++;
            if (character is '\r' or '\n' or '\v' or '\f' or '\u0085' or '\u2028' or '\u2029') lines++;
            inWord = !separator;
        }
        var characters = 0;
        var nextCancellationCheck = 0;
        for (var offset = 0; offset < text.Length; characters++)
        {
            if (offset >= nextCancellationCheck)
            {
                token.ThrowIfCancellationRequested();
                nextCancellationCheck = offset + 16_384;
            }
            offset += StringInfo.GetNextTextElementLength(text.AsSpan(offset));
        }
        return new(characters, words, lines);
    }

    internal static TextPreviewMetrics CountDocumentText(string text)
    {
        // WPF emits CRLF between paragraphs and after the document's last paragraph.
        if (text.EndsWith("\r\n", StringComparison.Ordinal)) text = text[..^2];
        return Count(text.Replace("\r\n", "\n", StringComparison.Ordinal));
    }

    public override string ToString() => $"{Characters:N0} 个字符  ·  {Words:N0} 单词  ·  {Lines:N0} 行";
}
