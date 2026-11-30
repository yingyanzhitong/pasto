using Microsoft.Data.Sqlite;

namespace Pasto.Core;

public sealed record ClipboardSearchScope(string Query, long? GroupId, ClipboardKind? Kind, ClipboardSearchFilters? Filters = null)
{
    internal bool IncludeGrouped => Query.Length != 0 || Kind is not null || Filters is { IsEmpty: false };
    internal bool MayIncludeUndatedItems => IncludeGrouped && (Filters?.Dates.Count ?? 0) == 0;
}

public sealed record ClipboardSelectionUpdate(bool SelectFirst, IReadOnlyDictionary<long, int> RetainedPositions)
{
    internal const int FullReloadThreshold = 300;
    internal static ClipboardSelectionUpdate FullReload { get; } = new(true, new Dictionary<long, int>());

    public static ClipboardSelectionUpdate Compare(IReadOnlyList<long> previous, IReadOnlyList<long> current,
        IReadOnlyList<long> selected)
    {
        if (Math.Abs(previous.Count - current.Count) > FullReloadThreshold) return FullReload;
        var oldPositions = previous.Select((id, index) => (id, index)).ToDictionary(row => row.id, row => row.index);
        var common = 0;
        var increasing = new List<int>();
        var retained = new Dictionary<long, int>();
        var selectedIds = selected.ToHashSet();
        for (var index = 0; index < current.Count; index++)
        {
            var id = current[index];
            if (selectedIds.Contains(id)) retained.Add(id, index);
            if (!oldPositions.TryGetValue(id, out var position)) continue;
            common++;
            // A common ID outside the longest increasing sequence is one move,
            // not an independent deletion plus insertion.
            var slot = increasing.BinarySearch(position);
            if (slot < 0) slot = ~slot;
            if (slot == increasing.Count) increasing.Add(position);
            else increasing[slot] = position;
        }
        var changes = previous.Count - common + current.Count - increasing.Count;
        return changes > FullReloadThreshold ? FullReload : new(false, retained);
    }
}

public sealed partial class ClipboardRepository
{
    public Task<ClipboardSelectionUpdate> ReadSearchSelectionAsync(ClipboardSearchScope previousScope,
        ClipboardSearchScope currentScope, IReadOnlyList<long>? previousComplete, IReadOnlyList<long>? currentComplete,
        IReadOnlyList<long> selected, CancellationToken cancellationToken = default) => ExecuteAsync(connection =>
    {
        if (previousComplete is null && currentComplete is null &&
            currentScope.Query.Length > previousScope.Query.Length &&
            currentScope.Query.StartsWith(previousScope.Query, StringComparison.Ordinal) &&
            currentScope.GroupId == previousScope.GroupId && currentScope.Kind == previousScope.Kind &&
            currentScope.Filters == previousScope.Filters)
        {
            // The longer query usually has fewer matches. Its count bounds the older read.
            currentComplete = ReadSearchIds(connection, currentScope, -1, cancellationToken);
        }
        var previous = previousComplete ?? ReadSearchIds(connection, previousScope, LimitForComparison(currentComplete), cancellationToken);
        if (currentComplete is not null && previous.Count - currentComplete.Count > ClipboardSelectionUpdate.FullReloadThreshold)
            return ClipboardSelectionUpdate.FullReload;
        var current = currentComplete ?? (previousScope == currentScope && previousComplete is null ? previous
            : ReadSearchIds(connection, currentScope, LimitForComparison(previous), cancellationToken));
        return ClipboardSelectionUpdate.Compare(previous, current, selected);
    }, cancellationToken);

    private static int LimitForComparison(IReadOnlyList<long>? other) =>
        other is null ? -1 : other.Count + ClipboardSelectionUpdate.FullReloadThreshold + 1;

    private static List<long> ReadSearchIds(SqliteConnection connection, ClipboardSearchScope scope, int limit,
        CancellationToken cancellationToken)
    {
        using var command = connection.CreateCommand();
        var filter = BindSearchFilter(command, scope.Query, scope.GroupId, scope.Kind, scope.IncludeGrouped, filters: scope.Filters);
        var groupOrder = scope.GroupId is not null && !scope.IncludeGrouped;
        var rank = groupOrder ? GroupOrderProjection : "";
        var order = ItemSortOrder(groupOrder ? "" : null, scope.MayIncludeUndatedItems);
        command.CommandText = $"SELECT id{rank} FROM items WHERE {filter} ORDER BY {order} LIMIT $limit";
        command.Parameters.AddWithValue("$limit", limit);
        using var rows = command.ExecuteReader();
        var ids = new List<long>();
        while (rows.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();
            ids.Add(rows.GetInt64(0));
        }
        return ids;
    }
}
