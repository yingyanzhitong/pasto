using System.Windows;
using System.Windows.Media.Imaging;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed record ClipboardSnapshot(ClipboardKind Kind, string Text, Dictionary<string, byte[]> Formats,
    BitmapSource? Bitmap, long QueuedBytes)
{
    internal const long MaximumQueuedBytes = 128 * 1024 * 1024;

    internal ClipboardCapture Encode(string source)
    {
        if (Bitmap is null)
        {
            if (Kind == ClipboardKind.Text &&
                (!Formats.TryGetValue(DataFormats.UnicodeText, out var plain) || plain.Length == 0) &&
                Formats.TryGetValue(DataFormats.Rtf, out var rtf) &&
                ClipboardSelectionFormats.ProjectRichText(rtf) is { Length: > 0 } text)
                return new ClipboardCapture(Kind, text, source, Formats) { HasDerivedPlainText = true };
            return new ClipboardCapture(Kind, Text, source, Formats);
        }
        var png = ClipboardService.EncodePng(Bitmap);
        if (png.Length > ClipboardService.MaximumBytes)
            throw new InvalidDataException("图片内容超过 64 MiB。");
        if (png.Length + Formats.Values.Sum(bytes => (long)bytes.Length) > ClipboardService.MaximumBytes)
            throw new InvalidDataException("剪贴板内容超过 64 MiB。");

        var formats = new Dictionary<string, byte[]>(Formats, StringComparer.Ordinal) { [ClipboardService.ImageFormat] = png };
        var thumbnail = Kind == ClipboardKind.Image ? ClipboardService.EncodeThumbnail(Bitmap) : null;
        return new ClipboardCapture(Kind, Text, source, formats, thumbnail);
    }
}
