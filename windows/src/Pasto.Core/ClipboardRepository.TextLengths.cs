using Microsoft.Data.Sqlite;

namespace Pasto.Core;

public sealed partial class ClipboardRepository
{
    public const int SummaryLength = 600;

    private static void WriteLongTextLength(SqliteConnection connection, SqliteTransaction transaction, long id, string text)
    {
        if (text.Length < SummaryLength) return;
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO item_text_lengths(item_id, utf16_length) VALUES($id, $length)
            ON CONFLICT(item_id) DO UPDATE SET utf16_length = excluded.utf16_length
            """;
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$length", text.Length);
        command.ExecuteNonQuery();
    }

    public async Task<int> BackfillTextLengthsAsync(CancellationToken token)
    {
        var updated = 0;
        long after = 0;
        while (true)
        {
            var (last, count) = await ExecuteAsync(connection =>
            {
                using var transaction = connection.BeginTransaction();
                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = """
                    SELECT id, text FROM items
                    WHERE id > $after AND kind = $kind AND length(text) >= $limit
                    AND NOT EXISTS (SELECT 1 FROM item_text_lengths WHERE item_id = items.id)
                    ORDER BY id LIMIT 16
                    """;
                command.Parameters.AddWithValue("$after", after);
                command.Parameters.AddWithValue("$kind", (int)ClipboardKind.Text);
                command.Parameters.AddWithValue("$limit", SummaryLength);
                var batch = new List<(long Id, int Length)>();
                using (var rows = command.ExecuteReader())
                    while (rows.Read())
                    {
                        token.ThrowIfCancellationRequested();
                        batch.Add((rows.GetInt64(0), rows.GetString(1).Length));
                    }
                if (batch.Count == 0) return (after, 0);
                command.Parameters.Clear();
                command.CommandText = "INSERT INTO item_text_lengths(item_id, utf16_length) VALUES($id, $length)";
                var id = command.Parameters.Add("$id", SqliteType.Integer);
                var length = command.Parameters.Add("$length", SqliteType.Integer);
                foreach (var record in batch)
                {
                    id.Value = record.Id;
                    length.Value = record.Length;
                    command.ExecuteNonQuery();
                }
                transaction.Commit();
                return (batch[^1].Id, batch.Count);
            }, token).ConfigureAwait(false);
            if (count == 0) return updated;
            after = last;
            updated += count;
        }
    }
}
