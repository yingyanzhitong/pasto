using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Pasto.Core;
using Pasto.Windows;
using HintPath = System.Windows.Shapes.Path;

internal static partial class Program
{
    private static async Task VerifyCardShortcutHintsAsync()
    {
        var directory = Directory.CreateTempSubdirectory("pasto-card-shortcut-hints-");
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            foreach (var sample in Enumerable.Range(0, 135).Select(index => $"翻页样本 {index:D3}")
                         .Concat(["第三张测试卡片", "第二张测试卡片", "第一张测试卡片"]))
                await repository.SaveAsync(new(ClipboardKind.Text, sample, "测试应用",
                    new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(sample) }));

            var panel = new PanelWindow(repository);
            try
            {
                panel.ApplyPanelAppearance(dark: false);
                var cards = (ListBox)panel.FindName("_cards");
                TextBlock? Number(int index) => cards.ItemContainerGenerator.ContainerFromIndex(index) is ListBoxItem item
                    ? Descendants<TextBlock>(item).FirstOrDefault(text => text.Name == "QuickPasteNumber" && text.IsVisible) : null;
                HintPath? Plain(int index) => cards.ItemContainerGenerator.ContainerFromIndex(index) is ListBoxItem item
                    ? Descendants<HintPath>(item).FirstOrDefault(icon => icon.Name == "PlainTextHint" && icon.IsVisible) : null;
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                await WaitUntilAsync(() => cards.IsKeyboardFocusWithin && cards.Items.Count == 60 &&
                    cards.ItemContainerGenerator.ContainerFromIndex(1) is ListBoxItem { ActualWidth: > 0 });
                Require(Number(0) is null && Plain(0) is null, "无修饰键时不占卡片内容");
                var firstFrame = await MeasureFrameAsync(() => SendKeyState((0x11, false)),
                    () => Number(0)?.Text == "1" && Number(1)?.Text == "2");
                Require(Plain(0) is null, "仅快贴修饰键显示编号");
                CheckShortcutBadgeInsets(cards, 0);
                SaveScreenshot(panel, "card-shortcut-hints-quick");

                SendKeyState((0x10, false));
                await WaitUntilAsync(() => Number(0)?.Text == "1" && Plain(0) is not null);
                SaveScreenshot(panel, "card-shortcut-hints-combined");
                SendKeyState((0x11, true));
                await WaitUntilAsync(() => Number(0) is null && Plain(0) is not null);
                SaveScreenshot(panel, "card-shortcut-hints-plain");
                SendKeyState((0x10, true));
                await WaitUntilAsync(() => Number(0) is null && Plain(0) is null);
                SaveScreenshot(panel, "card-shortcut-hints-released");

                SendChord(0x23);
                await WaitUntilAsync(() => panel.CardPageStart > 9 && cards.SelectedIndex == cards.Items.Count - 1 &&
                    cards.ItemContainerGenerator.ContainerFromIndex(cards.SelectedIndex) is ListBoxItem { ActualWidth: > 0 });
                SendKeyState((0x11, false), (0x10, false));
                await WaitUntilAsync(() => Plain(cards.SelectedIndex) is not null);
                Require(Descendants<TextBlock>(cards).All(text => text.Name != "QuickPasteNumber" || !text.IsVisible),
                    "尾页容器复用时不从 1 重新编号，纯文本图标仍可显示");
                SaveScreenshot(panel, "card-shortcut-hints-tail");
                SendKeyState((0x11, true), (0x10, true));
                SendChord(0x24);
                await WaitUntilAsync(() => panel.CardPageStart == 0 && cards.SelectedIndex == 0 &&
                    cards.ItemContainerGenerator.ContainerFromIndex(1) is ListBoxItem { ActualWidth: > 0 });

                panel.Shortcuts = new() { QuickPaste = ModifierKeys.Shift, PlainText = ModifierKeys.Alt };
                SendKeyState((0x11, false));
                await WaitUntilAsync(() => Keyboard.Modifiers.HasFlag(ModifierKeys.Control));
                Require(Number(0) is null && Plain(0) is null, "改键后旧修饰键不提示");
                SendKeyState((0x11, true), (0x10, false));
                await WaitUntilAsync(() => Number(0)?.Text == "1" && Number(1)?.Text == "2" && Plain(0) is null);
                SaveScreenshot(panel, "card-shortcut-hints-remapped");
                SendKeyState((0x10, true));

                panel.Dismiss();
                await WaitUntilAsync(() => !panel.IsVisible);
                panel.PreferredPanelHeight = PanelWindow.MinimumPanelHeight;
                panel.ApplyPanelAppearance(dark: true);
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                await WaitUntilAsync(() => cards.IsKeyboardFocusWithin && panel.CardSide < 200);
                SendKeyState((0x10, false));
                await WaitUntilAsync(() => Number(0)?.Text == "1" && Number(1)?.Text == "2");
                CheckShortcutBadgeInsets(cards, 0);
                SaveScreenshot(panel, "card-shortcut-hints-compact-dark");
                Console.WriteLine(FormattableString.Invariant($"First rendered quick-paste indicators: {firstFrame:F2} ms."));
            }
            finally
            {
                SendKeyState((0x11, true), (0x10, true));
                panel.CloseForExit();
            }
        }
        finally { directory.Delete(recursive: true); }
    }

    private static void CheckShortcutBadgeInsets(ListBox cards, int index)
    {
        var item = (ListBoxItem)cards.ItemContainerGenerator.ContainerFromIndex(index);
        var badge = Descendants<Border>(item).Single(border => border.Name == "ShortcutBadge" && border.IsVisible);
        var card = Descendants<Border>(item).Single(border => border.Name == "CardSurface");
        var corner = badge.TranslatePoint(new Point(badge.ActualWidth, badge.ActualHeight), card);
        Require(Math.Abs(badge.ActualHeight - 19) <= 1 && badge.CornerRadius == new CornerRadius(4) &&
                Math.Abs(card.ActualWidth - corner.X - 8) <= 1 && Math.Abs(card.ActualHeight - corner.Y - 8) <= 1,
            "快捷提示按 macOS 的高度、圆角和底部右侧边距绘制");
    }
}
