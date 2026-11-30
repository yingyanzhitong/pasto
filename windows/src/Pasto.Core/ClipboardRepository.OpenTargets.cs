using Microsoft.Data.Sqlite;

namespace Pasto.Core;

public sealed record ClipboardOpenTarget(ClipboardKind Kind, string Value);

public sealed partial class ClipboardRepository
{
    public Task<IReadOnlyList<ClipboardOpenTarget>> ReadOpenTargetsAsync(IReadOnlyList<long> ids,
        CancellationToken cancellationToken = default) => ExecuteAsync<IReadOnlyList<ClipboardOpenTarget>>(connection =>
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT kind, CASE WHEN kind = $files AND instr(text, char(10)) > 0
                THEN rtrim(substr(text, 1, instr(text, char(10)) - 1), char(13))
                ELSE text END
            FROM items WHERE id = $id AND kind IN ($link, $files)
            """;
        command.Parameters.AddWithValue("$link", (int)ClipboardKind.Link);
        command.Parameters.AddWithValue("$files", (int)ClipboardKind.Files);
        var itemId = command.Parameters.Add("$id", SqliteType.Integer);
        var targets = new List<ClipboardOpenTarget>();
        foreach (var id in ids)
        {
            cancellationToken.ThrowIfCancellationRequested();
            itemId.Value = id;
            using var row = command.ExecuteReader();
            if (!row.Read()) continue;
            var kind = (ClipboardKind)row.GetInt32(0);
            var value = row.GetString(1);
            if (kind == ClipboardKind.Link) value = ClipboardEntry.NormalizeWebLink(value) ?? "";
            if (value.Length != 0) targets.Add(new(kind, value));
        }
        return targets;
    }, cancellationToken);
}
