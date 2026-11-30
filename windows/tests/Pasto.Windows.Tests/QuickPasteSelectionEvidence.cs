using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyQuickPasteSelectionAsync()
    {
        var directory = Directory.CreateTempSubdirectory("pasto-quick-paste-selection-");
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            Task<long> Add(string text) => repository.SaveAsync(new(ClipboardKind.Text, text, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(text) }));
            for (var index = 0; index < 135; index++) await Add($"尾页测试 {index:D3}");
            var third = await Add("第三张原来选中");
            var second = await Add("第二张用于快贴");
            var first = await Add("第一张快贴后选中");
            var panel = new PanelWindow(repository);
            try
            {
                var cards = (ListBox)panel.FindName("_cards");
                var requests = new List<(long Id, int Key)>();
                panel.UseRequested += (entries, use, _, key) =>
                {
                    if (use == CardUse.Paste) requests.Add((entries.Single().Id, key));
                };
                bool FirstIs(long id) => cards.Items.Count > 0 && ((CardSlot)cards.Items[0]).Entry.Id == id;
                bool SelectedIs(long id) => cards.SelectedItem is CardSlot selected && selected.Entry.Id == id &&
                    cards.SelectedItems.Count == 1;

                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                await WaitUntilAsync(() => cards.IsKeyboardFocusWithin && FirstIs(first) && SelectedIs(first));
                SendChord(0x27);
                SendChord(0x27);
                await WaitUntilAsync(() => SelectedIs(third));
                SaveScreenshot(panel, "quick-paste-selection-before");
                var scroller = Descendants<ScrollViewer>(cards).First();
                cards.ScrollIntoView(cards.Items[12]);
                await WaitUntilAsync(() => scroller.HorizontalOffset > 0 && panel.CardPageStart == 0);
                var resetFrame = await MeasureFrameAsync(() => SendChord(0x11, 0x32), () =>
                    requests.Count == 1 && SelectedIs(first) && cards.IsKeyboardFocusWithin && scroller.HorizontalOffset == 0);
                Require(requests.SequenceEqual(new[] { (second, 0x32) }), "快贴派发第二张，焦点保留在卡片列表并选中原第一张");
                SaveScreenshot(panel, "quick-paste-selection-first");

                panel.ApplyHistoryPromotion(await repository.MoveItemsToHistoryAsync([second]));
                await WaitUntilAsync(() => FirstIs(second) && SelectedIs(first) && cards.SelectedIndex == 1);
                panel.Dismiss();
                await WaitUntilAsync(() => !panel.IsVisible);
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                await WaitUntilAsync(() => cards.IsKeyboardFocusWithin && FirstIs(second) && SelectedIs(first));
                SaveScreenshot(panel, "quick-paste-selection-promoted");

                panel.ApplyHistoryPromotion(await repository.MoveItemsToHistoryAsync([first]));
                await WaitUntilAsync(() => FirstIs(first));
                SendChord(0x23);
                await WaitUntilAsync(() => panel.CardPageStart > 0 && cards.SelectedIndex == cards.Items.Count - 1 &&
                    cards.ItemContainerGenerator.ContainerFromIndex(cards.SelectedIndex) is ListBoxItem { ActualWidth: > 0 });
                SaveScreenshot(panel, "quick-paste-selection-tail");
                var tailFrame = await MeasureFrameAsync(() => SendChord(0x11, 0x32), () => requests.Count == 2 &&
                    panel.CardPageStart == 0 && FirstIs(first) && SelectedIs(first) && cards.Items.Count == 60 &&
                    cards.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem { ActualWidth: > 0 });
                Require(requests.SequenceEqual(new[] { (second, 0x32), (second, 0x32) }) && cards.IsKeyboardFocusWithin,
                    "尾页快贴仍取全组第二张并在同一首页读取结果中复位到第一张");
                SaveScreenshot(panel, "quick-paste-selection-tail-reset");
                Console.WriteLine(FormattableString.Invariant($"Quick-paste selection first frame: first page {resetFrame:F2} ms, tail {tailFrame:F2} ms."));
            }
            finally { panel.CloseForExit(); }
        }
        finally { directory.Delete(recursive: true); }
    }
}
