using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Pasto.Core;
using global::Windows.ApplicationModel.DataTransfer;
using global::Windows.Storage;
using global::Windows.Storage.Streams;

namespace Pasto.Windows;

internal readonly record struct PreviewTextShare(string Text, string? Rtf = null);

internal static class PreviewShareContent
{
    internal static PreviewTextShare? CaptureSelection(TextBoxBase control) => control switch
    {
        TextBox { SelectionLength: > 0 } text => new(text.SelectedText),
        LongPlainTextPreview { Selection.IsEmpty: false } longText => new(longText.ReadSelectedOriginalText()),
        RichCardPreview { Selection.IsEmpty: false } rich => rich.CaptureShareSelection(),
        _ => null
    };

    internal static bool FillSelection(PreviewTextShare selection, DataPackage data)
    {
        if (selection.Text.Length == 0) return false;
        data.Properties.Title = "文本选区";
        data.RequestedOperation = DataPackageOperation.Copy;
        data.SetText(selection.Text);
        if (selection.Rtf is { Length: > 0 } rtf) data.SetRtf(rtf);
        return true;
    }

    internal static bool HasShareFormat(ClipboardEntry entry) => entry.Kind switch
    {
        ClipboardKind.Files => (entry.StoredFormats & ClipboardFormats.Files) != 0,
        ClipboardKind.Image => (entry.StoredFormats & ClipboardFormats.Image) != 0,
        _ => entry.HasPlainText
    };

    internal static async Task<bool> CanShareFilesAsync(ClipboardRepository repository, ClipboardEntry entry, CancellationToken token) =>
        (await ReadFilesAsync(repository, entry.Id, token).ConfigureAwait(false)).Count > 0;

    internal static async Task<bool> FillAsync(ClipboardRepository repository, ClipboardEntry entry, DataPackage data)
    {
        if (!HasShareFormat(entry)) return false;
        data.Properties.Title = entry.DisplayTitle;
        data.RequestedOperation = DataPackageOperation.Copy;

        if (entry.Kind == ClipboardKind.Files)
        {
            var paths = await ReadFilesAsync(repository, entry.Id, CancellationToken.None);
            if (paths.Count == 0) return false;
            var storage = new List<IStorageItem>(paths.Count);
            foreach (var file in paths)
            {
                IStorageItem item = file.IsDirectory
                    ? await StorageFolder.GetFolderFromPathAsync(file.Path)
                    : await StorageFile.GetFileFromPathAsync(file.Path);
                storage.Add(item);
            }
            data.SetStorageItems(storage, true);
            return true;
        }

        var format = entry.Kind == ClipboardKind.Image ? ClipboardService.ImageFormat : DataFormats.UnicodeText;
        var stored = await repository.ReadPreviewFormatAsync(entry.Id, format, ClipboardService.MaximumBytes, CancellationToken.None);
        if (stored is not { IsComplete: true, Bytes.Length: > 0 } content) return false;
        if (entry.Kind == ClipboardKind.Image)
        {
            ReadOnlySpan<byte> pngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
            if (!content.Bytes.AsSpan().StartsWith(pngSignature)) return false;
            var stream = new MemoryStream(content.Bytes, writable: false).AsRandomAccessStream();
            data.SetBitmap(RandomAccessStreamReference.CreateFromStream(stream));
            return true;
        }

        var text = Encoding.UTF8.GetString(content.Bytes);
        if (entry.Kind == ClipboardKind.Link)
        {
            if (!Uri.TryCreate(text.Trim(), UriKind.Absolute, out var link) ||
                link.Scheme is not ("http" or "https") || string.IsNullOrEmpty(link.Host)) return false;
            data.SetWebLink(link);
        }
        else data.SetText(text);
        return true;
    }

    private static async Task<IReadOnlyList<(string Path, bool IsDirectory)>> ReadFilesAsync(
        ClipboardRepository repository, long id, CancellationToken token)
    {
        var stored = await repository.ReadPreviewFormatAsync(id, DataFormats.FileDrop, ClipboardService.MaximumBytes, token)
            .ConfigureAwait(false);
        if (stored is not { IsComplete: true } content) return [];
        return await Task.Run<IReadOnlyList<(string Path, bool IsDirectory)>>(() =>
        {
            try
            {
                var paths = JsonSerializer.Deserialize<string[]>(content.Bytes) ?? [];
                var files = new List<(string Path, bool IsDirectory)>(paths.Length);
                foreach (var path in paths)
                {
                    token.ThrowIfCancellationRequested();
                    if (string.IsNullOrEmpty(path) || FileCardPreview.ReadLocalPath(path) is not { } local) return [];
                    files.Add(local);
                }
                return files;
            }
            catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException or ArgumentException)
            { return []; }
        }, token).ConfigureAwait(false);
    }
}
