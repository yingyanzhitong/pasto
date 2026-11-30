using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace Pasto.Core;

public readonly record struct ClipboardSearchDateRange(DateTimeOffset From, DateTimeOffset To);
public sealed record ClipboardSearchApp(string Name, string? IconPath);

public sealed record ClipboardSearchFilters
{
    public IReadOnlyList<ClipboardKind> Kinds { get; init; } = [];
    public IReadOnlyList<string> Apps { get; init; } = [];
    public IReadOnlyList<long> Groups { get; init; } = [];
    public IReadOnlyList<ClipboardSearchDateRange> Dates { get; init; } = [];
    internal bool IsEmpty => Kinds.Count == 0 && Apps.Count == 0 && Groups.Count == 0 && Dates.Count == 0;
}

public sealed partial class ClipboardRepository
{
    public Task<ClipboardPage> SearchAsync(ClipboardSearchScope scope, int offset = 0, int limit = 60,
        CancellationToken cancellationToken = default) => SearchPageAsync(scope.Query, offset, limit, cancellationToken,
        scope.GroupId, scope.Kind, scope.IncludeGrouped, null, null, null, scope.Filters, scope.MayIncludeUndatedItems);

    public Task<IReadOnlyList<ClipboardSearchApp>> ReadSearchAppsAsync(CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<ClipboardSearchApp>>(connection =>
        {
            using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT names.source, (SELECT content_hash FROM source_icons WHERE source_icons.source = names.source)
                FROM (SELECT DISTINCT source COLLATE NOCASE AS source FROM items WHERE trim(source) <> '') names
                ORDER BY names.source COLLATE NOCASE
                """;
            using var rows = command.ExecuteReader();
            var sources = new List<ClipboardSearchApp>();
            while (rows.Read())
            {
                cancellationToken.ThrowIfCancellationRequested();
                sources.Add(new(rows.GetString(0), rows.IsDBNull(1) ? null : ContentPath(rows.GetString(1))));
            }
            return sources;
        }, cancellationToken);

    private static void BindFilterChoices(SqliteCommand command, List<string> clauses, ClipboardSearchFilters filters)
    {
        if (filters.Kinds.Count > 0)
        {
            clauses.Add("kind IN (SELECT value FROM json_each($kinds))");
            command.Parameters.AddWithValue("$kinds", JsonSerializer.Serialize(filters.Kinds));
        }
        if (filters.Apps.Count > 0)
        {
            clauses.Add("source COLLATE NOCASE IN (SELECT value FROM json_each($sources))");
            command.Parameters.AddWithValue("$sources", JsonSerializer.Serialize(filters.Apps));
        }
        if (filters.Groups.Count > 0)
        {
            clauses.Add("id IN (SELECT item_id FROM group_items WHERE group_id IN (SELECT value FROM json_each($groups)))");
            command.Parameters.AddWithValue("$groups", JsonSerializer.Serialize(filters.Groups));
        }
        if (filters.Dates.Count > 0)
        {
            var ranges = new List<string>();
            for (var index = 0; index < filters.Dates.Count; index++)
            {
                var range = filters.Dates[index];
                var from = $"$dateFrom{index}";
                var to = $"$dateTo{index}";
                ranges.Add($"(copied_at >= {from} AND copied_at < {to})");
                command.Parameters.AddWithValue(from, range.From.ToUnixTimeMilliseconds());
                command.Parameters.AddWithValue(to, range.To.ToUnixTimeMilliseconds());
            }
            clauses.Add("in_history = 1 AND (" + string.Join(" OR ", ranges) + ")");
        }
    }
}
