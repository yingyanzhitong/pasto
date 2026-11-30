namespace Pasto.Core;

public sealed partial class ClipboardRepository
{
    public Task<bool> RenameCardAsync(long id, string? expectedTitle, string? title) => ExecuteAsync(connection =>
    {
        title = string.IsNullOrWhiteSpace(title) ? null : title.Trim();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.Parameters.AddWithValue("$item", id);
        command.CommandText = """
            SELECT t.title FROM items i LEFT JOIN item_titles t ON t.item_id = i.id WHERE i.id = $item
            """;
        var existing = command.ExecuteScalar();
        if (existing is null) return false;
        var previous = existing as string;
        if (title == previous) return true;
        if (expectedTitle != previous) return false;
        if (title is null)
            command.CommandText = "DELETE FROM item_titles WHERE item_id = $item";
        else
        {
            command.Parameters.AddWithValue("$title", title);
            command.CommandText = """
                INSERT INTO item_titles(item_id, title) VALUES($item, $title)
                ON CONFLICT(item_id) DO UPDATE SET title = excluded.title
                """;
        }
        command.ExecuteNonQuery();
        transaction.Commit();
        return true;
    });

    public Task<long?> DuplicateCardAsync(long id) => ExecuteAsync<long?>(connection =>
    {
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.Parameters.AddWithValue("$item", id);
        command.Parameters.AddWithValue("$time", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        // A copy gets a distinct storage key in the same clipboard deduplication range.
        command.CommandText = """
            INSERT INTO items(content_hash, kind, text, source, copied_at, thumbnail_hash, in_history)
            SELECT substr(content_hash, 1, 64) || ':copy:' || lower(hex(randomblob(16))),
                   kind, text, source, MAX($time, (SELECT MAX(copied_at) + 1 FROM items)), thumbnail_hash, in_history
            FROM items WHERE id = $item RETURNING id;
            """;
        if (command.ExecuteScalar() is not long copy) return null;
        command.Parameters.AddWithValue("$copy", copy);
        command.CommandText = """
            INSERT INTO formats(item_id, format, content_hash)
                SELECT $copy, format, content_hash FROM formats WHERE item_id = $item;
            INSERT INTO item_titles(item_id, title)
                SELECT $copy, title FROM item_titles WHERE item_id = $item;
            INSERT INTO item_text_lengths(item_id, utf16_length)
                SELECT $copy, utf16_length FROM item_text_lengths WHERE item_id = $item;
            INSERT INTO file_preview_sizes(item_id, copied_at, byte_count)
                SELECT $copy, duplicate.copied_at, size.byte_count
                FROM file_preview_sizes size
                JOIN items original ON original.id = size.item_id AND original.copied_at = size.copied_at
                JOIN items duplicate ON duplicate.id = $copy
                WHERE original.id = $item;
            INSERT INTO group_items(item_id, group_id)
                SELECT $copy, group_id FROM group_items WHERE item_id = $item;
            INSERT INTO group_item_order(item_id, group_id, ordinal)
                SELECT $copy, group_id, ordinal FROM group_item_order WHERE item_id = $item;
            """;
        command.ExecuteNonQuery();
        transaction.Commit();
        return copy;
    });
}
