using Microsoft.Data.Sqlite;
using System.Security.Cryptography;
using System.Text;

namespace Pasto.Core;

public sealed partial class ClipboardRepository
{
    public const string UnprojectedRichText = "富文本内容";
    private static readonly string EmptyTextHash = Convert.ToHexStringLower(SHA256.HashData([]));
    private const string MissingPlainText = """
        NOT EXISTS (SELECT 1 FROM formats
            WHERE item_id = items.id AND format = 'UnicodeText' AND content_hash <> $empty)
        """;

    public async Task<int> EnrichLegacyRichTextAsync(Func<byte[], string?> project, CancellationToken token)
    {
        var updated = 0;
        long after = 0;
        while (true)
        {
            var batch = await ExecuteAsync(connection =>
            {
                using var command = connection.CreateCommand();
                command.CommandText = $"""
                    SELECT items.id, items.content_hash, formats.content_hash
                    FROM items JOIN formats ON formats.item_id = items.id AND formats.format = 'Rich Text Format'
                    WHERE items.id > $after AND items.kind = $kind AND items.text = $placeholder AND {MissingPlainText}
                    ORDER BY items.id LIMIT 16
                    """;
                command.Parameters.AddWithValue("$after", after);
                BindMissingRichText(command);
                var records = new List<(long Id, string Revision, string RichHash)>();
                using var reader = command.ExecuteReader();
                while (reader.Read()) records.Add((reader.GetInt64(0), reader.GetString(1), reader.GetString(2)));
                return records;
            }, token).ConfigureAwait(false);
            if (batch.Count == 0) return updated;
            foreach (var (id, revision, richHash) in batch)
            {
                token.ThrowIfCancellationRequested();
                after = id;
                byte[] bytes;
                try { bytes = await File.ReadAllBytesAsync(ContentPath(richHash), token).ConfigureAwait(false); }
                catch (FileNotFoundException) { continue; }
                catch (DirectoryNotFoundException) { continue; }
                if (project(bytes) is not { Length: > 0 } text) continue;

                if (await ExecuteAsync(connection =>
                {
                    using var transaction = connection.BeginTransaction();
                    using var command = connection.CreateCommand();
                    command.Transaction = transaction;
                    command.CommandText = $"""
                        SELECT 1 FROM items WHERE id = $id AND content_hash = $revision
                        AND kind = $kind AND text = $placeholder AND {MissingPlainText}
                        """;
                    command.Parameters.AddWithValue("$id", id);
                    command.Parameters.AddWithValue("$revision", revision);
                    BindMissingRichText(command);
                    if (command.ExecuteScalar() is null) return false;
                    SaveRichTextProjection(connection, transaction, id, text);
                    transaction.Commit();
                    return true;
                }, token).ConfigureAwait(false)) updated++;
            }
        }
    }

    private static void BindMissingRichText(SqliteCommand command)
    {
        command.Parameters.AddWithValue("$kind", (int)ClipboardKind.Text);
        command.Parameters.AddWithValue("$placeholder", UnprojectedRichText);
        command.Parameters.AddWithValue("$empty", EmptyTextHash);
    }

    private void SaveRichTextProjection(SqliteConnection connection, SqliteTransaction transaction, long id, string text)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO formats(item_id, format, content_hash) VALUES($id, 'UnicodeText', $hash)
            ON CONFLICT(item_id, format) DO UPDATE SET content_hash = excluded.content_hash
            WHERE formats.content_hash = $empty;
            """;
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$hash", WriteContent(Encoding.UTF8.GetBytes(text)));
        command.Parameters.AddWithValue("$empty", EmptyTextHash);
        command.ExecuteNonQuery();
        command.CommandText = "UPDATE items SET text = $text WHERE id = $id AND text = $placeholder";
        command.Parameters.AddWithValue("$placeholder", UnprojectedRichText);
        command.Parameters.AddWithValue("$text", text);
        if (command.ExecuteNonQuery() != 0) WriteLongTextLength(connection, transaction, id, text);
    }
}
