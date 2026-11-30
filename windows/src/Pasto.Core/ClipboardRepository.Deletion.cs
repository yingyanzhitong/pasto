using System.Text.Json;

namespace Pasto.Core;

public sealed partial class ClipboardRepository
{
    public Task<(int Removed, long? Neighbor)> RemoveCardsAsync(
        ClipboardSearchScope scope, IReadOnlyList<long> selectedIds) => ExecuteAsync(connection =>
    {
        if (selectedIds.Count == 0) return (0, (long?)null);
        var selected = selectedIds.ToHashSet();
        // Resolve the neighbor in the applied scope, using only IDs. The storage
        // lock covers this read and the write, including access from MCP.
        var visible = ReadSearchIds(connection, scope, -1, default);
        var first = visible.FindIndex(selected.Contains);
        var last = visible.FindLastIndex(selected.Contains);
        if (first < 0) return (0, (long?)null);
        long? neighbor = last + 1 < visible.Count ? visible[last + 1] : first > 0 ? visible[first - 1] : null;
        var confirmed = visible.Where(selected.Contains).ToArray();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.Parameters.AddWithValue("$ids", JsonSerializer.Serialize(confirmed));
        const string ids = "SELECT value FROM json_each($ids)";
        if (scope.IncludeGrouped)
            command.CommandText = $"DELETE FROM items WHERE id IN ({ids})";
        else if (scope.GroupId is long group)
        {
            command.Parameters.AddWithValue("$group", group);
            command.CommandText = $"""
                DELETE FROM items WHERE in_history = 0 AND id IN ({ids});
                DELETE FROM group_items WHERE group_id = $group AND item_id IN ({ids});
                """;
        }
        else
            command.CommandText = $"""
                DELETE FROM items WHERE in_history = 1 AND id IN ({ids})
                    AND NOT EXISTS (SELECT 1 FROM group_items WHERE item_id = items.id);
                UPDATE items SET in_history = 0 WHERE in_history = 1 AND id IN ({ids});
                """;
        command.ExecuteNonQuery();
        transaction.Commit();
        return (confirmed.Length, neighbor);
    });
}
