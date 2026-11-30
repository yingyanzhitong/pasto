using System.Net.Mail;
using System.Text;

namespace Pasto.Core;

public sealed record ImageTextTarget(int Start, int End, Uri Destination)
{
    public bool IsEmail => Destination.Scheme == Uri.UriSchemeMailto;

    internal static IReadOnlyList<ImageTextTarget> Find(IReadOnlyList<ImageTextGlyph> glyphs, double imageAspect)
    {
        var targets = new List<ImageTextTarget>();
        var text = new StringBuilder();
        for (var start = 0; start < glyphs.Count;)
        {
            var end = start + 1;
            while (end < glyphs.Count && ContinuesToken(glyphs[end - 1], glyphs[end], imageAspect)) end++;
            var first = start;
            var last = end;
            while (first < last && IsPunctuation(glyphs[first].Text, "([{\"'“‘〈《<")) first++;
            while (first < last && IsPunctuation(glyphs[last - 1].Text, ".,;:!?，。；：！？\"'”’〉》>]}")) last--;
            if (last > first && glyphs[last - 1].Text == ")" &&
                !Enumerable.Range(first, last - first).Any(index => glyphs[index].Text.Contains('('))) last--;
            text.Clear();
            for (var index = first; index < last; index++) text.Append(glyphs[index].Text);
            if (DestinationFor(text.ToString()) is { } destination)
                targets.Add(new(first, last, destination));
            start = end;
        }
        return targets;
    }

    private static bool ContinuesToken(ImageTextGlyph left, ImageTextGlyph right, double imageAspect)
    {
        if (left.Line != right.Line) return false;
        if (left.Word == right.Word) return true;
        const string linkSeparators = ":/@._-?=&%#~";
        var gap = right.Bounds.X - (left.Bounds.X + left.Bounds.Width);
        return gap * imageAspect <= Math.Min(left.Bounds.Height, right.Bounds.Height) * 0.22 &&
            (linkSeparators.Contains(left.Text[^1]) || linkSeparators.Contains(right.Text[0]));
    }

    private static bool IsPunctuation(string glyph, string characters) => glyph.Length == 1 && characters.Contains(glyph[0]);

    private static Uri? DestinationFor(string value)
    {
        if (value.Length is < 4 or > 2048 || value.Any(character => char.IsControl(character) || char.IsWhiteSpace(character) ||
            character is '<' or '>' or '\\' or '"')) return null;
        if (value.StartsWith("www.", StringComparison.OrdinalIgnoreCase)) value = "https://" + value;
        if (value.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
        {
            return Uri.TryCreate(value, UriKind.Absolute, out var url) && url.IsWellFormedOriginalString() &&
                url.HostNameType != UriHostNameType.Unknown && url.UserInfo.Length == 0 ? url : null;
        }

        if (value.Contains(':') || !MailAddress.TryCreate(value, out var address) || address.Address != value ||
            Uri.CheckHostName(address.Host) != UriHostNameType.Dns || !address.Host.Contains('.') ||
            address.User.StartsWith('.') || address.User.EndsWith('.') || address.User.Contains("..")) return null;
        return Uri.TryCreate("mailto:" + Uri.EscapeDataString(address.User) + "@" + address.Host, UriKind.Absolute, out var email)
            ? email : null;
    }
}
