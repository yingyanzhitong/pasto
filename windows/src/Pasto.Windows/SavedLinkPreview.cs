using System.Windows.Media.Imaging;
using Pasto.Core;

namespace Pasto.Windows;

internal static class SavedLinkPreview
{
    internal readonly record struct Key(string Path, string Address)
    {
        internal FileCardPreviewCache.Key ArtworkCacheKey => new(Path, default, Address);
    }
    internal sealed record Artwork(BitmapSource? Image, bool IsIcon);

    private static readonly FileCardPreviewCache Links = new(ReadHtmlAsync);
    private static readonly FileCardPreviewCache Images = new(DecodeArtworkAsync, maximumEntries: 32);
    private static readonly Artwork NoArtwork = new(null, false);

    internal static Key? KeyFor(ClipboardEntry? entry) =>
        entry?.LinkHtmlPath is { } path && Uri.TryCreate(entry.LinkAddress.Trim(), UriKind.Absolute, out var target)
            ? new Key(path, target.AbsoluteUri) : null;

    internal static async Task<IReadOnlyList<LinkClipboardMetadata.StoredLink>?> ReadLinksAsync(string path, CancellationToken token) =>
        (IReadOnlyList<LinkClipboardMetadata.StoredLink>?)await Links.LoadAsync(new(path, default), token).ConfigureAwait(false);

    internal static IReadOnlyList<LinkClipboardMetadata.StoredLink>? FindLinks(string path) =>
        (IReadOnlyList<LinkClipboardMetadata.StoredLink>?)Links.Find(new(path, default));

    internal static Artwork? FindArtwork(Key key) => (Artwork?)Images.Find(key.ArtworkCacheKey);

    internal static async Task<Artwork> ReadArtworkAsync(Key key, CancellationToken token) =>
        (Artwork?)await Images.LoadAsync(key.ArtworkCacheKey, token, key.Address).ConfigureAwait(false) ?? NoArtwork;

    private static Task<object?> ReadHtmlAsync(string path, string? _, CancellationToken token) => Task.Run<object?>(() =>
    {
        try
        {
            using var stream = File.OpenRead(path);
            if (stream.Length > LinkClipboardMetadata.MaximumHtmlBytes) return Array.Empty<LinkClipboardMetadata.StoredLink>();
            var data = new byte[(int)stream.Length];
            stream.ReadExactly(data);
            token.ThrowIfCancellationRequested();
            return LinkClipboardMetadata.ReadLinks(data);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return null; }
    }, token);

    private static async Task<object?> DecodeArtworkAsync(string path, string? address, CancellationToken token)
    {
        var links = await ReadLinksAsync(path, token).ConfigureAwait(false);
        if (links is null) return null;
        var bytes = links.FirstOrDefault(item => item.Address.AbsoluteUri == address && item.Artwork is not null)?.Artwork;
        if (bytes is null) return NoArtwork;
        return await Task.Run(() =>
        {
            try
            {
                using var stream = new MemoryStream(bytes, writable: false);
                var image = FileCardPreview.ReadBitmap(stream, 640, out var source, maximumPixels: 4_000_000);
                return image is null ? NoArtwork : new Artwork(image, source.Width == source.Height);
            }
            catch (Exception error) when (error is IOException or ArgumentException or NotSupportedException or FileFormatException)
            {
                return NoArtwork;
            }
        }, token).ConfigureAwait(false);
    }
}
