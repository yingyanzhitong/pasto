using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifySearchSuggestionHandoffAsync()
    {
        var directory = Directory.CreateTempSubdirectory("pasto-suggestion-handoff-");
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            foreach (var name in new[] { "对照 A", "对照 B", "对照 C" })
            {
                var group = await repository.CreateGroupAsync(name);
                await repository.SetGroupColorAsync(group.Id, 0);
                await repository.SaveAsync(new(ClipboardKind.Text, name, "测试应用",
                    new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(name) }), group.Id);
            }

            var panel = new PanelWindow(repository);
            try
            {
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                panel.ApplyPanelAppearance(false);
                var cardList = (ListBox)panel.FindName("_cards");
                var search = (TextBox)panel.FindName("_search");
                var popup = (Popup)panel.FindName("SearchSuggestionsPopup");
                var candidates = (ListBox)panel.FindName("SearchSuggestionList");
                var surface = (Border)panel.FindName("SearchSuggestionsSurface");
                var chips = (StackPanel)panel.FindName("SearchFilterChips");
                await WaitUntilAsync(() => cardList.IsKeyboardFocusWithin && panel.IsActive);
                var outside = panel.PointToScreen(new Point(12, 70));
                Require(SetCursorPos((int)outside.X, (int)outside.Y), "鼠标先离开建议区域");
                SendChord(0x11, 0x46);
                await WaitUntilAsync(() => search.IsKeyboardFocusWithin);
                SendUnicodeText("对照");
                await WaitUntilAsync(() => popup.IsOpen && candidates.Items.Count == 3 && surface.IsVisible && surface.ActualWidth > 0);
                Require(candidates.SelectedIndex == -1, "搜索建议首次展开保持未选中");
                SaveScreenshot(surface, "suggestion-handoff-unselected");

                var middle = (ListBoxItem)candidates.Items[1];
                void HoverMiddle() => middle.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, Environment.TickCount)
                    { RoutedEvent = UIElement.PreviewMouseMoveEvent });
                var keyboardKeptSelection = false;
                KeyEventHandler afterEnd = (_, args) =>
                {
                    if (args.Key != Key.End || !args.Handled) return;
                    HoverMiddle();
                    candidates.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, Environment.TickCount)
                        { RoutedEvent = UIElement.MouseLeaveEvent });
                    keyboardKeptSelection = candidates.SelectedIndex == 0;
                };
                panel.AddHandler(UIElement.PreviewKeyDownEvent, afterEnd, handledEventsToo: true);
                double elapsed;
                try
                {
                    elapsed = await MeasureFrameAsync(() => SendChord(0x23),
                        () => keyboardKeptSelection && candidates.SelectedIndex == 0);
                }
                finally { panel.RemoveHandler(UIElement.PreviewKeyDownEvent, afterEnd); }
                Require(search.IsKeyboardFocusWithin, "End 选择首项且保留搜索焦点，立即指向其他项或移出时不抢高亮");
                SaveScreenshot(surface, "suggestion-handoff-keyboard");
                Console.WriteLine(FormattableString.Invariant($"Search suggestion End key to prepared frame: {elapsed:F2} ms"));

                await Task.Delay(130);
                HoverMiddle();
                Require(candidates.SelectedIndex == 1, "键盘冷却结束后恢复鼠标高亮");
                SaveScreenshot(surface, "suggestion-handoff-pointer");

                var clickPoint = middle.PointToScreen(new Point(middle.ActualWidth / 2, middle.ActualHeight / 2));
                Require(SetCursorPos((int)clickPoint.X, (int)clickPoint.Y), "定位第二条建议");
                SendChord(0x23);
                await WaitUntilAsync(() => candidates.SelectedIndex == 2);
                mouse_event(0x0002, 0, 0, 0, IntPtr.Zero);
                try
                {
                    await WaitUntilAsync(() => !popup.IsOpen && chips.Children.Count == 1 && search.Text.Length == 0 &&
                        cardList.Items.Count == 1 && cardList.Items[0] is CardSlot card && card.Entry.Preview == "对照 B");
                    Require(search.IsKeyboardFocusWithin, "鼠标按下直接采纳指向的建议，并保留搜索焦点");
                }
                finally { mouse_event(0x0004, 0, 0, 0, IntPtr.Zero); }
            }
            finally { panel.CloseForExit(); }
        }
        finally { directory.Delete(recursive: true); }
    }
}
