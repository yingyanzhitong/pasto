using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyStackViewportAsync()
    {
        const double offset = 324;
        var editor = new TextBox { Text = "Stack viewport target" };
        var editorWindow = new Window { Width = 320, Height = 140, Content = editor };
        var stack = new StackWindow();
        stack.ReverseRequested += stack.Reverse;
        try
        {
            editorWindow.Show();
            editorWindow.Activate();
            editor.Focus();
            var target = new WindowInteropHelper(editorWindow).Handle;
            await WaitUntilAsync(() => NativeMethods.GetForegroundWindow() == target && editor.IsKeyboardFocused);
            stack.ShowOnMonitor(target);
            var items = (ItemsControl)stack.FindName("StackItems");
            var surface = (Border)stack.FindName("StackSurface");
            var reverse = (Button)stack.FindName("ReverseStackButton");
            ClipboardEntry Entry(int n) =>
                new(n, ClipboardKind.Text, $"Stack {n:D2}", "合成数据", DateTimeOffset.UtcNow, null);
            stack.AddSelection(Enumerable.Range(1, 30).Select(Entry).ToArray());
            await WaitUntilAsync(() => items.Template.FindName("StackScroll", items) is ScrollViewer { ScrollableHeight: > 0 });
            var scroll = (ScrollViewer)items.Template.FindName("StackScroll", items);

            StackRow Row(int index) => (StackRow)items.Items[index];
            Grid? RealizedRow(StackRow row) => Descendants<Grid>(items).FirstOrDefault(grid =>
                ReferenceEquals(row, grid.DataContext) && grid.ContextMenu is not null);
            bool Near(double expected) => Math.Abs(scroll.VerticalOffset - expected) <= 1;
            bool AtBottom() => scroll.ScrollableHeight > 0 && Near(scroll.ScrollableHeight);
            void ClickReverse() => ClickScreen(reverse.PointToScreen(new Point(reverse.ActualWidth / 2, reverse.ActualHeight / 2)));
            scroll.ScrollToVerticalOffset(offset);
            await WaitUntilAsync(() => Near(offset) && RealizedRow(Row(10)) is not null);
            SaveScreenshot(surface, "stack-viewport-before");

            var reverseFrame = await MeasureFrameAsync(ClickReverse, () =>
                Row(0).Entry.Id == 1 && Row(29).Entry.Id == 30 && Near(offset) && RealizedRow(Row(10)) is not null);
            Require(ReferenceEquals(scroll, items.Template.FindName("StackScroll", items)), "反转保留原滚动视口");
            SaveScreenshot(surface, "stack-viewport-reversed");

            var removed = Row(10);
            var element = RealizedRow(removed)!;
            ClickScreen(element.PointToScreen(new Point(80, 22)), rightButton: true);
            var menu = element.ContextMenu;
            await WaitUntilAsync(() => menu.IsOpen && ReferenceEquals(menu.DataContext, removed));
            var remove = menu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "移除"));
            var removeFrame = await MeasureFrameAsync(() =>
                ClickScreen(remove.PointToScreen(new Point(remove.ActualWidth / 2, remove.ActualHeight / 2))),
                () => items.Items.Count == 29 && !stack.Contains(removed) && Near(offset));
            await WaitUntilAsync(() => !menu.IsOpen);
            await Task.Delay(175);
            SaveScreenshot(surface, "stack-viewport-removed");

            var appendFrame = await MeasureFrameAsync(() => stack.Add(Entry(31)), () =>
                items.Items.Count == 30 && Row(29).Entry.Id == 31 && AtBottom() && RealizedRow(Row(29)) is not null);
            await Task.Delay(175);
            SaveScreenshot(surface, "stack-viewport-appended");

            var bottom = scroll.VerticalOffset;
            ClickReverse();
            await WaitUntilAsync(() => Row(0).Entry.Id == 31 && Near(bottom));
            var prependFrame = await MeasureFrameAsync(() => stack.Add(Entry(32)), () =>
                items.Items.Count == 31 && Row(0).Entry.Id == 32 && Near(0) && RealizedRow(Row(0)) is not null);
            await Task.Delay(175);
            SaveScreenshot(surface, "stack-viewport-prepended");
            Require(NativeMethods.GetForegroundWindow() == target && editor.IsKeyboardFocused,
                "反转和更改队列后原编辑器保有焦点");
            Console.WriteLine(JsonSerializer.Serialize(new { reverseFrame, removeFrame, appendFrame, prependFrame }));
        }
        finally
        {
            stack.Close();
            editorWindow.Close();
        }
    }
}
