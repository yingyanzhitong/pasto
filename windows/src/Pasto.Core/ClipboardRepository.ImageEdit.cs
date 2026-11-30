namespace Pasto.Core;

public sealed partial class ClipboardRepository
{
    public const string StoredImageFormat = "Pasto.PNG";
    private const int MaximumImageBytes = 64 * 1024 * 1024;

    public Task<ClipboardImageEdit?> ReadImageEditAsync(long id, CancellationToken cancellationToken = default) =>
        ExecuteAsync<ClipboardImageEdit?>(connection =>
        {
            using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT items.content_hash, formats.content_hash
                FROM items JOIN formats ON formats.item_id = items.id
                WHERE items.id = $id AND items.kind = $kind AND formats.format = $format
                """;
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$kind", (int)ClipboardKind.Image);
            command.Parameters.AddWithValue("$format", StoredImageFormat);
            using var reader = command.ExecuteReader();
            if (!reader.Read()) return null;
            var revision = reader.GetString(0);
            using var stream = File.OpenRead(ContentPath(reader.GetString(1)));
            if (stream.Length is <= 0 or > MaximumImageBytes) return null;
            var bytes = new byte[(int)stream.Length];
            stream.ReadExactly(bytes);
            cancellationToken.ThrowIfCancellationRequested();
            return new ClipboardImageEdit(id, revision, bytes);
        }, cancellationToken);

    public Task<bool> UpdateImageEditAsync(ClipboardImageEdit original, int width, int height, byte[] png, byte[] thumbnail) =>
        ExecuteAsync(connection =>
        {
            if (width <= 0 || height <= 0 || (long)width * height > 32_000_000 ||
                png.Length is <= 0 or > MaximumImageBytes || thumbnail.Length is <= 0 or > MaximumImageBytes)
                throw new ArgumentException("编辑后的图片超出支持的尺寸或文件大小。");
            var formats = new Dictionary<string, byte[]>(StringComparer.Ordinal) { [StoredImageFormat] = png };
            return UpdateEditedContent(connection, original.Id, original.Revision, ClipboardKind.Image,
                ClipboardKind.Image, $"图片 {width} × {height}", formats, thumbnail);
        });
}
