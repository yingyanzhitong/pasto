namespace Pasto.Core;

public sealed record ClipboardCardLocation(long? GroupId, int Index, int StartOffset, ClipboardPage Page);

public sealed partial class ClipboardRepository
{
    public Task<ClipboardCardLocation?> ReadEndPageAsync(ClipboardSearchScope scope, CancellationToken cancellationToken = default) =>
        ExecuteAsync<ClipboardCardLocation?>(connection =>
        {
            using var snapshot = connection.BeginTransaction(deferred: true);
            using var command = connection.CreateCommand();
            command.Transaction = snapshot;
            var filter = BindSearchFilter(command, scope.Query, scope.GroupId, scope.Kind, scope.IncludeGrouped, filters: scope.Filters);
            command.CommandText = $"SELECT count(*) FROM items WHERE {filter}";
            var count = checked((int)(long)command.ExecuteScalar()!);
            if (count == 0) return null;
            cancellationToken.ThrowIfCancellationRequested();
            var page = ReadPage(connection, scope.Query, 0, 120, cancellationToken, scope.GroupId, scope.Kind,
                scope.IncludeGrouped, null, null, null, scope.Filters, scope.MayIncludeUndatedItems, fromEnd: true, transaction: snapshot);
            snapshot.Commit();
            return new ClipboardCardLocation(scope.GroupId, count - 1, count - page.Items.Count, page);
        }, cancellationToken);

    public Task<ClipboardCardLocation?> LocateCardAsync(long id, ClipboardSearchScope currentScope,
        CancellationToken cancellationToken = default) => LocateCardAsync(id, currentScope, currentListOnly: false, cancellationToken);

    public Task<ClipboardCardLocation?> LocateCardInListAsync(long id, long? groupId,
        CancellationToken cancellationToken = default) => LocateCardAsync(id, new("", groupId, null), currentListOnly: true, cancellationToken);

    private Task<ClipboardCardLocation?> LocateCardAsync(long id, ClipboardSearchScope currentScope, bool currentListOnly,
        CancellationToken cancellationToken) => ExecuteAsync<ClipboardCardLocation?>(connection =>
    {
        using var command = connection.CreateCommand();
        command.Parameters.AddWithValue("$id", id);
        command.CommandText = """
            SELECT i.in_history, m.group_id, i.copied_at, o.ordinal, COALESCE(t.copied_at, i.copied_at)
            FROM items i LEFT JOIN group_items m ON i.id = m.item_id
            LEFT JOIN group_item_order o ON o.item_id = m.item_id AND o.group_id = m.group_id
            LEFT JOIN group_item_times t ON t.item_id = m.item_id
            WHERE i.id = $id
            """;
        long? group;
        long? rank;
        long copiedAt;
        long groupTime;
        bool inHistory;
        using (var reader = command.ExecuteReader())
        {
            if (!reader.Read()) return null;
            inHistory = reader.GetInt64(0) != 0;
            group = reader.IsDBNull(1) ? null : reader.GetInt64(1);
            copiedAt = reader.GetInt64(2);
            rank = reader.IsDBNull(3) ? null : reader.GetInt64(3);
            groupTime = reader.GetInt64(4);
        }

        if (currentListOnly)
        {
            if (currentScope.GroupId is null ? !inHistory : group != currentScope.GroupId) return null;
            group = currentScope.GroupId;
        }
        else
        {
            var searching = currentScope.IncludeGrouped;
            if (inHistory && (searching || currentScope.GroupId is not null)) group = null;
            else if (group is null || (!searching && group == currentScope.GroupId)) return null;
        }

        command.Parameters.AddWithValue("$time", group is null ? copiedAt : groupTime);
        if (group is null)
            command.CommandText = """
                SELECT count(*) FROM items
                WHERE in_history = 1 AND (copied_at, id) > ($time, $id)
                """;
        else
        {
            command.Parameters.AddWithValue("$group", group.Value);
            command.Parameters.AddWithValue("$ordinal", (object?)rank ?? DBNull.Value);
            command.CommandText = """
                SELECT count(*) FROM group_items m JOIN items i ON i.id = m.item_id
                LEFT JOIN group_item_order o ON o.item_id = m.item_id
                LEFT JOIN group_item_times t ON t.item_id = m.item_id
                WHERE m.group_id = $group AND (
                    (o.ordinal IS NOT NULL AND ($ordinal IS NULL OR o.ordinal < $ordinal))
                    OR (o.ordinal IS $ordinal AND (COALESCE(t.copied_at, i.copied_at), i.id) > ($time, $id)))
                """;
        }
        var index = checked((int)(long)command.ExecuteScalar()!);
        const int pageSize = 60;
        const int followingCards = 12;
        var startOffset = Math.Max(0, (index / pageSize - 1) * pageSize);
        var endOffset = checked(((index + followingCards) / pageSize + 1) * pageSize);
        var page = ReadPage(connection, "", startOffset, endOffset - startOffset, cancellationToken, group, null, false, null, null, null);
        var pageIndex = index - startOffset;
        return pageIndex < page.Items.Count && page.Items[pageIndex].Id == id
            ? new ClipboardCardLocation(group, index, startOffset, page) : null;
    }, cancellationToken);
}
