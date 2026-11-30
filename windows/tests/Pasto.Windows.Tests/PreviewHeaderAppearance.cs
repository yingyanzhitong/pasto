using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Pasto.Windows;

internal static partial class Program
{
    private static void VerifyPreviewHeaderGeometry(FrameworkElement surface, Button share, Button edit, Action<bool, string> check)
    {
        surface.UpdateLayout();
        var group = Descendants<PreviewGroupButton>(surface).Single();
        var close = Descendants<Button>(surface).Single(button => AutomationProperties.GetName(button) == "关闭预览");
        var title = Descendants<TextBlock>(surface).Single(label => label.Name is "CardPreviewTitle" or "PreviewTitle");
        var sharePoint = share.TranslatePoint(default, surface);
        var editPoint = edit.TranslatePoint(default, surface);
        var groupPoint = group.TranslatePoint(default, surface);
        static bool Near(double actual, double expected) => Math.Abs(actual - expected) <= 1;
        check(Near(share.ActualHeight, 22) && Near(group.ActualHeight, 22) && Near(edit.ActualHeight, 22) &&
            Near(share.ActualWidth, 32) && Near(group.ActualWidth, 43) && Near(edit.ActualWidth, 42) &&
            Near(close.ActualWidth, 15) && Near(close.ActualHeight, 15) &&
            Near(close.TranslatePoint(default, surface).X, 10) && Near(title.TranslatePoint(default, surface).X, 33) &&
            Near(sharePoint.X - groupPoint.X, 51) && Near(editPoint.X - sharePoint.X, 40) &&
            Near(surface.ActualWidth - editPoint.X, 50),
            "预览标题栏保留 macOS 的按钮尺寸、标题起点、间距与右边距");
    }

    private static async Task VerifyPreviewHeaderAsync(PanelWindow panel, FrameworkElement surface, Button share, Button edit,
        Action<bool, string> check)
    {
        VerifyPreviewHeaderGeometry(surface, share, edit, check);
        await WaitUntilAsync(() => share.IsEnabled);
        static void MoveTo(FrameworkElement element, Point point)
        {
            var target = element.PointToScreen(point);
            if (!SetCursorPos((int)target.X, (int)target.Y)) throw new InvalidOperationException("无法定位鼠标以测试预览标题栏。");
        }
        static void Center(FrameworkElement element) => MoveTo(element, new Point(element.ActualWidth / 2, element.ActualHeight / 2));
        static bool HasFill(Button button, byte alpha, byte red) =>
            button.Template.FindName("ButtonBackground", button) is Border
            { Background: SolidColorBrush brush } && brush.Color.A == alpha && brush.Color.R == red;
        foreach (var dark in new[] { false, true })
        {
            var key = dark ? "dark" : "light";
            panel.ApplyPanelAppearance(dark);
            MoveTo(surface, new Point(surface.ActualWidth / 2, 19));
            await WaitUntilAsync(() => !share.IsMouseOver && !edit.IsMouseOver);
            SaveScreenshot(surface, $"preview-header-{key}-idle");
            var channel = dark ? (byte)255 : (byte)0;
            var hoverFrame = await MeasureFrameAsync(() => Center(share), () => share.IsMouseOver && HasFill(share, 13, channel));
            Console.WriteLine(FormattableString.Invariant($"Preview header ({key}) share hover to WPF frame: {hoverFrame:F2} ms"));
            SaveScreenshot(surface, $"preview-header-{key}-share-hover");
            Center(edit);
            await WaitUntilAsync(() => edit.IsMouseOver && HasFill(edit, 13, channel));
            SaveScreenshot(surface, $"preview-header-{key}-edit-hover");

            mouse_event(0x0002, 0, 0, 0, IntPtr.Zero);
            try
            {
                await WaitUntilAsync(() => edit.IsPressed && HasFill(edit, 38, channel));
                SaveScreenshot(surface, $"preview-header-{key}-edit-pressed");
            }
            finally
            {
                MoveTo(surface, new Point(surface.ActualWidth / 2, 19));
                mouse_event(0x0004, 0, 0, 0, IntPtr.Zero);
            }

            share.IsEnabled = false;
            try
            {
                Center(share);
                await WaitUntilAsync(() => HasFill(share, 0, 255));
                var expected = dark ? 103 : 200;
                check(share.Foreground is SolidColorBrush brush && brush.Color.R == expected && !share.IsPressed,
                    "禁用分享保留位置，使用专属灰度并取消悬停反馈");
                SaveScreenshot(surface, $"preview-header-{key}-share-disabled");
            }
            finally { share.IsEnabled = true; }
        }
        MoveTo(surface, new Point(surface.ActualWidth / 2, 19));
        panel.ApplyPanelAppearance(false);
    }
}
