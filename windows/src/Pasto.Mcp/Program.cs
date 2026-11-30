using System.Globalization;
using System.Text;
using System.Text.Json;
using Pasto.Core;

Console.InputEncoding = new UTF8Encoding(false);
Console.OutputEncoding = new UTF8Encoding(false);
if (args.Length != 2 || args[0] != "--data-dir" || string.IsNullOrWhiteSpace(args[1]))
{
    Console.Error.WriteLine("Usage: pasto-mcp --data-dir <Pasto data directory>");
    return 2;
}

try
{
    using var running = OperatingSystem.IsWindows() ? new Mutex(false, @"Local\Pasto.Windows.Running") : null;
    if (OperatingSystem.IsWindows() && Mutex.TryOpenExisting(@"Local\Pasto.Windows.Installing", out var installer))
    {
        installer.Dispose();
        Console.Error.WriteLine("Pasto is being installed or uninstalled.");
        return 1;
    }
    await using var repository = new ClipboardRepository(args[1]);
    var server = new McpServer(repository);
    while (await Console.In.ReadLineAsync() is { } line)
        await server.ReceiveAsync(line);
    return 0;
}
catch (IOException)
{
    // The MCP client can close its pipe before the last response.
    return 1;
}
catch (Exception)
{
    Console.Error.WriteLine("Pasto MCP could not start with the specified data directory.");
    return 1;
}

internal sealed class McpServer(ClipboardRepository repository)
{
    private const int MaximumResponseBytes = 2 * 1024 * 1024;
    private static readonly string ServerVersion = typeof(McpServer).Assembly.GetName().Version!.ToString(3);
    private static readonly string[] Versions = ["2024-11-05", "2025-03-26", "2025-06-18", "2025-11-25"];
    private static readonly JsonElement EmptyObject = JsonSerializer.SerializeToElement(new { });
    private static readonly object String = new { type = "string" };
    private static readonly object Id = new { type = "string", pattern = "^[1-9][0-9]*$" };
    private static readonly Tool[] Tools =
    [
        new("search", "搜索 Windows 剪贴板历史和分组。", new
        {
            query = String, app = String, pinboard_id = Id, date_from = String, date_to = String,
            type = new { type = "string", @enum = new[] { "text", "link", "image", "file", "color" } },
            limit = new { type = "integer", minimum = 1, maximum = 100, @default = 20 }
        }, [], true),
        new("read_item", "读取保存的文本、图片或文件路径。", new { id = Id }, ["id"], true),
        new("create_item", "在 Pasto 保存文本或链接。传入 list_id 时保存到指定分组。", new
        {
            content = String, list_id = Id
        }, ["content"], false),
        new("list_pinboards", "列出本地分组及其项目数。", new { }, [], true),
        new("create_pinboard", "创建本地分组。", new { name = String }, ["name"], false),
        new("rename_pinboard", "重命名本地分组。", new { id = Id, name = String }, ["id", "name"], false),
        new("add_item_to_pinboard", "将项目移动到指定分组。Windows 每条记录有一个分组。", new
        {
            item_id = Id, pinboard_id = Id
        }, ["item_id", "pinboard_id"], false)
    ];
    private bool _initialized;

    internal async Task ReceiveAsync(string line)
    {
        if (Encoding.UTF8.GetByteCount(line) > MaximumResponseBytes)
        {
            await SendErrorAsync(null, -32700, "Request exceeds 2 MiB");
            return;
        }
        JsonDocument document;
        try { document = JsonDocument.Parse(line); }
        catch (JsonException) { await SendErrorAsync(null, -32700, "Invalid JSON"); return; }

        using (document)
        {
            var request = document.RootElement;
            if (request.ValueKind != JsonValueKind.Object || Text(request, "jsonrpc") != "2.0" ||
                Text(request, "method") is not { } method)
            {
                await SendErrorAsync(null, -32600, "Invalid JSON-RPC request");
                return;
            }
            if (!request.TryGetProperty("id", out var id)) return;
            if (id.ValueKind is not (JsonValueKind.String or JsonValueKind.Number or JsonValueKind.Null))
            {
                await SendErrorAsync(null, -32600, "Invalid request id");
                return;
            }
            try
            {
                var parameters = request.TryGetProperty("params", out var supplied) ? supplied : EmptyObject;
                if (parameters.ValueKind != JsonValueKind.Object) throw new RpcError(-32602, "params must be an object");
                var result = await DispatchAsync(method, parameters);
                await SendAsync(id, new { jsonrpc = "2.0", id, result });
            }
            catch (RpcError failure) { await SendErrorAsync(id, failure.Code, failure.Message); }
            catch (Exception)
            {
                await SendErrorAsync(id, -32603, "Local storage operation failed");
            }
        }
    }

