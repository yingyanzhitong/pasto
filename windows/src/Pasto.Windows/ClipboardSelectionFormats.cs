using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Documents;

namespace Pasto.Windows;

internal static class ClipboardSelectionFormats
{
    internal static IReadOnlyDictionary<string, byte[]> Combine(
        IReadOnlyList<IReadOnlyDictionary<string, byte[]>> items, bool textSelection, bool plainText)
    {
        if (textSelection) return CombineText(items, plainText);

        var files = new List<string>();
        byte[]? image = null;
        foreach (var item in items)
        {
            if (item.TryGetValue(DataFormats.FileDrop, out var entryFiles))
                files.AddRange(JsonSerializer.Deserialize<string[]>(entryFiles) ?? []);
            else if (item.TryGetValue(ClipboardService.ImageFormat, out var entryImage))
            {
                if (image is not null)
                    throw new InvalidDataException("多张位图可加入 Pasto Stack 逐项粘贴。");
                image = entryImage;
            }
        }
        if (image is not null && files.Count != 0)
            throw new InvalidDataException("文件与位图可加入 Pasto Stack 逐项粘贴。");
        if (files.Count != 0) return new Dictionary<string, byte[]> { [DataFormats.FileDrop] = JsonSerializer.SerializeToUtf8Bytes(files) };
        if (image is not null) return new Dictionary<string, byte[]> { [ClipboardService.ImageFormat] = image };
        throw new InvalidDataException("所选记录没有可用内容。");
    }

    private static IReadOnlyDictionary<string, byte[]> CombineText(
        IReadOnlyList<IReadOnlyDictionary<string, byte[]>> items, bool plainText)
    {
        var text = new List<string>();
        var combined = plainText ? null : new FlowDocument();
        foreach (var item in items)
        {
            var rich = !plainText && item.TryGetValue(DataFormats.Rtf, out var rtf) ? ReadRichText(rtf) : null;
            if (rich is not null)
            {
                var value = DocumentText(rich);
                if (value.Length == 0) continue;
                text.Add(value);
                while (rich.Blocks.FirstBlock is { } block)
                {
                    rich.Blocks.Remove(block);
                    combined!.Blocks.Add(block);
                }
            }
            else if (item.TryGetValue(DataFormats.UnicodeText, out var unicode) && unicode.Length != 0)
            {
                var value = Encoding.UTF8.GetString(unicode);
                text.Add(value);
                combined?.Blocks.Add(new Paragraph(new Run(value)));
            }
        }
        if (text.Count == 0) throw new InvalidDataException("所选记录没有可用文本。");
        var formats = new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(string.Join("\r\n", text)) };
        if (combined is not null)
        {
            using var buffer = new MemoryStream();
            new TextRange(combined.ContentStart, combined.ContentEnd).Save(buffer, DataFormats.Rtf);
            if (buffer.Length + formats[DataFormats.UnicodeText].Length > ClipboardService.MaximumBytes)
                throw new InvalidDataException("合并后的剪贴板内容超过 64 MiB。");
            formats.Add(DataFormats.Rtf, buffer.ToArray());
        }
        else if (formats[DataFormats.UnicodeText].Length > ClipboardService.MaximumBytes)
            throw new InvalidDataException("合并后的剪贴板内容超过 64 MiB。");
        return formats;
    }

    internal static string? ProjectRichText(byte[] bytes) =>
        ReadRichText(bytes) is { } document ? DocumentText(document) : null;

    internal static string DocumentText(FlowDocument document)
    {
        var text = new TextRange(document.ContentStart, document.ContentEnd).Text;
        return text.EndsWith("\r\n", StringComparison.Ordinal) ? text[..^2] : text;
    }

    internal static FlowDocument? ReadRichText(byte[] bytes)
    {
        try
        {
            var document = new FlowDocument();
            using var stream = new MemoryStream(bytes, writable: false);
            var range = new TextRange(document.ContentStart, document.ContentEnd);
            range.Load(stream, DataFormats.Rtf);
            return range.IsEmpty ? null : document;
        }
        catch (Exception error) when (error is IOException or ArgumentException or FileFormatException or
            InvalidOperationException or System.Windows.Markup.XamlParseException)
        {
            return null;
        }
    }
}
