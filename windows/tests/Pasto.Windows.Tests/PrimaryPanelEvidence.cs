using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Data.Sqlite;
using Pasto.Core;
using Pasto.Windows;
using CaptureBitmap = System.Drawing.Bitmap;
using CaptureImageFormat = System.Drawing.Imaging.ImageFormat;
using CapturePixelFormat = System.Drawing.Imaging.PixelFormat;

internal static partial class Program
{
    private static readonly (string Name, int Index, int Light, int Dark)[] ReferenceGroupPalette = [
        ("红", 0, 0xFF383C, 0xFF4245), ("橙", 3, 0xFF8D28, 0xFF9230), ("黄", 6, 0xF2B600, 0xF2B600),
        ("绿", 2, 0x34C759, 0x30D158), ("蓝", 1, 0x0088FF, 0x0091FF), ("紫", 4, 0xCB30E0, 0xDB34F2),
        ("粉", 5, 0xFF2D55, 0xFF375F), ("灰", 7, 0x8E8E93, 0x98989D)
    ];

    private static async Task VerifyPrimaryPanelAsync(string scenario)
    {
        var directory = Directory.CreateTempSubdirectory("pasto-primary-panel-");
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            if (scenario == "history-drop-retention")
                await VerifyPrimaryHistoryDropRetentionAsync(repository, directory.FullName);
            else await VerifyPrimaryPanelAsync(scenario, repository, directory.FullName);
        }
        finally { directory.Delete(recursive: true); }
    }

    private static async Task VerifyPrimaryPanelAsync(string scenario, ClipboardRepository repository, string directory)
    {
        if (scenario == "history-drop")
        {
            await VerifyPrimaryHistoryDropAsync(repository);
            return;
        }
        var recolor = scenario == "group-recolor";
        var first = await SaveAsync(scenario switch
        {
            "group-recolor" => "同一张卡片 · 独立预览",
            "group-drop" => "拖入对照 A",
            _ => "标签对照 · 第一张卡片"
        });
        var second = await SaveAsync(scenario switch
        {
            "group-recolor" => "同一张卡片 · 附着预览",
            "preview-membership" => "编辑后仍是同一卡片",
            "group-drop" => "拖入对照 B",
            _ => "标签对照 · 第二张卡片"
        });
        if (recolor)
        {
            var group = await repository.CreateGroupAsync("改色对照");
            await repository.SetGroupColorAsync(group.Id, 0);
            await repository.AssignGroupsAsync([first, second], group.Id);
        }
        if (scenario == "group-keys")
        {
            var saved = await repository.CreateGroupAsync("对照分组");
            await repository.AssignGroupAsync(second, saved.Id);
        }
        if (scenario is "group-color" or "group-palette")
        {
            foreach (var (name, color, _, _) in ReferenceGroupPalette)
            {
                if (color == 4 && scenario == "group-color") continue;
                var group = await repository.CreateGroupAsync(name);
                await repository.SetGroupColorAsync(group.Id, color);
                if (color == 4) await repository.AssignGroupAsync(second, group.Id);
            }
        }
        if (scenario == "group-menu") await repository.CreateGroupAsync("菜单对照");
        if (scenario == "tab-shades") await repository.CreateGroupAsync("对照分组");
        if (scenario == "history-tab-menu")
        {
            var group = await repository.CreateGroupAsync("保留分组");
            await repository.AssignGroupAsync(second, group.Id);
        }
        if (scenario == "group-drop")
        {
            var target = await repository.CreateGroupAsync("拖入对照组");
            await repository.SaveAsync(new(ClipboardKind.Text, "分组原有卡片", "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes("分组原有卡片") }), target.Id);
        }
        if (scenario == "preview-membership")
        {
            var red = await repository.CreateGroupAsync("预览归类对照");
            var blue = await repository.CreateGroupAsync("第二分组");
            await repository.SetGroupColorAsync(red.Id, 0);
            await repository.SetGroupColorAsync(blue.Id, 1);
        }
        var panel = new PanelWindow(repository);
        try
        {
            var list = (ListBox)panel.FindName("_cards");
            var history = (Button)panel.FindName("HistoryTab");
            var slide = (TranslateTransform)((FrameworkElement)panel.Content).RenderTransform;
            panel.PrepareFirstOpen();
            await WaitUntilAsync(() => list.Items.Count == 2);
            if (scenario == "motion")
            {
                await VerifyPrimaryMotionAsync(panel, slide);
                return;
            }
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());

            switch (scenario)
            {
                case "group-name":
                    await WaitUntilAsync(() => slide.Y == 0 && list.IsKeyboardFocusWithin);
                    await VerifyPrimaryGroupNamesAsync(panel, list, repository, directory);
                    break;
                case "group-keys":
                    await WaitUntilAsync(() => slide.Y == 0 && list.IsKeyboardFocusWithin);
                    await VerifyPrimaryGroupKeysAsync(panel, list, history, first, second);
                    break;
                case "tab-shades":
                    await WaitUntilAsync(() => slide.Y == 0 && list.IsKeyboardFocusWithin);
                    await VerifyPrimaryTabShadesAsync(panel, list, history);
                    break;
                case "group-color":
                    await WaitUntilAsync(() => slide.Y == 0 && list.IsKeyboardFocusWithin);
                    await VerifyPrimaryGroupColorAsync(panel, repository);
                    break;
                case "group-menu":
                    await WaitUntilAsync(() => slide.Y == 0 && list.IsKeyboardFocusWithin);
                    await VerifyPrimaryGroupMenuAsync(panel, repository, second, directory);
                    break;
                case "history-tab-menu":
                    await WaitUntilAsync(() => slide.Y == 0 && list.IsKeyboardFocusWithin);
                    await VerifyPrimaryHistoryTabMenuAsync(panel, list, history, repository, first, second, directory);
                    break;
                case "group-palette":
                    await WaitUntilAsync(() => slide.Y == 0 && list.IsKeyboardFocusWithin);
                    await VerifyPrimaryGroupPaletteAsync(panel, list, second);
                    break;
                case "group-recolor":
                    await WaitUntilAsync(() => slide.Y == 0 && list.IsKeyboardFocusWithin);
                    await VerifyPrimaryGroupRecolorAsync(panel, list, repository, first);
                    break;
                case "group-drop":
                    await WaitUntilAsync(() => slide.Y == 0 && list.IsKeyboardFocusWithin);
                    await VerifyPrimaryGroupDropAsync(panel, list, history, repository, first, second);
                    break;
                case "preview-membership":
                    await WaitUntilAsync(() => slide.Y == 0 && list.IsKeyboardFocusWithin);
                    await VerifyPrimaryPreviewMembershipAsync(panel, list, repository);
                    break;
                default:
                    throw new ArgumentException("Expected group-name, group-keys, tab-shades, group-color, group-menu, group-palette, group-recolor, group-drop, history-drop, history-drop-retention, history-tab-menu, preview-membership, or motion.", nameof(scenario));
            }
        }
        finally
        {
            if (recolor)
                foreach (var window in Application.Current.Windows.OfType<CardPreviewWindow>().ToArray()) window.Close();
            panel.CloseForExit();
        }

        Task<long> SaveAsync(string value) => repository.SaveAsync(new(ClipboardKind.Text, value, "测试应用",
            new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(value) }));
    }

    private static async Task VerifyPrimaryHistoryDropRetentionAsync(ClipboardRepository repository, string directory)
    {
        var group = await repository.CreateGroupAsync("保留期限对照");
        var expired = await SaveAsync("过期未分组卡片");
        var preserved = await SaveAsync("过期已分组卡片");
        await repository.AssignGroupAsync(preserved, group.Id);
        var fresh = await SaveAsync("原剪贴板卡片");
        var restored = await SaveAsync("拖回置顶卡片", group.Id);
        using (var connection = new SqliteConnection($"Data Source={Path.Combine(directory, "history.db")};Pooling=False"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "UPDATE items SET copied_at = $past + CASE WHEN id = $preserved THEN 1000 ELSE 0 END WHERE id IN ($expired, $preserved)";
            command.Parameters.AddWithValue("$past", DateTimeOffset.UtcNow.AddDays(-1).AddSeconds(-15).ToUnixTimeMilliseconds());
            command.Parameters.AddWithValue("$expired", expired);
            command.Parameters.AddWithValue("$preserved", preserved);
            command.ExecuteNonQuery();
        }

        var panel = new PanelWindow(repository) { HistoryDays = 1 };
        try
        {
            var list = (ListBox)panel.FindName("_cards");
            var history = (Button)panel.FindName("HistoryTab");
            var slide = (TranslateTransform)((FrameworkElement)panel.Content).RenderTransform;
            var cleanupQueued = 0;
            panel.ExpiredHistoryContentQueued += () => cleanupQueued++;
            IEnumerable<long> CurrentOrder() => list.Items.Cast<CardSlot>().Select(slot => slot.Entry.Id);
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            await WaitUntilAsync(() => slide.Y == 0 && CurrentOrder().SequenceEqual([fresh, preserved, expired]));
            SaveScreenshot(panel, "history-retention-before");
            var tab = Descendants<Button>(panel).Single(button => Equals(button.Tag, group.Id));
            tab.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => CurrentOrder().SequenceEqual([restored, preserved]) &&
                list.SelectedItem is CardSlot selected && selected.Entry.Id == restored &&
                list.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem);
            var previous = (CardSlot)list.SelectedItem;
            var card = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0);
            var end = history.PointToScreen(new Point(history.ActualWidth / 2, history.ActualHeight / 2));
            long releasedAt = 0;
            var ready = new TaskCompletionSource<double>(TaskCreationOptions.RunContinuationsAsynchronously);
            void FirstFrame(object? sender, EventArgs args)
            {
                var start = Interlocked.Read(ref releasedAt);
                if (start != 0 && previous.Entry.IsInHistory && cleanupQueued == 1)
                    ready.TrySetResult(System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            }
            CompositionTarget.Rendering += FirstFrame;
            try
            {
                await DragScreenToAsync(card, end, null, beforeRelease: timestamp => Interlocked.Exchange(ref releasedAt, timestamp));
                var elapsed = await ready.Task.WaitAsync(TimeSpan.FromSeconds(6));
                Console.WriteLine(FormattableString.Invariant($"History drop with retention to WPF render: {elapsed:F2} ms"));
            }
            finally { CompositionTarget.Rendering -= FirstFrame; }
            Require(ReferenceEquals(list.SelectedItem, previous) && (await repository.ReadEntryAsync(expired)) is null,
                "拖回当次仅删除过期未分组卡片，保留源分组选区");

            history.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => CurrentOrder().SequenceEqual([restored, fresh, preserved]));
            Require(list.Items.Cast<CardSlot>().Last().Entry.GroupId == group.Id, "过期已分组卡片继续留在历史");
            SaveScreenshot(panel, "history-retention-after");
        }
        finally { panel.CloseForExit(); }

        Task<long> SaveAsync(string value, long? groupId = null) => repository.SaveAsync(new(ClipboardKind.Text, value, "测试应用",
            new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(value) }), groupId);
    }

    private static async Task VerifyPrimaryHistoryDropAsync(ClipboardRepository repository)
    {
        var group = await repository.CreateGroupAsync("拖回对照组");
        var third = await SaveAsync("分组卡片 C", group.Id);
        var second = await SaveAsync("分组卡片 B", group.Id);
        var first = await SaveAsync("分组卡片 A", group.Id);
        var previous = await SaveAsync("原剪贴板卡片", null);
        var panel = new PanelWindow(repository);
        try
        {
            var list = (ListBox)panel.FindName("_cards");
            var history = (Button)panel.FindName("HistoryTab");
            var slide = (TranslateTransform)((FrameworkElement)panel.Content).RenderTransform;
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            await WaitUntilAsync(() => slide.Y == 0 && Descendants<Button>(panel)
                .Any(button => Equals(button.Tag, group.Id) && button.ActualWidth > 0));
            var tab = Descendants<Button>(panel).Single(button => Equals(button.Tag, group.Id));
            tab.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            long[] groupOrder = [first, second, third];
            IEnumerable<long> CurrentOrder() => list.Items.Cast<CardSlot>().Select(slot => slot.Entry.Id);
            await WaitUntilAsync(() => list.IsKeyboardFocusWithin && CurrentOrder().SequenceEqual(groupOrder));
            SendChord(0x23);
            await WaitUntilAsync(() => list.SelectedItem is CardSlot slot && slot.Entry.Id == third);
            SendChord(0x10, 0x25);
            await WaitUntilAsync(() => list.SelectedItems.Count == 2 &&
                list.ItemContainerGenerator.ContainerFromIndex(2) is ListBoxItem { IsVisible: true });
            var source = list.ItemsSource;
            var selection = list.SelectedItems.Cast<CardSlot>().ToArray();
            var scroller = Descendants<ScrollViewer>(list).First();
            var offset = scroller.HorizontalOffset;
            SaveScreenshot(panel, "history-drop-group-before");
            var card = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(2);
            var end = history.PointToScreen(new Point(history.ActualWidth / 2, history.ActualHeight / 2));
            long releasedAt = 0;
            var ready = new TaskCompletionSource<double>(TaskCreationOptions.RunContinuationsAsynchronously);
            void FirstFrame(object? sender, EventArgs args)
            {
                var start = Interlocked.Read(ref releasedAt);
                if (start != 0 && selection.All(slot => slot.Entry.IsInHistory))
                    ready.TrySetResult(System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            }
            CompositionTarget.Rendering += FirstFrame;
            try
            {
                await DragScreenToAsync(card, end, () =>
                {
                    Require(PanelWindow.GetIsTabDropTarget(history), "拖回剪贴板时高亮目标标签");
                    SaveScreenshot(panel, "history-drop-target");
                    return Task.CompletedTask;
                }, beforeRelease: timestamp => Interlocked.Exchange(ref releasedAt, timestamp));
                var elapsed = await ready.Task.WaitAsync(TimeSpan.FromSeconds(6));
                Console.WriteLine(FormattableString.Invariant($"History drop release to WPF render: {elapsed:F2} ms"));
            }
            finally { CompositionTarget.Rendering -= FirstFrame; }
            Require(ReferenceEquals(source, list.ItemsSource) && CurrentOrder().SequenceEqual(groupOrder) &&
                list.SelectedItems.Cast<CardSlot>().SequenceEqual(selection) && list.IsKeyboardFocusWithin &&
                Math.Abs(scroller.HorizontalOffset - offset) < 0.5, "拖回后保留分组列表、顺序、选区、焦点和滚动位置");
            SaveScreenshot(panel, "history-drop-group-after");

            history.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => CurrentOrder().SequenceEqual([third, second, previous]));
            Require(list.Items.Cast<CardSlot>().Take(2).All(slot => slot.Entry.GroupId == group.Id),
                "按拖放顺序置顶并保留原分组");
            SaveScreenshot(panel, "history-drop-history-after");
        }
        finally { panel.CloseForExit(); }

        Task<long> SaveAsync(string value, long? groupId) => repository.SaveAsync(new(ClipboardKind.Text, value, "测试应用",
            new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(value) }), groupId);
    }

    private static async Task VerifyPrimaryGroupDropAsync(PanelWindow panel, ListBox list, Button history,
        ClipboardRepository repository, long first, long second)
    {
        var target = (await repository.ReadGroupsAsync()).Single();
        var original = (await repository.SearchAsync("", groupId: target.Id)).Items.Single().Id;
        await WaitUntilAsync(() => Descendants<Button>(panel).Any(button => Equals(button.Tag, target.Id) && button.ActualWidth > 0));
        var tab = Descendants<Button>(panel).Single(button => Equals(button.Tag, target.Id));
        tab.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await WaitUntilAsync(() => list.Items.Cast<CardSlot>().Select(slot => slot.Entry.Id).SequenceEqual([original]));
        SaveScreenshot(panel, "group-drop-before");

        history.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await WaitUntilAsync(() => list.IsKeyboardFocusWithin && list.SelectedItem is CardSlot selected && selected.Entry.Id == second);
        panel.ShowStandaloneCardPreview(list.Items.Cast<CardSlot>().Single(slot => slot.Entry.Id == first).Entry);
        var preview = Application.Current.Windows.OfType<CardPreviewWindow>().Single();
        var body = (ContentControl)preview.FindName("PreviewBody");
        var button = (PreviewGroupButton)preview.FindName("PreviewGroup");
        var dot = Descendants<System.Windows.Shapes.Ellipse>(button).Single();
        await WaitUntilAsync(() => preview.IsVisible && body.Content is not null && !panel.IsVisible);
        preview.Left = SystemParameters.WorkArea.Left + 4;
        preview.Top = Math.Max(SystemParameters.WorkArea.Top, panel.Top - preview.ActualHeight - 4);
        var content = body.Content;
        SaveScreenshot(preview.Surface, "group-drop-preview-before");
        panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
        var slide = (TranslateTransform)((FrameworkElement)panel.Content).RenderTransform;
        await WaitUntilAsync(() => slide.Y == 0 && list.IsKeyboardFocusWithin &&
            list.SelectedItem is CardSlot selected && selected.Entry.Id == second && tab.IsArrangeValid);
        SendChord(0x10, 0x27);
        await WaitUntilAsync(() => list.SelectedItems.Count == 2);
        var source = list.ItemsSource;
        var selectedSlots = list.SelectedItems.Cast<CardSlot>().ToArray();
        var card = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0);
        var end = tab.PointToScreen(new Point(tab.ActualWidth / 2, tab.ActualHeight / 2));
        var ready = new TaskCompletionSource<double>(TaskCreationOptions.RunContinuationsAsynchronously);
        long releasedAt = 0;
        void CaptureFirstFrame(object? sender, EventArgs args)
        {
            var start = Interlocked.Read(ref releasedAt);
            if (start != 0 && list.Items.Cast<CardSlot>().Count(slot => slot.Entry.GroupId == target.Id) == 2 &&
                ReferenceEquals(dot.Fill, panel.GroupColor(target.ColorIndex)))
                ready.TrySetResult(System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        }
        CompositionTarget.Rendering += CaptureFirstFrame;
        try
        {
            await DragScreenToAsync(card, end, () =>
            {
                Require(PanelWindow.GetIsTabDropTarget(tab), "拖住两张卡片时目标标签高亮");
                SaveScreenshot(panel, "group-drop-target");
                return Task.CompletedTask;
            }, beforeRelease: timestamp => Interlocked.Exchange(ref releasedAt, timestamp));
            var elapsed = await ready.Task.WaitAsync(TimeSpan.FromSeconds(6));
            Console.WriteLine(FormattableString.Invariant($"Group drop release to WPF render: {elapsed:F2} ms"));
        }
        finally { CompositionTarget.Rendering -= CaptureFirstFrame; }
        Require(list.Items.Cast<CardSlot>().Select(slot => slot.Entry.Id).SequenceEqual([second, first]) &&
            ReferenceEquals(source, list.ItemsSource) && list.SelectedItems.Cast<CardSlot>().SequenceEqual(selectedSlots) &&
            list.IsKeyboardFocusWithin, "保留历史列表、两项选择和卡片区焦点");
        Require(preview.IsVisible && ReferenceEquals(body.Content, content),
            "独立预览保持原窗口和正文，只更新分组色点");
        SaveScreenshot(preview.Surface, "group-drop-preview-after");

        tab.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        long[] expected = [first, second, original];
        await WaitUntilAsync(() => list.Items.Cast<CardSlot>().Select(slot => slot.Entry.Id).SequenceEqual(expected));
        SaveScreenshot(panel, "group-drop-after");
    }

    private static async Task VerifyPrimaryPreviewMembershipAsync(PanelWindow panel, ListBox list, ClipboardRepository repository)
    {
        var groups = await repository.ReadGroupsAsync();
        var red = groups.Single(group => group.ColorIndex == 0);
        var blue = groups.Single(group => group.ColorIndex == 1);
        var preview = (Popup)panel.FindName("CardPreview");
        var body = (ContentControl)panel.FindName("CardPreviewBody");
        var groupButton = (PreviewGroupButton)panel.FindName("CardPreviewGroup");
        var dot = Descendants<System.Windows.Shapes.Ellipse>(groupButton).Single();
        var surface = (FrameworkElement)panel.FindName("CardPreviewSurface");
        var selected = (CardSlot)list.SelectedItem!;
        var source = list.ItemsSource;
        SendChord(0x20);
        await WaitUntilAsync(() => preview.IsOpen && groupButton.IsVisible && body.Content is not null);
        var content = body.Content;
        SaveScreenshot(surface, "primary-preview-membership-unpinned");

        foreach (var (option, target, step) in new (string, ClipboardGroup?, string)[]
        {
            (red.Name, red, "red"), (blue.Name, blue, "blue"), ("取消固定", null, "cleared")
        })
        {
            ClickScreen(groupButton.PointToScreen(new Point(groupButton.ActualWidth / 2, groupButton.ActualHeight / 2)));
            await WaitUntilAsync(() => groupButton.ContextMenu is { IsOpen: true, IsVisible: true });
            var menu = groupButton.ContextMenu!;
            var change = menu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, option));
            var frame = await MeasureFrameAsync(
                () => ClickScreen(change.PointToScreen(new Point(change.ActualWidth / 2, change.ActualHeight / 2))),
                () => !menu.IsOpen && selected.Entry.GroupId == target?.Id &&
                    ReferenceEquals(dot.Fill, panel.GroupColor(target?.ColorIndex)));
            var persisted = await repository.ReadEntryAsync(selected.Entry.Id);
            Require(preview.IsOpen && persisted is { IsInHistory: true } && persisted.GroupId == target?.Id &&
                ReferenceEquals(list.ItemsSource, source) && ReferenceEquals(list.SelectedItem, selected) &&
                ReferenceEquals(body.Content, content), "历史预览原地更换分组，保留同一正文、列表和选区");
            SaveScreenshot(surface, $"primary-preview-membership-{step}");
            Console.WriteLine(FormattableString.Invariant($"preview membership {step}: WPF frame {frame:F2} ms"));
        }
    }

    private static async Task VerifyPrimaryGroupNamesAsync(PanelWindow panel, ListBox list, ClipboardRepository repository,
        string directory)
    {
        var add = (Button)panel.FindName("CreateGroupButton");
        var viewport = (ScrollViewer)panel.FindName("GroupViewport");
        TextBox? Editor() => Descendants<TextBox>(panel).FirstOrDefault(editor => editor.Name == "GroupNameEditor");
        Button? Group(string title) => Descendants<Button>(panel).FirstOrDefault(tab => AutomationProperties.GetName(tab) == title);
        bool EditingOutlineFitsViewport()
        {
            var clip = Descendants<ScrollContentPresenter>(viewport).First();
            var ring = Descendants<Border>(viewport).Single(border => border.Name == "GroupEditingRing");
            var origin = ring.TranslatePoint(new Point(), clip);
            return ring.ActualWidth > 0 && origin.X >= -0.5 && origin.X + ring.ActualWidth <= clip.ActualWidth + 0.5;
        }
        foreach (var (title, suffix, commit) in new (string, string, Action)[]
        {
            ("回车标签", "enter", () => SendChord(0x0d)),
            ("点空白标签", "outside", () => ClickScreen(panel.PointToScreen(new Point(24, 12))))
        })
        {
            double editFrame = 0;
            double saveFrame = 0;
            await WhilePanelStorageLockedAsync(directory, async () =>
            {
                editFrame = await MeasureFrameAsync(
                    () => ClickScreen(add.PointToScreen(new Point(3, 3))),
                    () => Editor()?.IsKeyboardFocusWithin == true);
                SendUnicodeText(title);
                await WaitUntilAsync(() => Editor()?.Text == title);
                await WaitUntilAsync(EditingOutlineFitsViewport);
                SaveScreenshot(panel, $"primary-group-name-{suffix}-editing");
                saveFrame = await MeasureFrameAsync(commit, () => Editor() is null && Group(title) is { IsEnabled: false });
            });
            await WaitUntilAsync(() => Group(title) is { IsEnabled: true });
            await WaitUntilAsync(async () => (await repository.ReadGroupsAsync()).Any(group => group.Name == title));
            SaveScreenshot(panel, $"primary-group-name-{suffix}-saved");
            Console.WriteLine(FormattableString.Invariant($"{suffix}: editor ready {editFrame:F2} ms, commit frame {saveFrame:F2} ms"));
        }

        const string original = "回车标签";
        async Task OpenNameAsync()
        {
            var title = Descendants<TextBlock>(Group(original)!).Single(block => block.Text == original);
            var point = title.PointToScreen(new Point(title.ActualWidth / 2, title.ActualHeight / 2));
            var frame = await MeasureFrameAsync(() => { ClickScreen(point); ClickScreen(point); },
                () => Editor() is { IsKeyboardFocusWithin: true } editor && editor.SelectedText == original);
            await WaitUntilAsync(EditingOutlineFitsViewport);
            Console.WriteLine(FormattableString.Invariant($"double click: title editor frame {frame:F2} ms"));
        }

        var originalTitle = Descendants<TextBlock>(Group(original)!).Single(block => block.Text == original);
        ClickScreen(originalTitle.PointToScreen(new Point(originalTitle.ActualWidth / 2, originalTitle.ActualHeight / 2)));
        await WaitUntilAsync(() => Selector.GetIsSelected(Group(original)!) && list.Items.Count == 0 && list.IsKeyboardFocusWithin);
        Require(Editor() is null, "单击标题只选中分组");
        SaveScreenshot(panel, "primary-group-name-double-click-selected");
        await Task.Delay(TimeSpan.FromMilliseconds(System.Windows.Forms.SystemInformation.DoubleClickTime));
        await OpenNameAsync();
        SaveScreenshot(panel, "primary-group-name-double-click-editing");
        SendUnicodeText("这次不保存");
        await WaitUntilAsync(() => Editor()?.Text == "这次不保存");
        SendChord(0x1b);
        await WaitUntilAsync(() => Editor() is null && Group(original) is { } tab && Selector.GetIsSelected(tab) && list.IsKeyboardFocusWithin);
        Require((await repository.ReadGroupsAsync()).Any(group => group.Name == original), "Esc 保留原分组名");
        SaveScreenshot(panel, "primary-group-name-double-click-canceled");

        await Task.Delay(TimeSpan.FromMilliseconds(System.Windows.Forms.SystemInformation.DoubleClickTime));
        await OpenNameAsync();
        SendUnicodeText("双击修改后");
        await WaitUntilAsync(() => Editor()?.Text == "双击修改后");
        SendChord(0x0d);
        await WaitUntilAsync(() => Editor() is null && Group("双击修改后") is { } tab && Selector.GetIsSelected(tab) && list.IsKeyboardFocusWithin);
        await WaitUntilAsync(async () => (await repository.ReadGroupsAsync()).Any(group => group.Name == "双击修改后"));
        SaveScreenshot(panel, "primary-group-name-double-click-saved");
    }

    private static async Task VerifyPrimaryGroupColorAsync(PanelWindow panel, ClipboardRepository repository)
    {
        var add = (Button)panel.FindName("CreateGroupButton");
        var tabs = (Panel)panel.FindName("GroupTabs");
        TextBox? Editor() => Descendants<TextBox>(tabs).FirstOrDefault(editor => editor.Name == "GroupNameEditor");
        await WaitUntilAsync(() => tabs.Children.OfType<Button>().Count(tab => tab.DataContext is ClipboardGroup) == 7 &&
            add.IsVisible && add.ActualWidth > 0);
        SaveScreenshot(panel, "primary-group-color-before");
        var ready = await MeasureFrameAsync(
            () => ClickScreen(add.PointToScreen(new Point(add.ActualWidth / 2, add.ActualHeight / 2))),
            () => Editor()?.IsKeyboardFocusWithin == true);
        SendUnicodeText("新组");
        await WaitUntilAsync(() => Editor()?.Text == "新组");
        SendChord(0x0d);
        Button? CreatedTab() => Descendants<Button>(tabs).FirstOrDefault(tab => AutomationProperties.GetName(tab) == "新组");
        await WaitUntilAsync(() => Editor() is null && CreatedTab() is not null);
        await WaitUntilAsync(async () => (await repository.ReadGroupsAsync()).Any(group => group.Name == "新组" && group.ColorIndex == 4));
        Require(ReferenceEquals(Descendants<System.Windows.Shapes.Ellipse>(CreatedTab()!).Single().Fill, panel.GroupColor(4)),
            "新分组标签显示唯一空出的紫色");
        SaveScreenshot(panel, "primary-group-color-after");
        Console.WriteLine(FormattableString.Invariant($"unused group color: editor frame {ready:F2} ms"));
    }

    private static async Task VerifyPrimaryGroupMenuAsync(PanelWindow panel, ClipboardRepository repository, long card,
        string directory)
    {
        var group = (await repository.ReadGroupsAsync()).Single();
        Button? GroupTab() => Descendants<Button>(panel).FirstOrDefault(button => Equals(button.Tag, group.Id));
        await WaitUntilAsync(() => GroupTab() is { ActualWidth: > 0 });
        var tab = GroupTab()!;
        var menu = tab.ContextMenu!;
        var delete = (MenuItem)menu.Items[1];
        string? openingLabel = null;
        menu.Opened += (_, _) => openingLabel = (string)delete.Header;
        var confirmation = (Grid)panel.FindName("DeleteConfirmation");
        async Task OpenAsync(string label, Action input, string screenshot)
        {
            openingLabel = null;
            var ready = await MeasureFrameAsync(input, () => menu.IsOpen && menu.IsVisible && menu.ActualHeight > 0);
            Require(openingLabel == label, $"菜单打开首帧显示{label}");
            Require(Near(menu.ActualWidth, 102) && Near(menu.ActualHeight, 93) &&
                menu.Items.OfType<MenuItem>().All(row => Near(row.ActualHeight, 24)),
                "分组菜单为 102 × 93 点，每行 24 点");
            SaveScreenshot(menu, screenshot);
            Console.WriteLine(FormattableString.Invariant($"{screenshot}: menu frame {ready:F2} ms"));
        }
        void RightClick() =>
            ClickScreen(tab.PointToScreen(new Point(tab.ActualWidth / 2, tab.ActualHeight / 2)), rightButton: true);
        void ClickDelete() =>
            ClickScreen(delete.PointToScreen(new Point(delete.ActualWidth / 2, delete.ActualHeight / 2)));

        await WhilePanelStorageLockedAsync(directory, () => OpenAsync("删除", RightClick, "primary-group-menu-empty"));
        await repository.AssignGroupAsync(card, group.Id);
        ClickDelete();
        await WaitUntilAsync(() => !menu.IsOpen && confirmation.IsVisible);
        Require((await repository.ReadEntryAsync(card))?.GroupId == group.Id, "菜单打开后移入的卡片等待确认");
        SaveScreenshot(panel, "primary-group-menu-confirm");
        SendChord(0x1b);
        await WaitUntilAsync(() => !confirmation.IsVisible);

        tab.Focus();
        await OpenAsync("删除…", () => SendChord(0x10, 0x79), "primary-group-menu-populated");
        var colors = (MenuItem)menu.Items[3];
        colors.IsSubmenuOpen = true;
        var popup = (Popup)colors.Template.FindName("PART_Popup", colors);
        await WaitUntilAsync(() => popup.IsOpen && popup.Child is Border { ActualHeight: > 0 });
        var surface = (Border)popup.Child;
        Require(Near(surface.ActualWidth, 84) && Near(surface.ActualHeight, 202) &&
            surface.CornerRadius.TopLeft == 10, "颜色子菜单为 84 × 202 点并保留 10 点圆角");
        var colorRows = colors.Items.OfType<MenuItem>().ToArray();
        Require(colorRows.Length == 8 && colorRows.Count(row => row.IsChecked) == 1, "单一已选颜色");
        foreach (var row in colorRows)
        {
            var icon = (ContentPresenter)row.Template.FindName("Icon", row);
            Require(Near(row.ActualHeight, 24) && Near(icon.ActualWidth, 12) && Near(icon.ActualHeight, 12)
                && Near(icon.TranslatePoint(new Point(), surface).X, 24), "各行色点同列并按 12 点绘制");
        }
        SaveScreenshot(surface, "primary-group-menu-colors");
        var selectedColor = colorRows.Single(row => row.IsChecked);
        ClickScreen(selectedColor.PointToScreen(new Point(selectedColor.ActualWidth / 2, selectedColor.ActualHeight / 2)));
        await WaitUntilAsync(() => !menu.IsOpen && !popup.IsOpen);
        Require(colorRows.Count(row => row.IsChecked) == 1 && selectedColor.IsChecked &&
            (await repository.ReadGroupsAsync()).Single().ColorIndex == group.ColorIndex,
            "再次点选当前颜色会收起菜单并保留这一项的勾选");
        await repository.AssignGroupAsync(card, null);
        RightClick();
        await WaitUntilAsync(() => menu.IsOpen && menu.IsVisible && Equals(delete.Header, "删除"));
        ClickDelete();
        await WaitUntilAsync(() => GroupTab() is null);
        Require(!confirmation.IsVisible && await repository.ReadEntryAsync(card) is not null, "空分组直接删除并保留历史");

        static bool Near(double size, double expected) => Math.Abs(size - expected) <= 1;
    }

    private static async Task VerifyPrimaryHistoryTabMenuAsync(PanelWindow panel, ListBox list, Button tab,
        ClipboardRepository repository, long first, long grouped, string directory)
    {
        var menu = tab.ContextMenu;
        var rename = (MenuItem)menu.Items[0];
        var delete = (MenuItem)menu.Items[1];
        var confirmation = (Grid)panel.FindName("DeleteConfirmation");
        var confirm = (Button)panel.FindName("ConfirmDeletionButton");
        var title = (TextBlock)panel.FindName("HistoryTitle");
        var clearCount = 0;
        panel.HistoryClearRequested += async () =>
        {
            clearCount++;
            panel.ApplyHistoryClear(await repository.ClearHistoryAndQueueCleanupAsync());
        };
        static void Click(FrameworkElement element, bool right = false) =>
            ClickScreen(element.PointToScreen(new Point(element.ActualWidth / 2, element.ActualHeight / 2)), rightButton: right);

        async Task OpenAsync(bool hasItems, string screenshot)
        {
            var frame = await MeasureFrameAsync(() => Click(tab, right: true),
                () => menu.IsOpen && menu.IsVisible && menu.ActualHeight > 0);
            Require(menu.Items.OfType<MenuItem>().Where(item => item.IsVisible).Select(item => item.Header as string)
                .SequenceEqual(hasItems ? new[] { "重命名", "删除历史…" } : new[] { "重命名" }),
                "剪贴板菜单在首帧只显示当前可用的操作");
            SaveScreenshot(menu, screenshot);
            Console.WriteLine(FormattableString.Invariant($"{screenshot}: menu frame {frame:F2} ms"));
        }

        async Task<TextBox> StartRenameAsync()
        {
            Click(rename);
            TextBox? editor = null;
            await WaitUntilAsync(() => (editor = Descendants<TextBox>(panel)
                .FirstOrDefault(field => field.Name == "GroupNameEditor" && field.IsKeyboardFocusWithin)) is not null);
            Require(editor!.SelectedText == title.Text, "重命名时全选旧名称");
            return editor;
        }

        await WhilePanelStorageLockedAsync(directory, () => OpenAsync(true, "primary-history-tab-menu-populated"));
        var items = list.ItemsSource;
        var selection = list.SelectedItem;
        var editor = await StartRenameAsync();
        SaveScreenshot(panel, "primary-history-tab-menu-editing");
        editor.Text = "这次不保存";
        SendChord(0x1b);
        await WaitUntilAsync(() => tab.IsVisible && title.Text == "剪贴板");
        SaveScreenshot(panel, "primary-history-tab-menu-canceled");

        await OpenAsync(true, "primary-history-tab-menu-reopened");
        editor = await StartRenameAsync();
        editor.Text = "工作剪贴板";
        SendChord(0x0d);
        await WaitUntilAsync(async () => title.Text == "工作剪贴板" && tab.IsVisible &&
            (await repository.ReadTabsAsync()).HistoryName == title.Text);
        Require(ReferenceEquals(list.ItemsSource, items) && ReferenceEquals(list.SelectedItem, selection),
            "剪贴板名称保存不重建卡片列表或选区");
        SaveScreenshot(panel, "primary-history-tab-menu-saved");

        await OpenAsync(true, "primary-history-tab-menu-renamed");
        Click(delete);
        await WaitUntilAsync(() => confirmation.IsVisible);
        SaveScreenshot(panel, "primary-history-tab-menu-confirm");
        SendChord(0x0d);
        await WaitUntilAsync(() => !confirmation.IsVisible);
        Require(clearCount == 0 && await repository.HasHistoryAsync(), "确认表单回车取消并保留历史");

        await OpenAsync(true, "primary-history-tab-menu-before-delete");
        Click(delete);
        await WaitUntilAsync(() => confirmation.IsVisible);
        Click(confirm);
        await WaitUntilAsync(() => !confirmation.IsVisible && list.Items.Count == 0);
        Require(clearCount == 1 && await repository.ReadEntryAsync(first) is null &&
            (await repository.ReadEntryAsync(grouped))?.GroupId is not null, "清空后保留已分组项目");
        await OpenAsync(false, "primary-history-tab-menu-empty");
    }

    private static Mutex PanelStorageMutex(string directory)
    {
        var lockPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory)).ToUpperInvariant();
        var lockId = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(lockPath)));
        return new Mutex(false, "Pasto.ClipboardRepository." + lockId);
    }

    private static async Task WhilePanelStorageLockedAsync(string directory, Func<Task> verify)
    {
        using var storageLock = PanelStorageMutex(directory);
        await WaitUntilAsync(() => storageLock.WaitOne(0));
        try { await verify(); }
        finally { storageLock.ReleaseMutex(); }
    }

    private static async Task VerifyPrimaryGroupPaletteAsync(PanelWindow panel, ListBox list, long cardId)
    {
        var tabs = (Panel)panel.FindName("GroupTabs");
        var card = list.Items.OfType<CardSlot>().Single(item => item.Entry.Id == cardId);
        await WaitUntilAsync(() => tabs.Children.OfType<Button>().Count(tab => tab.DataContext is ClipboardGroup) == 8 &&
            list.ItemContainerGenerator.ContainerFromItem(card) is ListBoxItem);
        var tabDots = tabs.Children.OfType<Button>().Where(tab => tab.DataContext is ClipboardGroup).ToDictionary(
            tab => ((ClipboardGroup)tab.DataContext).ColorIndex,
            tab => Descendants<System.Windows.Shapes.Ellipse>(tab).Single());
        var header = Descendants<Border>((ListBoxItem)list.ItemContainerGenerator.ContainerFromItem(card))
            .Single(border => border.Name == "CardHeader");
        var items = list.ItemsSource;
        var selection = list.SelectedItem;
        var tab = (Button)tabs.Children.OfType<Button>().Single(control => control.DataContext is ClipboardGroup { ColorIndex: 4 });
        var menu = tab.ContextMenu!;
        ClickScreen(tab.PointToScreen(new Point(tab.ActualWidth / 2, tab.ActualHeight / 2)), rightButton: true);
        await WaitUntilAsync(() => menu.IsOpen && menu.IsVisible && menu.ActualHeight > 0);
        var colors = (MenuItem)menu.Items[3];
        colors.IsSubmenuOpen = true;
        var popup = (Popup)colors.Template.FindName("PART_Popup", colors);
        await WaitUntilAsync(() => popup.IsOpen && popup.Child is Border { ActualHeight: > 0 });
        var surface = (Border)popup.Child;
        var menuDots = colors.Items.OfType<MenuItem>().Select(row => (System.Windows.Shapes.Ellipse)row.Icon).ToArray();

        bool Matches(bool dark)
        {
            for (var row = 0; row < ReferenceGroupPalette.Length; row++)
            {
                var (_, index, light, darkRgb) = ReferenceGroupPalette[row];
                var rgb = dark ? darkRgb : light;
                if (tabDots[index].Fill is not SolidColorBrush brush ||
                    brush.Color != Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb) ||
                    !ReferenceEquals(menuDots[row].Fill, brush) ||
                    (index == 4 && !ReferenceEquals(header.Background, brush))) return false;
            }
            return ReferenceEquals(items, list.ItemsSource) && ReferenceEquals(selection, list.SelectedItem) &&
                menu.IsOpen && popup.IsOpen;
        }

        panel.ApplyPanelAppearance(false);
        await WaitUntilAsync(() => Matches(false));
        SaveScreenshot(panel, "primary-group-palette-light");
        SaveScreenshot(surface, "primary-group-palette-menu-light");
        var elapsed = await MeasureFrameAsync(() => panel.ApplyPanelAppearance(true), () => Matches(true));
        SaveScreenshot(panel, "primary-group-palette-dark");
        SaveScreenshot(surface, "primary-group-palette-menu-dark");
        Console.WriteLine(FormattableString.Invariant($"group palette restored at WPF dark frame: {elapsed:F2} ms"));
        panel.ApplyPanelAppearance(false);
        Require(Matches(false), "切回浅色时复用标签、卡头和菜单的浅色画刷");
    }

    private static async Task VerifyPrimaryGroupRecolorAsync(PanelWindow panel, ListBox list, ClipboardRepository repository, long first)
    {
        var group = (await repository.ReadGroupsAsync()).Single();
        panel.ShowStandaloneCardPreview((await repository.ReadEntryAsync(first))!);
        await WaitUntilAsync(() => Application.Current.Windows.OfType<CardPreviewWindow>().Any(window => window.IsVisible));
        var detached = Application.Current.Windows.OfType<CardPreviewWindow>().Single();
        panel.OpenOnMonitor(new System.Windows.Interop.WindowInteropHelper(detached).Handle);
        await WaitUntilAsync(() => list.IsKeyboardFocusWithin);
        Button Tab() => Descendants<Button>(panel).Single(button => Equals(button.Tag, group.Id));
        Tab().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await WaitUntilAsync(() => Selector.GetIsSelected(Tab()) && list.IsKeyboardFocusWithin &&
            list.SelectedItem is CardSlot { Entry.GroupColorIndex: 0 });
        SendChord(0x20);
        var preview = (Popup)panel.FindName("CardPreview");
        var inlineBody = (ContentControl)panel.FindName("CardPreviewBody");
        var detachedBody = (ContentControl)detached.FindName("PreviewBody");
        await WaitUntilAsync(() => preview.IsOpen && inlineBody.Content is not null && detachedBody.Content is not null);
        var inlineDot = Descendants<System.Windows.Shapes.Ellipse>((Button)panel.FindName("CardPreviewGroup")).Single();
        var detachedDot = Descendants<System.Windows.Shapes.Ellipse>((Button)detached.FindName("PreviewGroup")).Single();
        Require(ReferenceEquals(inlineDot.Fill, panel.GroupColor(0)) &&
            ReferenceEquals(detachedDot.Fill, panel.GroupColor(0)), "改色前，两种预览都显示原分组色");
        var originalItems = list.ItemsSource;
        var selected = list.SelectedItem;
        var scroll = Descendants<ScrollViewer>(list).First();
        var offset = scroll.HorizontalOffset;
        var inlineContent = inlineBody.Content;
        var detachedContent = detachedBody.Content;
        var inlineSurface = (FrameworkElement)panel.FindName("CardPreviewSurface");
        SaveScreenshot(panel, "primary-group-recolor-panel-before");
        SaveScreenshot(inlineSurface, "primary-group-recolor-preview-before");

        var tab = Tab();
        var menu = tab.ContextMenu!;
        ClickScreen(tab.PointToScreen(new Point(tab.ActualWidth / 2, tab.ActualHeight / 2)), rightButton: true);
        await WaitUntilAsync(() => menu.IsOpen && menu.IsVisible && menu.ActualHeight > 0);
        var colors = (MenuItem)menu.Items[3];
        colors.IsSubmenuOpen = true;
        var blue = colors.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "蓝色"));
        await WaitUntilAsync(() => blue.IsVisible && blue.ActualWidth > 0);
        var elapsed = await MeasureFrameAsync(
            () => ClickScreen(blue.PointToScreen(new Point(blue.ActualWidth / 2, blue.ActualHeight / 2))),
            () => list.Items.OfType<CardSlot>().All(item => item.Entry.GroupColorIndex == 1) &&
                ReferenceEquals(inlineDot.Fill, panel.GroupColor(1)) &&
                ReferenceEquals(detachedDot.Fill, panel.GroupColor(1)) && Equals(Tab().DataContext, group with { ColorIndex = 1 }));
        Require(preview.IsOpen && detached.IsVisible &&
            ReferenceEquals(inlineBody.Content, inlineContent) && ReferenceEquals(detachedBody.Content, detachedContent) &&
            ReferenceEquals(list.ItemsSource, originalItems) && ReferenceEquals(list.SelectedItem, selected) &&
            Math.Abs(scroll.HorizontalOffset - offset) < 0.5,
            "改色保留列表、选区、滚动位置和两种预览正文");
        Require((await repository.ReadGroupsAsync()).Single().ColorIndex == 1, "分组新颜色已经保存");
        SaveScreenshot(panel, "primary-group-recolor-panel-after");
        SaveScreenshot(inlineSurface, "primary-group-recolor-preview-after");
        Console.WriteLine(FormattableString.Invariant($"group recolor to prepared WPF frame {elapsed:F2} ms"));
    }

    private static async Task VerifyPrimaryGroupKeysAsync(PanelWindow panel, ListBox list, Button history, long first, long second)
    {
        Button? Group() => Descendants<Button>(panel).FirstOrDefault(button => AutomationProperties.GetName(button) == "对照分组");
        await WaitUntilAsync(() => Group() is not null);
        var group = Group()!;
        bool InGroup() => Selector.GetIsSelected(group) && list.Items.Count == 1 &&
            list.Items[0] is CardSlot card && card.Entry.Id == second;
        bool InHistory() => Selector.GetIsSelected(history) && list.Items.Count == 2 &&
            list.Items.Cast<CardSlot>().Any(card => card.Entry.Id == first);

        foreach (var (key, inGroup, suffix) in new (ushort, bool, string)[]
        {
            (0x27, true, "next"), (0x25, false, "previous"),
            (0x25, true, "wrap-previous"), (0x27, false, "wrap-next")
        })
        {
            var elapsed = await MeasureFrameAsync(() => SendChord(0x11, key), () => inGroup ? InGroup() : InHistory());
            Require(list.IsKeyboardFocusWithin, "键盘切换保留卡片区焦点");
            if (inGroup)
            {
                var card = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0);
                var header = Descendants<Border>(card).Single(border => border.Name == "CardHeader");
                var slot = Descendants<Grid>(card).Single(grid => grid.Name == "CardGroupMarkSlot");
                var mark = Descendants<System.Windows.Shapes.Ellipse>(slot).Single();
                var left = mark.TranslatePoint(new Point(), header).X;
                Require(slot.ClipToBounds && slot.ActualWidth == 12 && mark.ActualWidth == 12 &&
                    Math.Abs(header.ActualWidth - left - 4) < 0.6 && mark.StrokeThickness == 0.6 &&
                    ReferenceEquals(mark.Fill, header.Background) && mark.Stroke is SolidColorBrush,
                    "常规分组卡头显示右缘裁切的同色标记");
            }
            SaveScreenshot(panel, $"primary-group-keys-{suffix}");
            Console.WriteLine(FormattableString.Invariant($"{suffix}: selected tab and card frame {elapsed:F2} ms"));
        }

        SendChord(0x11, 0x27);
        await WaitUntilAsync(InGroup);
        SendChord(0x11, 0x46);
        var search = (TextBox)panel.FindName("_search");
        await WaitUntilAsync(() => search.IsKeyboardFocusWithin);
        SendUnicodeText("对照 第二张");
        await WaitUntilAsync(() => search.Text == "对照 第二张");
        search.SelectionStart = search.Text.Length;
        SendChord(0x11, 0x25);
        await WaitUntilAsync(() => search.CaretIndex < search.Text.Length);
        Require(Selector.GetIsSelected(group), "搜索时组合键移动文本光标并保留原分组");
        SaveScreenshot(panel, "primary-group-keys-search");
    }

    private static async Task VerifyPrimaryTabShadesAsync(PanelWindow panel, ListBox cards, Button history)
    {
        var tabs = (Panel)panel.FindName("GroupTabs");
        Button? GroupTab() => tabs.Children.OfType<Button>().FirstOrDefault(button => button.DataContext is ClipboardGroup);
        await WaitUntilAsync(() => GroupTab() is { ActualWidth: > 0 });
        var group = GroupTab()!;
        var historySurface = (Border)history.Template.FindName("Surface", history);
        var groupSurface = (Border)group.Template.FindName("Surface", group);
        static bool IsShade(Border surface, byte alpha, byte value) =>
            surface.Background is SolidColorBrush brush && (alpha == 0 ? brush.Color.A == 0 :
                brush.Color == Color.FromArgb(alpha, value, value, value));
        static void MoveTo(FrameworkElement element)
        {
            var point = element.PointToScreen(new Point(element.ActualWidth / 2, element.ActualHeight / 2));
            Require(SetCursorPos((int)point.X, (int)point.Y), "定位标签悬停");
        }

        panel.ApplyPanelAppearance(true);
        MoveTo(cards);
        await WaitUntilAsync(() => !history.IsMouseOver && !group.IsMouseOver &&
            IsShade(historySurface, 26, 255) && IsShade(groupSurface, 0, 0));
        Require(Selector.GetIsSelected(history) && cards.IsKeyboardFocusWithin &&
            Math.Abs(historySurface.CornerRadius.TopLeft - 14) <= 0.5,
            "深色剪贴板选中底色为 10% 白色，胶囊与卡片区焦点保持");
        SaveScreenshot(panel, "tab-shades-dark-selected");

        MoveTo(history);
        await WaitUntilAsync(() => history.IsMouseOver);
        Require(IsShade(historySurface, 26, 255), "已选剪贴板被悬停时仍保持选中色");
        SaveScreenshot(panel, "tab-shades-dark-selected-hover");

        var hoverFrame = await MeasureFrameAsync(() => MoveTo(group),
            () => group.IsMouseOver && IsShade(groupSurface, 13, 255));
        SaveScreenshot(panel, "tab-shades-dark-hover");
        double pressedFrame;
        try
        {
            pressedFrame = await MeasureFrameAsync(() => mouse_event(0x0002, 0, 0, 0, IntPtr.Zero),
                () => group.IsPressed && IsShade(groupSurface, 38, 255));
            Require(Selector.GetIsSelected(history) && !Selector.GetIsSelected(group), "按住时尚未切换标签");
            SaveScreenshot(panel, "tab-shades-dark-pressed");
        }
        finally { mouse_event(0x0004, 0, 0, 0, IntPtr.Zero); }
        await WaitUntilAsync(() => Selector.GetIsSelected(group) && IsShade(groupSurface, 26, 255));

        panel.ApplyPanelAppearance(false);
        await WaitUntilAsync(() => IsShade(groupSurface, 26, 0));
        Require(ReferenceEquals(group, GroupTab()) && Selector.GetIsSelected(group) &&
            ReferenceEquals(group.Template.FindName("Surface", group), groupSurface), "切换外观复用选中标签与胶囊表面");
        SaveScreenshot(panel, "tab-shades-light-selected");
        Console.WriteLine(FormattableString.Invariant($"Toolbar tab to prepared frame: hover {hoverFrame:F2} ms; press {pressedFrame:F2} ms."));
    }

    private static async Task VerifyPrimaryMotionAsync(PanelWindow panel, TranslateTransform slide)
    {
        var backdrop = Color.FromRgb(54, 57, 60);
        var desktop = new Window
        {
            WindowStyle = WindowStyle.None, WindowState = WindowState.Maximized,
            ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Background = new SolidColorBrush(backdrop)
        };
        var renderFrames = new List<(long Time, double Offset, bool Animated)>();
        TimeSpan? lastRenderingTime = null;
        void ObserveFrame(object? sender, EventArgs args)
        {
            if (args is not RenderingEventArgs frame || frame.RenderingTime == lastRenderingTime) return;
            lastRenderingTime = frame.RenderingTime;
            renderFrames.Add((Stopwatch.GetTimestamp(), slide.Y, panel.IsPanelSlideActive));
        }
        try
        {
            desktop.Show();
            var target = new WindowInteropHelper(desktop).Handle;
            var center = desktop.PointToScreen(new Point(desktop.ActualWidth / 2, desktop.ActualHeight / 2));
            await WaitUntilAsync(() => Within(CopyDesktopPixel((int)center.X, (int)center.Y), backdrop, 3));
            CompositionTarget.Rendering += ObserveFrame;
            var preparationComplete = panel.InitialLayoutPreparation.IsCompletedSuccessfully;
            var stages = new List<(string Stage, long Time)>();
            void ObserveOpen(string stage, long time) => stages.Add((stage, time));
            panel.OpenStageMeasured += ObserveOpen;
            var start = Stopwatch.GetTimestamp();
            try { panel.OpenOnMonitor(target); }
            finally { panel.OpenStageMeasured -= ObserveOpen; }
            var openReturned = Stopwatch.GetTimestamp();
            Require(NativeMethods.GetWindowRect(new WindowInteropHelper(panel).Handle, out var bounds),
                "读取面板的物理像素边界");
            var width = bounds.Right - bounds.Left;
            var height = bounds.Bottom - bounds.Top;
            var artifacts = Environment.GetEnvironmentVariable("PASTO_SCREENSHOT_DIR");
            if (!string.IsNullOrWhiteSpace(artifacts)) Directory.CreateDirectory(artifacts);
            using var column = new CaptureBitmap(1, height, CapturePixelFormat.Format24bppRgb);
            using var frame = new CaptureBitmap(width, height, CapturePixelFormat.Format24bppRgb);
            var missingFrames = new List<string>();

            double VisibleFraction(CaptureBitmap bitmap)
            {
                var y = 0;
                while (y < height && Within(bitmap.GetPixel(bitmap.Width / 2, y), backdrop, 3)) y++;
                return (height - y) / (double)height;
            }

            double ProbeDesktop()
            {
                CopyDesktop(bounds.Left + width / 2, bounds.Top, column);
                return VisibleFraction(column);
            }

            async Task CaptureAsync(string key, double min, double max, long input, bool opening,
                Task<(double Fraction, long Time)>? reversal = null, TaskCompletionSource? captureReady = null)
            {
                // Test the pixels from the same full frame that will be saved. A second
                // desktop copy after a point probe can already belong to the next frame.
                var observed = await Task.Run(async () =>
                {
                    var samples = new List<(long Time, double Fraction)>();
                    var captureStarted = Stopwatch.GetTimestamp();
                    var lowest = 1.0;
                    var firstCopy = true;
                    do
                    {
                        var copyStarted = Stopwatch.GetTimestamp();
                        CopyDesktop(bounds.Left, bounds.Top, frame);
                        var time = Stopwatch.GetTimestamp();
                        var fraction = VisibleFraction(frame);
                        captureReady?.TrySetResult();
                        if (firstCopy && key == "primary-motion-open")
                        {
                            firstCopy = false;
                            Console.WriteLine(FormattableString.Invariant(
                                $"primary-motion-open first copy: after-request={Stopwatch.GetElapsedTime(input, copyStarted).TotalMilliseconds:F2} ms, desktop-copy={Stopwatch.GetElapsedTime(copyStarted, time).TotalMilliseconds:F2} ms"));
                        }
                        if (samples.Count == 0 || fraction != samples[^1].Fraction) samples.Add((time, fraction));
                        var rangeStart = min;
                        var startTime = input;
                        var reversing = reversal is null;
                        if (reversal is { IsCompletedSuccessfully: true })
                        {
                            var turn = reversal.Result;
                            startTime = turn.Time;
                            rangeStart = Math.Max(turn.Fraction, lowest) + 0.02;
                            reversing = time >= turn.Time && rangeStart <= max && fraction > lowest;
                        }
                        if (reversing && fraction >= rangeStart && fraction <= max)
                        {
                            if (!string.IsNullOrWhiteSpace(artifacts))
                                frame.Save(Path.Combine(artifacts, key + ".png"), CaptureImageFormat.Png);
                            Console.WriteLine(FormattableString.Invariant(
                                $"{key}: desktop visible {fraction:P1}, sample elapsed {Stopwatch.GetElapsedTime(startTime, time).TotalMilliseconds:F2} ms"));
                            return null;
                        }
                        if (reversing && (opening ? fraction > max : fraction < min)) break;
                        lowest = Math.Min(lowest, fraction);
                        await Task.Delay(4).ConfigureAwait(false);
                    } while (Stopwatch.GetElapsedTime(captureStarted) < TimeSpan.FromSeconds(2));
                    return samples;
                });
                if (observed is not null) ReportMissingFrame(key, input, observed);
            }

            void ReportMissingFrame(string key, long input, IEnumerable<(long Time, double Fraction)> observed)
            {
                missingFrames.Add(key);
                var renderSamples = renderFrames.Where(sample => sample.Time >= input && sample.Animated)
                    .Select(sample => FormattableString.Invariant(
                        $"{Stopwatch.GetElapsedTime(input, sample.Time).TotalMilliseconds:F1}ms/{sample.Offset:F1}dip"));
                var desktopSamples = observed.Select(sample => FormattableString.Invariant(
                    $"{Stopwatch.GetElapsedTime(input, sample.Time).TotalMilliseconds:F1}ms/{sample.Fraction:P1}"));
                Console.WriteLine($"{key}: desktop frames [{string.Join(", ", desktopSamples)}]; animated render frames [{string.Join(", ", renderSamples)}]");
            }

            await CaptureAsync("primary-motion-open", 0.15, 0.85, start, opening: true);
            WritePanelOpenStages($"direct panel (initial-preparation-complete={preparationComplete})", stages);
            await WaitUntilAsync(async () => panel.IsPanelOpen && slide.Y == 0 && !panel.IsPanelSlideActive &&
                await Task.Run(ProbeDesktop) >= 0.99);
            var firstMovedFrame = renderFrames.FirstOrDefault(sample =>
                sample.Time >= start && sample.Animated && sample.Offset < panel.ActualHeight - 0.5);
            Console.WriteLine(FormattableString.Invariant(
                $"primary-motion-open stages: open-call={Stopwatch.GetElapsedTime(start, openReturned).TotalMilliseconds:F2} ms, first-moving-prepared-frame={(firstMovedFrame.Time == 0 ? "none" : Stopwatch.GetElapsedTime(start, firstMovedFrame.Time).TotalMilliseconds.ToString("F2", System.Globalization.CultureInfo.InvariantCulture))} ms"));
            start = Stopwatch.GetTimestamp();
            SendChord(0x1b);
            await CaptureAsync("primary-motion-close", 0.15, 0.85, start, opening: false);
            await WaitUntilAsync(async () => !panel.IsVisible && await Task.Run(ProbeDesktop) == 0);
            panel.OpenOnMonitor(target);
            await WaitUntilAsync(async () => slide.Y == 0 && !panel.IsPanelSlideActive && await Task.Run(ProbeDesktop) >= 0.99);
            for (var attempt = 1; attempt <= 3; attempt++)
            {
                var key = attempt == 1 ? "primary-motion-reverse" : $"primary-motion-reverse-{attempt}";
                start = await CaptureReversalAsync(key);
                await WaitUntilAsync(async () => panel.IsPanelOpen && slide.Y == 0 && !panel.IsPanelSlideActive &&
                    await Task.Run(ProbeDesktop) >= 0.99);
            }
            await CaptureAsync("primary-motion-settled", 0.99, 1, start, opening: true);
            Require(missingFrames.Count == 0, "桌面动画缺帧 " + string.Join(", ", missingFrames));

            async Task<long> CaptureReversalAsync(string key)
            {
                var reversal = new TaskCompletionSource<(double Fraction, long Time)>(TaskCreationOptions.RunContinuationsAsynchronously);
                var captureReady = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                DispatcherOperation? reverseRequest = null;
                void ObserveSlide(object? sender, EventArgs args)
                {
                    if (panel.IsPanelOpen || !panel.IsPanelSlideActive ||
                        slide.Y < panel.ActualHeight * 0.30 || slide.Y > panel.ActualHeight * 0.85 ||
                        reverseRequest is not null) return;
                    // Observe the current transform value and run before the next render can advance it.
                    reverseRequest = panel.Dispatcher.InvokeAsync(() =>
                    {
                        var interrupted = slide.Y;
                        var requestedAt = Stopwatch.GetTimestamp();
                        try
                        {
                            Require(!panel.IsPanelOpen && IsIntermediateMotion(panel, slide),
                                "The reopen request must run while the panel is sliding out.");
                            panel.OpenOnMonitor(target);
                            Require(Math.Abs(slide.Y - interrupted) < 1, "动画反向从当前位移接续");
                            panel.OpenOnMonitor(target);
                            Require(panel.IsPanelSlideActive && Math.Abs(slide.Y - interrupted) < 1,
                                "反向首帧前重复打开时保持原位移");
                            reversal.SetResult((1 - interrupted / panel.ActualHeight, requestedAt));
                        }
                        catch (Exception error) { reversal.SetException(error); }
                    }, DispatcherPriority.Send);
                }
                var watcherStarted = Stopwatch.GetTimestamp();
                var desktopReversal = CaptureAsync(key, 0, 0.95, watcherStarted, opening: true,
                    reversal: reversal.Task, captureReady: captureReady);
                await Task.WhenAny(captureReady.Task, desktopReversal);
                if (!captureReady.Task.IsCompletedSuccessfully)
                {
                    await desktopReversal;
                    throw new InvalidOperationException("Desktop capture ended before the close request.");
                }
                slide.Changed += ObserveSlide;
                var closeRequested = Stopwatch.GetTimestamp();
                try
                {
                    SendChord(0x1b);
                    var turn = reversal.Task.WaitAsync(TimeSpan.FromSeconds(2));
                    await Task.WhenAll(turn, desktopReversal);
                    var interrupted = await turn;
                    Console.WriteLine(FormattableString.Invariant(
                        $"{key}: resumed from {interrupted.Fraction:P1} prepared, {Stopwatch.GetElapsedTime(closeRequested, interrupted.Time).TotalMilliseconds:F2} ms after close input"));
                    return interrupted.Time;
                }
                catch (TimeoutException)
                {
                    ReportMissingFrame(key + "-trigger", closeRequested, []);
                    var reopened = Stopwatch.GetTimestamp();
                    panel.OpenOnMonitor(target);
                    return reopened;
                }
                finally
                {
                    slide.Changed -= ObserveSlide;
                    reverseRequest?.Abort();
                }
            }
        }
        finally
        {
            CompositionTarget.Rendering -= ObserveFrame;
            panel.Dismiss();
            desktop.Close();
        }
    }

}
