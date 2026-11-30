using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Pasto.Core;

public static partial class LinkClipboardMetadata
{
    public const int MaximumHtmlBytes = 256 * 1024;

    public sealed record StoredLink(Uri Address, string? Name, byte[]? Artwork = null);

    public static IReadOnlyList<StoredLink> ReadLinks(ReadOnlySpan<byte> html)
    {
        if (html.IsEmpty || html.Length > MaximumHtmlBytes) return [];
        var prefix = Encoding.UTF8.GetString(html[..Math.Min(html.Length, 8192)]).TrimStart('\uFEFF')
            .Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        if (prefix.StartsWith("Version:", StringComparison.OrdinalIgnoreCase))
        {
            // CF_HTML fragment positions count UTF-8 bytes from the start of the payload.
            if (!int.TryParse(StartFragment().Match(prefix).Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var start) ||
                !int.TryParse(EndFragment().Match(prefix).Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var end) ||
                end <= start || end > html.Length) return [];
            html = html[start..end];
        }

        var links = new List<StoredLink>();
        var fragment = Encoding.UTF8.GetString(html);
        foreach (Match anchor in LinkMarkup().Matches(fragment))
        {
            if (!anchor.Groups["label"].Success) continue;
            var href = ReadAttribute(anchor.Groups["attributes"].Value, "href");
            if (!Uri.TryCreate(href, UriKind.Absolute, out var url) || url.Scheme is not ("http" or "https")) continue;
            var contents = anchor.Groups["label"].Value;
            var name = WebUtility.HtmlDecode(NonTextMarkup().Replace(contents, ""));
            name = Whitespace().Replace(name, " ").Trim();
            if (name.Length > 256) name = name[..(char.IsHighSurrogate(name[255]) ? 255 : 256)];
            var artwork = ReadArtwork(contents);
            var title = name.Length == 0 || name == href ? null : name;
            if (title is not null || artwork is not null) links.Add(new(url, title, artwork));
            if (links.Count == 32) break;
        }
        return links;
    }

    private static string? ReadAttribute(string attributes, string key)
    {
        foreach (Match attribute in HtmlAttribute().Matches(attributes))
            if (attribute.Groups["key"].Value.Equals(key, StringComparison.OrdinalIgnoreCase))
                return WebUtility.HtmlDecode(attribute.Groups["value"].Value).Trim();
        return null;
    }

    private static byte[]? ReadArtwork(string contents)
    {
        foreach (Match image in ImageMarkup().Matches(contents))
        {
            if (!image.Groups["attributes"].Success || ReadAttribute(image.Groups["attributes"].Value, "src") is not { } source) continue;
            var comma = source.IndexOf(',');
            if (comma < 0) continue;
            var kind = source[..comma].ToLowerInvariant();
            if (kind is not ("data:image/png;base64" or "data:image/jpeg;base64" or "data:image/gif;base64")) continue;
            var data = new byte[(source.Length - comma - 1) * 3 / 4];
            if (!Convert.TryFromBase64Chars(source.AsSpan(comma + 1), data, out var length)) continue;
            var bytes = data.AsSpan(0, length);
            if (kind == "data:image/png;base64" && bytes is [137, 80, 78, 71, 13, 10, 26, 10, ..] ||
                kind == "data:image/jpeg;base64" && bytes is [255, 216, 255, ..] ||
                kind == "data:image/gif;base64" && (bytes.StartsWith("GIF87a"u8) || bytes.StartsWith("GIF89a"u8)))
                return bytes.ToArray();
        }
        return null;
    }

    public static string DisplayAddress(string address)
    {
        if (!Uri.TryCreate(address.Trim(), UriKind.Absolute, out var url) || url.Scheme is not ("http" or "https")) return address;
        var result = url.IdnHost.Replace("www.", "", StringComparison.Ordinal) +
            url.GetComponents(UriComponents.Path | UriComponents.KeepDelimiter, UriFormat.SafeUnescaped);
        if (!result.StartsWith("pasteapp.io", StringComparison.Ordinal)) result += url.Query;
        return result.Trim('/');
    }

    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking;
    private const string CommentsAndRawText = @"<!--.*?-->|<script\b[^>]*>.*?</script\s*>|<style\b[^>]*>.*?</style\s*>";

    [GeneratedRegex(@"^StartFragment:[ \t]*([0-9]+)", Options | RegexOptions.Multiline)]
    private static partial Regex StartFragment();

    [GeneratedRegex(@"^EndFragment:[ \t]*([0-9]+)", Options | RegexOptions.Multiline)]
    private static partial Regex EndFragment();

    [GeneratedRegex(CommentsAndRawText + "|<a\\s+(?<attributes>(?:\"[^\"]*\"|'[^']*'|[^'\">])*)>(?<label>.*?)</a\\s*>", Options | RegexOptions.Singleline)]
    private static partial Regex LinkMarkup();

    [GeneratedRegex(CommentsAndRawText + "|<img\\s+(?<attributes>(?:\"[^\"]*\"|'[^']*'|[^'\">])*)>", Options | RegexOptions.Singleline)]
    private static partial Regex ImageMarkup();

    [GeneratedRegex("(?<key>[^\\s=]+)\\s*=\\s*(?:\"(?<value>[^\"]*)\"|'(?<value>[^']*)'|(?<value>[^\\s'\"=<>]+))", Options)]
    private static partial Regex HtmlAttribute();

    [GeneratedRegex(CommentsAndRawText + @"|<[^>]+>", Options | RegexOptions.Singleline)]
    private static partial Regex NonTextMarkup();

    [GeneratedRegex(@"\s+", RegexOptions.NonBacktracking)]
    private static partial Regex Whitespace();
}
