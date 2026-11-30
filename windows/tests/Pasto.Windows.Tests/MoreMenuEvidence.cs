using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyMoreMenuAsync(Application application)
    {
        var directory = Directory.CreateTempSubdirectory("pasto-more-menu-");
        AppController? controller = null;
        try
        {
            var settingsPath = Path.Combine(directory.FullName, "settings.json");
            await using var repository = new ClipboardRepository(directory.FullName);
            const string initial = "菜单对照 · 已保存的卡片";
            await repository.SaveAsync(new(ClipboardKind.Text, initial, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(initial) }));
            controller = new AppController(application, directory.FullName, allowLaunchAtLogin: false);
            await controller.StartAsync();
            var panel = application.Windows.OfType<PanelWindow>().Single();
            panel.ApplyPanelAppearance(dark: false);
            var button = (Button)panel.FindName("MenuButton");
            var menu = button.ContextMenu;
            var pause = menu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "暂停 Pasto"));
            var list = (ListBox)panel.FindName("_cards");
            static void Click(FrameworkElement element) => ClickScreen(element.PointToScreen(
                new Point(element.ActualWidth / 2, element.ActualHeight / 2)));
            async Task OpenPanelAsync()
            {
                SendChord(0x10, 0x12, 0x56);
                await WaitUntilAsync(() => panel.IsPanelOpen && list.IsKeyboardFocusWithin);
            }
            async Task OpenMenuAsync(string? screenshot = null)
            {
                var frame = await MeasureFrameAsync(() => Click(button), () => menu.IsOpen && menu.IsVisible && menu.ActualHeight > 0);
                if (screenshot is not null) SaveScreenshot(menu, screenshot);
                Console.WriteLine(FormattableString.Invariant($"More menu input to first frame {frame:F2} ms."));
            }
            async Task OpenPauseAsync(string screenshot, string[] expected)
            {
                pause.IsSubmenuOpen = true;
                var popup = (Popup)pause.Template.FindName("PART_Popup", pause);
                await WaitUntilAsync(() => popup.IsOpen && popup.Child is Border { ActualHeight: > 0 });
                Require(pause.Items.OfType<MenuItem>().Where(item => item.IsVisible).Select(item => item.Header as string)
                    .SequenceEqual(expected), "暂停子菜单只有当前状态的可用动作");
                SaveScreenshot((Border)popup.Child, screenshot);
            }
            MenuItem PauseAction(string title) => pause.Items.OfType<MenuItem>().Single(item => Equals(item.Header, title));
            PanelFeedbackOverlay? VisibleFeedback(string title) => application.Windows.OfType<PanelFeedbackOverlay>()
                .SingleOrDefault(window => window.IsVisible && window.Title == title && window.ActualWidth == 200 && window.ActualHeight == 200);
            var durations = new[] { "暂停", "暂停 15分钟", "暂停 30分钟", "暂停 1小时", "暂停 3小时", "暂停 8小时" };

            await OpenPanelAsync();
            await OpenMenuAsync("more-menu-open");
            Require(menu.Items.OfType<MenuItem>().Select(item => item.Header as string)
                    .SequenceEqual(new[] { "关于 Pasto", "新文本项", "设置…", "暂停 Pasto", "退出 Pasto" }),
                "更多操作按参考顺序显示");
            Require(Math.Abs(menu.ActualWidth - 215) <= 1 &&
                menu.Items.OfType<MenuItem>().All(item => Math.Abs(item.ActualHeight - 24) <= 1) &&
                Math.Abs(menu.PointToScreen(new Point(menu.ActualWidth, 0)).X -
                    button.PointToScreen(new Point(button.ActualWidth, button.ActualHeight)).X) <= 2,
                "菜单为 215 点宽、24 点行高并对齐按钮右缘");
            await OpenPauseAsync("more-menu-pause-options", durations);
            using (File.Open(settingsPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var pauseFrame = await MeasureFrameAsync(() => Click(PauseAction("暂停 15分钟")),
                    () => !menu.IsOpen && VisibleFeedback("Pasto 暂停") is not null);
                var paused = VisibleFeedback("Pasto 暂停")!;
                Require(!paused.IsActive && NativeMethods.GetForegroundWindow() == new WindowInteropHelper(panel).Handle,
                    "暂停提示显示但不获取前台焦点");
                Require(Descendants<TextBlock>(paused).Any(text => text.Text.StartsWith("直到 ", StringComparison.Ordinal)),
                    "暂停提示显示恢复时间");
                SaveScreenshot(paused, "more-menu-paused-feedback");
                Require(!WindowsPreferences.Read(settingsPath).CapturePaused, "设置文件仍被占用时已切换到暂停");
                Clipboard.SetText("占用设置文件时暂停 | " + Guid.NewGuid());
                await Task.Delay(300);
                Require((await repository.SearchAsync("")).Items.Select(entry => entry.Preview).SequenceEqual([initial]),
                    "无法写入设置仍立即暂停剪贴板采集");

                await OpenMenuAsync();
                await OpenPauseAsync("more-menu-resume", ["继续 Pasto"]);
                panel.ApplyPanelAppearance(dark: true);
                var resumeFrame = await MeasureFrameAsync(() => Click(PauseAction("继续 Pasto")),
                    () => !menu.IsOpen && VisibleFeedback("Pasto 恢复") is not null);
                Require(ReferenceEquals(paused, VisibleFeedback("Pasto 恢复")) && !paused.IsActive, "继续采集复用提示窗口且不抢焦点");
                SaveScreenshot(paused, "more-menu-resumed-feedback");
                await MeasureFrameAsync(() => Clipboard.SetText("占用设置文件时继续"),
                    () => FirstCardShows(list, "占用设置文件时继续"));
                await WaitUntilAsync(() => !paused.IsVisible);
                panel.ApplyPanelAppearance(dark: false);
                Console.WriteLine(FormattableString.Invariant($"Pause and resume feedback while settings are locked: {pauseFrame:F2} / {resumeFrame:F2} ms."));
            }

            await OpenMenuAsync();
            pause.IsSubmenuOpen = true;
            await WaitUntilAsync(() => PauseAction("暂停 15分钟").IsVisible);
            Click(PauseAction("暂停 15分钟"));
            await WaitUntilAsync(() => !menu.IsOpen && WindowsPreferences.Read(settingsPath).CapturePauseUntil is not null);
            var saved = WindowsPreferences.Read(settingsPath);
            Require(saved.CapturePaused && saved.CapturePauseUntil > DateTimeOffset.UtcNow.AddMinutes(14), "15 分钟暂停保存到期时间");
            Clipboard.SetText("暂停期间不保存 | " + Guid.NewGuid());
            await Task.Delay(250);
            Require((await repository.SearchAsync("")).Items.Select(entry => entry.Preview)
                    .SequenceEqual(["占用设置文件时继续", initial]),
                "暂停期间的新剪贴板内容不入库");

            await OpenMenuAsync();
            pause.IsSubmenuOpen = true;
            await WaitUntilAsync(() => PauseAction("继续 Pasto").IsVisible);
            Click(PauseAction("继续 Pasto"));
            await WaitUntilAsync(() => !menu.IsOpen && !WindowsPreferences.Read(settingsPath).CapturePaused);
            var frame = await MeasureFrameAsync(() => Clipboard.SetText("恢复后正常采集"),
                () => FirstCardShows(list, "恢复后正常采集"));
            Require((await repository.SearchAsync("暂停期间不保存")).Items.Count == 0, "继续采集未补录暂停期间的条目");
            SaveScreenshot(panel, "more-menu-capture-resumed");
            Console.WriteLine(FormattableString.Invariant($"Resumed clipboard notification to card frame {frame:F2} ms."));

            await OpenMenuAsync();
            Click(menu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "关于 Pasto")));
            await WaitUntilAsync(() => application.Windows.OfType<AboutWindow>().Any(window => window.IsActive));
            var about = application.Windows.OfType<AboutWindow>().Single();
            Require(Descendants<TextBlock>(about).Any(text => text.Text.StartsWith("当前版本 ")), "关于窗口显示实际版本");
            SaveScreenshot(about, "more-menu-about");
            SendChord(0x1b);
            await WaitUntilAsync(() => !about.IsVisible);
        }
        finally
        {
            if (controller is not null) await controller.ExitAsync();
            directory.Delete(recursive: true);
        }
    }
}
