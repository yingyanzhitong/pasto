using System.Globalization;

namespace Pasto.Core;

public enum ClipboardKind { Text, Link, Image, Files, Color }

[Flags]
public enum ClipboardFormats
{
    None = 0,
    UnicodeText = 1,
    Rtf = 2,
    Html = 4,
    Image = 8,
    Files = 16
}

public sealed record ClipboardCapture(
    ClipboardKind Kind,
    string Text,
    string Source,
    IReadOnlyDictionary<string, byte[]> Formats,
    byte[]? Thumbnail = null,
    byte[]? SourceIcon = null)
{
    public bool HasDerivedPlainText { get; init; }
}

public sealed record ClipboardEntry(
    long Id,
    ClipboardKind Kind,
    string Preview,
    string Source,
    DateTimeOffset CopiedAt,
    string? ThumbnailPath,
    int? GroupColorIndex = null,
    string? SourceIconPath = null)
{
    public string LinkDomain => Uri.TryCreate(LinkAddress.Trim(), UriKind.Absolute, out var uri) ? uri.Host : LinkAddress;
    public bool HasThumbnail => ThumbnailPath is not null;
    public bool HasGroup => GroupColorIndex is not null;
    public int? ColorRgb => Kind == ClipboardKind.Color ? ParseColor(Preview) : null;
    public bool CanEdit => Kind is ClipboardKind.Text or ClipboardKind.Link || ColorRgb is not null ||
        Kind == ClipboardKind.Image && (StoredFormats & ClipboardFormats.Image) != 0;
    public int? FileCount { get; init; }
    public long? FirstFileSize { get; init; }
    internal string? FullFilePath { get; init; }
    public string FilePath => FullFilePath ?? Preview;
    public long? GroupId { get; init; }
    public bool IsInHistory { get; init; } = true;
    public bool HasPlainText { get; init; }
    public ClipboardFormats StoredFormats { get; init; }
    public string? RichTextPath { get; init; }
    public string? LinkHtmlPath { get; init; }
    internal string? FullLinkAddress { get; init; }
    public string LinkAddress => FullLinkAddress ?? Preview;
    public int? TextLength { get; init; }
    public string? Title { get; init; }
    public string DisplayTitle => string.IsNullOrEmpty(Title) ? KindLabel : Title;

    public string KindLabel => Kind == ClipboardKind.Files && FileCount is int count ? $"{count} 个文件" : LabelFor(Kind);

    public static string LabelFor(ClipboardKind kind) => kind switch
    {
        ClipboardKind.Link => "链接",
        ClipboardKind.Image => "图片",
        ClipboardKind.Files => "文件",
        ClipboardKind.Color => "颜色",
        _ => "文本"
    };

    public static ClipboardKind ClassifyText(string text)
    {
        if (ParseColor(text) is not null) return ClipboardKind.Color;
        return Uri.TryCreate(text.Trim(), UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"
            ? ClipboardKind.Link : ClipboardKind.Text;
    }

    public static int? ParseColor(string text)
    {
        if (text.Length is not (6 or 7)) return null;
        var hex = text.AsSpan();
        if (hex.Length == 7)
        {
            if (hex[0] != '#') return null;
            hex = hex[1..];
        }
        else if (hex.IndexOfAnyExceptInRange('0', '9') < 0) return null;
        foreach (var digit in hex)
            if (!char.IsAsciiHexDigit(digit)) return null;
        return int.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var rgb) ? rgb : null;
    }

    public static string? NormalizeWebLink(string text)
    {
        text = text.Trim();
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) &&
            !Uri.TryCreate("https://" + text, UriKind.Absolute, out uri)) return null;
        return uri.Scheme is "http" or "https" && uri.Host.Length > 0 ? uri.AbsoluteUri : null;
    }

    public string TimeLabel => CopiedAt.ToLocalTime().ToString("MM-dd HH:mm");
}

public sealed record ClipboardPage(IReadOnlyList<ClipboardEntry> Items, bool HasMore);

public sealed record ClipboardGroup(long Id, string Name, int ColorIndex);

public sealed record ClipboardGroupDrop(int ColorIndex, IReadOnlySet<long> MovedIds);

public sealed record ClipboardHistoryDrop(IReadOnlyDictionary<long, DateTimeOffset> Promoted, IReadOnlyList<long> ExpiredIds);

public sealed record ClipboardHistoryClear(IReadOnlySet<long> DeletedIds, IReadOnlySet<long> UnlistedIds);

public sealed record ClipboardTabLayout(IReadOnlyList<ClipboardGroup> Groups, int HistoryIndex)
{
    public const string DefaultHistoryName = "剪贴板";
    public static string NormalizeHistoryName(string name) => name.Length == 0 ? "未命名" : name;
    public string HistoryName { get; init; } = DefaultHistoryName;
}

public sealed record ClipboardTextEdit(long Id, ClipboardKind Kind, string Revision, string? Text, byte[]? Rtf);

public sealed record ClipboardImageEdit(long Id, string Revision, byte[] Png);
