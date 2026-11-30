using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyPrivacySaveAsync(Application application, bool exclusionList = false)
    {
        var directory = Directory.CreateTempSubdirectory("pasto-privacy-save-");
        var path = Path.Combine(directory.FullName, "settings.json");
        var controller = new AppController(application, directory.FullName, allowLaunchAtLogin: false);
        try
        {
            await controller.StartAsync();
            var cards = (ListBox)application.Windows.OfType<PanelWindow>().Single().FindName("_cards");
            SendChord(0x10, 0x12, 0x56);
            await WaitUntilAsync(() => cards.IsKeyboardFocusWithin);
            SendChord(0x11, 0xbc);
            await WaitUntilAsync(() => application.Windows.OfType<SettingsWindow>().Any(window => window.IsVisible && window.IsActive));
            var window = application.Windows.OfType<SettingsWindow>().Single();
            ((ListBox)window.FindName("Tabs")).SelectedIndex = 1;
            if (exclusionList)
            {
                await VerifyExclusionListSaveAsync(window, directory.FullName, path);
                return;
            }
            var surface = (Grid)window.FindName("SettingsContent");
            var toggle = (CheckBox)window.FindName("IgnoreTransientClipboard");
            var status = (TextBlock)window.FindName("Status");
            await WaitUntilAsync(() => toggle.IsVisible && toggle.ActualWidth > 0);
            var display = (ClippedBorder)window.FindName("PrivacyDisplayGroup");
            var capture = (ClippedBorder)window.FindName("PrivacyCaptureGroup");
            RequirePrivacyClip(display);
            var captureClip = RequirePrivacyClip(capture);
            var track = (Border)toggle.Template.FindName("Track", toggle);
            var thumb = (Border)toggle.Template.FindName("Thumb", toggle);
            Require(track.Width == 26 && track.Height == 15 && thumb.Width == 13 && thumb.Height == 13 &&
                thumb.HorizontalAlignment == HorizontalAlignment.Right, "开关使用 26 × 15 点迷你轨道与圆形滑块");
            Require(toggle.IsChecked == true, "初始状态忽略瞬时内容");
            SaveScreenshot(surface, "settings-privacy-save-before");

            void ClickToggle() => ClickScreen(toggle.PointToScreen(new Point(toggle.ActualWidth / 2, toggle.ActualHeight / 2)));
            double lockedFrame;
            using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                lockedFrame = await MeasureFrameAsync(ClickToggle, () => toggle.IsChecked == false);
                await WaitUntilAsync(() => status.IsVisible && status.Text.StartsWith("未能保存隐私设置", StringComparison.Ordinal));
                Require(WindowsPreferences.Read(path).IgnoreTransientClipboard &&
                    toggle.IsChecked == false && window.IsActive, "写入受阻时保留新开关状态及原焦点窗");
                Require(ReferenceEquals(RequirePrivacyClip(capture), captureClip), "切换开关时保留同尺寸分组裁切");
                Require(thumb.HorizontalAlignment == HorizontalAlignment.Left, "关闭时滑块沿同一外框移到左侧");
                SaveScreenshot(surface, "settings-privacy-save-locked");

                const string marker = "隐私设置锁文件期间捕获的合成瞬时记录";
                var data = new DataObject();
                data.SetData(DataFormats.UnicodeText, marker);
                data.SetData("org.nspasteboard.TransientType", "Pasto fixture");
                Clipboard.SetDataObject(data, copy: true);
                await using var profile = new ClipboardRepository(directory.FullName);
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                while (!(await profile.SearchAsync(marker, limit: 1, cancellationToken: timeout.Token)).Items
                    .Any(item => item.Preview == marker))
                    await Task.Delay(20, timeout.Token);
                Require(WindowsPreferences.Read(path).IgnorePrivateClipboard, "其他隐私开关保持原设定");
            }

            ClickToggle();
            await WaitUntilAsync(() => toggle.IsChecked == true);
            ClickToggle();
            await WaitUntilAsync(() => toggle.IsChecked == false && !WindowsPreferences.Read(path).IgnoreTransientClipboard);
            ClickToggle();
            await WaitUntilAsync(() => toggle.IsChecked == true && WindowsPreferences.Read(path).IgnoreTransientClipboard);
            Require(!status.IsVisible && window.IsActive, "解除占用后的保存更新磁盘并清除错误提示");
            SaveScreenshot(surface, "settings-privacy-save-restored");
            Console.WriteLine(JsonSerializer.Serialize(new { lockedFrame }));
        }
        finally
        {
            await controller.ExitAsync();
            directory.Delete(recursive: true);
        }
    }

    private static async Task VerifyExclusionListSaveAsync(SettingsWindow window, string directory, string path)
    {
        var executable = Environment.ProcessPath ?? throw new InvalidOperationException("无法读取测试应用路径。");
        var list = (ListBox)window.FindName("ExcludedApplications");
        var remove = (Button)window.FindName("RemoveExcludedApplication");
        var status = (TextBlock)window.FindName("Status");
        var surface = (Grid)window.FindName("SettingsContent");
        var empty = (TextBlock)window.FindName("NoExcludedApplications");
        var frame = (ClippedBorder)window.FindName("PrivacyExclusionGroup");
        await using var profile = new ClipboardRepository(directory);

        async Task<bool> ContainsAsync(string value, CancellationToken cancellationToken = default) =>
            (await profile.SearchAsync(value, limit: 1, cancellationToken: cancellationToken)).Items
                .Any(item => item.Preview == value);

        async Task WaitForCaptureAsync(string value)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            while (!await ContainsAsync(value, timeout.Token))
                await Task.Delay(20, timeout.Token);
        }

        const string blocked = "Pasto 排除列表阻止的合成测试内容";
        const string allowedBefore = "Pasto 添加排除项前接收的合成内容";
        const string allowedAfter = "Pasto 移除排除项后接收的合成内容";
        Clipboard.SetText(allowedBefore);
        await WaitForCaptureAsync(allowedBefore);
        await WaitUntilAsync(() => empty.IsVisible && list.Items.Count == 0);
        RequirePrivacyClip(frame);
        SaveScreenshot(surface, "settings-exclusions-before");

        double addFrame;
        double removeFrame;
        using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            addFrame = await MeasureFrameAsync(() => window.AddExcludedApplications([executable, executable.ToUpperInvariant()]),
                () => list.Items.Count == 1 && !empty.IsVisible);
            await WaitUntilAsync(() => status.IsVisible && status.Text.StartsWith("未能保存隐私设置", StringComparison.Ordinal));
            Require(WindowsPreferences.Read(path).ExcludedApplications.Length == 0, "文件占用时新增只应用到当前会话");
            SaveScreenshot(surface, "settings-exclusions-added");

            Clipboard.SetText(blocked);
            await Task.Delay(400);
            Require(!await ContainsAsync(blocked), "来源应用被排除时，观察期内未写入历史");
            await WaitUntilAsync(() => list.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem);
            var row = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0)!;
            ClickScreen(row.PointToScreen(new Point(row.ActualWidth / 2, row.ActualHeight / 2)));
            await WaitUntilAsync(() => remove.IsEnabled && list.SelectedItems.Count == 1);
            RequirePrivacyClip(frame);
            SaveScreenshot(surface, "settings-exclusions-selected");

            removeFrame = await MeasureFrameAsync(() => SendChord(0x2e),
                () => list.Items.Count == 0 && empty.IsVisible && !remove.IsEnabled);
            Clipboard.SetText(allowedAfter);
            await WaitForCaptureAsync(allowedAfter);
            Require(!await ContainsAsync(blocked), "解除排除后接收同一来源的下一次复制");
            SaveScreenshot(surface, "settings-exclusions-removed");
        }

        window.AddExcludedApplications([executable]);
        await WaitUntilAsync(() => WindowsPreferences.Read(path).ExcludedApplications.SequenceEqual([executable]));
        SaveScreenshot(surface, "settings-exclusions-saved");

        window.AddExcludedApplications(Enumerable.Range(1, 8)
            .Select(index => Path.Combine(directory, $"QA 隐私对照 {index:D2}.exe")));
        await WaitUntilAsync(() => list.Items.Count == 9 && Math.Abs(list.ActualHeight - 180) <= 0.5 &&
            list.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem { ActualHeight: > 0 });
        var scrollClip = RequirePrivacyClip(frame);
        var firstRow = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0);
        Require(Math.Abs(firstRow.ActualHeight - 32) <= 0.5 && firstRow.BorderThickness.Bottom == 1,
            "忽略应用行高为 32 点并有底部分隔线");
        firstRow.BringIntoView();
        firstRow.Focus();
        await WaitUntilAsync(() => list.IsKeyboardFocusWithin);
        SendChord(0x23);
        await WaitUntilAsync(() => ReferenceEquals(list.SelectedItem, list.Items[list.Items.Count - 1]) &&
            Descendants<ScrollViewer>(list).Any(scroller => scroller.VerticalOffset > 0));
        Require(ReferenceEquals(scrollClip, RequirePrivacyClip(frame)) && remove.IsEnabled,
            "滚动到末项并选中时复用列表与底部按钮的连续外框");
        SaveScreenshot(surface, "settings-exclusions-scrolled");
        Console.WriteLine(JsonSerializer.Serialize(new { addFrame, removeFrame }));
    }

    private static StreamGeometry RequirePrivacyClip(ClippedBorder frame)
    {
        if (frame.UseContinuousCorners && frame.CornerRadius.TopLeft == 12 &&
            frame.Clip is StreamGeometry { IsFrozen: true } clip &&
            !clip.FillContains(new Point(0.5, 0.5)) && clip.FillContains(new Point(12, 12)))
            return clip;
        throw new InvalidOperationException("隐私分组需要用 12 点连续圆角裁切背景与子控件。");
    }
}
