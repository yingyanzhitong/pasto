using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifySettingsRetentionAsync()
    {
        var temp = Directory.CreateTempSubdirectory("pasto-settings-retention-");
        var path = Path.Combine(temp.FullName, "settings.json");
        var initial = WindowsPreferences.Read(path, persistInitialDefaults: true);
        var settings = new SettingsWindow(initial, false, preferences => preferences.Save(path), () => Task.CompletedTask);
        try
        {
            Require(initial.HistoryDays == 7 && WindowsPreferences.Read(path).HistoryDays == 7, "新资料库的一周默认值持久化");
            settings.ApplySettingsAppearance(false);
            settings.Show();
            settings.Activate();
            var retention = (HistoryRetentionSlider)settings.FindName("Retention");
            var confirmation = (Grid)settings.FindName("Confirmation");
            var surface = (FrameworkElement)settings.Content;
            retention.BringIntoView();
            retention.Focus();
            await WaitUntilAsync(() => retention.IsKeyboardFocused && retention.ActualWidth > 100);
            Require(retention.Value == 2 && Descendants<System.Windows.Shapes.Ellipse>(retention).Count() == 5,
                "默认一周位置正确，显示五个主刻度");
            SaveScreenshot(surface, "settings-retention-week");

            var keyboard = await MeasureFrameAsync(() => SendChord(0x27), () =>
                AutomationProperties.GetHelpText(retention) == "保留 14 天" && !confirmation.IsVisible);
            Require(WindowsPreferences.Read(path).HistoryDays == 14, "一次右键到 14 天并立即保存");
            SaveScreenshot(surface, "settings-retention-fortnight");
            var track = Descendants<Track>(retention).Single();
            var start = track.Thumb.PointToScreen(new Point(track.Thumb.ActualWidth / 2, track.Thumb.ActualHeight / 2));
            var endX = track.Thumb.ActualWidth / 2 + (track.ActualWidth - track.Thumb.ActualWidth) * (3.14 - 1) / 4;
            var end = track.PointToScreen(new Point(endX, track.ActualHeight / 2));
            await DragScreenToAsync(track.Thumb, end, () =>
            {
                Require(AutomationProperties.GetHelpText(retention) == "保留 60 天" &&
                    WindowsPreferences.Read(path).HistoryDays == 14, "拖动时即时显示 60 天，松手前仍保存旧值");
                SaveScreenshot(surface, "settings-retention-drag");
                return Task.CompletedTask;
            }, startPoint: start);
            await WaitUntilAsync(() => WindowsPreferences.Read(path).HistoryDays == 60);
            SaveScreenshot(surface, "settings-retention-two-months");

            SendChord(0x24);
            await WaitUntilAsync(() => WindowsPreferences.Read(path).HistoryDays == 1);
            Require(!confirmation.IsVisible && retention.IsKeyboardFocused, "缩短保留期限直接保存并保留滑条焦点");
            SaveScreenshot(surface, "settings-retention-one-day");
            settings.ApplySettingsAppearance(true);
            await WaitUntilAsync(() => retention.IsVisible && retention.IsArrangeValid);
            SaveScreenshot(surface, "settings-retention-dark");
            Console.WriteLine(FormattableString.Invariant($"History retention key to WPF frame: {keyboard:F2} ms"));
        }
        finally
        {
            settings.Close();
            temp.Delete(recursive: true);
        }
    }
}