    private async Task<object> DispatchAsync(string method, JsonElement parameters)
    {
        if (method == "initialize")
        {
            if (_initialized) throw new RpcError(-32600, "Already initialized");
            var requested = Text(parameters, "protocolVersion");
            if (requested is null || !parameters.TryGetProperty("capabilities", out var capabilities) ||
                capabilities.ValueKind != JsonValueKind.Object || !parameters.TryGetProperty("clientInfo", out var client) ||
                Text(client, "name") is null || Text(client, "version") is null)
                throw new RpcError(-32602, "initialize requires protocolVersion, capabilities and clientInfo");
            _initialized = true;
            return new
            {
                protocolVersion = Versions.Contains(requested) ? requested : Versions[^1],
                capabilities = new { tools = new { listChanged = false } },
                serverInfo = new { name = "pasto", version = ServerVersion },
                instructions = "Pasto Windows 本地剪贴板。项目与分组使用十进制字符串 ID。"
            };
        }
        if (method == "ping") return new { };
        if (!_initialized) throw new RpcError(-32002, "Server not initialized");
        if (method == "tools/list")
        {
            if (parameters.TryGetProperty("cursor", out var cursor) && cursor.ValueKind != JsonValueKind.Null)
                throw new RpcError(-32602, "No cursor is supported");
            return new { tools = Tools.Select(tool => tool.Definition) };
        }
        if (method != "tools/call") throw new RpcError(-32601, "Method not found");

        var name = Text(parameters, "name");
        var tool = Tools.FirstOrDefault(candidate => candidate.Name == name) ?? throw new RpcError(-32602, "Unknown tool");
        var arguments = parameters.TryGetProperty("arguments", out var supplied) ? supplied : EmptyObject;
        tool.Validate(arguments);
        try { return await CallAsync(tool.Name, arguments); }
        catch (ArgumentException error) { return Content("text", error.Message, isError: true); }
        catch (Microsoft.Data.Sqlite.SqliteException error) when (error.SqliteExtendedErrorCode == 787)
        { return Content("text", "项目或分组不存在。", isError: true); }
    }

    private async Task<object> CallAsync(string name, JsonElement arguments)
    {
        switch (name)
        {
            case "search":
                var kind = Text(arguments, "type") switch
                {
                    "text" => ClipboardKind.Text, "link" => ClipboardKind.Link, "image" => ClipboardKind.Image,
                    "file" => ClipboardKind.Files, "color" => ClipboardKind.Color, _ => (ClipboardKind?)null
                };
                var from = Date(arguments, "date_from", false);
                var to = Date(arguments, "date_to", true);
                if (from >= to) throw new ArgumentException("date_from 必须早于 date_to。");
                var page = await repository.SearchAsync(Text(arguments, "query") ?? "",
                    limit: arguments.TryGetProperty("limit", out var limit) ? limit.GetInt32() : 20,
                    groupId: ParseId(arguments, "pinboard_id"), kind: kind, includeGrouped: true,
                    app: Text(arguments, "app"), dateFrom: from, dateTo: to);
                return Structured(new
                {
                    items = page.Items.Select(item => new
                    {
                        id = IdString(item.Id), type = item.Kind == ClipboardKind.Files ? "file" : item.Kind.ToString().ToLowerInvariant(),
                        preview = item.Preview, title = item.Title, app = item.Source, timestamp = item.CopiedAt
                    }),
                    hasMore = page.HasMore
                });
            case "read_item":
                var formats = await repository.ReadFormatsAsync(ParseId(arguments, "id")!.Value);
                if (formats.TryGetValue("FileDrop", out var paths))
                    return paths.Length <= 1024 * 1024 ? Content("text", Encoding.UTF8.GetString(paths))
                        : Content("text", "文件路径列表大于 1 MiB，无法通过 MCP 返回。", isError: true);
                if (formats.TryGetValue("Pasto.PNG", out var image))
                {
                    if (image.Length > 1024 * 1024) return Content("text", "图片大于 1 MiB，无法通过 MCP 返回。", isError: true);
                    return new { content = new[] { new { type = "image", data = Convert.ToBase64String(image), mimeType = "image/png" } }, isError = false };
                }
                foreach (var format in new[] { "UnicodeText", "HTML Format", "Rich Text Format" })
                {
                    if (!formats.TryGetValue(format, out var bytes)) continue;
                    if (bytes.Length > 1024 * 1024) return Content("text", "内容大于 1 MiB，无法通过 MCP 返回。", isError: true);
                    return Content("text", Encoding.UTF8.GetString(bytes));
                }
                return Content("text", "项目不存在或没有可读取的格式。", isError: true);
            case "create_item":
                var text = RequireText(arguments, "content");
                var created = await repository.SaveAsync(new(ClipboardEntry.ClassifyText(text), text, "Pasto MCP",
                    new Dictionary<string, byte[]> { ["UnicodeText"] = Encoding.UTF8.GetBytes(text) }), ParseId(arguments, "list_id"));
                return Structured(new { id = IdString(created) });
            case "list_pinboards":
                var groups = await repository.ReadGroupsAsync();
                var counts = await repository.GroupItemCountsAsync();
                return Structured(new
                {
                    pinboards = groups.Select(group => new { id = IdString(group.Id), name = group.Name, itemCount = counts.GetValueOrDefault(group.Id) })
                });
            case "create_pinboard":
                var group = await repository.CreateGroupAsync(RequireText(arguments, "name").Trim());
                return Structured(new { id = IdString(group.Id), name = group.Name });
            case "rename_pinboard":
                var boardId = ParseId(arguments, "id")!.Value;
                var title = RequireText(arguments, "name").Trim();
                if (await repository.RenameGroupAsync(boardId, title) == 0) throw new ArgumentException("分组不存在。");
                return Structured(new { id = IdString(boardId), name = title });
            case "add_item_to_pinboard":
                var itemId = ParseId(arguments, "item_id")!.Value;
                var pinboardId = ParseId(arguments, "pinboard_id")!.Value;
                await repository.AssignGroupAsync(itemId, pinboardId);
                return Structured(new { item_id = IdString(itemId), pinboard_id = IdString(pinboardId) });
            default: throw new RpcError(-32602, "Unknown tool");
        }
    }

