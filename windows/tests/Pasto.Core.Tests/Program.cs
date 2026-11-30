using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Pasto.Core;

var directory = Path.Combine(Path.GetTempPath(), "pasto-core-" + Guid.NewGuid().ToString("N"));
var checks = new List<string>();
void Check(bool condition, string name)
{
    if (!condition) throw new InvalidOperationException(name);
    checks.Add(name);
}
ClipboardCapture Capture(string text, string source = "合成数据") => new(ClipboardKind.Text, text, source,
    new Dictionary<string, byte[]> { ["UnicodeText"] = Encoding.UTF8.GetBytes(text) });

try
{
    var paletteDirectory = Path.Combine(directory, "group-palette");
    await using (var palette = new ClipboardRepository(paletteDirectory))
    await using (var secondWriter = new ClipboardRepository(paletteDirectory))
    {
        var colors = new List<ClipboardGroup>();
        for (var index = 0; index < ClipboardRepository.GroupColorCount; index++)
            colors.Add(await palette.CreateGroupAsync($"分组 {index + 1}"));
        Check(colors.Select(group => group.ColorIndex).Order().SequenceEqual(
            Enumerable.Range(0, ClipboardRepository.GroupColorCount)), "八个新分组各取一种未使用的颜色");

        var extra = await palette.CreateGroupAsync("全部颜色已使用");
        Check(colors.Any(group => group.ColorIndex == extra.ColorIndex), "颜色全部用过时仍能创建分组");
        await palette.DeleteGroupAsync(extra.Id);

        await palette.SetGroupColorAsync(colors[^1].Id, colors[0].ColorIndex);
        var (recolored, snapshot) = await palette.CreateGroupAndReadGroupsAsync();
        Check(recolored.ColorIndex == colors[^1].ColorIndex && snapshot.Contains(recolored),
            "更改已有分组颜色后，面板创建优先选择空出的颜色");

        await palette.DeleteGroupAsync(colors[1].Id);
        await palette.DeleteGroupAsync(colors[2].Id);
        var concurrent = await Task.WhenAll(
            palette.CreateGroupAsync("并发分组 A"),
            secondWriter.CreateGroupAsync("并发分组 B"));
        Check(concurrent.Select(group => group.ColorIndex).Order().SequenceEqual(
            new[] { colors[1].ColorIndex, colors[2].ColorIndex }.Order()),
            "删除两个分组后，两个连接同时创建各自使用一个空出的颜色");

        await palette.DeleteGroupAsync(concurrent[0].Id);
        var groupsBeforeCommit = (await palette.ReadGroupsAsync()).Count;
        var (named, namedSnapshot) = await palette.CreateGroupForItemsAndReadGroupsAsync(
            [], "一次提交的名称", concurrent[0].ColorIndex);
        Check(named.Name == "一次提交的名称" && named.ColorIndex == concurrent[0].ColorIndex &&
            namedSnapshot[^1] == named && namedSnapshot.Count == groupsBeforeCommit + 1,
            "提交最终名称时创建一条记录，并保留尚未被使用的预览色");
        await palette.DeleteGroupAsync(concurrent[1].Id);
        var (withFallback, _) = await secondWriter.CreateGroupForItemsAndReadGroupsAsync(
            [], "并发占用后的分组", named.ColorIndex);
        Check(withFallback.ColorIndex == concurrent[1].ColorIndex, "提交时预览色已被占用，事务改用实际空出的颜色");
    }

    var menuDirectory = Path.Combine(directory, "group-menu");
    await using (var menu = new ClipboardRepository(menuDirectory))
    await using (var writer = new ClipboardRepository(menuDirectory))
    {
        var group = await menu.CreateGroupAsync("分组菜单");
        Check(!await menu.GroupHasItemsAsync(group.Id), "空分组的菜单可以直接删除");
        var card = await writer.SaveAsync(Capture("菜单打开后移入的卡片"), group.Id);
        await writer.SaveAsync(Capture("保留在剪贴板历史中的卡片"));
        Check(await menu.GroupHasItemsAsync(group.Id), "已打开的读取连接发现另一连接移入的卡片");
        var layoutBeforeWrite = await menu.ReadTabsAsync();
        Task<IReadOnlyList<ClipboardGroup>> queuedWritePathRead;
        var lockPath = OperatingSystem.IsWindows() ? menuDirectory.ToUpperInvariant() : menuDirectory;
        var lockId = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(lockPath)));
        using var storageLock = new Mutex(false, "Pasto.ClipboardRepository." + lockId);
        using (var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(menuDirectory, "history.db"), Pooling = false
        }.ToString()))
        {
            Check(storageLock.WaitOne(TimeSpan.FromSeconds(5)), "可占用仓储写入锁进行菜单对照");
            try
            {
                connection.Open();
                using var transaction = connection.BeginTransaction(deferred: false);
                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = "DELETE FROM group_items; UPDATE items SET in_history = 0; UPDATE clipboard_groups SET name = '未提交名称'";
                command.ExecuteNonQuery();
                var stopwatch = Stopwatch.StartNew();
                var pending = Task.WhenAll(menu.ReadTabMenuHasItemsAsync(group.Id), menu.ReadTabMenuHasItemsAsync(null));
                var committed = pending.WaitAsync(TimeSpan.FromSeconds(3)).GetAwaiter().GetResult();
                Check(committed.All(hasItems => hasItems), "两类菜单在写入锁定时读取同一已提交状态");
                Console.WriteLine(FormattableString.Invariant($"tab menu snapshot under writer lock: {stopwatch.Elapsed.TotalMilliseconds:F2} ms"));
                queuedWritePathRead = menu.ReadGroupsAsync();
                var groupScope = new ClipboardSearchScope("", group.Id, null);
                stopwatch.Restart();
                var groupPage = menu.SearchAsync(groupScope).WaitAsync(TimeSpan.FromSeconds(3)).GetAwaiter().GetResult();
                Console.WriteLine(FormattableString.Invariant($"uncached group page under writer lock: {stopwatch.Elapsed.TotalMilliseconds:F2} ms"));
                Check(!queuedWritePathRead.IsCompleted && groupPage.Items.Single().Id == card,
                    "同一仓库的串行操作在等待持锁事务时，分组首屏可读取已提交卡片");
                Check(ReferenceEquals(groupPage, menu.SearchAsync(groupScope).WaitAsync(TimeSpan.FromSeconds(3)).GetAwaiter().GetResult()),
                    "持锁期间命中同一分组首页缓存");
                Check(menu.SearchAsync(new ClipboardSearchScope("", null, null)).WaitAsync(TimeSpan.FromSeconds(3))
                        .GetAwaiter().GetResult().Items.Count == 1 &&
                    ReferenceEquals(layoutBeforeWrite, menu.ReadTabsAsync().WaitAsync(TimeSpan.FromSeconds(3)).GetAwaiter().GetResult()),
                    "持锁期间剪贴板首页和标签保留已提交状态");
                Check(menu.SearchAsync(new ClipboardSearchScope("移入的卡片", null, null)).WaitAsync(TimeSpan.FromSeconds(3))
                        .GetAwaiter().GetResult().Items.Single().Id == card,
                    "持锁期间面板普通文本检索仍可搜索分组内容");
                transaction.Rollback();
            }
            finally { storageLock.ReleaseMutex(); }
        }
        await queuedWritePathRead;
        Check(!await menu.TryDeleteEmptyGroupAsync(group.Id) &&
            (await menu.ReadEntryAsync(card))?.GroupId == group.Id, "空分组删除重新检查并保留刚移入的卡片");
        await writer.MoveItemsToHistoryAsync([card]);
        await writer.AssignGroupAsync(card, null);
        Check((await menu.SearchAsync(new ClipboardSearchScope("", group.Id, null))).Items.Count == 0 &&
            (await menu.SearchAsync(new ClipboardSearchScope("", null, null))).Items.Count == 2,
            "另一连接提交后失效分组和剪贴板两个首屏缓存");
        Check(!await menu.GroupHasItemsAsync(group.Id) && !await menu.ReadTabMenuHasItemsAsync(group.Id) &&
            await menu.ReadTabMenuHasItemsAsync(null) && await menu.TryDeleteEmptyGroupAsync(group.Id) &&
            (await menu.ReadGroupsAsync()).Count == 0 && await menu.ReadEntryAsync(card) is not null,
            "移走卡片后直接删除空分组并保留历史");
    }

    var transferDirectory = Path.Combine(directory, "paste-transfer-snapshot");
    await using (var transfer = new ClipboardRepository(transferDirectory))
    {
        var payloads = new Dictionary<string, byte[]> {
            ["UnicodeText"] = Encoding.UTF8.GetBytes("回贴持锁对照"),
            ["Rtf"] = Encoding.UTF8.GetBytes(@"{\rtf1\ansi\b snapshot}")
        };
        var entry = await transfer.SaveAsync(new(ClipboardKind.Text, "回贴持锁对照", "合成数据", payloads));
        var lockPath = OperatingSystem.IsWindows() ? transferDirectory.ToUpperInvariant() : transferDirectory;
        var lockId = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(lockPath)));
        using var storageLock = new Mutex(false, "Pasto.ClipboardRepository." + lockId);
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(transferDirectory, "history.db"), Pooling = false
        }.ToString());
        connection.Open();
        Task<IReadOnlyDictionary<string, byte[]>> serialRead;
        Check(storageLock.WaitOne(TimeSpan.FromSeconds(5)), "回贴对照占用跨进程存储锁");
        try
        {
            using var transaction = connection.BeginTransaction(deferred: false);
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "DELETE FROM formats WHERE item_id = $id";
            command.Parameters.AddWithValue("$id", entry);
            command.ExecuteNonQuery();
            var timer = Stopwatch.StartNew();
            serialRead = transfer.ReadFormatsAsync(entry);
            var snapshot = transfer.ReadTransferFormatsAsync(entry, null)
                .WaitAsync(TimeSpan.FromSeconds(3)).GetAwaiter().GetResult();
            Console.WriteLine(FormattableString.Invariant($"single-card transfer under writer lock: {timer.Elapsed.TotalMilliseconds:F2} ms"));
            Check(!serialRead.IsCompleted && snapshot.Count == payloads.Count &&
                payloads.All(pair => snapshot[pair.Key].SequenceEqual(pair.Value)),
                "持锁时回贴读取整套已提交格式，串行读取仍等待");
            var plain = transfer.ReadTransferFormatsAsync(entry, "UnicodeText")
                .WaitAsync(TimeSpan.FromSeconds(3)).GetAwaiter().GetResult();
            Check(plain.Count == 1 && plain["UnicodeText"].SequenceEqual(payloads["UnicodeText"]),
                "持锁时纯文本回贴只读取原始纯文本");
            transaction.Rollback();
        }
        finally { storageLock.ReleaseMutex(); }
        Check((await serialRead).Count == payloads.Count, "解锁后串行读取也取到相同格式");

        // Simulate a blob being reclaimed after the read-only query chose an older version.
        var hash = Convert.ToHexStringLower(SHA256.HashData(payloads["Rtf"]));
        File.Delete(Path.Combine(transferDirectory, "content", hash));
        Task<IReadOnlyDictionary<string, byte[]>> retried;
        Check(storageLock.WaitOne(TimeSpan.FromSeconds(5)), "可控制回收与回贴重读的顺序");
        try
        {
            retried = transfer.ReadTransferFormatsAsync(entry, null);
            Check(!retried.Wait(TimeSpan.FromMilliseconds(180)), "发现已回收文件时等待一致的串行读");
            using var delete = connection.CreateCommand();
            delete.CommandText = "DELETE FROM formats WHERE item_id = $id";
            delete.Parameters.AddWithValue("$id", entry);
            delete.ExecuteNonQuery();
        }
        finally { storageLock.ReleaseMutex(); }
        Check((await retried).Count == 0, "重读已删除条目时不返回半套原格式");
    }

    var pasteDirectory = Path.Combine(directory, "paste-history-order");
    await using (var fixture = new ClipboardRepository(pasteDirectory))
    await using (var app = new ClipboardRepository(pasteDirectory))
    {
        var target = await fixture.SaveAsync(Capture("QA second card"));
        var decoy = await fixture.SaveAsync(Capture("QA first card must not paste"));
        Check((await app.SearchAsync("")).Items.Select(item => item.Id).SequenceEqual([decoy, target]),
            "回贴用例以目标卡片位于第二张开始");

        await app.MoveItemsToHistoryAsync([target]);
        Check((await fixture.SearchAsync("", limit: 2)).Items.Select(item => item.Id).SequenceEqual([target, decoy]),
            "另一连接能读到回贴将已有历史卡片移到首位");
        Check((await app.SearchAsync("")).Items[0].Id == target, "回贴后历史首屏更新顺序");

        await fixture.MoveItemsToHistoryAsync([decoy]);
        Check((await app.SearchAsync("")).Items.Select(item => item.Id).SequenceEqual([decoy, target]),
            "另一连接恢复测试顺序后历史首屏放弃已缓存的旧顺序");
    }

    var shanghai = TimeZoneInfo.CreateCustomTimeZone("Shanghai-Reference", TimeSpan.FromHours(8), "Shanghai", "Shanghai");
    var reference = new DateTimeOffset(2026, 11, 26, 17, 40, 0, TimeSpan.FromHours(8));
    foreach (var (seconds, named, compact) in new (double, string, string)[]
    {
        (0, "现在", "现在"), (0.9, "现在", "现在"), (29, "29秒钟前", "29秒"), (59.9, "59秒钟前", "59秒"),
        (60, "1分钟前", "1分钟"), (3599.8, "59分钟前", "59分钟"), (3600, "1小时前", "1小时"),
        (86400, "昨天", "1天"), (172800, "前天", "2天"), (604800, "上周", "7天"),
        (2592000, "4周前", "30天"), (2678400, "上个月", "1个月"), (31536000, "去年", "1年"),
        (-10, "10秒钟后", "10秒钟后"), (-86400, "明天", "明天")
    })
    {
        var date = reference.AddSeconds(-seconds);
        Check(ClipboardCardTime.Relative(date, reference, compact: false, shanghai) == named &&
            ClipboardCardTime.Relative(date, reference, compact: true, shanghai) == compact,
            $"卡头完整及紧凑时间符合原生参考 {seconds}");
    }
    var januaryEnd = new DateTimeOffset(2026, 1, 31, 5, 2, 0, TimeSpan.FromHours(8));
    var februaryEnd = januaryEnd.AddMonths(1);
    Check(ClipboardCardTime.Relative(januaryEnd, februaryEnd, compact: false, shanghai) == "4周前" &&
        ClipboardCardTime.Relative(januaryEnd, februaryEnd, compact: true, shanghai) == "1个月" &&
        ClipboardCardTime.Absolute(januaryEnd, shanghai) == "2026年1月31日 05:02",
        "月末沿用原生两种相对格式，悬停时间使用本地日期和补零小时");
    var newYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
    var previewViewport = new ImagePreviewViewport();
    previewViewport.Resize(380, 240);
    previewViewport.SetImage(120, 80);
    Check(previewViewport.Frame == new ImagePreviewFrame(130, 80, 120, 80) &&
        !previewViewport.Pan(50, -20), "小图原始大小居中，无空余滚动范围");
    Check(previewViewport.Zoom(30, 190, 120) && previewViewport.Scale == 2 &&
        previewViewport.Frame == new ImagePreviewFrame(70, 40, 240, 160), "小图放大到原图的两倍，在视口内保持居中");
    previewViewport.SetImage(960, 600);
    var initialZoomFrame = previewViewport.Frame;
    Check(initialZoomFrame.Width == 380 && initialZoomFrame.Height == 237.5, "大图打开时完整适应可用范围");
    Check(previewViewport.Zoom(2, 100, 90) && previewViewport.Frame.X == -100 &&
        previewViewport.Frame.Y == -87.5, "缩放后指针下的图片坐标保持一致");
    Check(previewViewport.Pan(-1000, -1000) && previewViewport.Frame.X == -380 && previewViewport.Frame.Y == -235 &&
        !previewViewport.Pan(-1, -1), "平移限制在图片边缘");
    previewViewport.Zoom(0.001, 100, 90);
    previewViewport.Rotate(1);
    Check(previewViewport.Frame.Width == 148.4375 && previewViewport.Frame.Height == 237.5 &&
        !previewViewport.CanPanX && !previewViewport.CanPanY, "回到初始缩放后旋转在原预览高度内适配");
    var imageText = ImageTextLayout.ReadHocr("""
        <!DOCTYPE html SYSTEM "https://example.invalid/hocr">
        <html xmlns="http://www.w3.org/1999/xhtml"><body>
          <span class="ocr_line">
            <span class="ocrx_word" title="bbox 96 48 300 144">
              <span class="ocrx_cinfo" title="x_bboxes 96 48 150 144; x_conf 99">P</span>
              <span class="ocrx_cinfo" title="x_bboxes 138 48 180 144">A</span>
              <span class="ocrx_cinfo" title="x_bboxes 184 48 220 144">S</span>
              <span class="ocrx_cinfo" title="x_bboxes 222 48 260 144">T</span>
              <span class="ocrx_cinfo" title="x_bboxes 262 48 300 144">O</span>
            </span>
            <span class="ocrx_word" title="bbox 480 48 576 144">&amp;</span>
          </span>
          <span class="ocr_line">
            <span class="ocrx_word"><span class="ocrx_cinfo" title="x_bboxes -2 240 96 336">剪</span></span>
            <span class="ocrx_word"><span class="ocrx_cinfo" title="x_bboxes 950 240 960 336">贴</span></span>
            <span class="ocrx_word"><span class="ocrx_cinfo" title="x_bboxes 959 240 1000 336">板</span></span>
            <span class="ocrx_word" title="bbox 1020 240 1100 336">超出</span>
          </span>
          <span class="ocr_line">
            <span class="ocrx_word" title="bbox 96 350 288 450">Å🧪</span>
          </span>
        </body></html>
        """, 960, 480);
    Check(imageText.Glyphs.Count == 11 && imageText.Glyphs[0].Line == imageText.Glyphs[5].Line &&
        imageText.Glyphs[6].Line != imageText.Glyphs[5].Line, "hOCR 解析保留行和字符顺序，忽略超出图像的框");
    var innerWordRange = imageText.WordRange(1, 3);
    Check(innerWordRange == (0, 5) && imageText.WordRange(3, 1) == innerWordRange &&
        imageText.Selection(innerWordRange.Start, innerWordRange.End) == "PASTO",
        "单词内部正向及反向拖选都吸附到同一个整词范围");
    var crossLineRange = imageText.WordRange(4, 8);
    Check(imageText.Selection(crossLineRange.Start, crossLineRange.End) == $"PASTO &{Environment.NewLine}剪贴板" &&
        imageText.Selection(2, 2) == "", "整词和跨行选取保留英文空格和连续中文");
    var characterFrame = imageText.Glyphs[0].InFrame(new ImagePreviewFrame(-80, -20, 960, 480));
    Check(characterFrame.X == 16 && characterFrame.Y == 28 && Math.Abs(characterFrame.Width - 42) < 0.0001 &&
        imageText.Glyphs[8].Bounds.X + imageText.Glyphs[8].Bounds.Width <= 1,
        "字符框随画布移动并限制重叠及超出图像的范围");
    Check(imageText.Selection(9, 10) == "Å" && imageText.Selection(10, 11) == "🧪",
        "回退字符框保持组合字符和 Unicode 补充字符");
    var actionableText = ImageTextLayout.ReadHocr("""
        <html><body>
          <span class="ocr_line"><span class="ocrx_word" title="bbox 40 30 144 64">https://</span>
            <span class="ocrx_word" title="bbox 147 30 365 64">example.com/pasto。</span></span>
          <span class="ocr_line"><span class="ocrx_word" title="bbox 40 80 422 114">(pasto@example.com)</span></span>
          <span class="ocr_line"><span class="ocrx_word" title="bbox 40 130 410 164">www.example.com</span></span>
          <span class="ocr_line"><span class="ocrx_word" title="bbox 40 180 422 214">file:///C:/private.txt</span>
            <span class="ocrx_word" title="bbox 460 180 915 214">https://user:pass@example.com</span></span>
          <span class="ocr_line"><span class="ocrx_word" title="bbox 40 230 610 264">pasto@example.com?body=ignored</span></span>
        </body></html>
        """, 960, 480);
    Check(actionableText.Targets.Select(target => target.Destination.AbsoluteUri).SequenceEqual(new[]
        { "https://example.com/pasto", "mailto:pasto@example.com", "https://www.example.com/" }),
        "识别网页与邮箱，屏蔽本地路径、含凭据网址和额外邮件参数");
    Check(actionableText.Targets[1].IsEmail &&
        actionableText.Selection(actionableText.Targets[1].Start, actionableText.Targets[1].End) == "pasto@example.com" &&
        actionableText.Glyphs[actionableText.Targets[0].End - 1].Text == "o",
        "可操作范围排除外围括号与句末标点");
    var springNoon = new DateTimeOffset(2026, 3, 7, 12, 0, 0, TimeSpan.FromHours(-5));
    var fallNoon = new DateTimeOffset(2026, 10, 31, 12, 0, 0, TimeSpan.FromHours(-4));
    Check(ClipboardCardTime.Relative(springNoon, springNoon.AddHours(23), compact: false, newYork) == "昨天" &&
        ClipboardCardTime.Relative(fallNoon, fallNoon.AddHours(24), compact: false, newYork) == "24小时前",
        "夏令时切换按本地日历周年点选择天或小时");

    await using (var repository = new ClipboardRepository(directory))
    {
        await repository.InitializeAsync();
        var formats = new Dictionary<string, byte[]>
        {
            ["UnicodeText"] = Encoding.UTF8.GetBytes("中文搜索测试 Alpha 100% _ \"引号\""),
            ["HTML Format"] = Encoding.UTF8.GetBytes("<b>中文搜索测试</b>"),
            ["DeviceIndependentBitmap"] = [0, 1, 2, 255]
        };
        var captured = await repository.CaptureAsync(new(ClipboardKind.Text, "中文搜索测试 Alpha 100% _ \"引号\"", "合成应用", formats));
        var id = captured.Id;
        byte[] icon = [1, 2, 3, 4];
        var repeated = await repository.CaptureAsync(new(ClipboardKind.Text, "中文搜索测试 Alpha 100% _ \"引号\"", "第二应用", formats.Reverse().ToDictionary(), SourceIcon: icon));
        Check(captured.IsNew && repeated == (id, false), "新剪贴板记录报告新建，格式顺序变化后仍为已有记录");
        var all = await repository.SearchAsync("");
        Check(all.Items.Count == 1 && all.Items[0].Source == "第二应用", "重复内容更新来源与排序");
        Check(all.Items[0].SourceIconPath is { } sourceIconPath && File.ReadAllBytes(sourceIconPath).SequenceEqual(icon), "保存来源图标且图标不参与剪贴板内容去重");
        await using (var sourceProfile = new ClipboardRepository(Path.Combine(directory, "source-icon-deferred")))
        {
            const string source = "图标延迟应用";
            Check(await sourceProfile.SaveSourceIconAsync(source, icon) == (false, false), "无对应来源卡片时不保存延迟图标");
            var before = await sourceProfile.SaveAsync(Capture("第一条", source));
            var after = await sourceProfile.SaveAsync(Capture("第二条", source));
            var initialCards = (await sourceProfile.SearchAsync("")).Items;
            Check(initialCards.Select(entry => entry.Id).SequenceEqual([after, before]) && initialCards.All(entry => entry.SourceIconPath is null),
                "没有图标时内容仍按实际复制顺序保存");
            Check(await sourceProfile.SaveSourceIconAsync(source, icon) == (true, true) &&
                await sourceProfile.SaveSourceIconAsync(source, icon) == (true, false), "来源图标补齐并去重重复更新");
            var updatedCards = (await sourceProfile.SearchAsync("")).Items;
            Check(updatedCards.Select(entry => (entry.Id, entry.CopiedAt)).SequenceEqual(initialCards.Select(entry => (entry.Id, entry.CopiedAt))) &&
                updatedCards.All(entry => entry.SourceIconPath is { } path && File.ReadAllBytes(path).SequenceEqual(icon)),
                "同一来源的多条卡片补齐图标，不变更记录身份和时间");
        }
        var restored = await repository.ReadFormatsAsync(id);
        Check(formats.All(pair => restored[pair.Key].SequenceEqual(pair.Value)), "文本富文本二进制完整恢复");
        var plainOnly = await repository.ReadFormatsAsync(id, "UnicodeText");
        Check(all.Items[0].HasPlainText && plainOnly.Count == 1 && plainOnly["UnicodeText"].SequenceEqual(formats["UnicodeText"]),
            "记录摘要标识可用纯文本，按格式恢复只返回指定内容");
        Check(all.Items[0].StoredFormats == (ClipboardFormats.UnicodeText | ClipboardFormats.Html),
            "拖放元数据只枚举已保存且可传输的格式");
        var previewPrefix = await repository.ReadPreviewFormatAsync(id, "UnicodeText", 4);
        Check(previewPrefix is { IsComplete: false } prefix && prefix.Bytes.SequenceEqual(formats["UnicodeText"][..4]),
            "预览按指定字节上限读取文本并标记截断");
        var previewBitmap = await repository.ReadPreviewFormatAsync(id, "DeviceIndependentBitmap", 4);
        Check(previewBitmap is { IsComplete: true } complete && complete.Bytes.SequenceEqual(formats["DeviceIndependentBitmap"]) &&
            await repository.ReadPreviewFormatAsync(id, "Rich Text Format", 4) is null,
            "预览区分完整二进制和缺失格式");
        await using (var previewRepository = new ClipboardRepository(Path.Combine(directory, "long-text-preview")))
        {
            var longText = "\uFEFF开始\n" + string.Concat(Enumerable.Repeat("中\r\n英 🧑🏽‍💻\n", 6_000)) + "Pasto 长文本末尾 e\u0301";
            var longTextId = await previewRepository.SaveAsync(Capture(longText));
            var richOnlyId = await previewRepository.SaveAsync(new(ClipboardKind.Text, "RTF", "测试应用",
                new Dictionary<string, byte[]> { ["Rich Text Format"] = Encoding.UTF8.GetBytes(@"{\rtf1 RTF}") }));
            Check(Encoding.UTF8.GetByteCount(longText) > 32_768 && await previewRepository.ReadPlainTextPreviewAsync(longTextId) == longText,
                "完整纯文本预览保留 BOM 字符、换行、组合字符和超过原上限的尾部");
            Check(await previewRepository.ReadPlainTextPreviewAsync(richOnlyId) is null &&
                await previewRepository.ReadPlainTextPreviewAsync(long.MaxValue) is null, "缺少纯文本格式或卡片时使用原回退");
            using var canceled = new CancellationTokenSource();
            canceled.Cancel();
            try
            {
                await previewRepository.ReadPlainTextPreviewAsync(longTextId, canceled.Token);
                throw new InvalidOperationException("已取消的长文本读取不应完成。");
            }
            catch (OperationCanceledException) when (canceled.IsCancellationRequested) { }
            Check(await previewRepository.ReadPlainTextPreviewAsync(longTextId) == longText, "取消读取后仓库允许重新打开相同内容");
        }
        foreach (var query in new[] { "中文", "文搜索", "ALPHA", "%", "_", "\"引号\"", "100%" })
            Check((await repository.SearchAsync(query)).Items.Count == 1, "字面搜索 " + query);
        Check((await repository.SearchAsync("不存在")).Items.Count == 0, "空结果");
        var newer = await repository.SaveAsync(Capture("中间的新内容"));
        await repository.SaveAsync(new(ClipboardKind.Text, "中文搜索测试 Alpha 100% _ \"引号\"", "第二应用", formats));
        Check((await repository.SearchAsync("")).Items[0].Id == id, "同毫秒重复记录提升至最前");
        Check((await repository.SearchAsync("中间")).Items[0].Id == newer, "重复提升保留其他记录");
        var emoji = await repository.SaveAsync(Capture("合成 🌱🌷🍀 搜索"));
        Check((await repository.SearchAsync("🌱🌷🍀")).Items[0].Id == emoji, "Unicode 标量检索");
        var (group, groupSnapshot) = await repository.CreateGroupAndReadGroupsAsync();
        Check(groupSnapshot.Count == 1 && groupSnapshot[0] == group, "创建分组同时读取包含新分组的有序快照");
        var (previewGroup, withPreviewGroup) = await repository.CreateGroupAndReadGroupsAsync(emoji);
        Check(withPreviewGroup.Any(candidate => candidate == previewGroup) &&
            (await repository.ReadEntryAsync(emoji)) is { GroupId: var previewGroupId } && previewGroupId == previewGroup.Id,
            "预览创建分组并在同一事务中归类原卡片");
        try
        {
            await repository.CreateGroupAndReadGroupsAsync(long.MaxValue);
            throw new InvalidOperationException("已删除卡片不应创建分组。");
        }
        catch (Microsoft.Data.Sqlite.SqliteException error) when (error.SqliteErrorCode == 19) { }
        Check((await repository.ReadGroupsAsync()).Count == 2, "卡片不存在时新建分组一并回滚");
        var (batchGroup, withBatchGroup) = await repository.CreateGroupForItemsAndReadGroupsAsync([newer, emoji]);
        Check(withBatchGroup.Contains(batchGroup) && (await repository.ReadEntryAsync(newer))?.GroupId == batchGroup.Id &&
            (await repository.ReadEntryAsync(emoji))?.GroupId == batchGroup.Id, "创建分组同时归类整个选区");
        try
        {
            await repository.CreateGroupForItemsAndReadGroupsAsync([newer, long.MaxValue]);
            throw new InvalidOperationException("失效选区不应提交部分归类。");
        }
        catch (Microsoft.Data.Sqlite.SqliteException error) when (error.SqliteErrorCode == 19) { }
        Check((await repository.ReadGroupsAsync()).Count == 3 && (await repository.ReadEntryAsync(newer))?.GroupId == batchGroup.Id,
            "选区中的卡片失效时回滚整组操作");
        await repository.DeleteGroupAsync(batchGroup.Id);
        await repository.AssignGroupAsync(emoji, null);
        Check((await repository.ReadEntryAsync(emoji)) is { GroupId: null, GroupColorIndex: null },
            "取消固定后历史卡片保留且分组标记清空");
        await repository.DeleteGroupAsync(previewGroup.Id);
        await repository.RenameGroupAsync(group.Id, "测试分组");
        Check(await repository.SetGroupColorAsync(group.Id, 7) == 1 &&
            await repository.SetGroupColorAsync(long.MaxValue, 7) == 0,
            "改色返回实际更新数量，已不存在的分组返回零");
        await repository.AssignGroupAsync(id, group.Id);
        Check((await repository.SearchAsync("Alpha", groupId: group.Id)).Items.Single().Id == id, "分组内搜索");
        Check((await repository.SearchAsync("🌱🌷🍀", groupId: group.Id)).Items.Count == 0, "其他组的内容不进入分组搜索");
        Check((await repository.SearchAsync("Alpha")).Items.Single().Id == id, "分组同时保留剪贴板历史");
        Check(await repository.ReadEntryAsync(id) is { GroupId: var assignedId, GroupColorIndex: 7 } &&
            assignedId == group.Id && (await repository.SearchAsync("Alpha")).Items.Single().GroupId == group.Id,
            "预览和首屏同时取得归属分组的 ID 和颜色");
        Check((await repository.SearchAsync("Alpha", groupId: group.Id, kind: ClipboardKind.Text)).Items.Single().Id == id &&
            (await repository.SearchAsync("Alpha", groupId: group.Id, kind: ClipboardKind.Image)).Items.Count == 0, "分组、关键词和类型筛选同时生效");
        var richOnly = await repository.SaveAsync(new(ClipboardKind.Text, "合成富格式样本", "合成数据",
            new Dictionary<string, byte[]> { ["Rich Text Format"] = Encoding.UTF8.GetBytes(@"{\rtf1 sample}") }));
        Check(!(await repository.SearchAsync("合成富格式样本")).Items.Single().HasPlainText &&
            (await repository.ReadFormatsAsync(richOnly, "UnicodeText")).Count == 0,
            "只有富文本的记录保持普通恢复并禁用纯文本路径");
        foreach (var (value, rgb) in new (string, int?)[]
        {
            ("#00a3fF", 0x00A3FF), ("f8e9ac", 0xF8E9AC), ("#123456", 0x123456), ("#000000", 0),
            ("123456", null), ("#123", null), ("#00A3FF00", null), (" #00a3ff", null),
            ("#00a3ff\n", null), ("ab123\0", null)
        })
            Check(ClipboardEntry.ParseColor(value) == rgb, "六位颜色判定 " + JsonSerializer.Serialize(value));
        var colorId = await repository.SaveAsync(Capture("#00a3fF"));
        await repository.SaveAsync(Capture("f8e9ac"));
        await repository.SaveAsync(Capture("123456"));
        await repository.SaveAsync(Capture("ab123\0"));
        Check((await repository.SearchAsync("", kind: ClipboardKind.Color)).Items.Count == 2 &&
            (await repository.SearchAsync("00a3ff", kind: ClipboardKind.Text)).Items.Count == 0 &&
            (await repository.SearchAsync("00a3ff", kind: ClipboardKind.Color)).Items.Single().ColorRgb == 0x00A3FF,
            "颜色类型和文字查询可叠加，颜色不进入文本筛选");
        var color = (await repository.SearchAsync("00a3ff")).Items.Single();
        Check(color is { HasPlainText: true, Preview: "#00a3fF" } &&
            Encoding.UTF8.GetString((await repository.ReadFormatsAsync(colorId))["UnicodeText"]) == "#00a3fF",
            "颜色回贴保留原始内容和大小写");
        await Task.WhenAll(Enumerable.Range(0, 125).Select(i => repository.SaveAsync(Capture($"分页记录 {i:D4}"))));
        var first = await repository.SearchAsync("分页", limit: 60);
        var second = await repository.SearchAsync("分页", offset: 60, limit: 60);
        var last = await repository.SearchAsync("分页", offset: 120, limit: 60);
        Check(first.HasMore && second.HasMore && !last.HasMore && last.Items.Count == 5, "分页末端与加载标记");
        Check(!first.Items.Select(item => item.Id).Intersect(second.Items.Select(item => item.Id)).Any(), "稳定历史分页无重复");
        var completePage = await repository.ReadCompletePageAsync(new("分页", null, null));
        Check(!completePage.HasMore && completePage.Items.Select(item => item.Id)
            .SequenceEqual(first.Items.Concat(second.Items).Concat(last.Items).Select(item => item.Id)),
            "完整摘要读取与分页排序一致且到达真正的末尾");
        var lastMatch = last.Items[^1];
        var nextPageSelection = await repository.ReadSearchSelectionAsync(new(lastMatch.Preview, null, null),
            new("分页", null, null), [lastMatch.Id], null, [lastMatch.Id]);
        Check(!nextPageSelection.SelectFirst && nextPageSelection.RetainedPositions[lastMatch.Id] == 124,
            "放宽搜索后仍能保留跨页的选中记录");
        var threeHundredMoves = Enumerable.Range(1, 301).Select(value => (long)value).ToArray();
        var threeHundredOneMoves = threeHundredMoves.Append(302L).ToArray();
        Check(!ClipboardSelectionUpdate.Compare(threeHundredMoves, threeHundredMoves.Reverse().ToArray(), [1]).SelectFirst &&
            ClipboardSelectionUpdate.Compare(threeHundredOneMoves, threeHundredOneMoves.Reverse().ToArray(), [1]).SelectFirst,
            "300 次移动保留选区，301 次移动选择首项");
        var longPaths = Enumerable.Range(0, 14).Select(index => $"C:\\fixtures\\{new string('p', 65)}\\file-{index}.txt").ToArray();
        await repository.SaveAsync(new(ClipboardKind.Files, string.Join("\r\n", longPaths), "合成数据",
            new Dictionary<string, byte[]> { ["FileDrop"] = JsonSerializer.SerializeToUtf8Bytes(longPaths) }));
        var fileCard = (await repository.SearchAsync("", kind: ClipboardKind.Files)).Items.Single();
        Check(fileCard.Preview.Length == 600 && fileCard.FileCount == longPaths.Length, "文件计数独立于摘要长度");
        Check(fileCard.StoredFormats == ClipboardFormats.Files, "文件卡片可以发现路径格式而无需读文件正文");
        var singleLongPath = @"C:\fixtures\" + string.Join('\\', Enumerable.Repeat(new string('p', 82), 8)) + @"\归档报告 2026-11.txt";
        var longFileId = await repository.SaveAsync(new(ClipboardKind.Files, singleLongPath, "合成数据",
            new Dictionary<string, byte[]> { ["FileDrop"] = JsonSerializer.SerializeToUtf8Bytes(new[] { singleLongPath }) }));
        Check(singleLongPath.Length > 600 && await repository.ReadEntryAsync(longFileId) is { FileCount: 1 } singleFile &&
            singleFile.FilePath == singleLongPath && singleFile.Preview.Length == 600 &&
            (await repository.SearchAsync("", kind: ClipboardKind.Files)).Items
                .Any(entry => entry.Id == longFileId && entry.FilePath == singleLongPath && entry.Preview.Length == 600),
            "文件卡分页和单条读取均保留超过 600 字符的单文件路径及原有摘要上限");
        var stackSingle = await repository.CaptureForDesktopAsync(new(ClipboardKind.Files, singleLongPath, "Stack 测试",
            new Dictionary<string, byte[]> { ["FileDrop"] = JsonSerializer.SerializeToUtf8Bytes(new[] { singleLongPath }) }),
            expireBefore: null, includeEntry: true);
        Check(stackSingle.Id == longFileId && stackSingle.Entry is { FileCount: 1, Source: "Stack 测试" } stackFile &&
            stackFile.FilePath == singleLongPath && stackFile.CopiedAt == stackSingle.CopiedAt,
            "自动入栈用已保存摘要，保留长路径与复制时间");
        var stackMultiple = new ClipboardCapture(ClipboardKind.Files, string.Join("\r\n", longPaths), "Stack 测试",
            new Dictionary<string, byte[]> { ["FileDrop"] = JsonSerializer.SerializeToUtf8Bytes(longPaths) });
        Check(await repository.RenameCardAsync(fileCard.Id, null, "归档资料") &&
            (await repository.CaptureForDesktopAsync(stackMultiple, expireBefore: null, includeEntry: true))
                is { IsNew: false, Entry: { DisplayTitle: "归档资料", StoredFormats: ClipboardFormats.Files } entry } &&
            entry.FileCount == longPaths.Length, "重复复制多文件时自动入栈保留文件数、格式和原有标题");
        Check((await repository.CaptureForDesktopAsync(Capture("Stack 未打开时的采集"), expireBefore: null, includeEntry: false))
            is { IsNew: true, Entry: null }, "Stack 未打开时无需读取卡片摘要");
        var snapshotDirectory = Path.Combine(directory, "file-card-snapshot");
        const string snapshotSource = @"C:\fixtures\persistent.pdf";
        var fileCapture = new ClipboardCapture(ClipboardKind.Files, snapshotSource, "合成数据",
            new Dictionary<string, byte[]> { ["FileDrop"] = JsonSerializer.SerializeToUtf8Bytes(new[] { snapshotSource }) });
        var firstSnapshot = "snapshot of the first capture"u8.ToArray();
        var secondSnapshot = "snapshot of the second capture"u8.ToArray();
        long snapshotId;
        string snapshotFile;
        await using (var fileStore = new ClipboardRepository(snapshotDirectory))
        {
            var initialSnapshot = await fileStore.CaptureWithTimestampAsync(fileCapture);
            snapshotId = initialSnapshot.Id;
            await fileStore.MoveItemToHistoryAsync(snapshotId);
            Check((await fileStore.ReadEntryAsync(snapshotId))?.CopiedAt > initialSnapshot.CopiedAt,
                "写回使原文件卡片置顶，历史时间与采集时间分开");
            Check((await fileStore.ReadEntryAsync(snapshotId))?.FirstFileSize is null &&
                await fileStore.SaveFilePreviewSizeAsync(snapshotId, initialSnapshot.CopiedAt, snapshotSource, 34) &&
                (await fileStore.ReadFilePreviewAsync(snapshotId, 1)) is { FirstFileSize: 34, IsComplete: false, Bytes.Length: 1 },
                "旧摘要可通过同一次文件预览读取取得新大小并保留字节上限");
            var duplicateId = await fileStore.DuplicateCardAsync(snapshotId);
            Check(duplicateId is long copy && (await fileStore.ReadEntryAsync(copy))?.FirstFileSize == 34,
                "创建副本保留已捕获的文件大小");
            await fileStore.MoveItemToHistoryAsync(snapshotId);
            Check(initialSnapshot.IsNew && await fileStore.SaveFileCardSnapshotAsync(
                    initialSnapshot.Id, initialSnapshot.CopiedAt, snapshotSource, firstSnapshot) &&
                (await fileStore.ReadEntryAsync(snapshotId)) is { FirstFileSize: 34, ThumbnailPath: not null },
                "两次置顶之间保存的大小与置顶后完成的缩略图均可读取");
            var recaptured = await fileStore.CaptureWithTimestampAsync(fileCapture);
            Check((await fileStore.ReadEntryAsync(snapshotId))?.FirstFileSize is null &&
                !await fileStore.SaveFilePreviewSizeAsync(snapshotId, initialSnapshot.CopiedAt, snapshotSource, 34) &&
                await fileStore.SaveFilePreviewSizeAsync(snapshotId, recaptured.CopiedAt, snapshotSource, 2048),
                "重新复制时前一次的大小失效，旧任务无法覆盖新的文件大小");
            Check(recaptured.Id == initialSnapshot.Id && !recaptured.IsNew && recaptured.CopiedAt > initialSnapshot.CopiedAt &&
                (await fileStore.ReadEntryAsync(recaptured.Id))?.ThumbnailPath is null &&
                !await fileStore.SaveFileCardSnapshotAsync(initialSnapshot.Id, initialSnapshot.CopiedAt, snapshotSource, firstSnapshot) &&
                !await fileStore.SaveFileCardSnapshotAsync(recaptured.Id, recaptured.CopiedAt, "different", secondSnapshot) &&
                !Directory.EnumerateFiles(Path.Combine(snapshotDirectory, "content"), "*.tmp").Any(),
                "重新复制清除旧缩略图，延迟到达或来源路径不符的请求无法更新");
            Check(await fileStore.SaveFileCardSnapshotAsync(recaptured.Id, recaptured.CopiedAt, snapshotSource, secondSnapshot),
                "当前复制可写入新的文件缩略图");
            snapshotFile = (await fileStore.ReadEntryAsync(recaptured.Id))!.ThumbnailPath!;
        }
        await using (var reopenedFileStore = new ClipboardRepository(snapshotDirectory))
        {
            var reopenedEntry = (await reopenedFileStore.SearchAsync("")).Items.Single(entry => entry.Id == snapshotId);
            var reopenedFormats = await reopenedFileStore.ReadFormatsAsync(snapshotId);
            Check(reopenedEntry.FirstFileSize == 2048 && reopenedEntry.ThumbnailPath == snapshotFile &&
                (await File.ReadAllBytesAsync(snapshotFile)).SequenceEqual(secondSnapshot) &&
                reopenedFormats["FileDrop"].SequenceEqual(fileCapture.Formats["FileDrop"]),
                "冷开持久库读取新缩略图并保持原回贴格式");
            Check(await reopenedFileStore.ClearHistoryAsync() == 2 && !File.Exists(snapshotFile) &&
                !await reopenedFileStore.SaveFileCardSnapshotAsync(snapshotId, reopenedEntry.CopiedAt, snapshotSource, secondSnapshot) &&
                !await reopenedFileStore.SaveFilePreviewSizeAsync(snapshotId, reopenedEntry.CopiedAt, snapshotSource, 34),
                "清空历史移除缩略图，后台写入无法恢复已删内容");
        }
        await using (var rich = new ClipboardRepository(Path.Combine(directory, "rtf-projection")))
        {
            const string rtfFormat = "Rich Text Format";
            const string derived = "仅富文本的完整正文";
            var bytes = @"{\rtf1\ansi\b distinct legacy body}"u8.ToArray();
            var original = new ClipboardCapture(ClipboardKind.Text, ClipboardRepository.UnprojectedRichText, "测试",
                new Dictionary<string, byte[]> { [rtfFormat] = bytes });
            var legacyId = await rich.SaveAsync(original);
            var stored = (await rich.ReadEntryAsync(legacyId))!;
            Check(!stored.HasPlainText && (await rich.SearchAsync(derived)).Items.Count == 0,
                "旧版 RTF 记录开始时仅有原始富文本表示");
            Check(await rich.EnrichLegacyRichTextAsync(raw => raw.SequenceEqual(bytes) ? derived : null, CancellationToken.None) == 1 &&
                await rich.EnrichLegacyRichTextAsync(_ => throw new InvalidOperationException(), CancellationToken.None) == 0,
                "后台补全旧记录，已有正文后不会再次读取");
            var legacyFormats = await rich.ReadFormatsAsync(legacyId);
            Check(legacyFormats[rtfFormat].SequenceEqual(bytes) && Encoding.UTF8.GetString(legacyFormats["UnicodeText"]) == derived &&
                (await rich.SearchAsync(derived)).Items.Single() is { HasPlainText: true, RichTextPath: string rtfPath } indexedRtf &&
                (await File.ReadAllBytesAsync(rtfPath)).SequenceEqual(bytes) &&
                indexedRtf.Id == legacyId && indexedRtf.CopiedAt == stored.CopiedAt && indexedRtf.Preview == derived,
                "旧记录保持标识和时间，正文可搜索并保留原始格式");
            var projected = original with { Text = derived, HasDerivedPlainText = true };
            Check(await rich.SaveAsync(projected) == legacyId && (await rich.SearchAsync("")).Items.Count == 1,
                "新采集按原始格式去重，不因生成纯文本创建副本");
            const string newBody = "新记录的另一段正文";
            var newRtf = @"{\rtf1\ansi\b distinct new body}"u8.ToArray();
            var newId = await rich.SaveAsync(projected with { Text = newBody,
                Formats = new Dictionary<string, byte[]> { [rtfFormat] = newRtf, ["UnicodeText"] = [] } });
            var newFormats = await rich.ReadFormatsAsync(newId);
            Check((await rich.SearchAsync(newBody)).Items.Single().Id == newId &&
                Encoding.UTF8.GetString(newFormats["UnicodeText"]) == newBody && newFormats[rtfFormat].SequenceEqual(newRtf),
                "新记录将空纯文本补全并保留原始 RTF");
        }
        var lengthProfile = Path.Combine(directory, "text-card-length");
        var longFooterText = string.Concat(Enumerable.Repeat("Pasto 😀 e\u0301\r\n", 120));
        long footerId;
        await using (var footerStore = new ClipboardRepository(lengthProfile))
        {
            footerId = await footerStore.SaveAsync(Capture(longFooterText));
            var full = (await footerStore.ReadEntryAsync(footerId))!;
            Check(longFooterText.Length == 1560 && full.TextLength == 1560 && full.Preview.Length < full.TextLength,
                "卡片摘要保留独立的全文 UTF-16 长度，包括代理对、组合字符和原换行");
            var footerCopy = (await footerStore.DuplicateCardAsync(footerId))!.Value;
            Check((await footerStore.ReadEntryAsync(footerCopy))?.TextLength == 1560, "副本保留全文长度");
            var footerDraft = (await footerStore.ReadTextEditAsync(footerCopy))!;
            Check(await footerStore.UpdateTextEditAsync(footerDraft, "新的短文本", null) &&
                (await footerStore.ReadEntryAsync(footerCopy)) is { TextLength: null, Preview: "新的短文本" },
                "改为短文本时清除既有全文长度");
        }
        using (var legacyLength = new SqliteConnection($"Data Source={Path.Combine(lengthProfile, "history.db")}"))
        {
            legacyLength.Open();
            using var erase = legacyLength.CreateCommand();
            erase.CommandText = "DELETE FROM item_text_lengths";
            erase.ExecuteNonQuery();
        }
        await using (var migratedFooters = new ClipboardRepository(lengthProfile))
        {
            var oldFooter = (await migratedFooters.ReadEntryAsync(footerId))!;
            Check(oldFooter.TextLength is null &&
                await migratedFooters.BackfillTextLengthsAsync(CancellationToken.None) == 1 &&
                await migratedFooters.BackfillTextLengthsAsync(CancellationToken.None) == 0 &&
                (await migratedFooters.ReadEntryAsync(footerId)) is { TextLength: 1560 } migrated &&
                migrated.CopiedAt == oldFooter.CopiedAt && migrated.Preview == oldFooter.Preview,
                "旧版后台补全可重入并保持原历史时间及摘要");
        }
        var historyPage = await repository.SearchAsync("");
        var groupPage = await repository.SearchAsync("", groupId: group.Id);
        Check(ReferenceEquals(historyPage, await repository.SearchAsync("")) &&
            ReferenceEquals(groupPage, await repository.SearchAsync("", groupId: group.Id)),
            "历史与分组首屏在数据未变时各自复用");
        await using (var writer = new ClipboardRepository(directory))
        {
            var sharedId = await writer.SaveAsync(Capture("独立连接新增卡片"));
            await writer.AssignGroupAsync(sharedId, group.Id);
            var refreshed = await repository.SearchAsync("", groupId: group.Id);
            Check(!ReferenceEquals(groupPage, refreshed) && refreshed.Items[0].Id == sharedId &&
                (await repository.SearchAsync("")).Items[0].Id == sharedId,
                "第二个仓库写入后首屏同步刷新");
            await writer.AssignGroupAsync(sharedId, null);
            Check((await repository.SearchAsync("", groupId: group.Id)).Items.All(item => item.Id != sharedId),
                "分组移出使缓存立即失效");
        }
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        try { await repository.SearchAsync("", cancellationToken: cancelled.Token); throw new Exception("取消未生效"); }
        catch (OperationCanceledException) { checks.Add("查询取消"); }
        try { await repository.SaveAsync(new(ClipboardKind.Text, "空", "测试", new Dictionary<string, byte[]>())); throw new Exception("空格式被接受"); }
        catch (ArgumentException) { checks.Add("拒绝空格式且既有记录保留"); }
    }

    var panelDirectory = Path.Combine(directory, "warm-panel");
    await using (var panelReader = new ClipboardRepository(panelDirectory))
    await using (var panelWriter = new ClipboardRepository(panelDirectory))
    {
        var group = await panelWriter.CreateGroupAsync("重新打开前的分组");
        var privateItem = await panelWriter.SaveAsync(Capture("重新打开检索对照"), group.Id);
        var scope = new ClipboardSearchScope("重新打开检索", null, null);
        var tabs = await panelReader.ReadTabsAsync();
        var page = await panelReader.SearchAsync(scope);
        Check(ReferenceEquals(tabs, await panelReader.ReadTabsAsync()) && tabs.Groups.Single() == group,
            "常驻重开复用同一版标签快照");
        Check(ReferenceEquals(page, await panelReader.SearchAsync(scope with { })) && page.Items.Single().Id == privateItem,
            "相同桌面搜索复用首屏并保留仅分组记录");
        Check((await panelReader.SearchAsync(scope.Query)).Items.Count == 0 &&
            (await panelReader.SearchAsync(scope with { Filters = new ClipboardSearchFilters { Apps = ["其他应用"] } })).Items.Count == 0 &&
            (await panelReader.SearchAsync(scope, offset: 1)).Items.Count == 0,
            "字符串搜索、过滤和后续分页保留各自的结果");
        _ = await panelReader.SearchAsync(scope with { Query = "另一次检索" });
        Check(!ReferenceEquals(page, await panelReader.SearchAsync(scope)), "只保留最近一次桌面文本搜索");
        page = await panelReader.SearchAsync(scope);
        await panelWriter.RenameGroupAsync(group.Id, "其他连接改名后");
        var incoming = await panelWriter.SaveAsync(Capture("重新打开检索新记录"));
        var changedTabs = await panelReader.ReadTabsAsync();
        var changedPage = await panelReader.SearchAsync(scope);
        Check(!ReferenceEquals(tabs, changedTabs) && changedTabs.Groups.Single().Name == "其他连接改名后" &&
            !ReferenceEquals(page, changedPage) && changedPage.Items.Any(item => item.Id == incoming) &&
            changedPage.Items.Any(item => item.Id == privateItem),
            "另一仓库提交后同时更新标签与搜索首屏");
        await panelReader.DeleteGroupAsync(group.Id);
        Check((await panelReader.ReadTabsAsync()).Groups.Count == 0 &&
            (await panelReader.SearchAsync(scope)).Items.Single().Id == incoming,
            "同一仓库的写入也使标签与搜索快照失效");
    }

    var closedCaptureDirectory = Path.Combine(directory, "closed-capture");
    await using (var other = new ClipboardRepository(closedCaptureDirectory))
    await using (var monitor = new ClipboardRepository(closedCaptureDirectory))
    {
        var group = await other.CreateGroupAsync("关闭复制对照");
        var knownContent = Capture("先保存在其他进程的分组");
        var knownId = await other.SaveAsync(knownContent, group.Id);
        var captured = await monitor.CaptureAsync(knownContent);
        Check(captured == (knownId, false) &&
            (await monitor.SearchAsync("")).Items.Single() is { GroupId: var groupId } && groupId == group.Id,
            "另一进程保存的仅分组记录重新复制时回到历史并报告已有");
        var capture = Capture("同一内容并发采集");
        var captures = await Task.WhenAll(other.CaptureAsync(capture), monitor.CaptureAsync(capture));
        Check(captures[0].Id == captures[1].Id && captures.Count(result => result.IsNew) == 1,
            "同一内容并发采集只报告一次新建");
    }

    // The first Windows build stored every item in history without a visibility column.
    using (var legacy = new SqliteConnection(new SqliteConnectionStringBuilder
    {
        DataSource = Path.Combine(directory, "history.db")
    }.ToString()))
    {
        legacy.Open();
        using var command = legacy.CreateCommand();
        command.CommandText = $"DROP TRIGGER items_delete; ALTER TABLE items DROP COLUMN in_history; " +
            $"UPDATE items SET kind = {(int)ClipboardKind.Text} WHERE kind = {(int)ClipboardKind.Color}; PRAGMA user_version = 1;";
        command.ExecuteNonQuery();
    }

    await using (var reopened = new ClipboardRepository(directory))
    {
        Check((await reopened.SearchAsync("中文")).Items.Count == 1, "旧版数据库升级后保留可检索的历史");
        var colors = (await reopened.SearchAsync("", kind: ClipboardKind.Color)).Items;
        Check(colors.Select(entry => entry.Preview).SequenceEqual(["f8e9ac", "#00a3fF"]) &&
            (await reopened.SearchAsync("123456", kind: ClipboardKind.Text)).Items.Count == 1,
            "旧历史的六位颜色可直接筛选，数字文本和嵌入空字符的样本不误判");
        var group = (await reopened.ReadGroupsAsync()).Single();
        Check(group.Name == "测试分组" && (await reopened.SearchAsync("", groupId: group.Id)).Items.Count == 1,
            "分组名称和项目归属重启后保留");
        var groupedEntry = (await reopened.SearchAsync("", groupId: group.Id)).Items.Single();
        Check(group.ColorIndex == 7 && groupedEntry.GroupColorIndex == 7, "重启后标签和卡头使用新分组色");
        Check(groupedEntry.SourceIconPath is { } iconPath && File.Exists(iconPath) &&
            (await reopened.ReadFormatsAsync(groupedEntry.Id)).Count == 3, "重启后来源图标可用，与剪贴板恢复格式隔离");
        await reopened.DeleteGroupAsync(group.Id);
        Check((await reopened.ReadGroupsAsync()).Count == 0 && (await reopened.SearchAsync("Alpha")).Items.Count == 1,
            "删除分组保留历史及原始内容");
        var orphan = Path.Combine(directory, "content", new string('a', 64));
        await File.WriteAllTextAsync(orphan, "崩溃遗留合成文件");
        File.SetLastWriteTimeUtc(orphan, DateTime.UtcNow.AddDays(-2));
        Check(await reopened.CleanupOrphansAsync() == 1, "仅清理过期孤立内容");
        Check((await reopened.ReadFormatsAsync((await reopened.SearchAsync("中文")).Items[0].Id)).Count == 3, "清理保留被引用内容");
        var contentDirectory = Path.Combine(directory, "content");
        var recentOrphan = Path.Combine(contentDirectory, new string('b', 64));
        await File.WriteAllTextAsync(recentOrphan, "近期写入");
        for (var index = 0; index < 70; index++)
        {
            var aged = Path.Combine(contentDirectory, $"{index + 10_000:X64}".ToLowerInvariant());
            await File.WriteAllTextAsync(aged, "批次清理");
            File.SetLastWriteTimeUtc(aged, DateTime.UtcNow.AddDays(-3));
        }
        using (var cancellation = new CancellationTokenSource())
        {
            cancellation.Cancel();
            var canceled = false;
            try { await reopened.CleanupOrphansAsync(cancellation.Token); }
            catch (OperationCanceledException) { canceled = true; }
            Check(canceled && File.Exists(Path.Combine(contentDirectory, $"{10_000:X64}".ToLowerInvariant())),
                "退出取消维护时保留候选文件");
        }
        var capture = Capture("维护期间由另一连接复制");
        var savedBytes = capture.Formats["UnicodeText"];
        var previousHash = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(savedBytes));
        var previousFile = Path.Combine(contentDirectory, previousHash);
        await File.WriteAllBytesAsync(previousFile, savedBytes);
        File.SetLastWriteTimeUtc(previousFile, DateTime.UtcNow.AddDays(-3));
        await using (var parallel = new ClipboardRepository(directory))
        {
            var maintenance = reopened.CleanupOrphansAsync();
            var saved = await parallel.SaveAsync(capture);
            var removed = await maintenance;
            Check(removed is 70 or 71 && File.Exists(recentOrphan) && File.Exists(previousFile) &&
                (await reopened.ReadFormatsAsync(saved))["UnicodeText"].SequenceEqual(savedBytes),
                "多批次清理保留近期孤立文件和其他连接并发保存的内容");
        }

        var tabDirectory = Path.Combine(directory, "tab-layout");
        Directory.CreateDirectory(tabDirectory);
        using (var previousVersion = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(tabDirectory, "history.db")
        }.ToString()))
        {
            previousVersion.Open();
            using var command = previousVersion.CreateCommand();
            command.CommandText = """
                CREATE TABLE clipboard_groups(id INTEGER PRIMARY KEY AUTOINCREMENT, name TEXT NOT NULL, color_index INTEGER NOT NULL);
                INSERT INTO clipboard_groups(name, color_index) VALUES('A', 0), ('B', 1), ('C', 2);
                PRAGMA user_version = 2;
                """;
            command.ExecuteNonQuery();
        }
        await using (var tabs = new ClipboardRepository(tabDirectory))
        {
            var original = await tabs.ReadTabsAsync();
            var a = original.Groups[0].Id;
            var b = original.Groups[1].Id;
            var c = original.Groups[2].Id;
            Check(original.HistoryName == ClipboardTabLayout.DefaultHistoryName && original.HistoryIndex == 0 &&
                original.Groups.Select(group => group.Name).SequenceEqual(new[] { "A", "B", "C" }),
                "无排序表的 Windows 历史保留默认标签顺序");
            var backwards = await tabs.MoveTabAsync(b, a);
            Check(backwards.HistoryIndex == 0 && backwards.Groups.Select(group => group.Id).SequenceEqual(new[] { b, a, c }),
                "向左拖放后源标签占据目标原位置");
            var forwards = await tabs.MoveTabAsync(0, a);
            Check(forwards.HistoryIndex == 2 && forwards.Groups.Select(group => group.Id).SequenceEqual(new[] { b, a, c }),
                "剪贴板标签向右移动，与分组共用顺序");
            await using (var other = new ClipboardRepository(tabDirectory))
            {
                await other.RenameHistoryTabAsync("");
                var untitled = await tabs.ReadTabsAsync();
                Check(untitled.HistoryName == "未命名" && untitled.HistoryIndex == forwards.HistoryIndex &&
                    untitled.Groups.SequenceEqual(forwards.Groups), "剪贴板空名称回退为未命名并保留标签顺序");
                await other.RenameHistoryTabAsync("  工作历史  ");
                var renamed = await tabs.MoveTabAsync(0, 0);
                Check(renamed.HistoryName == "  工作历史  " && renamed.Groups.SequenceEqual(untitled.Groups),
                    "历史名称按原字符保存并随标签布局读回");
                var d = await other.CreateGroupAsync("D");
                var appended = await tabs.ReadTabsAsync();
                Check(appended.HistoryIndex == 2 && appended.Groups[^1] == d, "第二连接新建分组后追加到当前顺序末尾");
                var ontoHistory = await other.MoveTabAsync(c, 0);
                Check(ontoHistory.HistoryIndex == 3 && ontoHistory.Groups.Select(group => group.Id).SequenceEqual(new[] { b, a, c, d.Id }),
                    "第二连接可拖到剪贴板原位置");
                await other.DeleteGroupAsync(a);
                var afterDelete = await tabs.MoveTabAsync(a, b);
                Check(afterDelete.HistoryIndex == 2 && afterDelete.Groups.Select(group => group.Id).SequenceEqual(new[] { b, c, d.Id }),
                    "删除后剪贴板位置自然更新，失效拖放保留当前顺序");
                var grouped = await tabs.SaveAsync(Capture("拖回历史的本地项目"), d.Id);
                await other.SaveAsync(Capture("原剪贴板最新项目"));
                Check((await tabs.SearchAsync("拖回历史")).Items.Count == 0, "仅分组内容起初不出现在剪贴板");
                await other.MoveItemToHistoryAsync(grouped);
                Check((await tabs.SearchAsync("")).Items[0].Id == grouped &&
                    (await tabs.SearchAsync("", groupId: d.Id)).Items.Single().Id == grouped &&
                    (await tabs.ReadFormatsAsync(grouped)).Count > 0,
                    "拖到剪贴板恢复到历史顶部并保留分组和数据");

                var older = await tabs.SaveAsync(Capture("批量操作第一项"));
                var newer = await tabs.SaveAsync(Capture("批量操作第二项"));
                await tabs.AssignGroupsAsync([older, newer], d.Id);
                var assigned = (await other.SearchAsync("批量操作", groupId: d.Id)).Items;
                Check(assigned.Select(item => item.Id).ToHashSet().SetEquals(new[] { older, newer }),
                    "批量归类写入全部所选项目");
                await other.MoveItemsToHistoryAsync([older, newer]);
                Check((await tabs.SearchAsync("")).Items.Take(2).Select(item => item.Id).SequenceEqual(new[] { older, newer }) &&
                    (await tabs.SearchAsync("批量操作", groupId: d.Id)).Items.Count == 2,
                    "批量拖回剪贴板按选择顺序排列并保留分组");
                var formats = new HashSet<string>(StringComparer.Ordinal) { "UnicodeText" };
                var selected = await other.ReadSelectionFormatsAsync([newer, older], formats, 1024);
                Check(selected.Select(row => Encoding.UTF8.GetString(row.Single().Value))
                        .SequenceEqual(new[] { "批量操作第二项", "批量操作第一项" }), "按选择顺序读取指定格式");
                var sizeRejected = false;
                try { await other.ReadSelectionFormatsAsync([older, newer], formats, 1); }
                catch (InvalidDataException) { sizeRejected = true; }
                Check(sizeRejected, "超出合并读取容量时终止操作");

                var beforeReorder = (await tabs.SearchAsync("", groupId: d.Id)).Items;
                var order = await other.ReorderGroupItemsAsync(d.Id, [grouped, newer], older, after: false);
                Check(order is not null && order.SequenceEqual(new[] { newer, grouped, older }),
                    "分组内拖动多项时保留它们在分组内的相对顺序");
                var afterReorder = (await tabs.SearchAsync("", groupId: d.Id)).Items;
                Check(afterReorder.Select(item => item.Id).SequenceEqual(order!) &&
                    afterReorder.All(item => beforeReorder.Single(before => before.Id == item.Id).CopiedAt == item.CopiedAt) &&
                    (await tabs.SearchAsync("")).Items.Take(2).Select(item => item.Id).SequenceEqual(new[] { older, newer }),
                    "另一连接读取到调整后的分组首屏，历史时间和顺序保持原样");
                var lastPage = await tabs.SearchAsync("", offset: 1, limit: 2, groupId: d.Id);
                Check(lastPage.Items.Select(item => item.Id).SequenceEqual(new[] { grouped, older }) &&
                    await other.ReorderGroupItemsAsync(d.Id, [older], -1, after: true) is null,
                    "分组分页沿手动顺序，失效的落点不写入");
                var adjacent = await other.ReorderGroupItemsAsync(d.Id, [older], grouped, after: false);
                Check(adjacent?.SequenceEqual([newer, older, grouped]) == true &&
                    (await tabs.SearchAsync("", groupId: d.Id)).Items.Select(item => item.Id).SequenceEqual(adjacent),
                    "已有全量排序位置时，仅调换相邻项仍可从另一连接读取正确顺序");
                await other.ReorderGroupItemsAsync(d.Id, [older], grouped, after: true);
                using (var orderWriter = new SqliteConnection(new SqliteConnectionStringBuilder
                    { DataSource = Path.Combine(tabDirectory, "history.db") }.ToString()))
                {
                    orderWriter.Open();
                    using var trigger = orderWriter.CreateCommand();
                    trigger.CommandText = """
                        CREATE TRIGGER qa_reject_second_order BEFORE UPDATE ON group_item_order
                        WHEN NEW.ordinal = 2 BEGIN SELECT RAISE(ABORT, 'Synthetic reorder failure'); END
                        """;
                    trigger.ExecuteNonQuery();
                    var rejected = false;
                    try { await other.ReorderGroupItemsAsync(d.Id, [older], grouped, after: false); }
                    catch (SqliteException error) when (error.SqliteErrorCode == 19) { rejected = true; }
                    finally
                    {
                        trigger.CommandText = "DROP TRIGGER qa_reject_second_order";
                        trigger.ExecuteNonQuery();
                    }
                    Check(rejected && (await tabs.SearchAsync("", groupId: d.Id)).Items
                        .Select(item => item.Id).SequenceEqual([newer, grouped, older]),
                        "第二项写入失败后整次分组重排回滚");
                }
                var added = await tabs.SaveAsync(Capture("排序分组新增项"), d.Id);
                await other.AssignGroupAsync(older, d.Id);
                Check((await tabs.SearchAsync("", groupId: d.Id)).Items.Select(item => item.Id)
                    .SequenceEqual(new[] { added, newer, grouped, older }), "新卡放到分组开头，重复归类保留原位置");
                await other.AssignGroupAsync(newer, b);
                await other.AssignGroupAsync(newer, d.Id);
                Check((await tabs.SearchAsync("", groupId: d.Id)).Items[0].Id == newer,
                    "移出再归入时不复用旧的手动位置");
            }
        }
        await using (var tabsReloaded = new ClipboardRepository(tabDirectory))
        {
            var persisted = await tabsReloaded.ReadTabsAsync();
            Check(persisted.HistoryName == "  工作历史  " && persisted.HistoryIndex == 2 &&
                persisted.Groups.Select(group => group.Name).SequenceEqual(new[] { "B", "C", "D" }),
                "重启后保留剪贴板和分组的具体顺序");
            var reordered = await tabsReloaded.SearchAsync("", groupId: persisted.Groups[^1].Id);
            Check(reordered.Items.Select(item => item.Preview).SequenceEqual(new[]
            {
                "批量操作第二项", "排序分组新增项", "拖回历史的本地项目", "批量操作第一项"
            }), "分组内排序在重启后保持");
        }

        await using (var drops = new ClipboardRepository(Path.Combine(directory, "group-drops")))
        {
            var source = await drops.CreateGroupAsync("拖动来源");
            var target = await drops.CreateGroupAsync("拖入分组");
            var first = await drops.SaveAsync(Capture("拖入对照 A"));
            await drops.AssignGroupAsync(first, source.Id);
            var second = await drops.SaveAsync(Capture("拖入对照 B"));
            var original = await drops.SaveAsync(Capture("分组原有卡片"), target.Id);
            var existing = await drops.SearchAsync("");
            await drops.SetGroupColorAsync(target.Id, 3);
            var move = await drops.MoveItemsToGroupFrontAsync([second, original, first, -1], target.Id);
            Check(move is { ColorIndex: 3 } && move.MovedIds.SetEquals([second, first]),
                "事务返回最新分组颜色和实际移动的卡片，跳过已归类和失效项");
            var order = (await drops.SearchAsync("", groupId: target.Id)).Items.Select(item => item.Id);
            Check(order.SequenceEqual(new[] { first, second, original }),
                "无手动排序的分组按拖入顺序逐张置顶，原有卡片留在后面");
            Check((await drops.SearchAsync("", groupId: source.Id)).Items.Count == 0 &&
                (await drops.SearchAsync("")).Items.Select(item => (item.Id, item.CopiedAt))
                    .SequenceEqual(existing.Items.Select(item => (item.Id, item.CopiedAt))),
                "移动分组不改变历史归属、顺序或复制时间");
            Check(await drops.MoveItemsToGroupFrontAsync([original, second], target.Id) is null,
                "原组重复拖入不重新排列");
            var newest = await drops.SaveAsync(Capture("再次拖入"));
            await drops.MoveItemsToGroupFrontAsync([newest], target.Id);
            await using var reader = new ClipboardRepository(Path.Combine(directory, "group-drops"));
            Check((await reader.SearchAsync("", groupId: target.Id)).Items.Select(item => item.Id)
                .SequenceEqual(new[] { newest, first, second, original }), "新连接读到已有排序前的新落点");
        }

        var historyDropDirectory = Path.Combine(directory, "history-drop");
        long firstInGroup, secondInGroup, fileInGroup, priorHistory, sourceGroup;
        await using (var setup = new ClipboardRepository(historyDropDirectory))
        {
            sourceGroup = (await setup.CreateGroupAsync("拖回对照组")).Id;
            const string filePath = "C:\\pasto-test\\drop.txt";
            fileInGroup = await setup.SaveAsync(new(ClipboardKind.Files, filePath, "测试应用",
                new Dictionary<string, byte[]> { ["FileDrop"] = Encoding.UTF8.GetBytes(filePath) }), sourceGroup);
            var file = (await setup.ReadEntryAsync(fileInGroup))!;
            Check(await setup.SaveFilePreviewSizeAsync(file.Id, file.CopiedAt, filePath, 2048),
                "写入拖回前的文件大小快照");
            secondInGroup = await setup.SaveAsync(Capture("分组卡片 B"), sourceGroup);
            firstInGroup = await setup.SaveAsync(Capture("分组卡片 A"), sourceGroup);
            priorHistory = await setup.SaveAsync(Capture("原剪贴板卡片"));
        }
        using (var legacy = new SqliteConnection($"Data Source={Path.Combine(historyDropDirectory, "history.db")}"))
        {
            legacy.Open();
            using var schema = legacy.CreateCommand();
            schema.CommandText = "DROP TRIGGER clear_time_after_group_change; DROP TABLE group_item_times;";
            schema.ExecuteNonQuery();
        }
        await using (var promoted = new ClipboardRepository(historyDropDirectory))
        {
            long[] groupOrder = [firstInGroup, secondInGroup, fileInGroup];
            var groupScope = new ClipboardSearchScope("", sourceGroup, null);
            Check((await promoted.SearchAsync(groupScope)).Items.Select(entry => entry.Id).SequenceEqual(groupOrder),
                "旧库引入分组时间后维持原有排序");
            var (updates, expired) = await promoted.MoveItemsToHistoryAsync([fileInGroup, -1, secondInGroup]);
            Check(updates.Count == 2 && updates[fileInGroup] > updates[secondInGroup] &&
                expired.Count == 0 && (await promoted.SearchAsync("")).Items.Select(entry => entry.Id)
                    .SequenceEqual([fileInGroup, secondInGroup, priorHistory]),
                "拖回剪贴板按输入顺序置顶，只为存在的卡片返回已提交时间");
            Check((await promoted.ReadCompletePageAsync(groupScope)).Items.Select(entry => entry.Id).SequenceEqual(groupOrder) &&
                (await promoted.SearchAsync(groupScope, offset: 1, limit: 2)).Items.Select(entry => entry.Id).SequenceEqual(groupOrder.Skip(1)) &&
                await promoted.LocateCardInListAsync(fileInGroup, sourceGroup) is { Index: 2 },
                "读取整组、分页和定位使用拖回前的组内顺序");
            var item = await promoted.ReadEntryAsync(fileInGroup);
            Check(item is { FirstFileSize: 2048, IsInHistory: true } && item.GroupId == sourceGroup &&
                item.CopiedAt == updates[fileInGroup], "置顶保留文件快照、分组和新历史时间");
            var comparison = await promoted.ReadSearchSelectionAsync(groupScope, groupScope, null, null, [fileInGroup]);
            Check(!comparison.SelectFirst && comparison.RetainedPositions[fileInGroup] == 2,
                "全量选区位置使用同一个组内顺序");
            await promoted.ReorderGroupItemsAsync(sourceGroup, [fileInGroup], firstInGroup, after: false);
            Check((await promoted.SearchAsync(groupScope)).Items.Select(entry => entry.Id)
                .SequenceEqual([fileInGroup, firstInGroup, secondInGroup]), "显式重排优先于固定的组内时间");
        }

        var dropRetentionDirectory = Path.Combine(directory, "history-drop-retention");
        var oldCapture = Capture("拖放清理过期 未分组");
        var oldBlob = Path.Combine(dropRetentionDirectory, "content", Convert.ToHexStringLower(
            System.Security.Cryptography.SHA256.HashData(oldCapture.Formats["UnicodeText"])));
        var unrelatedCapture = Capture("拖放清理过期 独立文件");
        var unrelatedBlob = Path.Combine(dropRetentionDirectory, "content", Convert.ToHexStringLower(
            System.Security.Cryptography.SHA256.HashData(unrelatedCapture.Formats["UnicodeText"])));
        long sharedId;
        await using (var retention = new ClipboardRepository(dropRetentionDirectory))
        {
            var retentionGroup = await retention.CreateGroupAsync("拖回对照组");
            var old = await retention.SaveAsync(oldCapture);
            var unrelated = await retention.SaveAsync(unrelatedCapture);
            sharedId = (await retention.DuplicateCardAsync(old))!.Value;
            var protectedId = await retention.SaveAsync(Capture("拖放清理过期 已分组"));
            await retention.AssignGroupAsync(protectedId, retentionGroup.Id);
            var promotedId = await retention.SaveAsync(Capture("拖回置顶"), retentionGroup.Id);
            var boundaryId = await retention.SaveAsync(Capture("恰好在保留边界"));
            var cutoff = (await retention.ReadEntryAsync(boundaryId))!.CopiedAt;
            Check((await retention.MoveItemsToHistoryAsync([-1], cutoff)).ExpiredIds.Count == 0 &&
                (await retention.ReadEntryAsync(old)) is not null, "找不到落点卡片时不触发过期清理");
            Check((await retention.MoveItemsToHistoryAsync([promotedId])).ExpiredIds.Count == 0 &&
                (await retention.ReadEntryAsync(old)) is not null, "无限期保留时置顶不清理历史");

            // Keep one live reference to the expiring card's content.
            await retention.AssignGroupAsync(sharedId, retentionGroup.Id);
            var result = await retention.MoveItemsToHistoryAsync([promotedId], cutoff);
            var history = await retention.SearchAsync("");
            Check(result.Promoted.ContainsKey(promotedId) && result.ExpiredIds.ToHashSet().SetEquals([old, unrelated]) &&
                history.Items[0].Id == promotedId && history.Items.All(entry => entry.Id != old),
                "一次提交同时置顶并移除过期未分组卡片");
            Check(history.Items.Any(entry => entry.Id == protectedId && entry.IsInHistory && entry.GroupId == retentionGroup.Id) &&
                history.Items.Any(entry => entry.Id == boundaryId) && (await retention.SearchAsync("过期 未分组")).Items.All(entry => entry.Id != old) &&
                File.Exists(oldBlob) && File.Exists(unrelatedBlob), "过期分组卡片和边界卡片仍在历史，索引即时更新，文件稍后清理");
        }
        await using (var retention = new ClipboardRepository(dropRetentionDirectory))
        {
            Check(await retention.CleanupExpiredContentAsync() == 1 && !File.Exists(unrelatedBlob) && File.Exists(oldBlob) &&
                (await retention.ReadFormatsAsync(sharedId)).ContainsKey("UnicodeText"), "重开后清理独立文件并保留共享内容");
        }

        await using (var retentionCapture = new ClipboardRepository(Path.Combine(directory, "capture-retention")))
        {
            var retentionGroup = await retentionCapture.CreateGroupAsync("自动清理对照");
            var old = await retentionCapture.SaveAsync(Capture("过期未分组卡片"));
            var protectedId = await retentionCapture.SaveAsync(Capture("过期已分组卡片"));
            await retentionCapture.AssignGroupAsync(protectedId, retentionGroup.Id);
            var repeated = Capture("重复复制仍保留");
            var repeatedId = await retentionCapture.SaveAsync(repeated);
            var fresh = await retentionCapture.SaveAsync(Capture("原剪贴板卡片"));
            var cutoff = (await retentionCapture.ReadEntryAsync(fresh))!.CopiedAt;
            var saved = await retentionCapture.CaptureWithTimestampAsync(repeated, expireBefore: null);
            Check(saved.Id == repeatedId && saved.ExpiredIds.Count == 0 && await retentionCapture.ReadEntryAsync(old) is not null,
                "无限期保留时新复制不触发过期清理");
            var retained = await retentionCapture.CaptureWithTimestampAsync(repeated, cutoff);
            Check(retained.Id == repeatedId && !retained.IsNew && retained.ExpiredIds.SequenceEqual([old]) &&
                (await retentionCapture.SearchAsync("")).Items.Select(entry => entry.Id).SequenceEqual([repeatedId, fresh, protectedId]),
                "普通复制在同一事务更新历史，自动清理保留边界和分组旧卡片");
            Check(await retentionCapture.CleanupExpiredContentAsync() == 1 && await retentionCapture.ReadEntryAsync(old) is null &&
                (await retentionCapture.ReadFormatsAsync(protectedId)).ContainsKey("UnicodeText"),
                "普通复制清理队列移除独立内容并保留分组卡片格式");
        }

        await using (var edits = new ClipboardRepository(Path.Combine(directory, "edits")))
        {
            var editedId = await edits.SaveAsync(Capture("编辑前可检索文本"));
            var editedGroup = await edits.CreateGroupAsync("保留的分组");
            await edits.AssignGroupAsync(editedId, editedGroup.Id);
            var beforeEdit = (await edits.SearchAsync("", groupId: editedGroup.Id)).Items.Single();
            var draft = await edits.ReadTextEditAsync(editedId) ?? throw new InvalidOperationException("打开编辑记录");
            Check(draft.Text == "编辑前可检索文本" && draft.Rtf is null, "载入完整纯文本和提交版本");
            var duplicateGroup = await edits.CreateGroupAsync("已有内容的分组");
            var duplicateId = await edits.SaveAsync(Capture("编辑后的重复文本"), duplicateGroup.Id);
            Check(await edits.UpdateTextEditAsync(draft, "编辑后的重复文本", null), "可编辑成同一个已收录的内容");
            Check((await edits.SearchAsync("编辑前")).Items.Count == 0 &&
                (await edits.SearchAsync("编辑后的重复", includeGrouped: true)).Items.Count == 2,
                "编辑原地更新全文搜索并保留两条记录的身份");
            var afterEdit = (await edits.SearchAsync("", groupId: editedGroup.Id)).Items.Single();
            Check(afterEdit.Id == beforeEdit.Id && afterEdit.Source == beforeEdit.Source && afterEdit.CopiedAt == beforeEdit.CopiedAt &&
                (await edits.SearchAsync("", groupId: duplicateGroup.Id)).Items.Single().Id == duplicateId,
                "编辑保留原分组、来源、日期和其他同内容卡片");
            Check(!await edits.UpdateTextEditAsync(draft, "旧窗口覆盖", null), "过期的编辑窗口无法覆盖新内容");
            await edits.DeleteGroupAsync(duplicateGroup.Id);
            Check(await edits.SaveAsync(Capture("编辑后的重复文本")) == editedId, "原重复项删除后复制仍复用编辑项");

            var current = await edits.ReadTextEditAsync(editedId) ?? throw new InvalidOperationException("重新打开编辑记录");
            var rtf = Encoding.UTF8.GetBytes(@"{\rtf1\ansi \b saved}");
            Check(await edits.UpdateTextEditAsync(current, "持久化富文本", rtf), "保存富文本及纯文本剪贴板表示");
            await using var otherReader = new ClipboardRepository(Path.Combine(directory, "edits"));
            var saved = await otherReader.ReadTextEditAsync(editedId);
            Check(saved is { Text: "持久化富文本", Rtf: { } data } && data.SequenceEqual(rtf) &&
                (await otherReader.SearchAsync("持久化富")).Items.Single().Id == editedId,
                "其他进程的查询和剪贴板表示可读取保存后的内容");
            var link = await edits.SaveAsync(new(ClipboardKind.Link, "https://example.com/before", "浏览器",
                new Dictionary<string, byte[]> { ["UnicodeText"] = Encoding.UTF8.GetBytes("https://example.com/before") }));
            var urlDraft = await edits.ReadTextEditAsync(link) ?? throw new InvalidOperationException("打开链接编辑");
            Check(await edits.UpdateTextEditAsync(urlDraft, "example.org/after", null) &&
                (await edits.SearchAsync("example.org")).Items.Single() is
                    { Kind: ClipboardKind.Link, Preview: "https://example.org/after", LinkDomain: "example.org" },
                "缺少协议的链接补全 HTTPS 后保存并更新域名");
            var colorFormats = new Dictionary<string, byte[]> { ["UnicodeText"] = Encoding.UTF8.GetBytes("#00a3fF"),
                ["Rich Text Format"] = rtf };
            var colorId = await edits.SaveAsync(new(ClipboardKind.Color, "#00a3fF", "颜色来源", colorFormats), editedGroup.Id);
            var before = (await edits.SearchAsync("", groupId: editedGroup.Id, kind: ClipboardKind.Color)).Items.Single();
            var colorDraft = await edits.ReadTextEditAsync(colorId) ?? throw new InvalidOperationException("打开颜色编辑");
            Check(colorDraft is { Kind: ClipboardKind.Color, Text: "#00a3fF", Rtf: null }, "编辑颜色仅载入所需文本和版本");
            try
            {
                await edits.UpdateTextEditAsync(colorDraft, "#abc", null);
                throw new InvalidOperationException("无效的颜色进入历史");
            }
            catch (ArgumentException) { checks.Add("拒绝无效颜色"); }
            Check((await otherReader.ReadTextEditAsync(colorId))?.Text == "#00a3fF", "无效颜色保留原数据");
            Check(await edits.UpdateTextEditAsync(colorDraft, "8a2be2", rtf), "更新颜色保留卡片身份");
            var after = (await otherReader.SearchAsync("8a2be2", groupId: editedGroup.Id, kind: ClipboardKind.Color)).Items.Single();
            var updatedColor = await otherReader.ReadFormatsAsync(colorId);
            Check(after.Id == before.Id && after.Source == before.Source && after.CopiedAt == before.CopiedAt &&
                after.Preview == "#8A2BE2" && updatedColor.Count == 1 &&
                Encoding.UTF8.GetString(updatedColor["UnicodeText"]) == "#8A2BE2", "换色更新筛选和回贴并保留分组、来源和日期");
            Check(await otherReader.ReadEntryAsync(colorId) == after &&
                await otherReader.ReadEntryAsync(long.MaxValue) is null,
                "独立预览按记录 ID 获取最新摘要和分组信息，找不到记录时返回空值");
            Check(!await edits.UpdateTextEditAsync(colorDraft, "#AABBCC", null), "旧颜色编辑窗口无法覆盖新颜色");

            var image = new byte[] { 1, 2, 3 };
            var rotated = new byte[] { 4, 5, 6 };
            var imageId = await edits.SaveAsync(new(ClipboardKind.Image, "图片 120 × 80", "图片来源",
                new Dictionary<string, byte[]> { [ClipboardRepository.StoredImageFormat] = image, ["UnicodeText"] = [0x41] },
                Thumbnail: [7]), editedGroup.Id);
            await edits.RenameCardAsync(imageId, null, "图片标题");
            var originalImage = await otherReader.ReadImageEditAsync(imageId);
            var beforeImage = (await edits.ReadEntryAsync(imageId))!;
            Check(originalImage is not null && originalImage.Png.SequenceEqual(image) && beforeImage.CanEdit &&
                await edits.ReadImageEditAsync(colorId) is null, "图片编辑只读取同一记录版本的原图");
            var duplicateImage = await edits.SaveAsync(new(ClipboardKind.Image, "同内容图片", "合成数据",
                new Dictionary<string, byte[]> { [ClipboardRepository.StoredImageFormat] = rotated }));
            Check(await edits.UpdateImageEditAsync(originalImage!, 80, 120, rotated, [8]),
                "旋转保存可保留两条内容相同的独立图片记录");
            var afterImage = (await otherReader.ReadEntryAsync(imageId))!;
            var imageFormats = await otherReader.ReadFormatsAsync(imageId);
            Check(afterImage.Preview == "图片 80 × 120" && afterImage.Title == beforeImage.Title &&
                afterImage.CopiedAt == beforeImage.CopiedAt && afterImage.Source == beforeImage.Source &&
                afterImage.GroupColorIndex == beforeImage.GroupColorIndex && !afterImage.IsInHistory &&
                (await otherReader.SearchAsync("80 × 120", groupId: editedGroup.Id)).Items.Single().Id == imageId &&
                (await otherReader.ReadEntryAsync(duplicateImage))?.Id == duplicateImage,
                "保存图片更新尺寸和检索并保留名称、来源、日期和分组");
            Check(afterImage.ThumbnailPath is { } thumb && File.ReadAllBytes(thumb).SequenceEqual(new byte[] { 8 }) &&
                imageFormats.Count == 1 && imageFormats[ClipboardRepository.StoredImageFormat].SequenceEqual(rotated),
                "用旋转后的 PNG 和缩略图替换旧格式");
            Check(!await otherReader.UpdateImageEditAsync(originalImage!, 120, 80, image, [7]) &&
                (await edits.ReadImageEditAsync(imageId))!.Png.SequenceEqual(rotated), "旧窗口不能覆盖已保存的图片");
            await edits.DeleteGroupAsync(editedGroup.Id);
            Check(await otherReader.ReadImageEditAsync(imageId) is null &&
                !await otherReader.UpdateImageEditAsync(originalImage!, 120, 80, image, [7]), "晚到的图片保存不会恢复已删除的项目");
        }

        await using (var removal = new ClipboardRepository(Path.Combine(directory, "removal")))
        {
            var removalGroup = await removal.CreateGroupAsync("删除测试分组");
            var older = await removal.SaveAsync(Capture("删除目标 A"));
            var shared = await removal.SaveAsync(Capture("删除目标 B"));
            await removal.AssignGroupAsync(shared, removalGroup.Id);
            var groupOnly = await removal.SaveAsync(Capture("删除目标 C"), removalGroup.Id);
            var otherGroup = await removal.CreateGroupAsync("预览归属对照");
            var original = await removal.ReadEntryAsync(older);
            var pins = await removal.AssignGroupAndReadMembershipAsync(older, otherGroup.Id);
            Check(pins == (otherGroup.Id, otherGroup.ColorIndex) &&
                await removal.AssignGroupAndReadMembershipAsync(older, null) == (null, null) &&
                await removal.ReadEntryAsync(older) == original, "预览写入返回归属，取消固定保留同一条历史记录");
            var onlyPreview = await removal.SaveAsync(Capture("仅分组预览投影"), otherGroup.Id);
            Check(await removal.AssignGroupAndReadMembershipAsync(onlyPreview, null) is null &&
                await removal.ReadEntryAsync(onlyPreview) is null, "仅分组记录取消固定后返回记录已删除");
            var history = new ClipboardSearchScope("", null, null);
            var board = new ClipboardSearchScope("", removalGroup.Id, null);
            Check(await removal.RemoveCardsAsync(history, [shared, groupOnly]) == (1, older),
                "历史删除只处理可见项目，选中后一个仍可见的邻项");
            Check((await removal.SearchAsync("", groupId: removalGroup.Id)).Items.Count == 2 &&
                (await removal.ReadFormatsAsync(shared)).Count == 1, "从历史删除保留分组与内容");
            Check(await removal.RemoveCardsAsync(board, [shared]) == (1, groupOnly) &&
                (await removal.ReadFormatsAsync(shared)).Count == 0, "删除分组末项后选择前一项，组内孤立记录消失");
            await removal.AssignGroupAsync(older, removalGroup.Id);
            Check(await removal.RemoveCardsAsync(board, [older, older]) == (1, groupOnly) &&
                (await removal.SearchAsync("目标 A")).Items.Single().Id == older, "分组删除去重并保留历史副本");
            var allResults = new ClipboardSearchScope("删除目标", null, null);
            Check(await removal.RemoveCardsAsync(allResults, [older, groupOnly]) == (2, null) &&
                (await removal.SearchAsync("删除目标", includeGrouped: true)).Items.Count == 0 &&
                (await removal.ReadFormatsAsync(groupOnly)).Count == 0, "搜索删除原子移除跨范围记录、索引及格式引用");
            Check(await removal.RemoveCardsAsync(allResults, [older]) == (0, null), "删除请求可安全重试");
        }

        await using (var authored = new ClipboardRepository(Path.Combine(directory, "authored-text")))
        {
            var draftGroup = await authored.CreateGroupAsync("新建文本分组");
            var prefix = string.Concat(Enumerable.Repeat("👨‍👩‍👧‍👦", 80));
            var text = prefix + "长文本保留完整正文";
            var rtf = Encoding.UTF8.GetBytes(@"{\rtf1\ansi\b Authored text}");
            var id = await authored.CreateRichTextAsync(text, rtf, draftGroup.Id);
            var entry = await authored.ReadEntryAsync(id);
            Check(entry is { Kind: ClipboardKind.Text, IsInHistory: true, Source: "Pasto" } &&
                entry.GroupId == draftGroup.Id && entry.Title == prefix, "新建富文本用前 80 个完整字符作标题并保留历史和分组");
            var formats = await authored.ReadFormatsAsync(id);
            Check(Encoding.UTF8.GetString(formats["UnicodeText"]) == text && formats["Rich Text Format"].SequenceEqual(rtf) &&
                (await authored.SearchAsync("长文本保留完整正文", groupId: draftGroup.Id)).Items.Single().Id == id,
                "新建富文本同时保存原始格式和完整可检索正文");
            await authored.RenameCardAsync(id, prefix, "保留已有标题");
            Check(await authored.CreateRichTextAsync(text, rtf, draftGroup.Id) == id &&
                (await authored.ReadEntryAsync(id))?.Title == "保留已有标题", "重复创建同一内容时保留既有标题");
            var colorText = await authored.CreateRichTextAsync("#FF3B30", rtf);
            Check((await authored.ReadEntryAsync(colorText)) is { Kind: ClipboardKind.Text, Title: "#FF3B30" },
                "主动编写的富文本按文本保存，即使内容是色值");
            try
            {
                await authored.CreateRichTextAsync("无效分组不产生卡片", rtf, long.MaxValue);
                throw new InvalidOperationException("不存在的分组不应写入富文本。");
            }
            catch (Microsoft.Data.Sqlite.SqliteException error) when (error.SqliteErrorCode == 19) { }
            Check((await authored.SearchAsync("无效分组不产生卡片")).Items.Count == 0, "分组失效时创建事务一并回滚");
        }

        var metadataDir = Path.Combine(directory, "card-metadata");
        await using (var cards = new ClipboardRepository(metadataDir))
        {
            var metadataGroup = await cards.CreateGroupAsync("独立标题分组");
            var formats = new Dictionary<string, byte[]> { ["UnicodeText"] = Encoding.UTF8.GetBytes("删除对照 B"),
                ["HTML Format"] = Encoding.UTF8.GetBytes("<b>删除对照 B</b>") };
            var original = await cards.SaveAsync(new(ClipboardKind.Text, "删除对照 B", "合成数据", formats));
            await cards.AssignGroupAsync(original, metadataGroup.Id);
            var standalone = await cards.SaveAsync(Capture("分组中独立的卡片"), metadataGroup.Id);
            await cards.ReorderGroupItemsAsync(metadataGroup.Id, [original], standalone, after: false);
            var before = (await cards.SearchAsync("", groupId: metadataGroup.Id)).Items.First();
            Check(await cards.RenameCardAsync(original, null, "  标题对照  "), "重命名去除首尾空白");
            Check((await cards.SearchAsync("标题对照")).Items.Single().DisplayTitle == "标题对照" &&
                (await cards.SearchAsync("题对")).Items.Single().Id == original &&
                (await cards.SearchAsync("删除对照 B")).Items.Single().Preview == "删除对照 B", "长短标题都可搜索且正文不变");
            Check(!await cards.RenameCardAsync(original, null, "过时重命名"), "旧标题版本无法覆盖新标题");
            var copy = await cards.DuplicateCardAsync(original) ?? throw new InvalidOperationException("复制卡片");
            var rows = (await cards.SearchAsync("", groupId: metadataGroup.Id)).Items;
            var copiedFormats = await cards.ReadFormatsAsync(copy);
            Check(rows.Select(row => row.Id).SequenceEqual([copy, original, standalone]) &&
                rows[0].DisplayTitle == "标题对照" && rows[1].CopiedAt == before.CopiedAt &&
                copiedFormats.All(pair => formats[pair.Key].SequenceEqual(pair.Value)) && copiedFormats.Count == formats.Count,
                "副本继承标题、分组顺序及原格式，原项时间保留");
            var localCopy = await cards.DuplicateCardAsync(standalone) ?? throw new InvalidOperationException("复制本地分组卡片");
            Check((await cards.SearchAsync("分组中独立")).Items.Count == 0 &&
                (await cards.SearchAsync("分组中独立", groupId: metadataGroup.Id)).Items.Any(row => row.Id == localCopy),
                "仅分组可见的副本仍留在分组");
            Check(await cards.RenameCardAsync(copy, "标题对照", "   ") &&
                (await cards.SearchAsync("标题对照")).Items.Single().Id == original &&
                (await cards.SearchAsync("删除对照 B")).Items.First().DisplayTitle == "文本", "清空副本标题不改原卡");
        }
        await using (var reopenedCards = new ClipboardRepository(metadataDir))
            Check((await reopenedCards.SearchAsync("标题对照")).Items.Single().DisplayTitle == "标题对照",
                "重启后标题和搜索索引保留");

        await using (var locator = new ClipboardRepository(Path.Combine(directory, "card-location")))
        {
            var board = await locator.CreateGroupAsync("定位对照组");
            var shared = await locator.SaveAsync(Capture("定位历史双归属"));
            await locator.AssignGroupAsync(shared, board.Id);
            var standalone = await locator.SaveAsync(Capture("定位同组专属"), board.Id);
            for (var index = 0; index < 65; index++)
                await locator.SaveAsync(Capture($"定位合成记录 {index:D2}"), board.Id);
            await locator.ReorderGroupItemsAsync(board.Id, [shared], standalone, after: false);
            var groupScope = new ClipboardSearchScope("", board.Id, null);
            var searchScope = new ClipboardSearchScope("定位", null, null);
            var historyScope = new ClipboardSearchScope("", null, null);
            Check(await locator.LocateCardAsync(shared, searchScope) is { GroupId: null, Index: 0 },
                "搜索中有两个去处时优先定位剪贴板历史");
            Check(await locator.LocateCardAsync(shared, groupScope) is { GroupId: null, Index: 0 },
                "分组中的双归属记录可定位到历史");
            Check(await locator.LocateCardAsync(shared, historyScope) is { Index: 65 } rank && rank.GroupId == board.Id && rank.Page.Items[rank.Index].Id == shared,
                "从历史定位分组时按分组内手动顺序找到跨页记录");
            Check(await locator.LocateCardAsync(standalone, searchScope) is { Index: 66 } target && target.GroupId == board.Id && target.Page.Items[target.Index].Id == standalone,
                "搜索可定位只有分组归属的卡片");
            Check(await locator.LocateCardAsync(standalone, groupScope) is null && await locator.LocateCardAsync(long.MaxValue, searchScope) is null,
                "没有其他所属列表或记录不存在时保持当前页");
            Check(await locator.LocateCardInListAsync(shared, board.Id) is { Index: 65, StartOffset: 0 } visible &&
                visible.Page.Items[65].Id == shared && await locator.LocateCardInListAsync(standalone, null) is null,
                "刷新时只在原列表定位视口记录");
        }

        await using (var opener = new ClipboardRepository(Path.Combine(directory, "open-targets")))
        {
            const string firstFile = @"C:\测试文档\第一份.txt";
            const string secondFile = @"C:\测试文档\第二份.txt";
            var longLink = "https://example.invalid/" + new string('a', 700) + "?end=完整地址";
            var filesId = await opener.SaveAsync(new(ClipboardKind.Files, firstFile + "\r\n" + secondFile,
                "合成数据", new Dictionary<string, byte[]> { ["FileDrop"] = JsonSerializer.SerializeToUtf8Bytes(new[] { firstFile, secondFile }) }));
            var linkId = await opener.SaveAsync(Capture(longLink) with { Kind = ClipboardKind.Link });
            const string unsupportedLink = "file:///C:/fake.txt";
            var unsupportedId = await opener.SaveAsync(new(ClipboardKind.Link, unsupportedLink, "合成数据",
                new Dictionary<string, byte[]> { ["UnicodeText"] = Encoding.UTF8.GetBytes(unsupportedLink) }));
            var textId = await opener.SaveAsync(Capture("打开目标只使用链接和文件"));
            var targets = await opener.ReadOpenTargetsAsync([filesId, textId, linkId, unsupportedId, long.MaxValue]);
            Check(targets.SequenceEqual([new(ClipboardKind.Files, firstFile),
                new(ClipboardKind.Link, new Uri(longLink).AbsoluteUri)]),
                "保持选区顺序，取文件卡的第一个路径及未截断的网页地址，跳过其他记录");
            Check((await opener.ReadOpenTargetsAsync([textId, unsupportedId, long.MaxValue])).Count == 0,
                "普通文本、非 HTTP(S) 地址和已移除记录没有打开目标");
            Check(await opener.ReadEntryAsync(linkId) is { LinkHtmlPath: null } bareLink && bareLink.LinkAddress == longLink &&
                bareLink.Preview.Length == ClipboardRepository.SummaryLength,
                "历史卡片摘要仍有长度限制，展示和匹配可使用原完整链接");

            const string namedAddress = "https://www.example.com/pasto?topic=a&view=compact#same";
            const string context = "<html><body>多字节上下文<a href='https://example.com/context'>页外文字</a>";
            const string fragment = """
                <script>var x = '<a href="https://example.com/hidden">脚本内容</a>';</script>
                <!-- <a href="https://example.com/comment">注释内容</a> -->
                <a title="不使用此属性" href="https://www.example.com/pasto?topic=a&amp;view=compact#same"><strong>Pasto 文档</strong> &amp; 快速上手</a>
                """;
            static string Header(int start, int end) => FormattableString.Invariant($"Version:1.0\rStartFragment:{start:D10}\rEndFragment:{end:D10}\r");
            var offset = Encoding.UTF8.GetByteCount(Header(0, 0) + context);
            var html = Encoding.UTF8.GetBytes(Header(offset, offset + Encoding.UTF8.GetByteCount(fragment)) + context + fragment + "</body></html>");
            var namedId = await opener.SaveAsync(new(ClipboardKind.Link, namedAddress, "合成数据",
                new Dictionary<string, byte[]> { ["UnicodeText"] = Encoding.UTF8.GetBytes(namedAddress), ["HTML Format"] = html }));
            var namedEntry = (await opener.SearchAsync("")).Items.Single(item => item.Id == namedId);
            Check(namedEntry.LinkHtmlPath is { } htmlPath && File.ReadAllBytes(htmlPath).AsSpan().SequenceEqual(html) &&
                await opener.ReadEntryAsync(namedId) == namedEntry, "链接投影复用已存在的 HTML 验证内容文件");
            Check(LinkClipboardMetadata.ReadLinks(html).SequenceEqual([new(new Uri(namedAddress), "Pasto 文档 & 快速上手")]),
                "按字节读取 Unicode 片段，解码实体和格式标签，并跳过脚本及注释");
            Check(LinkClipboardMetadata.ReadLinks(Encoding.UTF8.GetBytes(Header(99999, 100000) + fragment)).Count == 0 &&
                LinkClipboardMetadata.ReadLinks(Encoding.UTF8.GetBytes("<a href='file:///ignored'>标题</a>")).Count == 0,
                "错误的片段偏移和非网页链接不提供预览名称");
            Check(LinkClipboardMetadata.DisplayAddress(namedAddress) == "example.com/pasto?topic=a&view=compact" &&
                LinkClipboardMetadata.DisplayAddress("https://www.pasteapp.io/pasto?skip=1#fragment") == "pasteapp.io/pasto",
                "链接缩写保留常规查询并匹配 macOS 对 Paste 自有域名的显示");
            const string embeddedPng = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jVEcAAAAASUVORK5CYII=";
            var artworkHtml = Encoding.UTF8.GetBytes($"""
                <a href="{namedAddress.Replace("&", "&amp;")}">
                  <!-- <img src="data:image/png;base64,c2tpcA=="> -->
                  <img src="file:///ignored.png"><img src="https://example.com/ignored.png">
                  <img src="data:image/png;base64,{embeddedPng}">
                </a>
                <a href='https://example.com/unrelated'><img src='data:image/jpeg;base64,{embeddedPng}'></a>
                """);
            var artwork = LinkClipboardMetadata.ReadLinks(artworkHtml).Single();
            Check(artwork.Address.AbsoluteUri == namedAddress && artwork.Name is null &&
                artwork.Artwork is { } bytes && bytes.AsSpan().SequenceEqual(Convert.FromBase64String(embeddedPng)),
                "链接可保留只有图片的锚点，忽略远程地址、文件来源和类型不匹配的图片");
        }

        Check(new ClipboardSuggestionQuery("  teX ").MatchesType("Text") &&
            !new ClipboardSuggestionQuery("ext").MatchesType("Text"), "类型建议匹配大小写无关的前缀");
        Check(new ClipboardSuggestionQuery("ca no").MatchesName("Café Node Studio") &&
            !new ClipboardSuggestionQuery("no ca").MatchesName("Café Node Studio") &&
            !new ClipboardSuggestionQuery("ode").MatchesName("Café Node Studio"),
            "应用和分组建议匹配按顺序出现的词首，可忽略变音");
        Check(new ClipboardSuggestionQuery("  \t").IsEmpty && new ClipboardSuggestionQuery("今").MatchesName("今天") &&
            new ClipboardSuggestionQuery(".app").MatchesName(" .App") &&
            !new ClipboardSuggestionQuery("A").MatchesName("𐐀A"), "建议处理 CJK、字面标点、补充平面字符与空输入");
        Check(new ClipboardSuggestionQuery("Ca No").HighlightRanges("Cafe Node").SequenceEqual([0..2, 5..7]) &&
            new ClipboardSuggestionQuery("Ca").HighlightRanges("Xca").Count == 0, "候选文本标出实际匹配的范围");

        var searchEditHistory = new ClipboardSearchEditHistory<string>();
        searchEditHistory.Record("", TimeSpan.Zero, atomic: false);
        searchEditHistory.Record("T", TimeSpan.FromMilliseconds(80), atomic: false);
        searchEditHistory.Record("Te", TimeSpan.FromMilliseconds(300), atomic: false);
        searchEditHistory.Record("Tex", TimeSpan.FromMilliseconds(353), atomic: true);
        Check(searchEditHistory.Undo("type:Text") == "Tex" && searchEditHistory.Undo("Tex") == "" &&
            !searchEditHistory.CanUndo, "快速键入合并，接受筛选建议保留单独一步");
        Check(searchEditHistory.Redo("") == "Tex" && searchEditHistory.Redo("Tex") == "type:Text" &&
            !searchEditHistory.CanRedo, "重做先恢复文字再恢复筛选");
        searchEditHistory.Clear();
        searchEditHistory.Record("", TimeSpan.Zero, atomic: false);
        searchEditHistory.Record("T", TimeSpan.FromMilliseconds(399), atomic: false);
        searchEditHistory.Record("Te", TimeSpan.FromMilliseconds(799), atomic: false);
        Check(searchEditHistory.Undo("Tex") == "Te" && searchEditHistory.Undo("Te") == "" &&
            searchEditHistory.CanRedo, "相邻键入间隔达到 400 毫秒后建立下一步");
        searchEditHistory.Record("", TimeSpan.FromMilliseconds(850), atomic: false);
        Check(!searchEditHistory.CanRedo && searchEditHistory.Undo("Chrome") == "", "撤销后编辑新内容丢弃旧的重做分支");
        searchEditHistory.Clear();
        Check(!searchEditHistory.CanUndo && !searchEditHistory.CanRedo, "收起查询后清空撤销和重做记录");

        await using (var searchFilters = new ClipboardRepository(Path.Combine(directory, "search-filters")))
        {
            var firstGroup = await searchFilters.CreateGroupAsync("来源分组 A");
            var secondGroup = await searchFilters.CreateGroupAsync("来源分组 B");
            var link = await searchFilters.SaveAsync(Capture("https://example.invalid/same", "Pasto") with
                { Kind = ClipboardKind.Link, SourceIcon = [1, 2, 3] });
            await searchFilters.AssignGroupAsync(link, firstGroup.Id);
            var similarApp = await searchFilters.SaveAsync(Capture("筛选对照文本", "Pasto Beta"));
            await searchFilters.AssignGroupAsync(similarApp, firstGroup.Id);
            var storageOnly = await searchFilters.SaveAsync(Capture("筛选对照分组内容", "Pasto"), secondGroup.Id);
            var appOptions = await searchFilters.ReadSearchAppsAsync();
            Check(appOptions.Select(app => app.Name).SequenceEqual(["Pasto", "Pasto Beta"]) &&
                appOptions[0].IconPath is { } icon && File.Exists(icon), "来源选项去重排序并保留图标路径");
            var choices = new ClipboardSearchFilters { Kinds = [ClipboardKind.Link, ClipboardKind.Text], Apps = ["pasto"],
                Groups = [firstGroup.Id, secondGroup.Id] };
            var combined = new ClipboardSearchScope("", null, null, choices);
            var firstPage = await searchFilters.SearchAsync(combined, limit: 1);
            var secondPage = await searchFilters.SearchAsync(combined, offset: 1, limit: 1);
            Check(firstPage.HasMore && firstPage.Items.Single().Id == link && secondPage.Items.Single().Id == storageOnly,
                "同类取并集，跨类取交集，来源按完整名称匹配，分页沿用筛选");
            var linkTime = firstPage.Items.Single().CopiedAt;
            var dates = choices with { Dates = [new(linkTime, linkTime.AddMilliseconds(1)), new(linkTime.AddDays(1), linkTime.AddDays(2))] };
            var dated = combined with { Filters = dates };
            Check((await searchFilters.ReadCompletePageAsync(dated)).Items.Select(item => item.Id).SequenceEqual([link]),
                "全选读取同样的筛选，日期区间含起点且跳过仅分组记录");
            var sameDate = choices with { Dates = [new(linkTime.AddMilliseconds(-1), linkTime)] };
            Check((await searchFilters.SearchAsync(combined with { Filters = sameDate })).Items.Count == 0,
                "日期区间排除终点");
            var comparison = await searchFilters.ReadSearchSelectionAsync(combined, dated, null, null, [link, storageOnly]);
            Check(!comparison.SelectFirst && comparison.RetainedPositions.Keys.SequenceEqual([link]),
                "筛选组合变更后仅保留仍匹配的记录");
            Check(await searchFilters.RemoveCardsAsync(dated, [link, storageOnly, similarApp]) == (1, null) &&
                (await searchFilters.SearchAsync(combined)).Items.Single().Id == storageOnly,
                "筛选中的删除仅处理当前可见结果");
        }

        await using (var orderedSearch = new ClipboardRepository(Path.Combine(directory, "ordered-search")))
        {
            var board = await orderedSearch.CreateGroupAsync("排序对照组");
            var olderHistory = await orderedSearch.SaveAsync(Capture("排序对照 历史 A"));
            var stored = new List<long>();
            for (var index = 0; index < 64; index++)
                stored.Add(await orderedSearch.SaveAsync(Capture($"排序对照 分组 {index:D2}"), board.Id));
            var newerHistory = await orderedSearch.SaveAsync(Capture("排序对照 历史 B"));
            var expected = new[] { newerHistory, olderHistory }.Concat(stored).ToArray();
            var scope = new ClipboardSearchScope("排序对照", null, null);
            var firstPage = await orderedSearch.SearchAsync(scope);
            var secondPage = await orderedSearch.SearchAsync(scope, offset: 60);
            Check(firstPage.HasMore && !secondPage.HasMore && firstPage.Items.Concat(secondPage.Items).Select(item => item.Id).SequenceEqual(expected),
                "混合搜索先按历史时间，再按仅分组项的写入顺序跨页返回");
            Check((await orderedSearch.ReadCompletePageAsync(scope)).Items.Select(item => item.Id).SequenceEqual(expected),
                "全选所用完整顺序与分页一致");
            Check(await orderedSearch.ReadEndPageAsync(scope) is { Index: 65, StartOffset: 0, Page.HasMore: false } mixedEnd &&
                mixedEnd.Page.Items.Select(item => item.Id).SequenceEqual(expected) &&
                await orderedSearch.ReadEndPageAsync(new("没有匹配结果", null, null)) is null,
                "短末页保留混合顺序，空结果没有末项");
            var groupFilter = new ClipboardSearchScope("", null, null, new ClipboardSearchFilters { Groups = [board.Id] });
            await orderedSearch.ReorderGroupItemsAsync(board.Id, [stored[0]], stored[^1], after: false);
            Check((await orderedSearch.SearchAsync(groupFilter)).Items.Select(item => item.Id).SequenceEqual(stored.Take(60)) &&
                (await orderedSearch.SearchAsync(new ClipboardSearchScope("", board.Id, null))).Items[0].Id == stored[0],
                "搜索排序独立于分组内手动顺序");
            var groupScope = new ClipboardSearchScope("", board.Id, null);
            var groupEnd = await orderedSearch.ReadEndPageAsync(groupScope);
            Check(groupEnd is { Index: 63, Page.HasMore: false } &&
                groupEnd.Page.Items.SequenceEqual((await orderedSearch.ReadCompletePageAsync(groupScope)).Items),
                "分组末页沿用分组的手动顺序");
            var selection = await orderedSearch.ReadSearchSelectionAsync(groupFilter, scope, null, null, [stored[0], stored[^1]]);
            Check(!selection.SelectFirst && selection.RetainedPositions[stored[0]] == 2 && selection.RetainedPositions[stored[^1]] == 65,
                "跨页选区位置使用同一顺序");
            Check(await orderedSearch.RemoveCardsAsync(scope, [stored[57]]) == (1, stored[58]),
                "删除分页边界的记录后定位下一页的邻项");
            await orderedSearch.MoveItemToHistoryAsync(stored[0]);
            Check((await orderedSearch.SearchAsync(scope)).Items[0].Id == stored[0] &&
                (await orderedSearch.SearchAsync(groupFilter)).Items[0].Id == stored[0], "恢复历史时间后排到搜索首位");
            Check((await orderedSearch.SearchAsync("排序对照", includeGrouped: true)).Items[1].Id == newerHistory,
                "旧搜索调用继续按复制时间降序");

            for (var index = 64; index < 132; index++)
                await orderedSearch.SaveAsync(Capture($"排序对照 分组 {index:D2}"), board.Id);
            foreach (var tailScope in new[] { scope, groupScope, groupFilter })
            {
                var all = (await orderedSearch.ReadCompletePageAsync(tailScope)).Items;
                var end = await orderedSearch.ReadEndPageAsync(tailScope);
                Check(all.Count > 120 && end is { Page.HasMore: false } &&
                    end.Index == all.Count - 1 && end.StartOffset == all.Count - 120 &&
                    end.Page.Items.SequenceEqual(all.TakeLast(120)),
                    "从末尾取 120 张时保留混合搜索、手动分组和分组筛选的完整顺序");
            }
        }

        await using (var extendedQuery = new ClipboardRepository(Path.Combine(directory, "extended-query-selection")))
        {
            var broad = new ClipboardSearchScope("筛选边界", null, null);
            var narrowed = broad with { Query = "筛选边界 保留" };
            var selectedId = await extendedQuery.SaveAsync(Capture("筛选边界 保留 00"));
            for (var index = 1; index < 400; index++)
                await extendedQuery.SaveAsync(Capture($"筛选边界 {(index < 100 ? "保留" : "排除")} {index:D3}"));

            Check((await extendedQuery.SearchAsync(broad)).HasMore && (await extendedQuery.SearchAsync(narrowed)).HasMore,
                "查询延长前后的结果都跨页");
            var retained = await extendedQuery.ReadSearchSelectionAsync(broad, narrowed, null, null, [selectedId]);
            Check(!retained.SelectFirst && retained.RetainedPositions[selectedId] == 99,
                "缩小跨页查询时，丢掉 300 项仍保留后续页选区与位置");

            await extendedQuery.SaveAsync(Capture("筛选边界 排除 400"));
            var reset = await extendedQuery.ReadSearchSelectionAsync(broad, narrowed, null, null, [selectedId]);
            var expanded = await extendedQuery.ReadSearchSelectionAsync(narrowed, broad, null, null, [selectedId]);
            Check(reset.SelectFirst && expanded.SelectFirst && reset.RetainedPositions.Count == 0,
                "跨页查询缩小或扩大时，差异为 301 项应重置到首项");
        }

        var ingest = Stopwatch.StartNew();
        for (var i = 0; i < 10_000; i++)
            await reopened.SaveAsync(Capture($"基准记录 {i:D5} 中文内容 Windows clipboard sample {i % 100:D2}"));
        ingest.Stop();
        var timings = new List<double>();
        foreach (var query in new[] { "中文内容", "clipboard", "sample 42", "基准", "不存在的查询" })
        {
            for (var run = 0; run < 25; run++)
            {
                var stopwatch = Stopwatch.StartNew();
                var result = await reopened.SearchAsync(query);
                stopwatch.Stop();
                timings.Add(stopwatch.Elapsed.TotalMilliseconds);
                Check(query == "不存在的查询" ? result.Items.Count == 0 : result.Items.Count > 0, $"万条检索 {query} 第 {run + 1} 次");
            }
        }
        timings.Sort();
        var filterScope = new ClipboardSearchScope("clipboard", null, null, new ClipboardSearchFilters
        {
            Kinds = [ClipboardKind.Text, ClipboardKind.Link], Apps = ["合成数据"],
            Dates = [new(DateTimeOffset.Now.AddDays(-1), DateTimeOffset.Now.AddDays(1))]
        });
        var filterTimes = new List<double>();
        for (var sample = 0; sample < 25; sample++)
        {
            var stopwatch = Stopwatch.StartNew();
            var filtered = await reopened.SearchAsync(filterScope);
            filterTimes.Add(stopwatch.Elapsed.TotalMilliseconds);
            Check(filtered.HasMore && filtered.Items.Count == 60 && filtered.Items.All(item => item.Source == "合成数据"),
                "万条组合筛选首屏使用相同条件");
        }
        filterTimes.Sort();
        var desktopScope = new ClipboardSearchScope("clipboard", null, null);
        var desktopSearchTimes = new List<double>();
        for (var sample = 0; sample < 25; sample++)
        {
            // Two spellings of the same broad match keep this sampling the query path.
            var query = sample % 2 == 0 ? "clipboard" : "CLIPBOARD";
            var stopwatch = Stopwatch.StartNew();
            var result = await reopened.SearchAsync(desktopScope with { Query = query });
            desktopSearchTimes.Add(stopwatch.Elapsed.TotalMilliseconds);
            Check(result.HasMore && result.Items.Count == 60, "万条桌面搜索正确读取有序首屏");
        }
        desktopSearchTimes.Sort();
        var broadSelectionTimes = new List<double>();
        var narrowSelectionTimes = new List<double>();
        var completeResultsTimes = new List<double>();
        var endPageTimes = new List<double>();
        var earliest = (await reopened.SearchAsync("基准记录 00000")).Items.Single().Id;
        for (var sample = 0; sample < 25; sample++)
        {
            var stopwatch = Stopwatch.StartNew();
            var broadPage = await reopened.SearchAsync("clipboard", includeGrouped: true);
            var broadSelection = await reopened.ReadSearchSelectionAsync(new("中文内容", null, null),
                new("clipboard", null, null), null, null, [earliest]);
            broadSelectionTimes.Add(stopwatch.Elapsed.TotalMilliseconds);
            Check(broadPage.HasMore && !broadSelection.SelectFirst && broadSelection.RetainedPositions[earliest] == 9999,
                "万条完整结果比较保留跨页选区");
            stopwatch.Restart();
            var narrowPage = await reopened.SearchAsync("基准记录 00000", includeGrouped: true);
            var narrowSelection = await reopened.ReadSearchSelectionAsync(new("clipboard", null, null),
                new("基准记录 00000", null, null), null, narrowPage.Items.Select(item => item.Id).ToArray(), []);
            narrowSelectionTimes.Add(stopwatch.Elapsed.TotalMilliseconds);
            Check(narrowSelection.SelectFirst, "万条缩至一条时按完整集合阈值重新选择");
            stopwatch.Restart();
            var allResults = await reopened.ReadCompletePageAsync(new("clipboard", null, null));
            completeResultsTimes.Add(stopwatch.Elapsed.TotalMilliseconds);
            Check(!allResults.HasMore && allResults.Items.Count == 10000 && allResults.Items[^1].Id == earliest,
                "万条摘要一次读取可达最后一项");
            stopwatch.Restart();
            var end = await reopened.ReadEndPageAsync(desktopScope);
            endPageTimes.Add(stopwatch.Elapsed.TotalMilliseconds);
            Check(end is { Index: 9999, StartOffset: 9880, Page.HasMore: false } &&
                end.Page.Items.SequenceEqual(allResults.Items.TakeLast(120)),
                "万条查询的快捷键定位只读取末尾 120 张摘要，顺序与完整结果相同");
        }
        broadSelectionTimes.Sort();
        narrowSelectionTimes.Sort();
        completeResultsTimes.Sort();
        endPageTimes.Sort();
        var locationTimes = new List<double>();
        for (var sample = 0; sample < 25; sample++)
        {
            var stopwatch = Stopwatch.StartNew();
            var location = await reopened.LocateCardAsync(earliest, new("基准记录 00000", null, null));
            locationTimes.Add(stopwatch.Elapsed.TotalMilliseconds);
            Check(location is { GroupId: null, Index: 9999, StartOffset: 9900 } &&
                location.Page.Items[location.Index - location.StartOffset].Id == earliest && location.Page.Items.Count <= 120,
                "万条历史定位只读取末页附近的摘要并返回精确位置");
        }
        locationTimes.Sort();
        var deletionTimes = new List<double>();
        var deletionCandidates = (await reopened.SearchAsync("clipboard")).Items.Take(26).Select(item => item.Id).ToArray();
        for (var index = 0; index < deletionCandidates.Length - 1; index++)
        {
            var timer = Stopwatch.StartNew();
            var result = await reopened.RemoveCardsAsync(new("clipboard", null, null), [deletionCandidates[index]]);
            deletionTimes.Add(timer.Elapsed.TotalMilliseconds);
            Check(result == (1, deletionCandidates[index + 1]), "万条结果删除后正确选择相邻记录");
        }
        deletionTimes.Sort();
        await using (var history = new ClipboardRepository(Path.Combine(directory, "retention")))
        {
            var firstId = await history.SaveAsync(Capture("测试过期记录"));
            var cutoff = (await history.SearchAsync("过期记录")).Items.Single().CopiedAt.AddMilliseconds(1);
            var keptId = await history.SaveAsync(Capture("测试分组记录"));
            var keptGroup = await history.CreateGroupAsync();
            await history.AssignGroupAsync(keptId, keptGroup.Id);
            Check(await history.ClearHistoryAsync(cutoff) == 1 &&
                (await history.SearchAsync("过期记录")).Items.Count == 0 &&
                (await history.ReadFormatsAsync(firstId)).Count == 0, "过期记录从索引和格式库移除");
            Check((await history.SearchAsync("")).Items.Single().Id == keptId, "保留期限不删除新记录");
            await history.ClearHistoryAsync();
            Check((await history.SearchAsync("")).Items.Count == 0 &&
                (await history.SearchAsync("分组记录", groupId: keptGroup.Id)).Items.Single() is { Id: var storedId, IsInHistory: false } && storedId == keptId &&
                (await history.ReadFormatsAsync(keptId)).Count == 1, "清空历史保留分组和内容");
            Check(await history.SaveAsync(Capture("测试分组记录")) == keptId &&
                (await history.SearchAsync("分组记录")).Items.Single() is { Id: var restoredId, IsInHistory: true } && restoredId == keptId,
                "再次复制分组记录恢复历史可见性和卡头历史时间");
            await history.ClearHistoryAsync();
            await history.DeleteGroupAsync(keptGroup.Id);
            Check((await history.ReadFormatsAsync(keptId)).Count == 0, "删除分组移除已清出历史的项目");
        }
        var manualClearDirectory = Path.Combine(directory, "manual-history-clear");
        long manualPinned;
        var manualCapture = Capture("手动清空独立记录");
        var manualBlob = Path.Combine(manualClearDirectory, "content", Convert.ToHexStringLower(
            System.Security.Cryptography.SHA256.HashData(manualCapture.Formats["UnicodeText"])));
        await using (var manualClear = new ClipboardRepository(manualClearDirectory))
        {
            var retainedGroup = await manualClear.CreateGroupAsync("手动清空保留组");
            var onlyGroup = await manualClear.SaveAsync(Capture("仅分组记录"), retainedGroup.Id);
            using var canceledHistoryCheck = new CancellationTokenSource();
            canceledHistoryCheck.Cancel();
            var canceledHistoryObserved = false;
            try { await manualClear.HasHistoryAsync(canceledHistoryCheck.Token); }
            catch (OperationCanceledException) { canceledHistoryObserved = true; }
            Check(canceledHistoryObserved && !await manualClear.HasHistoryAsync(),
                "取消历史查询后仍能读取只有分组记录的空历史");
            var plain = await manualClear.SaveAsync(manualCapture);
            manualPinned = await manualClear.SaveAsync(Capture("手动清空已固定记录"));
            await manualClear.AssignGroupAsync(manualPinned, retainedGroup.Id);
            Check(await manualClear.HasHistoryAsync(), "存在历史时可显示清空确认");
            var cleared = await manualClear.ClearHistoryAndQueueCleanupAsync();
            Check(cleared.DeletedIds.SetEquals([plain]) && cleared.UnlistedIds.SetEquals([manualPinned]) &&
                !await manualClear.HasHistoryAsync(), "手动清空提交删除与移出历史的不同身份");
            Check((await manualClear.SearchAsync("", groupId: retainedGroup.Id)).Items
                .Select(entry => (entry.Id, entry.IsInHistory)).SequenceEqual([(manualPinned, false), (onlyGroup, false)]) &&
                File.Exists(manualBlob), "分组及顺序保留，清空首帧无需等待文件删除");
        }
        await using (var manualClear = new ClipboardRepository(manualClearDirectory))
        {
            Check(await manualClear.CleanupExpiredContentAsync() == 1 && !File.Exists(manualBlob) &&
                (await manualClear.ReadFormatsAsync(manualPinned)).ContainsKey("UnicodeText"),
                "重开后清理无引用文件，保留已固定内容");
        }

        var expiryDirectory = Path.Combine(directory, "expiry-queue");
        var expiredBlobs = new List<string>();
        string BlobPath(byte[] bytes) => Path.Combine(expiryDirectory, "content",
            Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(bytes)));
        var restoredCapture = Capture("稍后重新复制");
        var restoredBlob = BlobPath(restoredCapture.Formats["UnicodeText"]);
        var thumbnail = new byte[] { 7, 11, 24, 67 };
        var expiredThumbnail = BlobPath(thumbnail);
        long protectedGroup;
        long protectedCard;
        await using (var expiry = new ClipboardRepository(expiryDirectory))
        {
            for (var index = 0; index < 70; index++)
            {
                var expiredCapture = Capture($"过期清理对照 {index:D2}");
                expiredBlobs.Add(BlobPath(expiredCapture.Formats["UnicodeText"]));
                await expiry.SaveAsync(expiredCapture);
            }
            await expiry.SaveAsync(restoredCapture with { Thumbnail = thumbnail });
            protectedGroup = (await expiry.CreateGroupAsync("保留分组")).Id;
            protectedCard = await expiry.SaveAsync(Capture("保留分组原始内容"));
            await expiry.AssignGroupAsync(protectedCard, protectedGroup);
            var before = await expiry.SearchAsync("");
            var cutoff = before.Items[0].CopiedAt.AddMilliseconds(1);
            Check(await expiry.ExpireHistoryAsync(cutoff) == 71 &&
                (await expiry.SearchAsync("")).Items.Single().Id == protectedCard &&
                (await expiry.SearchAsync("", groupId: protectedGroup)).Items.Single() is { IsInHistory: true },
                "自动过期事务只删除未分组记录，过期分组卡片继续留在历史");
            Check(expiredBlobs.All(File.Exists) && File.Exists(expiredThumbnail),
                "过期事务提交后无需等待内容文件删除");
            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();
            var canceled = false;
            try { await expiry.CleanupExpiredContentAsync(cancellation.Token); }
            catch (OperationCanceledException) { canceled = true; }
            Check(canceled && File.Exists(restoredBlob), "退出取消文件清理后仍可重试未消费的队列");
        }
        await using (var expiry = new ClipboardRepository(expiryDirectory))
        {
            var restored = await expiry.SaveAsync(restoredCapture);
            Check(await expiry.CleanupExpiredContentAsync() == 71 && expiredBlobs.All(path => !File.Exists(path)) &&
                !File.Exists(expiredThumbnail) && File.Exists(restoredBlob) && (await expiry.ReadFormatsAsync(restored)).Count == 1,
                "重启后分批清除已排队的过期正文和缩略图，保留清理前再次引用的内容");
            Check(await expiry.CleanupExpiredContentAsync() == 0 &&
                (await expiry.ReadFormatsAsync(protectedCard)).Count == 1 &&
                (await expiry.SearchAsync("", groupId: protectedGroup)).Items.Single().Id == protectedCard,
                "消费清理队列后可重复执行，分组原格式可回贴");
        }
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            checks = checks.Count,
            benchmarkRecords = 10_000,
            ingestMs = Math.Round(ingest.Elapsed.TotalMilliseconds, 2),
            queryP95Ms = Math.Round(timings[(int)Math.Ceiling(timings.Count * 0.95) - 1], 2),
            queryMaxMs = Math.Round(timings[^1], 2),
            combinedFilterP95Ms = Math.Round(filterTimes[23], 2),
            desktopSearchP95Ms = Math.Round(desktopSearchTimes[23], 2),
            broadSelectionP95Ms = Math.Round(broadSelectionTimes[23], 2),
            narrowSelectionP95Ms = Math.Round(narrowSelectionTimes[23], 2),
            completeResultsP95Ms = Math.Round(completeResultsTimes[23], 2),
            endPageP95Ms = Math.Round(endPageTimes[23], 2),
            cardLocationP95Ms = Math.Round(locationTimes[23], 2),
            singleRemovalP95Ms = Math.Round(deletionTimes[23], 2),
            environment = System.Runtime.InteropServices.RuntimeInformation.OSDescription,
            architecture = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(),
            scope = "Core 查询微基准，Windows 界面端到端性能待实测"
        }, new JsonSerializerOptions { WriteIndented = true }));
    }
}
finally
{
    // Explicit test connections can leave pooled file handles open on Windows.
    SqliteConnection.ClearAllPools();
    if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
}
