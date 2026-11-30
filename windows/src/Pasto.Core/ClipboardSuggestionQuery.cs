using System.Buffers;
using System.Globalization;
using System.Text;

namespace Pasto.Core;

public sealed class ClipboardSuggestionQuery
{
    private readonly string[] _words;
    private readonly string[] _displayWords;
    private readonly string _text;

    public ClipboardSuggestionQuery(string text)
    {
        var trimmed = text.Trim();
        _text = Fold(trimmed);
        _words = _text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        _displayWords = trimmed == _text ? _words : trimmed.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
    }

    public bool IsEmpty => _words.Length == 0;

    public bool MatchesType(string title) =>
        !IsEmpty && Fold(title).StartsWith(_text, StringComparison.OrdinalIgnoreCase);

    public bool MatchesName(string name) => MatchesWords(Fold(name), _words);

    public IReadOnlyList<Range> HighlightRanges(string title)
    {
        var ranges = new List<Range>();
        return MatchesWords(title, _displayWords, ranges) ? ranges : [];
    }

    private static bool MatchesWords(string value, string[] words, List<Range>? ranges = null)
    {
        if (words.Length == 0) return false;
        var offset = 0;
        foreach (var word in words)
        {
            int found;
            do
            {
                found = value.IndexOf(word, offset, StringComparison.OrdinalIgnoreCase);
                if (found < 0) return false;
                offset = found + 1;
            }
            while (found > 0 && Rune.DecodeLastFromUtf16(value.AsSpan(0, found), out var previous, out _) == OperationStatus.Done &&
                (Rune.IsLetterOrDigit(previous) || Rune.GetUnicodeCategory(previous) == UnicodeCategory.ConnectorPunctuation));
            offset = found + word.Length;
            ranges?.Add(new Range(found, offset));
        }
        return true;
    }

    private static string Fold(string text)
    {
        try { text = text.Normalize(NormalizationForm.FormD); }
        catch (ArgumentException) { return text; }
        StringBuilder? result = null;
        var offset = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            var category = Rune.GetUnicodeCategory(rune);
            if (category is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark)
                result ??= new StringBuilder(text.Length).Append(text.AsSpan(0, offset));
            else result?.Append(text.AsSpan(offset, rune.Utf16SequenceLength));
            offset += rune.Utf16SequenceLength;
        }
        return result?.ToString() ?? text;
    }
}
