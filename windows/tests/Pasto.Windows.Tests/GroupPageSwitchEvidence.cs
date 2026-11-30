using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private sealed class GroupSwitchTiming
    {
        internal long KeySent;
        internal long TabSelected;
        internal long ReadStarted;
        internal long ReadFinished;
        internal long ListUpdated;
        internal long CardsPrepared;

        internal void Write(string label)
        {
            Require(KeySent <= TabSelected && TabSelected <= ReadStarted && ReadStarted <= ReadFinished &&
                ReadFinished <= ListUpdated && ListUpdated <= CardsPrepared, "Group switch stages must follow the input in order.");
            double Elapsed(long start, long end) => Stopwatch.GetElapsedTime(start, end).TotalMilliseconds;
            Console.WriteLine(FormattableString.Invariant(
                $"{label}: key-to-tab={Elapsed(KeySent, TabSelected):F2} ms, tab-to-read={Elapsed(TabSelected, ReadStarted):F2} ms, read={Elapsed(ReadStarted, ReadFinished):F2} ms, read-to-list-update={Elapsed(ReadFinished, ListUpdated):F2} ms, list-update-to-frame={Elapsed(ListUpdated, CardsPrepared):F2} ms, total={Elapsed(KeySent, CardsPrepared):F2} ms"));
        }
    }

    private static async Task VerifyGroupPageSwitchAsync()
    {
        var directory = Directory.CreateTempSubdirectory("pasto-group-page-switch-");
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            var group = await repository.CreateGroupAsync("分组对照");
            await repository.SetGroupColorAsync(group.Id, 0);
            for (var index = 1; index < 60; index++)
                await repository.SaveAsync(PageCapture($"历史卡片 {index:D2}"));
            var shared = await repository.SaveAsync(PageCapture("共有卡片"));
            await repository.AssignGroupAsync(shared, group.Id);
            for (var index = 1; index < 60; index++)
                await repository.SaveAsync(PageCapture($"分组卡片 {index:D2}"), group.Id);
            var history = (await repository.SearchAsync(new ClipboardSearchScope("", null, null))).Items;
            var grouped = (await repository.SearchAsync(new ClipboardSearchScope("", group.Id, null))).Items;
            Require(history.Count == 60 && grouped.Count == 60 && history[0].Id == shared && grouped[^1].Id == shared,
                "两张满载首页仅共有一张卡片，并分别位于首页的首尾");

            await using var panelRepository = new ClipboardRepository(directory.FullName);
            GroupSwitchTiming? timing = null;
            var panel = new PanelWindow(panelRepository, async (scope, offset, limit, token) =>
            {
                var measuredRead = timing;
                if (measuredRead is not null) measuredRead.ReadStarted = Stopwatch.GetTimestamp();
                var page = await panelRepository.SearchAsync(scope, offset, limit, token).ConfigureAwait(false);
                if (measuredRead is not null) measuredRead.ReadFinished = Stopwatch.GetTimestamp();
                return page;
            });
            try
            {
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                panel.Width = Math.Min(1512, panel.Width);
                panel.ApplyPanelAppearance(false);
                var cards = (ListBox)panel.FindName("_cards");
                var tabs = (StackPanel)panel.FindName("GroupTabs");
                var historyTab = (Button)panel.FindName("HistoryTab");
                var slide = (TranslateTransform)((Border)panel.FindName("PanelSurface")).RenderTransform;
                await WaitUntilAsync(() => slide.Y == 0 && CardsMatch(history) && tabs.Children.Count == 2);
                var groupTab = tabs.Children.OfType<Button>().Single(tab => Equals(tab.Tag, group.Id));
                var reusedSlot = (CardSlot)cards.Items[0];
                SaveScreenshot(panel, "group-page-switch-history");

                await WhilePanelStorageLockedAsync(directory.FullName, async () =>
                {
                    await SwitchAsync(groupTab, grouped, "group-page-switch-group");
                    await SwitchAsync(historyTab, history, "group-page-switch-returned");
                    for (var index = 1; index <= 8; index++)
                    {
                        await SwitchAsync(groupTab, grouped, $"warm-group-{index}", saveScreenshot: false);
                        await SwitchAsync(historyTab, history, $"warm-history-{index}", saveScreenshot: false);
                    }
                });

                bool CardsMatch(IReadOnlyList<ClipboardEntry> expected) => cards.IsKeyboardFocusWithin &&
                    cards.Items.Count == expected.Count && cards.SelectedItem is CardSlot selected &&
                    selected.Entry.Id == expected[0].Id && FirstCardShows(cards, expected[0].Preview) &&
                    Descendants<ScrollViewer>(cards).FirstOrDefault() is { HorizontalOffset: < 0.5 } &&
                    cards.Items.OfType<CardSlot>().Select(slot => slot.Entry.Id).SequenceEqual(expected.Select(entry => entry.Id));

                async Task SwitchAsync(Button tab, IReadOnlyList<ClipboardEntry> expected, string label, bool saveScreenshot = true)
                {
                    var priorSlots = cards.Items.OfType<CardSlot>().ToDictionary(slot => slot, slot => slot.Entry.Id);
                    var container = (ListBoxItem)cards.ItemContainerGenerator.ContainerFromIndex(0);
                    var preview = Descendants<TextBlock>(container).First(text => text.Name == "PreviewText");
                    var itemsSource = cards.ItemsSource;
                    var view = (INotifyCollectionChanged)cards.Items;
                    var changes = new List<NotifyCollectionChangedAction>();
                    var stages = timing = new GroupSwitchTiming();
                    NotifyCollectionChangedEventHandler changed = (_, args) =>
                    {
                        changes.Add(args.Action);
                        stages.ListUpdated = Stopwatch.GetTimestamp();
                    };
                    var selection = DependencyPropertyDescriptor.FromProperty(Selector.IsSelectedProperty, typeof(Button));
                    EventHandler selected = (_, _) =>
                    {
                        if (Selector.GetIsSelected(tab)) stages.TabSelected = Stopwatch.GetTimestamp();
                    };
                    view.CollectionChanged += changed;
                    selection.AddValueChanged(tab, selected);
                    try
                    {
                        await MeasureFrameAsync(() =>
                        {
                            stages.KeySent = Stopwatch.GetTimestamp();
                            SendChord(0x11, 0x27);
                        }, () =>
                        {
                            if (!Selector.GetIsSelected(tab) || !CardsMatch(expected)) return false;
                            if (stages.CardsPrepared == 0) stages.CardsPrepared = Stopwatch.GetTimestamp();
                            return true;
                        });
                        Require(ReferenceEquals(cards.ItemsSource, itemsSource) &&
                            changes.Count == expected.Count && changes.All(action => action == NotifyCollectionChangedAction.Replace),
                            "A full, mostly disjoint group switch should rebind each position without resetting the list.");
                        Require(ReferenceEquals(cards.ItemContainerGenerator.ContainerFromIndex(0), container) &&
                            ReferenceEquals(Descendants<TextBlock>(container).First(text => text.Name == "PreviewText"), preview),
                            "The first visible container and its card template must be reused.");
                        Require(priorSlots.All(pair => pair.Key.Entry.Id == pair.Value) &&
                            cards.Items.OfType<CardSlot>().Single(slot => slot.Entry.Id == shared) == reusedSlot,
                            "同记录继续使用原卡片对象，旧对象不会被改写成其他记录");
                        if (saveScreenshot) SaveScreenshot(panel, label);
                        stages.Write(label);
                    }
                    finally
                    {
                        timing = null;
                        selection.RemoveValueChanged(tab, selected);
                        view.CollectionChanged -= changed;
                    }
                }
            }
            finally { panel.CloseForExit(); }
        }
        finally { directory.Delete(recursive: true); }
    }
}