    private static string? Text(JsonElement value, string key) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(key, out var property) && property.ValueKind == JsonValueKind.String
            ? property.GetString() : null;

    private static string RequireText(JsonElement value, string key) =>
        Text(value, key) is { } result && !string.IsNullOrWhiteSpace(result) ? result : throw new ArgumentException($"{key} 不能为空。");

    private static long? ParseId(JsonElement value, string key)
    {
        if (Text(value, key) is not { } id) return null;
        return long.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number > 0
            ? number : throw new ArgumentException($"{key} 无效。");
    }

    private static string IdString(long id) => id.ToString(CultureInfo.InvariantCulture);

    private static DateTimeOffset? Date(JsonElement value, string key, bool endOfDay)
    {
        if (Text(value, key) is not { } text) return null;
        if (DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return new DateTimeOffset((endOfDay ? date.AddDays(1) : date).ToDateTime(TimeOnly.MinValue));
        if (text.Contains('T') && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed))
            return parsed;
        throw new ArgumentException($"{key} 必须是 ISO 8601 日期或时间。");
    }

    private static object Content(string type, string text, bool isError = false) =>
        new { content = new[] { new { type, text } }, isError };

    private static object Structured(object value) => new
    {
        content = new[] { new { type = "text", text = JsonSerializer.Serialize(value) } },
        structuredContent = value,
        isError = false
    };

    private static Task SendErrorAsync(JsonElement? id, int code, string message) =>
        Console.Out.WriteLineAsync(JsonSerializer.Serialize(new { jsonrpc = "2.0", id, error = new { code, message } }));

    private static Task SendAsync(JsonElement id, object response)
    {
        var json = JsonSerializer.Serialize(response);
        return Encoding.UTF8.GetByteCount(json) <= MaximumResponseBytes
            ? Console.Out.WriteLineAsync(json) : SendErrorAsync(id, -32001, "Response exceeds 2 MiB");
    }

    private sealed record Tool(string Name, string Description, object Properties, string[] Required, bool ReadOnly)
    {
        private JsonElement Schema => JsonSerializer.SerializeToElement(Properties);

        public object Definition => new
        {
            name = Name,
            description = Description,
            inputSchema = new { type = "object", properties = Properties, required = Required, additionalProperties = false },
            annotations = new { readOnlyHint = ReadOnly, destructiveHint = Name == "add_item_to_pinboard", openWorldHint = false }
        };

        public void Validate(JsonElement args)
        {
            if (args.ValueKind != JsonValueKind.Object) throw new RpcError(-32602, "arguments must be an object");
            foreach (var name in Required)
                if (!args.TryGetProperty(name, out _)) throw new RpcError(-32602, $"Missing argument: {name}");
            var schema = Schema;
            foreach (var pair in args.EnumerateObject())
            {
                if (!schema.TryGetProperty(pair.Name, out var property))
                    throw new RpcError(-32602, $"Unknown argument: {pair.Name}");
                if (Text(property, "type") == "integer")
                {
                    if (pair.Value.ValueKind != JsonValueKind.Number || !pair.Value.TryGetInt32(out var number) || number is < 1 or > 100)
                        throw new RpcError(-32602, $"{pair.Name} must be an integer between 1 and 100");
                    continue;
                }
                if (pair.Value.ValueKind != JsonValueKind.String || pair.Value.GetString() is not { } text ||
                    Encoding.UTF8.GetByteCount(text) > 512 * 1024 ||
                    (property.TryGetProperty("enum", out var values) && !values.EnumerateArray().Any(value => value.GetString() == text)) ||
                    (property.TryGetProperty("pattern", out _) && (!long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id <= 0 || text[0] == '0')))
                    throw new RpcError(-32602, $"Invalid value for {pair.Name}");
            }
        }
    }

    private sealed class RpcError(int code, string message) : Exception(message) { public int Code { get; } = code; }
}
