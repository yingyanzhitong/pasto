using System.Security.Cryptography;

namespace Pasto.Core;

public sealed partial class ClipboardRepository
{
    public const int MaximumFileCardSnapshotBytes = 512 * 1024;
    // A history restore changes copied_at, but does not start another file capture.
    private const string CurrentFileCapture = """
        id = $id AND kind = $kind AND text = $path
        AND COALESCE((SELECT captured_at FROM file_capture_times WHERE item_id = items.id), copied_at) = $capturedAt
        """;

    public Task<(byte[] Bytes, bool IsComplete, long? FirstFileSize)?> ReadFilePreviewAsync(long id, int byteLimit,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(byteLimit);
        return ExecuteAsync<(byte[], bool, long?)?>(connection =>
        {
            using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT f.content_hash, size.byte_count
                FROM formats f JOIN items i ON i.id = f.item_id
                LEFT JOIN file_preview_sizes size ON size.item_id = i.id AND size.copied_at = i.copied_at
                WHERE f.item_id = $id AND f.format = 'FileDrop'
                """;
            command.Parameters.AddWithValue("$id", id);
            using var result = command.ExecuteReader();
            if (!result.Read()) return null;
            var (bytes, isComplete) = ReadContentPrefix(result.GetString(0), byteLimit, cancellationToken);
            return (bytes, isComplete, result.IsDBNull(1) ? null : result.GetInt64(1));
        }, cancellationToken);
    }

    public Task<bool> SaveFilePreviewSizeAsync(long id, DateTimeOffset copiedAt, string paths, long byteCount,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(byteCount);
        return ExecuteAsync(connection =>
        {
            using var command = connection.CreateCommand();
            command.CommandText = $"""
                INSERT INTO file_preview_sizes(item_id, copied_at, byte_count)
                SELECT id, copied_at, $bytes FROM items WHERE {CurrentFileCapture}
                ON CONFLICT(item_id) DO UPDATE SET copied_at = excluded.copied_at, byte_count = excluded.byte_count
                """;
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$kind", (int)ClipboardKind.Files);
            command.Parameters.AddWithValue("$capturedAt", copiedAt.ToUnixTimeMilliseconds());
            command.Parameters.AddWithValue("$path", paths);
            command.Parameters.AddWithValue("$bytes", byteCount);
            return command.ExecuteNonQuery() == 1;
        }, cancellationToken);
    }

    public async Task<bool> SaveFileCardSnapshotAsync(long id, DateTimeOffset copiedAt, string path, byte[] snapshot,
        CancellationToken cancellationToken = default)
    {
        if (snapshot.Length is 0 or > MaximumFileCardSnapshotBytes)
            throw new ArgumentException("文件卡片的预览数据大小无效。", nameof(snapshot));

        var hash = Convert.ToHexStringLower(SHA256.HashData(snapshot));
        var destination = ContentPath(hash);
        string? temporary = null;
        try
        {
            await Task.Run(() =>
            {
                if (File.Exists(destination)) return;
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
                WriteTemporaryContent(temporary, snapshot);
            }, cancellationToken).ConfigureAwait(false);

            return await ExecuteAsync(connection =>
            {
                using var command = connection.CreateCommand();
                command.CommandText = $"SELECT 1 FROM items WHERE {CurrentFileCapture}";
                command.Parameters.AddWithValue("$id", id);
                command.Parameters.AddWithValue("$kind", (int)ClipboardKind.Files);
                command.Parameters.AddWithValue("$capturedAt", copiedAt.ToUnixTimeMilliseconds());
                command.Parameters.AddWithValue("$path", path);
                if (command.ExecuteScalar() is null) return false;

                cancellationToken.ThrowIfCancellationRequested();
                if (!File.Exists(destination))
                {
                    if (temporary is not null) File.Move(temporary, destination);
                    else WriteContent(snapshot); // Cleanup can remove an unreferenced hash while staging is skipped.
                }
                command.Parameters.AddWithValue("$thumbnail", hash);
                command.CommandText = $"UPDATE items SET thumbnail_hash = $thumbnail WHERE {CurrentFileCapture}";
                return command.ExecuteNonQuery() == 1;
            }, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            if (temporary is not null && File.Exists(temporary)) File.Delete(temporary);
        }
    }
}
