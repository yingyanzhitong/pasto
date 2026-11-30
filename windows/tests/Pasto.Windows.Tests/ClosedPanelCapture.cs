using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Data.Sqlite;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyHistoryClearSettingsAsync(Application application)
    {
        await VerifyHistoryCheckFocusAsync();
        var directory = Directory.CreateTempSubdirectory("pasto-clear-history-settings-");
        AppController? controller = null;
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            var group = await repository.CreateGroupAsync("清空保留对照");
            var onlyGroup = await SaveAsync("仅分组卡片", group.Id);
            var retained = await SaveAsync("已固定卡片");
            await repository.AssignGroupAsync(retained, group.Id);
            var ordinary = await SaveAsync("普通历史卡片");
            controller = new AppController(application, directory.FullName, allowLaunchAtLogin: false);
            await controller.StartAsync();
            var panel = application.Windows.OfType<PanelWindow>().Single();
            var list = (ListBox)panel.FindName("_cards");
            SendChord(0x10, 0x12, 0x56);
            await WaitUntilAsync(() => panel.IsPanelOpen && list.IsKeyboardFocusWithin);
            SendChord(0x11, 0xbc);
            await WaitUntilAsync(() => application.Windows.OfType<SettingsWindow>().Any(window => window.IsActive));
            var settings = application.Windows.OfType<SettingsWindow>().Single();
            var clear = (Button)settings.FindName("ClearHistory");
            var cancel = (Button)settings.FindName("CancelButton");
            var delete = (Button)settings.FindName("ConfirmButton");
            var confirmation = (Grid)settings.FindName("Confirmation");
            var surface = (FrameworkElement)settings.Content;
            clear.BringIntoView();
            clear.Focus();
            await WaitUntilAsync(() => clear.IsKeyboardFocused);

            var opened = await MeasureFrameAsync(() => SendChord(0x20), () => confirmation.IsVisible && cancel.IsKeyboardFocused);
            Require(await repository.ReadEntryAsync(ordinary) is not null, "显示确认时历史保持原样");
            var dialog = (Border)settings.FindName("ConfirmationSurface");
            Require(dialog.ActualWidth == 260 && cancel.ActualWidth == 110 && delete.ActualWidth == 110 &&
                cancel.TranslatePoint(new Point(), dialog).X < delete.TranslatePoint(new Point(), dialog).X,
                "确认表单为 260 点宽，取消和删除按钮按 macOS 顺序等宽排列");
            SaveScreenshot(surface, "clear-history-sheet");
            delete.Focus();
            SendChord(0x0d);
            await WaitUntilAsync(() => !confirmation.IsVisible && clear.IsKeyboardFocused);
            Require(await repository.ReadEntryAsync(ordinary) is not null, "回车取消并返回删除历史按钮");
            SaveScreenshot(surface, "clear-history-cancelled");

            SendChord(0x20);
            await WaitUntilAsync(() => confirmation.IsVisible && cancel.IsKeyboardFocused);
            SendChord(0x1b);
            await WaitUntilAsync(() => !confirmation.IsVisible && clear.IsKeyboardFocused);
            Require(await repository.HasHistoryAsync(), "Esc 取消时保留历史");

            SendChord(0x20);
            await WaitUntilAsync(() => confirmation.IsVisible && cancel.IsKeyboardFocused);
            delete.Focus();
            var cleared = await MeasureFrameAsync(() => SendChord(0x20), () => !confirmation.IsVisible && clear.IsKeyboardFocused);
            Require(!await repository.HasHistoryAsync() && await repository.ReadEntryAsync(ordinary) is null &&
                (await repository.SearchAsync("", groupId: group.Id)).Items.Select(entry => entry.Id).SequenceEqual([retained, onlyGroup]),
                "确认清空后已固定及仅分组卡片仍在原组");
            SendChord(0x20);
            await Task.Delay(150);
            Require(!confirmation.IsVisible && clear.IsKeyboardFocused, "空历史不再显示确认");
            SaveScreenshot(surface, "clear-history-empty-settings");

            SendChord(0x10, 0x12, 0x56);
            await WaitUntilAsync(() => panel.IsPanelOpen && list.Items.Count == 0);
            SaveScreenshot(panel, "clear-history-empty-panel");
            var tab = Descendants<Button>(panel).Single(button => Equals(button.Tag, group.Id));
            tab.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => list.Items.Cast<CardSlot>().Select(slot => slot.Entry.Id).SequenceEqual([retained, onlyGroup]));
            SaveScreenshot(panel, "clear-history-group-preserved");
            Console.WriteLine(FormattableString.Invariant($"Clear sheet input to frame {opened:F2} ms, confirm to restored focus frame {cleared:F2} ms."));

            Task<long> SaveAsync(string text, long? groupId = null) => repository.SaveAsync(new(ClipboardKind.Text, text, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(text) }), groupId);
        }
        finally
        {
            if (controller is not null) await controller.ExitAsync();
            directory.Delete(recursive: true);
        }
    }

    private static async Task VerifyHistoryCheckFocusAsync()
    {
        var checks = new Queue<(CancellationToken Token, TaskCompletionSource<bool> Result)>();
        var settings = new SettingsWindow(new WindowsPreferences(), false, _ => { }, () => Task.CompletedTask,
            hasHistory: token =>
            {
                var result = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                checks.Enqueue((token, result));
                return result.Task;
            });
        try
        {
            settings.Show();
            settings.Activate();
            await WaitUntilAsync(() => settings.IsActive);
            var clear = (Button)settings.FindName("ClearHistory");
            var playSounds = (CheckBox)settings.FindName("PlaySounds");
            var confirmation = (Grid)settings.FindName("Confirmation");
            var status = (TextBlock)settings.FindName("Status");
            var tabs = (ListBox)settings.FindName("Tabs");
            var surface = (FrameworkElement)settings.Content;
            async Task<(CancellationToken Token, TaskCompletionSource<bool> Result)> StartCheckAsync()
            {
                clear.BringIntoView();
                clear.Focus();
                await WaitUntilAsync(() => clear.IsKeyboardFocused);
                SendChord(0x20);
                await WaitUntilAsync(() => checks.Count != 0);
                return checks.Dequeue();
            }

            var first = await StartCheckAsync();
            playSounds.BringIntoView();
            playSounds.Focus();
            await WaitUntilAsync(() => playSounds.IsKeyboardFocused);
            Require(first.Token.IsCancellationRequested, "切到同页其他控件取消历史查询");
            first.Result.SetResult(true);
            await settings.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ContextIdle);
            Require(playSounds.IsKeyboardFocused && !confirmation.IsVisible, "迟到结果保留当前控件焦点");
            SaveScreenshot(surface, "clear-history-check-focus-kept");

            var second = await StartCheckAsync();
            tabs.SelectedIndex = 1;
            tabs.SelectedIndex = 0;
            Require(second.Token.IsCancellationRequested, "切页后旧查询保持取消");
            var current = await StartCheckAsync();
            second.Result.SetException(new IOException("测试迟到的读取错误。"));
            await settings.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ContextIdle);
            Require(!status.IsVisible && !confirmation.IsVisible && !current.Token.IsCancellationRequested,
                "旧错误不覆盖当前设置页或中断新查询");
            current.Result.SetResult(true);
            var cancel = (Button)settings.FindName("CancelButton");
            await WaitUntilAsync(() => confirmation.IsVisible && cancel.IsKeyboardFocused);
            SaveScreenshot(surface, "clear-history-check-current-sheet");
            SendChord(0x1b);
            await WaitUntilAsync(() => !confirmation.IsVisible && clear.IsKeyboardFocused);
        }
        finally { settings.Close(); }
    }

    private static async Task VerifyAutomaticRetentionAsync(Application application)
    {
        var directory = Directory.CreateTempSubdirectory("pasto-automatic-retention-");
        AppController? controller = null;
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            var group = await repository.CreateGroupAsync("自动清理对照");
            var expired = await SaveAsync("过期未分组卡片");
            var retained = await SaveAsync("过期已分组卡片");
            await repository.AssignGroupAsync(retained, group.Id);
            var original = await SaveAsync("原剪贴板卡片");
            Age(expired, retained);
            new WindowsPreferences { HistoryDays = 1 }.Save(Path.Combine(directory.FullName, "settings.json"));
            controller = new AppController(application, directory.FullName, allowLaunchAtLogin: false);
            await controller.StartAsync();
            var panel = application.Windows.OfType<PanelWindow>().Single();
            var list = (ListBox)panel.FindName("_cards");
            var slide = (TranslateTransform)((FrameworkElement)panel.Content).RenderTransform;
            IEnumerable<long> Order() => list.Items.Cast<CardSlot>().Select(slot => slot.Entry.Id);
            SendChord(0x10, 0x12, 0x56);
            await WaitUntilAsync(() => panel.IsPanelOpen && slide.Y == 0 && Order().SequenceEqual([original, retained]));
            Require(await repository.ReadEntryAsync(expired) is null &&
                await repository.ReadEntryAsync(retained) is { IsInHistory: true, GroupId: var owner } && owner == group.Id,
                "启动清理仅移除过期未分组卡片");
            SaveScreenshot(panel, "auto-retention-startup");

            var agedAfterStartup = await SaveAsync("过期未分组卡片");
            Age(agedAfterStartup);
            panel.QueueCaptureRefresh();
            await WaitUntilAsync(() => Order().SequenceEqual([original, retained, agedAfterStartup]));
            SaveScreenshot(panel, "auto-retention-capture-before");
            const string incoming = "新复制卡片";
            var captureFrame = await MeasureFrameAsync(() => Clipboard.SetText(incoming), () =>
                list.Items.Count == 3 && FirstCardShows(list, incoming) && Order().Skip(1).SequenceEqual([original, retained]));
            Require(await repository.ReadEntryAsync(agedAfterStartup) is null && panel.IsPanelOpen && list.IsKeyboardFocusWithin,
                "普通复制在同次刷新置顶新卡片并移除过期项");
            SaveScreenshot(panel, "auto-retention-capture-after");
            Console.WriteLine(FormattableString.Invariant($"Clipboard write to WPF frame including retention: {captureFrame:F2} ms"));

            Task<long> SaveAsync(string text) => repository.SaveAsync(new(ClipboardKind.Text, text, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(text) }));

            void Age(long old, long? grouped = null)
            {
                using var connection = new SqliteConnection($"Data Source={Path.Combine(directory.FullName, "history.db")};Pooling=False");
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = "UPDATE items SET copied_at = $time + CASE WHEN id = $grouped THEN 1000 ELSE 0 END WHERE id IN ($old, $grouped)";
                command.Parameters.AddWithValue("$time", DateTimeOffset.UtcNow.AddDays(-2).ToUnixTimeMilliseconds());
                command.Parameters.AddWithValue("$old", old);
                command.Parameters.AddWithValue("$grouped", (object?)grouped ?? DBNull.Value);
                command.ExecuteNonQuery();
            }
        }
        finally
        {
            if (controller is not null) await controller.ExitAsync();
            directory.Delete(recursive: true);
        }
    }

    private static async Task VerifyClosedPanelCaptureAsync(Application application)
    {
        const string existing = "关闭期间已存在文本";
        const string incoming = "关闭期间新复制文本";
        var directory = Path.Combine(Path.GetTempPath(), "pasto-closed-capture-" + Guid.NewGuid().ToString("N"));
        AppController? controller = null;
        try
        {
            await using var repository = new ClipboardRepository(directory);
            var group = await repository.CreateGroupAsync("关闭复制对照");
            const string groupText = "关闭前的分组卡片";
            await repository.SaveAsync(new(ClipboardKind.Text, groupText, "合成数据",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(groupText) }), group.Id);
            controller = new AppController(application, directory, allowLaunchAtLogin: false);
            await controller.StartAsync();
            var panel = application.Windows.OfType<PanelWindow>().Single();
            var cards = (ListBox)panel.FindName("_cards");
            var search = (TextBox)panel.FindName("_search");
            var history = (Button)panel.FindName("HistoryTab");
            var searchToolbar = (FrameworkElement)panel.FindName("SearchToolbar");
            var slide = (TranslateTransform)((FrameworkElement)panel.Content).RenderTransform;
            Clipboard.SetText(existing);
            await WaitUntilAsync(async () => (await repository.SearchAsync(existing)).Items.Count == 1);
            var initial = (await repository.SearchAsync(existing)).Items.Single();

            async Task OpenAsync()
            {
                SendChord(0x10, 0x12, 0x56);
                await WaitUntilAsync(() => panel.IsPanelOpen && slide.Y == 0);
            }
            async Task CloseAsync()
            {
                SendChord(0x10, 0x12, 0x56);
                await WaitUntilAsync(() => !panel.IsVisible);
            }
            async Task StartSearchAsync()
            {
                SendChord(0x11, 0x46);
                await WaitUntilAsync(() => search.IsKeyboardFocusWithin);
                search.Text = existing;
                await WaitUntilAsync(() => FirstCardShows(cards, existing));
            }

            await OpenAsync();
            var groupTab = Descendants<Button>(panel).Single(button => Equals(button.Tag, group.Id));
            groupTab.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => Selector.GetIsSelected(groupTab) && FirstCardShows(cards, groupText));
            SaveScreenshot(panel, "closed-capture-group");
            await CloseAsync();
            Clipboard.SetText(existing);
            await WaitUntilAsync(async () =>
                (await repository.SearchAsync(existing)).Items is [var repeated] && repeated.Id == initial.Id &&
                repeated.CopiedAt > initial.CopiedAt);
            await OpenAsync();
            if (!Selector.GetIsSelected(groupTab) || !FirstCardShows(cards, groupText))
                throw new InvalidOperationException("A repeated capture left the previous group.");
            SaveScreenshot(panel, "closed-capture-duplicate");

            await StartSearchAsync();
            await CloseAsync();
            Clipboard.SetText(incoming);
            await WaitUntilAsync(async () => (await repository.SearchAsync(incoming)).Items.Count == 1);
            await Task.Delay(TimeSpan.FromSeconds(10.25));
            await OpenAsync();
            if (!Selector.GetIsSelected(history) || search.Text != existing || !search.IsKeyboardFocusWithin ||
                !FirstCardShows(cards, existing))
                throw new InvalidOperationException("A new capture did not switch to history while keeping the search.");
            SaveScreenshot(panel, "closed-capture-search-kept");
            SendChord(0x1B);
            await WaitUntilAsync(() => FirstCardShows(cards, incoming) && searchToolbar.Visibility == Visibility.Collapsed);
            SaveScreenshot(panel, "closed-capture-history");

            groupTab.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => Selector.GetIsSelected(groupTab) && FirstCardShows(cards, groupText));
            await StartSearchAsync();
            await CloseAsync();
            await OpenAsync();
            if (search.Text != existing || !search.IsKeyboardFocusWithin)
                throw new InvalidOperationException("A quick reopen did not preserve the search.");
            await CloseAsync();
            await Task.Delay(TimeSpan.FromSeconds(10.25));
            await OpenAsync();
            await WaitUntilAsync(() => Selector.GetIsSelected(groupTab) && FirstCardShows(cards, groupText));
            if (search.Text.Length != 0 || searchToolbar.Visibility != Visibility.Collapsed)
                throw new InvalidOperationException("An idle closed search did not clear.");
            SaveScreenshot(panel, "closed-search-expired");
            Console.WriteLine("Closed capture and idle search verified with actual clipboard updates and hotkeys.");
        }
        finally
        {
            if (controller is not null) await controller.ExitAsync();
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }
}
