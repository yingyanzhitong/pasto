using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyStackOccurrencesAsync()
    {
        var editor = new TextBox { Text = "Stack focus target" };
        var editorWindow = new Window { Width = 320, Height = 140, Content = editor };
        var stack = new StackWindow();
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
            var first = new ClipboardEntry(1, ClipboardKind.Text, "Stack 第一项", "合成数据", DateTimeOffset.UtcNow, null);
            var link = new ClipboardEntry(2, ClipboardKind.Link, "https://example.com/stack", "合成数据", DateTimeOffset.UtcNow, null);
            stack.AddSelection([first, link]);
            var oldest = (StackRow)items.Items[1];
            StackRow[] Rows() => items.Items.Cast<StackRow>().ToArray();
            Grid? Realized(StackRow row) => Descendants<Grid>(items).FirstOrDefault(grid =>
                ReferenceEquals(row, grid.DataContext) && grid.ContextMenu is not null);
            void VerifyTopInset(StackRow[] rows) => Require(rows.Select((row, index) =>
                    row.IsFirst == (index == 0) && Realized(row)?.Margin.Top == (index == 0 ? 10 : 0)).All(match => match),
                "仅当前第一行前保留 10 点留白");
            var firstFrame = await MeasureFrameAsync(() => stack.Add(first), () =>
                items.Items.Count == 3 && stack.ActualHeight == 164 && Realized((StackRow)items.Items[0]) is not null);
            var ordered = Rows();
            Require(ordered.Select(row => row.Entry.Id).SequenceEqual([first.Id, link.Id, first.Id]) &&
                ReferenceEquals(ordered[2], oldest) && !ReferenceEquals(ordered[0], oldest),
                "同一历史条目保留两个各自的入栈位置");
            await WaitUntilAsync(() => ordered.All(row => Realized(row) is { RenderTransform: not TranslateTransform }));
            VerifyTopInset(ordered);
            SaveScreenshot(surface, "stack-occurrences-light");
            var source = items.ItemsSource;
            var themeFrame = await MeasureFrameAsync(() => stack.ApplyAppearance(dark: true, transparency: true),
                () => surface.Background is SolidColorBrush { Color.R: 42, Color.A: 235 } &&
                      stack.Foreground is SolidColorBrush { Color.R: 238 });
            Require(ReferenceEquals(source, items.ItemsSource) && Rows().SequenceEqual(ordered) &&
                NativeMethods.GetForegroundWindow() == target && editor.IsKeyboardFocused,
                "切换外观不重建队列或改变焦点");
            SaveScreenshot(surface, "stack-occurrences-dark");
            stack.ApplyAppearance(dark: true, transparency: false);
            Require(surface.Background is SolidColorBrush { Color.A: 255 }, "关闭透明效果后使用实色");

            await WaitUntilAsync(() => Realized(oldest) is { });
            var clickedRow = Realized(oldest)!;
            ClickScreen(clickedRow.PointToScreen(new Point(80, 22)), rightButton: true);
            var menu = clickedRow.ContextMenu;
            await WaitUntilAsync(() => menu.IsOpen && ReferenceEquals(menu.DataContext, oldest));
            Require(Descendants<Border>(menu).Any(border => border.Name == "MenuSurfaceChrome" &&
                border.Background is SolidColorBrush { Color.R: 48 }), "行菜单使用深色背景");
            SaveScreenshot(menu, "stack-occurrences-dark-menu");
            var remove = menu.Items.OfType<MenuItem>().Single(row => Equals(row.Header, "移除"));
            ClickScreen(remove.PointToScreen(new Point(remove.ActualWidth / 2, remove.ActualHeight / 2)));
            await WaitUntilAsync(() => items.Items.Count == 2 && stack.ActualHeight == 120);
            Require(Rows().SequenceEqual(ordered[..2]) && !stack.Contains(oldest) && ReferenceEquals(stack.NextRow, ordered[0]),
                "右键只移除被点中的重复行，保留队首");
            VerifyTopInset(Rows());
            SaveScreenshot(surface, "stack-occurrences-removed");
            stack.ApplyAppearance(dark: false, transparency: true);
            stack.Reverse();
            stack.AddSelection([link, first]);
            await WaitUntilAsync(() => stack.ActualHeight == 208);
            Require(Rows().Select(row => row.Entry.Id).SequenceEqual([link.Id, first.Id, link.Id, first.Id]),
                "反转后按输入顺序追加每次入栈");
            await WaitUntilAsync(() => Rows().All(row => Realized(row) is { RenderTransform: not TranslateTransform }));
            VerifyTopInset(Rows());
            SaveScreenshot(surface, "stack-occurrences-reversed");
            Console.WriteLine(FormattableString.Invariant($"Stack repeated row frame {firstFrame:F2} ms, appearance frame {themeFrame:F2} ms."));
        }
        finally
        {
            stack.Close();
            editorWindow.Close();
        }
    }
}
