using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;

namespace Pasto.Core;

public sealed partial class ClipboardRepository : IAsyncDisposable
{
    public const int GroupColorCount = 8;
    private readonly string _directory;
    private readonly string _connectionString;
    private readonly Mutex _storageLock;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly SemaphoreSlim _panelReadGate = new(1, 1);
    private readonly Dictionary<long, ClipboardPage> _firstPages = [];
    private SqliteConnection? _firstPageReader;
    private long _firstPageDataVersion = -1;
    private (string Query, ClipboardPage Page)? _lastDesktopSearch;
    private ClipboardTabLayout? _tabLayout;
    private volatile bool _initialized;
    private bool _disposed;

    public ClipboardRepository(string directory)
    {
        _directory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        var lockPath = OperatingSystem.IsWindows() ? _directory.ToUpperInvariant() : _directory;
        var lockId = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(lockPath)));
        _storageLock = new Mutex(false, "Pasto.ClipboardRepository." + lockId);
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(_directory, "history.db"),
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = true
        }.ToString();
    }

    public Task InitializeAsync() => ExecuteAsync(connection => true);

    public Task<long> SaveAsync(ClipboardCapture capture, long? groupId = null) =>
        ExecuteAsync(connection => SaveCapture(connection, capture, groupId).Id);

    public Task<(long Id, bool IsNew)> CaptureAsync(ClipboardCapture capture) =>
        ExecuteAsync(connection =>
        {
            var result = SaveCapture(connection, capture, groupId: null);
            return (result.Id, result.IsNew);
        });

    public Task<(long Id, bool IsNew, DateTimeOffset CopiedAt)> CaptureWithTimestampAsync(ClipboardCapture capture) =>
        ExecuteAsync(connection =>
        {
            var saved = SaveCapture(connection, capture, groupId: null);
            return (saved.Id, saved.IsNew, saved.CopiedAt);
        });

    public Task<(long Id, bool IsNew, DateTimeOffset CopiedAt, IReadOnlyList<long> ExpiredIds)> CaptureWithTimestampAsync(
        ClipboardCapture capture, DateTimeOffset? expireBefore) =>
        ExecuteAsync(connection => SaveCapture(connection, capture, groupId: null, expireBefore: expireBefore));

    public Task<(long Id, bool IsNew, DateTimeOffset CopiedAt, IReadOnlyList<long> ExpiredIds, ClipboardEntry? Entry)> CaptureForDesktopAsync(
        ClipboardCapture capture, DateTimeOffset? expireBefore, bool includeEntry) =>
        ExecuteAsync(connection =>
        {
            var saved = SaveCapture(connection, capture, groupId: null, expireBefore: expireBefore);
            var entry = includeEntry ? ReadEntry(connection, saved.Id) : null;
            return (saved.Id, saved.IsNew, saved.CopiedAt, saved.ExpiredIds, entry);
        });

    public Task<long> CreateRichTextAsync(string text, byte[] rtf, long? groupId = null)
    {
        if (text.Length == 0) throw new ArgumentException("文本为空。", nameof(text));
        var elements = StringInfo.GetTextElementEnumerator(text);
        var count = 0;
        while (count < 80 && elements.MoveNext()) count++;
        var title = elements.MoveNext() ? text[..elements.ElementIndex] : text;
        return ExecuteAsync(connection => SaveCapture(connection, new ClipboardCapture(
            ClipboardKind.Text, text, "Pasto", new Dictionary<string, byte[]>
        {
            ["UnicodeText"] = Encoding.UTF8.GetBytes(text),
            ["Rich Text Format"] = rtf
        }), groupId, title).Id);
    }

    private (long Id, bool IsNew, DateTimeOffset CopiedAt, IReadOnlyList<long> ExpiredIds) SaveCapture(
        SqliteConnection connection, ClipboardCapture capture, long? groupId, string? authoredTitle = null,
        DateTimeOffset? expireBefore = null)
    {
        if (capture.Formats.Count == 0 || capture.Formats.Values.Sum(bytes => (long)bytes.Length) > 64 * 1024 * 1024)
            throw new ArgumentException("剪贴板格式为空或总内容超过 64 MiB。", nameof(capture));

        var payloads = capture.Formats.OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => (Format: pair.Key, Hash: WriteContent(pair.Value))).ToArray();
        var contentHash = ComputeCaptureHash(capture.Formats);
        var thumbnailHash = capture.Thumbnail is null ? null : WriteContent(capture.Thumbnail);
        var sourceIconHash = capture.SourceIcon is { Length: > 0 and <= 65536 } icon ? WriteContent(icon) : null;
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT COALESCE(
                (SELECT content_hash FROM items WHERE content_hash = $hash),
                (SELECT content_hash FROM items WHERE content_hash >= $hash || ':' AND content_hash < $hash || ';'
                    ORDER BY copied_at DESC, id DESC LIMIT 1))
            """;
        var hash = command.Parameters.AddWithValue("$hash", contentHash);
        var existingHash = command.ExecuteScalar() as string;
        hash.Value = existingHash ?? contentHash;
        command.CommandText = $"""
            INSERT INTO items(content_hash, kind, text, source, copied_at, thumbnail_hash, in_history)
            VALUES($hash, $kind, $text, $source,
                MAX($time, COALESCE((SELECT MAX(copied_at) + 1 FROM items), $time)), $thumbnail, $history)
            ON CONFLICT(content_hash) DO UPDATE SET
                source = excluded.source, copied_at = excluded.copied_at, in_history = MAX(items.in_history, excluded.in_history),
                thumbnail_hash = CASE WHEN items.kind = {(int)ClipboardKind.Files}
                    THEN excluded.thumbnail_hash ELSE items.thumbnail_hash END
            RETURNING id, copied_at;
            """;
        var kind = authoredTitle is null && !capture.HasDerivedPlainText && capture.Kind == ClipboardKind.Text &&
            capture.Formats.ContainsKey("UnicodeText") &&
            ClipboardEntry.ParseColor(capture.Text) is not null ? ClipboardKind.Color : capture.Kind;
        command.Parameters.AddWithValue("$kind", (int)kind);
        command.Parameters.AddWithValue("$text", capture.Text);
        command.Parameters.AddWithValue("$source", capture.Source);
        command.Parameters.AddWithValue("$time", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        command.Parameters.AddWithValue("$thumbnail", (object?)thumbnailHash ?? DBNull.Value);
        command.Parameters.AddWithValue("$history", groupId is null || authoredTitle is not null ? 1 : 0);
        long id;
        DateTimeOffset copiedAt;
        using (var saved = command.ExecuteReader())
        {
            if (!saved.Read()) throw new InvalidOperationException("未能保存剪贴板记录。");
            id = saved.GetInt64(0);
            copiedAt = DateTimeOffset.FromUnixTimeMilliseconds(saved.GetInt64(1));
        }
        if (existingHash is null && kind == ClipboardKind.Text)
            WriteLongTextLength(connection, transaction, id, capture.Text);
        if (existingHash is not null && capture.Kind == ClipboardKind.Files)
        {
            using var reset = connection.CreateCommand();
            reset.Transaction = transaction;
            reset.CommandText = "DELETE FROM file_capture_times WHERE item_id = $id";
            reset.Parameters.AddWithValue("$id", id);
            reset.ExecuteNonQuery();
        }
        if (sourceIconHash is not null) SaveSourceIcon(command, capture.Source, sourceIconHash);
        foreach (var payload in payloads)
        {
            using var format = connection.CreateCommand();
            format.Transaction = transaction;
            format.CommandText = "INSERT OR IGNORE INTO formats(item_id, format, content_hash) VALUES($id, $format, $hash)";
            format.Parameters.AddWithValue("$id", id);
            format.Parameters.AddWithValue("$format", payload.Format);
            format.Parameters.AddWithValue("$hash", payload.Hash);
            format.ExecuteNonQuery();
        }
        if (capture.HasDerivedPlainText)
            SaveRichTextProjection(connection, transaction, id, capture.Text);
        if (authoredTitle is not null && existingHash is null)
        {
            command.Parameters.Clear();
            command.CommandText = "INSERT INTO item_titles(item_id, title) VALUES($id, $title)";
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$title", authoredTitle);
            command.ExecuteNonQuery();
        }
        if (groupId is not null) AssignGroup(connection, transaction, id, groupId.Value);
        var expired = expireBefore is { } cutoff ? ExpireUngroupedHistory(command, cutoff < copiedAt ? cutoff : copiedAt) : [];
        transaction.Commit();
        return (id, existingHash is null, copiedAt, expired);
    }

    public Task<(bool Present, bool Changed)> SaveSourceIconAsync(string source, byte[] icon, CancellationToken token = default) =>
        ExecuteAsync(connection =>
        {
            if (icon.Length is 0 or > 65536) return (false, false);
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT 1 FROM items WHERE source = $source LIMIT 1";
            command.Parameters.AddWithValue("$source", source);
            if (command.ExecuteScalar() is null) return (false, false);
            token.ThrowIfCancellationRequested();
            return (true, SaveSourceIcon(command, source, WriteContent(icon)));
        }, token);

    private static bool SaveSourceIcon(SqliteCommand command, string source, string iconHash)
    {
        command.Parameters.Clear();
        command.CommandText = """
            INSERT INTO source_icons(source, content_hash) VALUES($source, $icon)
            ON CONFLICT(source) DO UPDATE SET content_hash = excluded.content_hash
                WHERE source_icons.content_hash <> excluded.content_hash
            """;
        command.Parameters.AddWithValue("$source", source);
        command.Parameters.AddWithValue("$icon", iconHash);
        return command.ExecuteNonQuery() != 0;
    }

    public Task<ClipboardPage> SearchAsync(string query, int offset = 0, int limit = 60,
        CancellationToken cancellationToken = default, long? groupId = null, ClipboardKind? kind = null, bool includeGrouped = false,
        string? app = null, DateTimeOffset? dateFrom = null, DateTimeOffset? dateTo = null, ClipboardSearchFilters? filters = null) =>
        SearchPageAsync(query, offset, limit, cancellationToken, groupId, kind, includeGrouped, app, dateFrom, dateTo, filters, mixedOrder: false);

    private Task<ClipboardPage> SearchPageAsync(string query, int offset, int limit, CancellationToken cancellationToken,
        long? groupId, ClipboardKind? kind, bool includeGrouped, string? app, DateTimeOffset? dateFrom, DateTimeOffset? dateTo,
        ClipboardSearchFilters? filters, bool mixedOrder)
    {
        if (limit is < 1 or > 200)
            return Task.FromException<ClipboardPage>(new ArgumentOutOfRangeException(nameof(limit), limit, "页大小必须在 1 到 200 之间。"));
        var unfilteredFirstPage = offset == 0 && limit == 60 &&
            kind is null && app is null && dateFrom is null && dateTo is null && filters is not { IsEmpty: false };
        var firstPage = unfilteredFirstPage && query.Length == 0 && groupId is null or > 0 && !includeGrouped;
        var desktopSearch = unfilteredFirstPage && query.Length > 0 && groupId is null && mixedOrder;
        return ExecuteAsync(connection =>
        {
            if (!firstPage && !desktopSearch) return ReadPage(connection, query, offset, limit, cancellationToken,
                groupId, kind, includeGrouped, app, dateFrom, dateTo, filters, mixedOrder);
            UpdatePanelReadVersion(connection);
            if (desktopSearch && _lastDesktopSearch is { } previous && query == previous.Query) return previous.Page;
            var key = groupId ?? 0;
            if (firstPage && _firstPages.TryGetValue(key, out var cached)) return cached;
            var page = ReadPage(connection, query, offset, limit, cancellationToken, groupId, kind, includeGrouped,
                app, dateFrom, dateTo, filters, mixedOrder);
            page = page with { Items = Array.AsReadOnly(page.Items.ToArray()) };
            if (desktopSearch) _lastDesktopSearch = (query, page);
            else
            {
                if (_firstPages.Count == 8) _firstPages.Clear();
                _firstPages[key] = page;
            }
            return page;
        }, cancellationToken, useFirstPageReader: firstPage || desktopSearch);
    }

    private void UpdatePanelReadVersion(SqliteConnection connection)
    {
        // SQLite versions are comparable only on the same connection. All writes
        // use other connections, including writes from the MCP process.
        using var query = connection.CreateCommand();
        query.CommandText = "PRAGMA data_version";
        var version = (long)query.ExecuteScalar()!;
        if (version == _firstPageDataVersion) return;
        _firstPageDataVersion = version;
        _firstPages.Clear();
        _lastDesktopSearch = null;
        _tabLayout = null;
    }

    public Task<ClipboardPage> ReadCompletePageAsync(ClipboardSearchScope scope, CancellationToken cancellationToken = default) =>
        ExecuteAsync(connection => ReadPage(connection, scope.Query, 0, null, cancellationToken,
            scope.GroupId, scope.Kind, scope.IncludeGrouped, null, null, null, scope.Filters, scope.MayIncludeUndatedItems), cancellationToken);

    private ClipboardPage ReadPage(SqliteConnection connection, string query, int offset, int? limit,
        CancellationToken cancellationToken, long? groupId, ClipboardKind? kind, bool includeGrouped,
        string? app, DateTimeOffset? dateFrom, DateTimeOffset? dateTo, ClipboardSearchFilters? filters = null, bool mixedOrder = false,
        bool fromEnd = false, SqliteTransaction? transaction = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        if (limit is int pageSize) ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        var filter = BindSearchFilter(command, query, groupId, kind, includeGrouped, app, dateFrom, dateTo, filters);
        var useGroupOrder = groupId is not null && query.Length == 0 && kind is null && app is null && dateFrom is null && dateTo is null &&
            filters is not { IsEmpty: false };
        var groupRank = useGroupOrder ? GroupOrderProjection : "";
        var order = ItemSortOrder(useGroupOrder ? "" : null, mixedOrder, reverse: fromEnd);
        var pageOrder = ItemSortOrder(useGroupOrder ? "page." : null, mixedOrder);
        command.CommandText = $"""
            WITH page AS MATERIALIZED (
                SELECT id{groupRank} FROM items WHERE {filter}
                ORDER BY {order} LIMIT $limit OFFSET $offset
            )
            SELECT {EntryColumns}
            FROM page JOIN items ON items.id = page.id
            {EntryGroupJoins}
            ORDER BY {pageOrder}
            """;
        // A tail query starts at the final row, so it needs no lookahead row.
        command.Parameters.AddWithValue("$limit", (fromEnd ? limit : limit + 1) ?? -1);
        command.Parameters.AddWithValue("$offset", offset);
        using var reader = command.ExecuteReader();
        var entries = new List<ClipboardEntry>();
        while (reader.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();
            entries.Add(ReadEntry(reader));
        }
        var hasMore = limit is int pageLimit && entries.Count > pageLimit;
        if (hasMore) entries.RemoveAt(entries.Count - 1);
        return new ClipboardPage(entries, hasMore);
    }

    public Task<ClipboardEntry?> ReadEntryAsync(long id) => ExecuteAsync(connection => ReadEntry(connection, id));

    private ClipboardEntry? ReadEntry(SqliteConnection connection, long id)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {EntryColumns} FROM items {EntryGroupJoins} WHERE items.id = $id";
        command.Parameters.AddWithValue("$id", id);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadEntry(reader) : null;
    }

    private const string EntryGroupJoins = """
                   LEFT JOIN group_items AS membership ON membership.item_id = items.id
                   LEFT JOIN clipboard_groups AS owner ON owner.id = membership.group_id
                   """;

    private static readonly string EntryColumns = $"""
                   items.id, kind, substr(text, 1, {SummaryLength}), source, copied_at, thumbnail_hash,
                   owner.color_index,
                   (SELECT content_hash FROM source_icons WHERE source_icons.source = items.source),
                   CASE WHEN kind = {(int)ClipboardKind.Files}
                        THEN 1 + length(text) - length(replace(text, char(10), '')) END,
                   COALESCE((SELECT SUM(CASE format
                       WHEN 'UnicodeText' THEN {(int)ClipboardFormats.UnicodeText}
                       WHEN 'Rich Text Format' THEN {(int)ClipboardFormats.Rtf}
                       WHEN 'HTML Format' THEN {(int)ClipboardFormats.Html}
                       WHEN 'Pasto.PNG' THEN {(int)ClipboardFormats.Image}
                       WHEN 'FileDrop' THEN {(int)ClipboardFormats.Files}
                       ELSE 0 END) FROM formats WHERE item_id = items.id), 0),
                   (SELECT title FROM item_titles WHERE item_id = items.id), items.in_history, owner.id,
                   CASE WHEN kind = {(int)ClipboardKind.Files} AND length(text) > 600
                             AND instr(text, char(10)) = 0 THEN text END,
                   CASE WHEN kind = {(int)ClipboardKind.Files} THEN
                       (SELECT byte_count FROM file_preview_sizes
                        WHERE item_id = items.id AND copied_at = items.copied_at) END,
                   CASE WHEN kind = {(int)ClipboardKind.Text} THEN
                       (SELECT content_hash FROM formats WHERE item_id = items.id AND format = 'Rich Text Format') END,
                   CASE WHEN kind = {(int)ClipboardKind.Text} THEN
                       (SELECT utf16_length FROM item_text_lengths WHERE item_id = items.id) END,
                   CASE WHEN kind = {(int)ClipboardKind.Link} THEN
                       (SELECT content_hash FROM formats WHERE item_id = items.id AND format = 'HTML Format') END,
                   CASE WHEN kind = {(int)ClipboardKind.Link} AND length(text) > {SummaryLength} THEN text END
                   """;

    private ClipboardEntry ReadEntry(SqliteDataReader reader)
    {
        var entryKind = (ClipboardKind)reader.GetInt32(1);
        var formats = (ClipboardFormats)reader.GetInt32(9);
        return new ClipboardEntry(reader.GetInt64(0), entryKind,
            reader.GetString(2), reader.GetString(3), DateTimeOffset.FromUnixTimeMilliseconds(reader.GetInt64(4)),
            reader.IsDBNull(5) ? null : ContentPath(reader.GetString(5)),
            reader.IsDBNull(6) ? null : reader.GetInt32(6),
            reader.IsDBNull(7) ? null : ContentPath(reader.GetString(7)))
        {
            FileCount = reader.IsDBNull(8) ? null : reader.GetInt32(8),
            FirstFileSize = reader.IsDBNull(14) ? null : reader.GetInt64(14),
            FullFilePath = reader.IsDBNull(13) ? null : reader.GetString(13),
            HasPlainText = (formats & ClipboardFormats.UnicodeText) != 0 &&
                entryKind is (ClipboardKind.Text or ClipboardKind.Link or ClipboardKind.Color),
            StoredFormats = formats,
            RichTextPath = reader.IsDBNull(15) ? null : ContentPath(reader.GetString(15)),
            TextLength = reader.IsDBNull(16) ? null : reader.GetInt32(16),
            LinkHtmlPath = reader.IsDBNull(17) ? null : ContentPath(reader.GetString(17)),
            FullLinkAddress = reader.IsDBNull(18) ? null : reader.GetString(18),
            Title = reader.IsDBNull(10) ? null : reader.GetString(10),
            IsInHistory = reader.GetInt64(11) != 0,
            GroupId = reader.IsDBNull(12) ? null : reader.GetInt64(12)
        };
    }

    private const string GroupOrderProjection = """
        , (SELECT ordinal FROM group_item_order WHERE item_id = items.id) AS pin_order
        , COALESCE((SELECT copied_at FROM group_item_times WHERE item_id = items.id), items.copied_at) AS pin_time
        """;

    private static string ItemSortOrder(string? pinPrefix, bool mixedOrder, bool reverse = false)
    {
        var ascending = reverse ? "DESC" : "ASC";
        var descending = reverse ? "ASC" : "DESC";
        if (pinPrefix is not null)
            return $"{pinPrefix}pin_order IS NULL {ascending}, {pinPrefix}pin_order {ascending}, {pinPrefix}pin_time {descending}, items.id {descending}";
        // The native search sorts by its nullable history timestamp. Group-only items
        // follow the dated items, in stable local insertion order.
        return mixedOrder
            ? $"CASE WHEN items.in_history = 1 THEN items.copied_at END {descending}, CASE WHEN items.in_history = 1 THEN -items.id ELSE items.id END {ascending}"
            : $"items.copied_at {descending}, items.id {descending}";
    }

    private static string BindSearchFilter(SqliteCommand command, string query, long? groupId, ClipboardKind? kind,
        bool includeGrouped, string? app = null, DateTimeOffset? dateFrom = null, DateTimeOffset? dateTo = null, ClipboardSearchFilters? filters = null)
    {
        var runeCount = query.EnumerateRunes().Count();
        var clauses = new List<string>();
        if (query.Length > 0) clauses.Add(runeCount >= 3
            ? """
              id IN (SELECT rowid FROM search WHERE search MATCH $query
                     UNION ALL SELECT rowid FROM search_titles WHERE search_titles MATCH $query)
              """
            : """
              (instr(lower(text), lower($query)) > 0 OR
                 id IN (SELECT item_id FROM item_titles WHERE instr(lower(title), lower($query)) > 0))
              """);
        if (groupId is not null)
        {
            clauses.Add("id IN (SELECT item_id FROM group_items WHERE group_id = $group)");
            command.Parameters.AddWithValue("$group", groupId.Value);
        }
        else clauses.Add(includeGrouped ? "(in_history = 1 OR id IN (SELECT item_id FROM group_items))" : "in_history = 1");
        if (kind is not null)
        {
            clauses.Add("kind = $kind");
            command.Parameters.AddWithValue("$kind", (int)kind.Value);
        }
        if (app is not null)
        {
            clauses.Add("instr(lower(source), lower($app)) > 0");
            command.Parameters.AddWithValue("$app", app);
        }
        if (dateFrom is not null)
        {
            clauses.Add("in_history = 1 AND copied_at >= $from");
            command.Parameters.AddWithValue("$from", dateFrom.Value.ToUnixTimeMilliseconds());
        }
        if (dateTo is not null)
        {
            clauses.Add("in_history = 1 AND copied_at < $to");
            command.Parameters.AddWithValue("$to", dateTo.Value.ToUnixTimeMilliseconds());
        }
        if (filters is not null) BindFilterChoices(command, clauses, filters);
        if (query.Length > 0)
            command.Parameters.AddWithValue("$query", runeCount >= 3 ? "\"" + query.Replace("\"", "\"\"") + "\"" : query);
        return string.Join(" AND ", clauses);
    }

    public Task<IReadOnlyList<ClipboardGroup>> ReadGroupsAsync() =>
        ExecuteAsync(connection => ReadTabs(connection).Groups);

    public Task<ClipboardTabLayout> ReadTabsAsync() => ExecuteAsync(connection =>
    {
        UpdatePanelReadVersion(connection);
        if (_tabLayout is { } current) return current;
        var layout = ReadTabs(connection);
        return _tabLayout = layout with { Groups = Array.AsReadOnly(layout.Groups.ToArray()) };
    }, useFirstPageReader: true);

    private static ClipboardTabLayout ReadTabs(SqliteConnection connection, SqliteTransaction? transaction = null)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT id, name, color_index FROM (
                SELECT 0 AS id, COALESCE((SELECT name FROM clipboard_history_tab WHERE id = 0), $historyName) AS name, 0 AS color_index,
                    COALESCE((SELECT ordinal FROM clipboard_tab_order WHERE tab_id = 0), -1) AS ordinal
                UNION ALL
                SELECT g.id, g.name, g.color_index, ordering.ordinal
                FROM clipboard_groups AS g LEFT JOIN clipboard_tab_order AS ordering ON ordering.tab_id = g.id
            )
            ORDER BY ordinal IS NULL, ordinal, id
            """;
        command.Parameters.AddWithValue("$historyName", ClipboardTabLayout.DefaultHistoryName);
        using var reader = command.ExecuteReader();
        var groups = new List<ClipboardGroup>();
        var historyIndex = 0;
        var historyName = ClipboardTabLayout.DefaultHistoryName;
        while (reader.Read())
        {
            var id = reader.GetInt64(0);
            if (id == 0)
            {
                historyIndex = groups.Count;
                historyName = reader.GetString(1);
            }
            else groups.Add(new ClipboardGroup(id, reader.GetString(1), reader.GetInt32(2)));
        }
        return new ClipboardTabLayout(groups, historyIndex) { HistoryName = historyName };
    }

    public Task<ClipboardTabLayout> MoveTabAsync(long sourceId, long targetId) => ExecuteAsync(connection =>
    {
        using var transaction = connection.BeginTransaction();
        var current = ReadTabs(connection, transaction);
        var ids = current.Groups.Select(group => group.Id).ToList();
        ids.Insert(current.HistoryIndex, 0);
        var from = ids.IndexOf(sourceId);
        var to = ids.IndexOf(targetId);
        if (from < 0 || to < 0 || from == to) return current;
        ids.RemoveAt(from);
        ids.Insert(to, sourceId);
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO clipboard_tab_order(tab_id, ordinal) VALUES($id, $ordinal)
            ON CONFLICT(tab_id) DO UPDATE SET ordinal = excluded.ordinal WHERE ordinal <> excluded.ordinal
            """;
        var idParameter = command.Parameters.Add("$id", SqliteType.Integer);
        var orderParameter = command.Parameters.Add("$ordinal", SqliteType.Integer);
        for (var index = 0; index < ids.Count; index++)
        {
            idParameter.Value = ids[index];
            orderParameter.Value = index;
            command.ExecuteNonQuery();
        }
        command.Parameters.Clear();
        command.CommandText = """
            DELETE FROM clipboard_tab_order WHERE tab_id <> 0
                AND tab_id NOT IN (SELECT id FROM clipboard_groups)
            """;
        command.ExecuteNonQuery();
        var moved = ReadTabs(connection, transaction);
        transaction.Commit();
        return moved;
    });

    public Task<ClipboardGroup> CreateGroupAsync(string name = "未命名") =>
        ExecuteAsync(connection => CreateGroup(connection, name));

    public Task<(ClipboardGroup Created, IReadOnlyList<ClipboardGroup> Groups)> CreateGroupAndReadGroupsAsync(long? itemId = null) =>
        CreateGroupForItemsAndReadGroupsAsync(itemId is long id ? [id] : []);

    public Task<(ClipboardGroup Created, IReadOnlyList<ClipboardGroup> Groups)> CreateGroupForItemsAndReadGroupsAsync(
        IReadOnlyList<long> itemIds) => CreateGroupForItemsAndReadGroupsAsync(itemIds, "未命名");

    public Task<(ClipboardGroup Created, IReadOnlyList<ClipboardGroup> Groups)> CreateGroupForItemsAndReadGroupsAsync(
        IReadOnlyList<long> itemIds, string name, int? preferredColor = null) =>
        ExecuteAsync(connection =>
        {
            using var transaction = connection.BeginTransaction();
            var created = CreateGroup(connection, name, transaction, preferredColor);
            foreach (var id in itemIds) AssignGroup(connection, transaction, id, created.Id);
            var groups = ReadTabs(connection, transaction).Groups;
            transaction.Commit();
            return (created, groups);
        });

    private static ClipboardGroup CreateGroup(SqliteConnection connection, string name,
        SqliteTransaction? transaction = null, int? preferredColor = null)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            WITH RECURSIVE palette(color_index) AS (
                VALUES(0)
                UNION ALL
                SELECT color_index + 1 FROM palette WHERE color_index + 1 < $colors
            )
            INSERT INTO clipboard_groups(name, color_index)
            SELECT $name, color_index FROM palette
            ORDER BY color_index IN (SELECT color_index FROM clipboard_groups),
                     CASE WHEN color_index = $preferred THEN 0 ELSE 1 END, random()
            LIMIT 1
            RETURNING id, name, color_index
            """;
        command.Parameters.AddWithValue("$colors", GroupColorCount);
        command.Parameters.AddWithValue("$name", name);
        command.Parameters.AddWithValue("$preferred", (object?)preferredColor ?? DBNull.Value);
        using var reader = command.ExecuteReader();
        reader.Read();
        return new ClipboardGroup(reader.GetInt64(0), reader.GetString(1), reader.GetInt32(2));
    }

    public Task<int> RenameGroupAsync(long id, string name) => ExecuteAsync(connection =>
    {
        if (string.IsNullOrWhiteSpace(name)) return 0;
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE clipboard_groups SET name = $name WHERE id = $group";
        command.Parameters.AddWithValue("$name", name);
        command.Parameters.AddWithValue("$group", id);
        return command.ExecuteNonQuery();
    });

    public Task RenameHistoryTabAsync(string name) => ExecuteAsync(connection =>
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO clipboard_history_tab(id, name) VALUES(0, $name)
            ON CONFLICT(id) DO UPDATE SET name = excluded.name WHERE name <> excluded.name
            """;
        command.Parameters.AddWithValue("$name", ClipboardTabLayout.NormalizeHistoryName(name));
        return command.ExecuteNonQuery();
    });

    public Task<bool> GroupHasItemsAsync(long id) =>
        ExecuteAsync(connection => GroupHasItems(connection, id), useFirstPageReader: true);

    public Task<bool> ReadTabMenuHasItemsAsync(long? groupId)
    {
        if (!_initialized) return groupId is long id ? GroupHasItemsAsync(id) : HasHistoryAsync();
        return Task.Run(() =>
        {
            // WAL permits a read of committed rows while capture or cleanup holds the writer lock.
            using var connection = OpenSnapshotConnection();
            return groupId is long selectedGroup ? GroupHasItems(connection, selectedGroup) : HasHistory(connection);
        });
    }

    private SqliteConnection OpenSnapshotConnection() => OpenConnection(new SqliteConnectionStringBuilder(_connectionString)
    {
        Mode = SqliteOpenMode.ReadOnly, Pooling = false, DefaultTimeout = 1
    }.ToString());

    private static bool GroupHasItems(SqliteConnection connection, long id, SqliteTransaction? transaction = null)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT EXISTS(SELECT 1 FROM group_items WHERE group_id = $group)";
        command.Parameters.AddWithValue("$group", id);
        return (long)command.ExecuteScalar()! != 0;
    }

    public Task DeleteGroupAsync(long id) => ExecuteAsync(connection =>
    {
        using var transaction = connection.BeginTransaction();
        var changed = DeleteGroup(connection, transaction, id);
        transaction.Commit();
        return changed;
    });

    public Task<bool> TryDeleteEmptyGroupAsync(long id) => ExecuteAsync(connection =>
    {
        using var transaction = connection.BeginTransaction();
        if (GroupHasItems(connection, id, transaction)) return false;
        DeleteGroup(connection, transaction, id);
        transaction.Commit();
        return true;
    });

    private static int DeleteGroup(SqliteConnection connection, SqliteTransaction transaction, long id)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            DELETE FROM items WHERE in_history = 0
                AND id IN (SELECT item_id FROM group_items WHERE group_id = $group);
            DELETE FROM clipboard_tab_order WHERE tab_id = $group AND tab_id <> 0;
            DELETE FROM clipboard_groups WHERE id = $group;
            """;
        command.Parameters.AddWithValue("$group", id);
        return command.ExecuteNonQuery();
    }

    public Task<int> SetGroupColorAsync(long id, int colorIndex) => ExecuteAsync(connection =>
    {
        ArgumentOutOfRangeException.ThrowIfNegative(colorIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(colorIndex, GroupColorCount);
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE clipboard_groups SET color_index = $color WHERE id = $group";
        command.Parameters.AddWithValue("$color", colorIndex);
        command.Parameters.AddWithValue("$group", id);
        return command.ExecuteNonQuery();
    });

    public Task AssignGroupAsync(long itemId, long? groupId) => AssignGroupsAsync([itemId], groupId);

    public Task AssignGroupsAsync(IReadOnlyList<long> itemIds, long? groupId) => ExecuteAsync(connection =>
    {
        using var transaction = connection.BeginTransaction();
        foreach (var itemId in itemIds)
            AssignGroup(connection, transaction, itemId, groupId);
        transaction.Commit();
        return true;
    });

    public Task<ClipboardGroupDrop?> MoveItemsToGroupFrontAsync(IReadOnlyList<long> itemIds, long groupId) =>
        ExecuteAsync<ClipboardGroupDrop?>(connection =>
        {
            using var transaction = connection.BeginTransaction();
            using var move = connection.CreateCommand();
            move.Transaction = transaction;
            move.CommandText = """
                INSERT INTO group_items(item_id, group_id)
                SELECT id, $group FROM items WHERE id = $item
                ON CONFLICT(item_id) DO UPDATE SET group_id = excluded.group_id
                WHERE group_id <> excluded.group_id
                """;
            move.Parameters.AddWithValue("$group", groupId);
            var item = move.Parameters.Add("$item", SqliteType.Integer);
            using var prepend = connection.CreateCommand();
            prepend.Transaction = transaction;
            prepend.CommandText = """
                INSERT INTO group_item_order(item_id, group_id, ordinal)
                SELECT $item, $group, COALESCE(MIN(ordinal), 0) - 1 FROM group_item_order WHERE group_id = $group
                """;
            prepend.Parameters.AddWithValue("$group", groupId);
            var rankedItem = prepend.Parameters.Add("$item", SqliteType.Integer);
            var moved = new HashSet<long>();
            foreach (var id in itemIds)
            {
                item.Value = id;
                if (move.ExecuteNonQuery() == 0) continue;
                // Each incoming item goes in front of the existing cards, in drag payload order.
                rankedItem.Value = id;
                prepend.ExecuteNonQuery();
                moved.Add(id);
            }
            if (moved.Count == 0)
            {
                transaction.Commit();
                return null;
            }
            using var group = connection.CreateCommand();
            group.Transaction = transaction;
            group.CommandText = "SELECT color_index FROM clipboard_groups WHERE id = $group";
            group.Parameters.AddWithValue("$group", groupId);
            var color = (int)(long)group.ExecuteScalar()!;
            transaction.Commit();
            return new ClipboardGroupDrop(color, moved);
        });

    public Task<(long? GroupId, int? ColorIndex)?> AssignGroupAndReadMembershipAsync(long itemId, long? groupId) =>
        ExecuteAsync<(long? GroupId, int? ColorIndex)?>(connection =>
        {
            using var transaction = connection.BeginTransaction();
            AssignGroup(connection, transaction, itemId, groupId);
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = $"SELECT membership.group_id, owner.color_index FROM items {EntryGroupJoins} WHERE items.id = $item";
            command.Parameters.AddWithValue("$item", itemId);
            (long? GroupId, int? ColorIndex)? membership = null;
            using (var reader = command.ExecuteReader())
                if (reader.Read())
                    membership = (reader.IsDBNull(0) ? null : reader.GetInt64(0), reader.IsDBNull(1) ? null : reader.GetInt32(1));
            transaction.Commit();
            return membership;
        });

    public Task MoveItemToHistoryAsync(long itemId) => MoveItemsToHistoryAsync([itemId]);

    public Task<IReadOnlyList<long>?> ReorderGroupItemsAsync(long groupId, IReadOnlyList<long> ids, long targetId, bool after) =>
        ExecuteAsync<IReadOnlyList<long>?>(connection =>
        {
            using var transaction = connection.BeginTransaction();
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                SELECT m.item_id, o.ordinal FROM group_items AS m JOIN items AS i ON i.id = m.item_id
                LEFT JOIN group_item_order AS o ON o.item_id = m.item_id
                LEFT JOIN group_item_times AS t ON t.item_id = m.item_id
                WHERE m.group_id = $group
                ORDER BY o.ordinal IS NULL, o.ordinal, COALESCE(t.copied_at, i.copied_at) DESC, i.id DESC
                """;
            command.Parameters.AddWithValue("$group", groupId);
            var current = new List<long>();
            var canonicalOrder = true;
            using (var reader = command.ExecuteReader())
                while (reader.Read())
                {
                    canonicalOrder = canonicalOrder && !reader.IsDBNull(1) && reader.GetInt64(1) == current.Count;
                    current.Add(reader.GetInt64(0));
                }
            if (ProjectGroupItemOrder(current, ids, targetId, after) is not { } reordered) return null;
            command.CommandText = """
                INSERT INTO group_item_order(item_id, group_id, ordinal) VALUES($id, $group, $position)
                ON CONFLICT(item_id) DO UPDATE SET ordinal = excluded.ordinal
                WHERE ordinal <> excluded.ordinal
                """;
            var item = command.Parameters.Add("$id", SqliteType.Integer);
            var position = command.Parameters.Add("$position", SqliteType.Integer);
            for (var index = 0; index < reordered.Count; index++)
            {
                if (canonicalOrder && current[index] == reordered[index]) continue;
                item.Value = reordered[index];
                position.Value = index;
                command.ExecuteNonQuery();
            }
            transaction.Commit();
            return reordered;
        });

    public static List<long>? ProjectGroupItemOrder(List<long> current, IReadOnlyList<long> ids, long targetId, bool after)
    {
        var targetIndex = current.IndexOf(targetId);
        if (targetIndex < 0) return null;
        var selected = ids.ToHashSet();
        var boundary = targetIndex + (after ? 1 : 0);
        var insertion = 0;
        var moved = new List<long>();
        var reordered = new List<long>(current.Count);
        for (var index = 0; index < current.Count; index++)
        {
            var id = current[index];
            if (selected.Contains(id)) moved.Add(id);
            else
            {
                if (index < boundary) insertion++;
                reordered.Add(id);
            }
        }
        reordered.InsertRange(insertion, moved);
        return current.SequenceEqual(reordered) ? null : reordered;
    }

    public Task<ClipboardHistoryDrop> MoveItemsToHistoryAsync(IReadOnlyList<long> itemIds, DateTimeOffset? expireBefore = null) =>
        ExecuteAsync(connection =>
        {
            using var transaction = connection.BeginTransaction();
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "SELECT MAX(copied_at) FROM items";
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var time = command.ExecuteScalar() is long latest ? Math.Max(now, latest + 1) : now;
            command.CommandText = $"""
                INSERT INTO group_item_times(item_id, copied_at)
                SELECT items.id, items.copied_at FROM items JOIN group_items ON group_items.item_id = items.id
                WHERE items.id = $id ON CONFLICT(item_id) DO NOTHING;
                INSERT INTO file_capture_times(item_id, captured_at)
                SELECT id, copied_at FROM items WHERE id = $id AND kind = {(int)ClipboardKind.Files}
                ON CONFLICT(item_id) DO NOTHING;
                UPDATE file_preview_sizes SET copied_at = $time
                WHERE item_id = $id AND copied_at = (SELECT copied_at FROM items WHERE id = $id);
                UPDATE items SET in_history = 1, copied_at = $time WHERE id = $id RETURNING copied_at;
                """;
            var id = command.Parameters.Add("$id", SqliteType.Integer);
            var timestamp = command.Parameters.Add("$time", SqliteType.Integer);
            var promoted = new Dictionary<long, DateTimeOffset>();
            for (var index = itemIds.Count - 1; index >= 0; index--)
            {
                id.Value = itemIds[index];
                timestamp.Value = time;
                if (command.ExecuteScalar() is not long updated) continue;
                promoted[itemIds[index]] = DateTimeOffset.FromUnixTimeMilliseconds(updated);
                time++;
            }
            var expired = promoted.Count != 0 && expireBefore is { } cutoff
                ? ExpireUngroupedHistory(command, cutoff) : [];
            transaction.Commit();
            return new ClipboardHistoryDrop(promoted, expired);
        });

    private static void AssignGroup(SqliteConnection connection, SqliteTransaction transaction, long itemId, long? groupId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = groupId is null ? """
            DELETE FROM items WHERE id = $item AND in_history = 0;
            DELETE FROM group_items WHERE item_id = $item;
            """ : """
            INSERT INTO group_items(item_id, group_id) VALUES($item, $group)
            ON CONFLICT(item_id) DO UPDATE SET group_id = excluded.group_id
            WHERE group_id <> excluded.group_id;
            INSERT INTO group_item_order(item_id, group_id, ordinal)
            SELECT $item, $group, first_rank - 1 FROM (
                SELECT MIN(ordinal) AS first_rank FROM group_item_order WHERE group_id = $group
            ) WHERE first_rank IS NOT NULL
            ON CONFLICT(item_id) DO NOTHING;
            """;
        command.Parameters.AddWithValue("$item", itemId);
        if (groupId is long destination) command.Parameters.AddWithValue("$group", destination);
        command.ExecuteNonQuery();
    }

    public Task<IReadOnlyDictionary<long, int>> GroupItemCountsAsync() => ExecuteAsync<IReadOnlyDictionary<long, int>>(connection =>
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT group_id, count(*) FROM group_items GROUP BY group_id";
        using var reader = command.ExecuteReader();
        var counts = new Dictionary<long, int>();
        while (reader.Read()) counts.Add(reader.GetInt64(0), reader.GetInt32(1));
        return counts;
    });

    public Task<IReadOnlyDictionary<string, byte[]>> ReadFormatsAsync(long id) => ReadFormatsAsync(id, null);

    public Task<IReadOnlyDictionary<string, byte[]>> ReadFormatsAsync(long id, string? format,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(connection => ReadFormats(connection, id, format, cancellationToken), cancellationToken);

    public async Task<IReadOnlyDictionary<string, byte[]>> ReadTransferFormatsAsync(long id, string? format,
        CancellationToken cancellationToken = default)
    {
        if (_initialized)
        {
            try
            {
                return await Task.Run(() =>
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    using var connection = OpenSnapshotConnection();
                    return ReadFormats(connection, id, format, cancellationToken);
                }, cancellationToken).ConfigureAwait(false);
            }
            catch (FileNotFoundException)
            {
                // Cleanup may remove an old snapshot's blob before it can be opened.
                // Reread the entire current record under the storage lock.
            }
            catch (SqliteException exception) when (exception.SqliteErrorCode is 5 or 6)
            {
                // A transient schema or recovery lock may prevent opening a WAL snapshot.
            }
        }
        return await ReadFormatsAsync(id, format, cancellationToken).ConfigureAwait(false);
    }

    private IReadOnlyDictionary<string, byte[]> ReadFormats(SqliteConnection connection, long id, string? format,
        CancellationToken cancellationToken)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT format, content_hash FROM formats WHERE item_id = $id";
        command.Parameters.AddWithValue("$id", id);
        if (format is not null)
        {
            command.CommandText += " AND format = $format";
            command.Parameters.AddWithValue("$format", format);
        }
        using var reader = command.ExecuteReader();
        var formats = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        while (reader.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();
            // Keep this immutable blob readable even if cleanup unlinks it after opening.
            using var stream = new FileStream(ContentPath(reader.GetString(1)), FileMode.Open, FileAccess.Read,
                FileShare.Read | FileShare.Delete);
            var bytes = new byte[stream.Length];
            stream.ReadExactly(bytes);
            formats.Add(reader.GetString(0), bytes);
        }
        return formats;
    }

    public Task<IReadOnlyList<IReadOnlyDictionary<string, byte[]>>> ReadSelectionFormatsAsync(
        IReadOnlyList<long> ids, IReadOnlySet<string> allowedFormats, long byteLimit, CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<IReadOnlyDictionary<string, byte[]>>>(connection =>
        {
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT format, content_hash FROM formats WHERE item_id = $id";
            var idParameter = command.Parameters.Add("$id", SqliteType.Integer);
            var items = new List<IReadOnlyDictionary<string, byte[]>>(ids.Count);
            foreach (var id in ids)
            {
                cancellationToken.ThrowIfCancellationRequested();
                idParameter.Value = id;
                using var reader = command.ExecuteReader();
                var formats = new Dictionary<string, byte[]>(StringComparer.Ordinal);
                while (reader.Read())
                {
                    var format = reader.GetString(0);
                    if (!allowedFormats.Contains(format)) continue;
                    using var stream = File.OpenRead(ContentPath(reader.GetString(1)));
                    if (stream.Length > byteLimit)
                        throw new InvalidDataException("多选的剪贴板内容超过 64 MiB。");
                    byteLimit -= stream.Length;
                    var bytes = new byte[stream.Length];
                    stream.ReadExactly(bytes);
                    formats.Add(format, bytes);
                }
                items.Add(formats);
            }
            return items;
        }, cancellationToken);

    public Task<ClipboardTextEdit?> ReadTextEditAsync(long id, CancellationToken cancellationToken = default) =>
        ExecuteAsync<ClipboardTextEdit?>(connection =>
        {
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT kind, content_hash FROM items WHERE id = $id AND kind IN ($text, $link, $color)";
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$text", (int)ClipboardKind.Text);
            command.Parameters.AddWithValue("$link", (int)ClipboardKind.Link);
            command.Parameters.AddWithValue("$color", (int)ClipboardKind.Color);
            ClipboardKind kind;
            string revision;
            using (var item = command.ExecuteReader())
            {
                if (!item.Read()) return null;
                kind = (ClipboardKind)item.GetInt32(0);
                revision = item.GetString(1);
            }
            command.Parameters.Clear();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$readRtf", kind != ClipboardKind.Color);
            command.CommandText = """
                SELECT format, content_hash FROM formats WHERE item_id = $id
                AND (format = 'UnicodeText' OR ($readRtf AND format = 'Rich Text Format'))
                """;
            using var formats = command.ExecuteReader();
            string? text = null;
            byte[]? rtf = null;
            while (formats.Read())
            {
                cancellationToken.ThrowIfCancellationRequested();
                var data = File.ReadAllBytes(ContentPath(formats.GetString(1)));
                if (formats.GetString(0) == "UnicodeText") text = Encoding.UTF8.GetString(data);
                else rtf = data;
            }
            return new ClipboardTextEdit(id, kind, revision, text, rtf);
        }, cancellationToken);

    public Task<bool> UpdateTextEditAsync(ClipboardTextEdit original, string text, byte[]? rtf) => ExecuteAsync(connection =>
    {
        if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("请输入内容。", nameof(text));
        if (original.Kind == ClipboardKind.Link)
            text = ClipboardEntry.NormalizeWebLink(text) ??
                throw new ArgumentException("请输入有效的 HTTP 或 HTTPS 链接。", nameof(text));
        if (original.Kind == ClipboardKind.Color)
        {
            var rgb = ClipboardEntry.ParseColor(text) ?? throw new ArgumentException("请输入六位十六进制颜色。", nameof(text));
            text = $"#{rgb:X6}";
            rtf = null;
        }
        var kind = ClipboardEntry.ClassifyText(text);
        var textBytes = Encoding.UTF8.GetBytes(text);
        if (textBytes.LongLength + (rtf?.LongLength ?? 0) > 64 * 1024 * 1024)
            throw new ArgumentException("剪贴板总内容超过 64 MiB。", nameof(text));
        var formats = new Dictionary<string, byte[]>(StringComparer.Ordinal) { ["UnicodeText"] = textBytes };
        if (rtf is not null && original.Kind == ClipboardKind.Text) formats["Rich Text Format"] = rtf;
        return original.Kind is (ClipboardKind.Text or ClipboardKind.Link or ClipboardKind.Color) &&
            UpdateEditedContent(connection, original.Id, original.Revision, original.Kind, kind, text, formats);
    });

    private bool UpdateEditedContent(SqliteConnection connection, long id, string revision, ClipboardKind originalKind,
        ClipboardKind kind, string text, IReadOnlyDictionary<string, byte[]> formats, byte[]? thumbnail = null)
    {
        var hash = ComputeCaptureHash(formats);
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$original", revision);
        command.Parameters.AddWithValue("$originalKind", (int)originalKind);
        command.Parameters.AddWithValue("$hash", hash);
        command.Parameters.AddWithValue("$kind", (int)kind);
        command.Parameters.AddWithValue("$text", text);
        command.Parameters.AddWithValue("$thumbnail", DBNull.Value);
        // An edit keeps its item identity even if another card already has the resulting content.
        // Clipboard capture still deduplicates against either storage key.
        command.CommandText = """
            UPDATE items
            SET kind = $kind, text = $text, thumbnail_hash = $thumbnail,
                content_hash = CASE WHEN EXISTS (SELECT 1 FROM items WHERE content_hash = $hash AND id <> $id)
                    THEN $hash || ':' || $id ELSE $hash END
            WHERE id = $id AND content_hash = $original AND kind = $originalKind
            """;
        if (command.ExecuteNonQuery() == 0) return false;
        if (kind == ClipboardKind.Text) WriteLongTextLength(connection, transaction, id, text);
        if (thumbnail is not null)
        {
            command.Parameters["$thumbnail"].Value = WriteContent(thumbnail);
            command.CommandText = "UPDATE items SET thumbnail_hash = $thumbnail WHERE id = $id";
            command.ExecuteNonQuery();
        }
        command.CommandText = "DELETE FROM formats WHERE item_id = $id";
        command.ExecuteNonQuery();
        foreach (var (format, bytes) in formats)
        {
            using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = "INSERT INTO formats(item_id, format, content_hash) VALUES($id, $format, $hash)";
            insert.Parameters.AddWithValue("$id", id);
            insert.Parameters.AddWithValue("$format", format);
            insert.Parameters.AddWithValue("$hash", WriteContent(bytes));
            insert.ExecuteNonQuery();
        }
        transaction.Commit();
        return true;
    }

    public Task<(byte[] Bytes, bool IsComplete)?> ReadPreviewFormatAsync(long id, string format, int byteLimit,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(byteLimit);
        return ExecuteAsync<(byte[], bool)?>(connection =>
        {
            var hash = ReadFormatHash(connection, id, format);
            return hash is null ? null : ReadContentPrefix(hash, byteLimit, cancellationToken);
        }, cancellationToken);
    }

    public async Task<string?> ReadPlainTextPreviewAsync(long id, CancellationToken cancellationToken = default)
    {
        using var stream = await ExecuteAsync(connection =>
        {
            var hash = ReadFormatHash(connection, id, "UnicodeText");
            if (hash is null) return null;
            return new FileStream(ContentPath(hash), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete,
                64 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
        }, cancellationToken).ConfigureAwait(false);
        if (stream is null) return null;
        // The open handle pins the immutable blob. Reading and decoding can proceed after releasing the database lock.
        using var reader = new StreamReader(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            detectEncodingFromByteOrderMarks: false, bufferSize: 16 * 1024, leaveOpen: true);
        return await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
    }

    private static string? ReadFormatHash(SqliteConnection connection, long id, string format)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT content_hash FROM formats WHERE item_id = $id AND format = $format";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$format", format);
        return command.ExecuteScalar() as string;
    }

    private (byte[] Bytes, bool IsComplete) ReadContentPrefix(string hash, int byteLimit, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        using var stream = File.OpenRead(ContentPath(hash));
        var length = stream.Length;
        var bytes = new byte[(int)Math.Min(length, byteLimit)];
        stream.ReadExactly(bytes);
        return (bytes, length == bytes.Length);
    }

    public Task<int> CleanupOrphansAsync() => CleanupOrphansAsync(default);

    public async Task<int> CleanupOrphansAsync(CancellationToken cancellationToken)
    {
        var cutoff = DateTime.UtcNow.AddDays(-1);
        var referenced = await ExecuteAsync(ReadReferencedContent, cancellationToken).ConfigureAwait(false);
        var candidates = await Task.Run(() =>
        {
            var result = new List<string>();
            foreach (var file in Directory.EnumerateFiles(Path.Combine(_directory, "content")))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var name = Path.GetFileName(file);
                if (IsOrphanCandidate(file, name, referenced, cutoff)) result.Add(name);
            }
            return result;
        }, cancellationToken).ConfigureAwait(false);
        var removed = 0;
        foreach (var batch in candidates.Chunk(ContentCleanupBatchSize))
            removed += await ExecuteAsync(connection => RemoveOrphanBatch(connection, batch, cutoff, cancellationToken),
                cancellationToken).ConfigureAwait(false);
        return removed;
    }

    private const int ContentCleanupBatchSize = 64;

    private static HashSet<string> ReadReferencedContent(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT content_hash FROM formats
            UNION SELECT thumbnail_hash FROM items WHERE thumbnail_hash IS NOT NULL
            UNION SELECT content_hash FROM source_icons
            """;
        using var reader = command.ExecuteReader();
        var referenced = new HashSet<string>(StringComparer.Ordinal);
        while (reader.Read()) referenced.Add(reader.GetString(0));
        return referenced;
    }

    private int RemoveOrphanBatch(SqliteConnection connection, string[] candidates, DateTime? cutoff, CancellationToken cancellationToken)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT EXISTS(SELECT 1 FROM formats WHERE content_hash = $hash)
                OR EXISTS(SELECT 1 FROM items WHERE thumbnail_hash = $hash)
                OR EXISTS(SELECT 1 FROM source_icons WHERE content_hash = $hash)
            """;
        var hash = command.Parameters.Add("$hash", SqliteType.Text);
        var removed = 0;
        foreach (var name in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var file = Path.Combine(_directory, "content", name);
            if (!File.Exists(file) || cutoff is { } ageLimit && File.GetLastWriteTimeUtc(file) >= ageLimit) continue;
            // A capture or edit can add a reference after the background file scan.
            hash.Value = name;
            if ((long)command.ExecuteScalar()! != 0) continue;
            File.Delete(file);
            removed++;
        }
        return removed;
    }

    private int CleanupOrphans(SqliteConnection connection, DateTime newerThan)
    {
        var referenced = ReadReferencedContent(connection);
        var removed = 0;
        foreach (var file in Directory.EnumerateFiles(Path.Combine(_directory, "content")))
        {
            var name = Path.GetFileName(file);
            if (!IsOrphanCandidate(file, name, referenced, newerThan)) continue;
            File.Delete(file);
            removed++;
        }
        return removed;
    }

    private static bool IsOrphanCandidate(string path, string name, HashSet<string> referenced, DateTime cutoff) =>
        name.Length == 64 && name.All(Uri.IsHexDigit) && !referenced.Contains(name) && File.GetLastWriteTimeUtc(path) < cutoff;

    public Task<int> ClearHistoryAsync(DateTimeOffset? olderThan = null) => ExecuteAsync(connection =>
    {
        var changed = RemoveHistory(connection, olderThan);
        if (changed != 0) CleanupOrphans(connection, DateTime.MaxValue);
        return changed;
    });

    public Task<bool> HasHistoryAsync() => HasHistoryAsync(CancellationToken.None);

    public Task<bool> HasHistoryAsync(CancellationToken cancellationToken) =>
        ExecuteAsync(HasHistory, cancellationToken, useFirstPageReader: true);

    private static bool HasHistory(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT EXISTS (SELECT 1 FROM items WHERE in_history = 1)";
        return (long)command.ExecuteScalar()! != 0;
    }

    public Task<ClipboardHistoryClear> ClearHistoryAndQueueCleanupAsync() => ExecuteAsync(connection =>
    {
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.Parameters.AddWithValue("$cutoff", long.MaxValue);
        QueueExpiredHistoryContent(command);
        var deleted = ReadChangedIds(DeleteExpiredUngroupedHistory);
        var unlisted = ReadChangedIds(UnlistHistory);
        transaction.Commit();
        return new ClipboardHistoryClear(deleted, unlisted);

        HashSet<long> ReadChangedIds(string statement)
        {
            command.CommandText = statement + " RETURNING id";
            using var rows = command.ExecuteReader();
            var ids = new HashSet<long>();
            while (rows.Read()) ids.Add(rows.GetInt64(0));
            return ids;
        }
    });

    public async Task<int> ExpireHistoryAsync(DateTimeOffset olderThan) =>
        (await ExpireHistoryAndReadIdsAsync(olderThan).ConfigureAwait(false)).Count;

    public Task<IReadOnlyList<long>> ExpireHistoryAndReadIdsAsync(DateTimeOffset olderThan) => ExecuteAsync(connection =>
    {
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        var expired = ExpireUngroupedHistory(command, olderThan);
        transaction.Commit();
        return expired;
    });

    private const string ExpiredUngroupedHistory = """
        in_history = 1 AND copied_at < $cutoff
            AND NOT EXISTS (SELECT 1 FROM group_items WHERE item_id = items.id)
        """;

    private const string DeleteExpiredUngroupedHistory = "DELETE FROM items WHERE " + ExpiredUngroupedHistory;
    private const string UnlistHistory = "UPDATE items SET in_history = 0 WHERE in_history = 1 AND copied_at < $cutoff";

    private static void QueueExpiredHistoryContent(SqliteCommand command)
    {
        // Persist the hashes in the same transaction so shutdown can interrupt file cleanup.
        command.CommandText = $"""
            WITH expired AS (SELECT id, thumbnail_hash FROM items WHERE {ExpiredUngroupedHistory})
            INSERT OR IGNORE INTO expired_content_cleanup(content_hash)
            SELECT f.content_hash FROM expired e JOIN formats f ON f.item_id = e.id
            UNION ALL SELECT thumbnail_hash FROM expired WHERE thumbnail_hash IS NOT NULL;
            """;
        command.ExecuteNonQuery();
    }

    private static IReadOnlyList<long> ExpireUngroupedHistory(SqliteCommand command, DateTimeOffset cutoff)
    {
        command.Parameters.Clear();
        command.Parameters.AddWithValue("$cutoff", cutoff.ToUnixTimeMilliseconds());
        QueueExpiredHistoryContent(command);
        command.CommandText = DeleteExpiredUngroupedHistory + " RETURNING id";
        using var reader = command.ExecuteReader();
        var expired = new List<long>();
        while (reader.Read()) expired.Add(reader.GetInt64(0));
        return expired;
    }

    private static int RemoveHistory(SqliteConnection connection, DateTimeOffset? olderThan)
    {
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.Parameters.AddWithValue("$cutoff", olderThan?.ToUnixTimeMilliseconds() ?? long.MaxValue);
        command.CommandText = $"""
            {DeleteExpiredUngroupedHistory};
            {UnlistHistory};
            """;
        var changed = command.ExecuteNonQuery();
        transaction.Commit();
        return changed;
    }

    public async Task<int> CleanupExpiredContentAsync(CancellationToken cancellationToken = default)
    {
        var removed = 0;
        while (true)
        {
            var batch = await ExecuteAsync(connection => RemoveExpiredContentBatch(connection, cancellationToken),
                cancellationToken).ConfigureAwait(false);
            removed += batch.Removed;
            if (batch.Processed < ContentCleanupBatchSize) return removed;
        }
    }

    private (int Processed, int Removed) RemoveExpiredContentBatch(SqliteConnection connection, CancellationToken token)
    {
        using var command = connection.CreateCommand();
        const string firstBatch = "SELECT content_hash FROM expired_content_cleanup ORDER BY content_hash LIMIT $limit";
        command.CommandText = firstBatch;
        command.Parameters.AddWithValue("$limit", ContentCleanupBatchSize);
        var candidates = new List<string>();
        using (var reader = command.ExecuteReader())
            while (reader.Read()) candidates.Add(reader.GetString(0));
        if (candidates.Count == 0) return (0, 0);

        var removed = RemoveOrphanBatch(connection, candidates.ToArray(), cutoff: null, token);
        command.CommandText = $"DELETE FROM expired_content_cleanup WHERE content_hash IN ({firstBatch})";
        command.ExecuteNonQuery();
        return (candidates.Count, removed);
    }

    private async Task<T> ExecuteAsync<T>(Func<SqliteConnection, T> operation, CancellationToken cancellationToken = default,
        bool useFirstPageReader = false)
    {
        if (useFirstPageReader)
            return await ExecutePanelReadAsync(operation, cancellationToken).ConfigureAwait(false);

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return await Task.Run(() =>
            {
                // The desktop app and an MCP subprocess can share the same database and content files.
                try
                {
                    while (!_storageLock.WaitOne(60)) cancellationToken.ThrowIfCancellationRequested();
                }
                catch (AbandonedMutexException) { }
                try
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (!_initialized) Directory.CreateDirectory(Path.Combine(_directory, "content"));
                    using var connection = OpenConnection(_connectionString);
                    if (!_initialized) Initialize(connection);
                    return operation(connection);
                }
                finally { _storageLock.ReleaseMutex(); }
            }, cancellationToken).ConfigureAwait(false);
        }
        finally { _gate.Release(); }
    }

    private async Task<T> ExecutePanelReadAsync<T>(Func<SqliteConnection, T> operation, CancellationToken cancellationToken)
    {
        if (!_initialized) await ExecuteAsync(_ => true, cancellationToken).ConfigureAwait(false);
        await _panelReadGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            // Keep one connection for data_version and its caches. Its WAL reads can
            // proceed while the writer gate is occupied.
            T Read() => operation(_firstPageReader ??= OpenSnapshotConnection());
            try { return await Task.Run(Read, cancellationToken).ConfigureAwait(false); }
            catch (SqliteException exception) when (exception.SqliteErrorCode is 5 or 6)
            {
                return await ExecuteAsync(_ => Read(), cancellationToken).ConfigureAwait(false);
            }
        }
        finally { _panelReadGate.Release(); }
    }

    private static SqliteConnection OpenConnection(string connectionString)
    {
        var connection = new SqliteConnection(connectionString);
        try
        {
            connection.Open();
            using var foreignKeys = connection.CreateCommand();
            foreignKeys.CommandText = "PRAGMA foreign_keys = ON";
            foreignKeys.ExecuteNonQuery();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private void Initialize(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version";
        var version = (long)command.ExecuteScalar()!;
        if (version > 3) throw new InvalidOperationException("数据库由更新版本创建，请升级 Pasto。");
        command.CommandText = "PRAGMA journal_mode = WAL";
        command.ExecuteNonQuery();
        using var transaction = connection.BeginTransaction();
        command.Transaction = transaction;
        if (version == 1)
        {
            command.CommandText = "ALTER TABLE items ADD COLUMN in_history INTEGER NOT NULL DEFAULT 1";
            command.ExecuteNonQuery();
        }
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS items(
                id INTEGER PRIMARY KEY,
                content_hash TEXT NOT NULL UNIQUE,
                kind INTEGER NOT NULL,
                text TEXT NOT NULL,
                source TEXT NOT NULL,
                copied_at INTEGER NOT NULL,
                thumbnail_hash TEXT,
                in_history INTEGER NOT NULL DEFAULT 1);
            CREATE INDEX IF NOT EXISTS items_time ON items(copied_at DESC, id DESC);
            CREATE TABLE IF NOT EXISTS item_text_lengths(
                item_id INTEGER PRIMARY KEY REFERENCES items(id) ON DELETE CASCADE,
                utf16_length INTEGER NOT NULL);
            CREATE TRIGGER IF NOT EXISTS clear_text_length_on_edit AFTER UPDATE OF text, kind ON items
                WHEN old.text <> new.text OR old.kind <> new.kind BEGIN
                    DELETE FROM item_text_lengths WHERE item_id = new.id;
                END;
            CREATE TABLE IF NOT EXISTS source_icons(
                source TEXT PRIMARY KEY COLLATE NOCASE,
                content_hash TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS formats(
                item_id INTEGER NOT NULL REFERENCES items(id) ON DELETE CASCADE,
                format TEXT NOT NULL,
                content_hash TEXT NOT NULL,
                PRIMARY KEY(item_id, format));
            CREATE TABLE IF NOT EXISTS expired_content_cleanup(content_hash TEXT PRIMARY KEY);
            CREATE INDEX IF NOT EXISTS formats_content_hash ON formats(content_hash);
            CREATE INDEX IF NOT EXISTS items_thumbnail_hash ON items(thumbnail_hash) WHERE thumbnail_hash IS NOT NULL;
            CREATE INDEX IF NOT EXISTS source_icons_content_hash ON source_icons(content_hash);
            CREATE VIRTUAL TABLE IF NOT EXISTS search USING fts5(text, content='items', content_rowid='id', tokenize='trigram');
            CREATE TRIGGER IF NOT EXISTS items_insert AFTER INSERT ON items BEGIN
                INSERT INTO search(rowid, text) VALUES(new.id, new.text);
            END;
            CREATE TRIGGER IF NOT EXISTS items_delete AFTER DELETE ON items BEGIN
                INSERT INTO search(search, rowid, text) VALUES('delete', old.id, old.text);
            END;
            CREATE TRIGGER IF NOT EXISTS items_text_update AFTER UPDATE OF text ON items WHEN old.text <> new.text BEGIN
                INSERT INTO search(search, rowid, text) VALUES('delete', old.id, old.text);
                INSERT INTO search(rowid, text) VALUES(new.id, new.text);
            END;
            CREATE TABLE IF NOT EXISTS item_titles(
                item_id INTEGER PRIMARY KEY REFERENCES items(id) ON DELETE CASCADE,
                title TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS file_preview_sizes(
                item_id INTEGER PRIMARY KEY REFERENCES items(id) ON DELETE CASCADE,
                copied_at INTEGER NOT NULL,
                byte_count INTEGER NOT NULL);
            CREATE TABLE IF NOT EXISTS file_capture_times(
                item_id INTEGER PRIMARY KEY REFERENCES items(id) ON DELETE CASCADE,
                captured_at INTEGER NOT NULL);
            CREATE VIRTUAL TABLE IF NOT EXISTS search_titles USING fts5(
                title, content='item_titles', content_rowid='item_id', tokenize='trigram');
            CREATE TRIGGER IF NOT EXISTS item_titles_insert AFTER INSERT ON item_titles BEGIN
                INSERT INTO search_titles(rowid, title) VALUES(new.item_id, new.title);
            END;
            CREATE TRIGGER IF NOT EXISTS item_titles_delete AFTER DELETE ON item_titles BEGIN
                INSERT INTO search_titles(search_titles, rowid, title) VALUES('delete', old.item_id, old.title);
            END;
            CREATE TRIGGER IF NOT EXISTS item_titles_update AFTER UPDATE OF title ON item_titles WHEN old.title <> new.title BEGIN
                INSERT INTO search_titles(search_titles, rowid, title) VALUES('delete', old.item_id, old.title);
                INSERT INTO search_titles(rowid, title) VALUES(new.item_id, new.title);
            END;
            CREATE TABLE IF NOT EXISTS clipboard_groups(
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL,
                color_index INTEGER NOT NULL);
            CREATE TABLE IF NOT EXISTS group_items(
                item_id INTEGER PRIMARY KEY REFERENCES items(id) ON DELETE CASCADE,
                group_id INTEGER NOT NULL REFERENCES clipboard_groups(id) ON DELETE CASCADE);
            CREATE INDEX IF NOT EXISTS group_items_group ON group_items(group_id, item_id);
            CREATE TABLE IF NOT EXISTS group_item_order(
                item_id INTEGER PRIMARY KEY REFERENCES group_items(item_id) ON DELETE CASCADE,
                group_id INTEGER NOT NULL REFERENCES clipboard_groups(id) ON DELETE CASCADE,
                ordinal INTEGER NOT NULL);
            CREATE INDEX IF NOT EXISTS group_item_order_first ON group_item_order(group_id, ordinal);
            CREATE TABLE IF NOT EXISTS group_item_times(
                item_id INTEGER PRIMARY KEY REFERENCES group_items(item_id) ON DELETE CASCADE,
                copied_at INTEGER NOT NULL);
            CREATE TRIGGER IF NOT EXISTS clear_time_after_group_change AFTER UPDATE OF group_id ON group_items
                WHEN old.group_id <> new.group_id BEGIN
                    DELETE FROM group_item_times WHERE item_id = new.item_id;
                END;
            CREATE TRIGGER IF NOT EXISTS clear_order_after_group_change AFTER UPDATE OF group_id ON group_items
                WHEN old.group_id <> new.group_id BEGIN
                    DELETE FROM group_item_order WHERE item_id = new.item_id;
                END;
            CREATE TABLE IF NOT EXISTS clipboard_tab_order(
                tab_id INTEGER PRIMARY KEY,
                ordinal INTEGER NOT NULL);
            CREATE TABLE IF NOT EXISTS clipboard_history_tab(
                id INTEGER PRIMARY KEY CHECK(id = 0),
                name TEXT NOT NULL);
            """;
        command.ExecuteNonQuery();
        if (version < 3)
        {
            const string hex = "[0-9A-Fa-f]";
            var sixDigits = string.Concat(Enumerable.Repeat(hex, 6));
            command.CommandText = $"""
                UPDATE items SET kind = {(int)ClipboardKind.Color}
                WHERE kind = {(int)ClipboardKind.Text}
                  AND length(CAST(text AS BLOB)) IN (6, 7)
                  AND (text GLOB '#{sixDigits}' OR (text GLOB '{sixDigits}' AND text GLOB '*[A-Fa-f]*'))
                  AND EXISTS (SELECT 1 FROM formats WHERE item_id = items.id AND format = 'UnicodeText');
                PRAGMA user_version = 3;
                """;
            command.ExecuteNonQuery();
        }
        transaction.Commit();
        _initialized = true;
    }

    private string WriteContent(byte[] bytes)
    {
        var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
        var path = ContentPath(hash);
        if (File.Exists(path)) return hash;
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            WriteTemporaryContent(temporary, bytes);
            File.Move(temporary, path);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
        return hash;
    }

    private static void WriteTemporaryContent(string path, byte[] bytes)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(bytes);
        stream.Flush(flushToDisk: true);
    }

    private string ContentPath(string hash)
    {
        if (hash.Length != 64 || hash.Any(character => !char.IsAsciiHexDigit(character)))
            throw new InvalidDataException("内容哈希无效。");
        return Path.Combine(_directory, "content", hash);
    }

    private static string ComputeCaptureHash(IReadOnlyDictionary<string, byte[]> formats)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> length = stackalloc byte[8];
        foreach (var pair in formats.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            var name = Encoding.UTF8.GetBytes(pair.Key);
            BinaryPrimitives.WriteInt64LittleEndian(length, name.Length);
            hash.AppendData(length);
            hash.AppendData(name);
            BinaryPrimitives.WriteInt64LittleEndian(length, pair.Value.Length);
            hash.AppendData(length);
            hash.AppendData(pair.Value);
        }
        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    public async ValueTask DisposeAsync()
    {
        await _panelReadGate.WaitAsync().ConfigureAwait(false);
        try
        {
            await _gate.WaitAsync().ConfigureAwait(false);
            try
            {
                if (_disposed) return;
                _disposed = true;
                _firstPageReader?.Dispose();
                // Clear the pooled connections so temporary test databases can be deleted.
                using var connection = new SqliteConnection(_connectionString);
                SqliteConnection.ClearPool(connection);
                _storageLock.Dispose();
            }
            finally { _gate.Release(); }
        }
        finally { _panelReadGate.Release(); }
    }
}
