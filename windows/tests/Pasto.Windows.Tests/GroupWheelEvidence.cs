using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyGroupWheelAsync(bool verifyHandoff = false)
    {
        var directory = Directory.CreateTempSubdirectory("pasto-group-wheel-");
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            for (var index = 1; index <= 18; index++)
            {
                var group = await repository.CreateGroupAsync($"对照 {index:D2}");
                await repository.SetGroupColorAsync(group.Id, 0);
                if (verifyHandoff && index is 1 or 18)
                {
                    var text = index == 1 ? "首个分组对照记录" : "末尾分组对照记录";
                    await repository.SaveAsync(new(ClipboardKind.Text, text, "测试应用",
                        new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(text) }), group.Id);
                }
            }
            foreach (var text in new[] { "第二条对照记录", "第一条对照记录" })
                await repository.SaveAsync(new(ClipboardKind.Text, text, "测试应用",
                    new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(text) }));

            var panel = new PanelWindow(repository);
            try
            {
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                if (verifyHandoff) panel.Width = Math.Min(panel.Width, 1000);
                panel.ApplyPanelAppearance(false);
                var tabs = (ScrollViewer)panel.FindName("GroupViewport");
                var history = (Button)panel.FindName("HistoryTab");
                var cards = (ListBox)panel.FindName("_cards");
                var slide = (TranslateTransform)((Border)panel.FindName("PanelSurface")).RenderTransform;
                await WaitUntilAsync(() => slide.Y == 0 && tabs.ScrollableWidth >= 129 &&
                    cards.IsKeyboardFocusWithin && cards.SelectedItem is CardSlot);
                var selected = cards.SelectedItem;
                var cardScroll = Descendants<ScrollViewer>(cards).First();
                var cardOffset = cardScroll.HorizontalOffset;
                var pointer = tabs.PointToScreen(new Point(tabs.ActualWidth / 2, tabs.ActualHeight / 2));
                Require(SetCursorPos((int)pointer.X, (int)pointer.Y), "鼠标需位于标签条");
                if (verifyHandoff)
                {
                    await VerifyGroupWheelHandoffAsync(panel, tabs, history, cards, pointer);
                    return;
                }
                SaveScreenshot(panel, "group-wheel-start");

                // With a burst from the vertical wheel, both fractional steps count.
                SendWheel(0x0800, -7);
                SendWheel(0x0800, -9);
                await WaitUntilAsync(() => At(8));
                var elapsed = await MeasureFrameAsync(() => SendWheel(0x1000, 240), () => At(128));
                Console.WriteLine(FormattableString.Invariant($"Group wheel input to movement frame: {elapsed:F2} ms."));
                SaveScreenshot(panel, "group-wheel-right");

                SendWheel(0x1000, -128);
                await WaitUntilAsync(() => At(64));
                SaveScreenshot(panel, "group-wheel-back");

                SendWheel(0x1000, 32);
                await panel.Dispatcher.InvokeAsync(() => SendWheel(0x1000, -32), DispatcherPriority.Input);
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Require(At(64) && Selector.GetIsSelected(history), "相反输入抵消，保留已选剪贴板标签");
                Require(ReferenceEquals(cards.SelectedItem, selected) && cards.IsKeyboardFocusWithin &&
                    cardScroll.HorizontalOffset == cardOffset, "标签横滚独立于卡片的选区、焦点和滚动位置");

                SendChord(0x11, 0x25);
                await WaitUntilAsync(() => !Selector.GetIsSelected(history) && At(tabs.ScrollableWidth));
                Require(!At(64), "键盘循环选择仍能露出末尾标签");

                bool At(double expected) => Math.Abs(tabs.HorizontalOffset - expected) < 0.6;
            }
            finally { panel.CloseForExit(); }
        }
        finally { directory.Delete(recursive: true); }
    }

    private static async Task VerifyGroupWheelHandoffAsync(PanelWindow panel, ScrollViewer tabs, Button history,
        ListBox cards, Point pointer)
    {
        var row = (StackPanel)panel.FindName("GroupTabs");
        var first = (Button)row.Children[1];
        var last = (Button)row.Children[^1];
        Require(tabs.HorizontalOffset == 0 && Selector.GetIsSelected(history), "从剪贴板标签的视口起点开始");
        SaveScreenshot(panel, "group-wheel-handoff-start");

        // Select the first group after the wheel callback submits its command to WPF, before layout
        // applies that command. The first group is already visible so selection usually needs no scroll.
        var dispatcher = panel.Dispatcher;
        DispatcherOperation? wheelSubmission = null;
        var selectedBeforeLayout = false;
        void CaptureWheelSubmission(object? _, DispatcherHookEventArgs args)
        {
            if (args.Operation.Priority == DispatcherPriority.Input) wheelSubmission ??= args.Operation;
        }
        void SelectBeforeLayout(object? _, DispatcherHookEventArgs args)
        {
            if (!ReferenceEquals(args.Operation, wheelSubmission)) return;
            selectedBeforeLayout = tabs.HorizontalOffset == 0;
            first.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        dispatcher.Hooks.OperationPosted += CaptureWheelSubmission;
        dispatcher.Hooks.OperationCompleted += SelectBeforeLayout;
        try
        {
            var handle = new WindowInteropHelper(panel).Handle;
            var cursor = (int)pointer.X & 0xffff | ((int)pointer.Y & 0xffff) << 16;
            var response = NativeMethods.SendMessageTimeout(handle, 0x020e, new IntPtr(1200 << 16),
                new IntPtr(cursor), 2, 1000, out _);
            Require(response != IntPtr.Zero && wheelSubmission is not null, "同步派发原生横向滚轮并捕获滚动提交");
            await WaitUntilAsync(() => Selector.GetIsSelected(first) && ShowsCard("首个分组对照记录"));
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        }
        finally
        {
            dispatcher.Hooks.OperationPosted -= CaptureWheelSubmission;
            dispatcher.Hooks.OperationCompleted -= SelectBeforeLayout;
        }
        Require(selectedBeforeLayout && tabs.HorizontalOffset == 0 &&
            first.TranslatePoint(new Point(), tabs).X >= -0.5, "在可见标签上切换时，旧滚轮请求不会滚走它");
        SaveScreenshot(panel, "group-wheel-handoff-visible-first");

        SendChord(0x11, 0x25);
        await WaitUntilAsync(() => Selector.GetIsSelected(history));
        var elapsed = await MeasureFrameAsync(() => SendChord(0x11, 0x25), () =>
            Selector.GetIsSelected(last) && tabs.HorizontalOffset > 0);
        await WaitUntilAsync(() => Math.Abs(tabs.HorizontalOffset - tabs.ScrollableWidth) < 0.6 &&
            ShowsCard("末尾分组对照记录"));
        Console.WriteLine(FormattableString.Invariant($"Group wrap key to first movement frame: {elapsed:F2} ms."));
        SaveScreenshot(panel, "group-wheel-handoff-wrap-last");

        SendChord(0x11, 0x27);
        await WaitUntilAsync(() => Selector.GetIsSelected(history) && tabs.HorizontalOffset < 0.6 &&
            cards.Items.Count == 2);
        SaveScreenshot(panel, "group-wheel-handoff-restored");

        bool ShowsCard(string text) => cards.Items.Count == 1 &&
            cards.Items[0] is CardSlot slot && slot.Entry.Preview == text;
    }
}
