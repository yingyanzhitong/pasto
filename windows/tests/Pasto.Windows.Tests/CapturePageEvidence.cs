using System.Collections.Specialized;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyCapturePageChangesAsync()
    {
        var directory = Directory.CreateTempSubdirectory("pasto-capture-page-");
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            var originals = new long[18];
            for (var index = 0; index < originals.Length; index++)
                originals[index] = await repository.SaveAsync(PageCapture($"刷新对照 {index:D2}"));
            var panel = new PanelWindow(repository);
            try
            {
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                panel.Width = Math.Min(1024, panel.Width);
                panel.ApplyPanelAppearance(false);
                var cards = (ListBox)panel.FindName("_cards");
                var slide = (TranslateTransform)((Border)panel.FindName("PanelSurface")).RenderTransform;
                await WaitUntilAsync(() => slide.Y == 0 && cards.Items.Count == originals.Length &&
                    cards.IsKeyboardFocusWithin);
                var originalIds = originals.Reverse().ToArray();
                Require(cards.Items.OfType<CardSlot>().Select(slot => slot.Entry.Id).SequenceEqual(originalIds),
                    "参考记录应以新到旧显示");
                var scroller = Descendants<ScrollViewer>(cards).First();
                var collection = (INotifyCollectionChanged)cards.ItemsSource;
                var existing = cards.Items.OfType<CardSlot>().ToDictionary(slot => slot.Entry.Id);
                var selected = existing[originals[13]];
                cards.SelectedItem = selected;
                scroller.ScrollToHorizontalOffset(512);
                await WaitUntilAsync(() => Math.Abs(scroller.HorizontalOffset - 512) < 1);
                SaveScreenshot(panel, "capture-page-before");

                var history = new ClipboardSearchScope("", null, null);
                await using var writer = new ClipboardRepository(directory.FullName);
                var changes = new List<NotifyCollectionChangedAction>();
                collection.CollectionChanged += (_, change) => changes.Add(change.Action);
                var removed = await writer.RemoveCardsAsync(history, [originals[15]]);
                Require(removed.Removed == 1, "外部写入应移除一张记录");
                var afterRemoval = originalIds.Where(id => id != originals[15]).ToArray();
                await RefreshAsync(afterRemoval, [NotifyCollectionChangedAction.Remove], "capture-page-removed");

                removed = await writer.RemoveCardsAsync(history, [originals[16]]);
                Require(removed.Removed == 1, "第二次外部写入应移除一张记录");
                var added = await writer.SaveAsync(PageCapture("刷新对照 新项"));
                var afterCapture = afterRemoval.Where(id => id != originals[16]).Prepend(added).ToArray();
                await RefreshAsync(afterCapture, [NotifyCollectionChangedAction.Remove, NotifyCollectionChangedAction.Add],
                    "capture-page-replaced");

                async Task RefreshAsync(long[] expected, NotifyCollectionChangedAction[] expectedActions, string screenshot)
                {
                    changes.Clear();
                    var elapsed = await MeasureFrameAsync(() => panel.QueueCaptureRefresh(), () =>
                        cards.Items.Count == expected.Length &&
                        cards.Items.OfType<CardSlot>().Select(slot => slot.Entry.Id).SequenceEqual(expected));
                    await Dispatcher.Yield(DispatcherPriority.Loaded);
                    Require(changes.SequenceEqual(expectedActions) && ReferenceEquals(cards.ItemsSource, collection),
                        "刷新只发送真实的集合插入或删除，避免给仍按相同顺序排列的卡片发送移位");
                    Require(ReferenceEquals(cards.SelectedItem, selected) && cards.IsKeyboardFocusWithin &&
                        Math.Abs(scroller.HorizontalOffset - 512) < 1 &&
                        cards.Items.OfType<CardSlot>().All(slot => !existing.TryGetValue(slot.Entry.Id, out var before) ||
                            ReferenceEquals(slot, before)), "保留记录对象、选区、卡片焦点及浏览位置");
                    Console.WriteLine(FormattableString.Invariant($"{screenshot} request to ready frame: {elapsed:F2} ms."));
                    SaveScreenshot(panel, screenshot);
                }
            }
            finally { panel.CloseForExit(); }
        }
        finally { directory.Delete(recursive: true); }
    }

    private static ClipboardCapture PageCapture(string text) => new(ClipboardKind.Text, text, "测试应用",
        new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(text) });
}
