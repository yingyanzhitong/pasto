using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyCopyFeedbackAsync(Application application)
    {
        var directory = Directory.CreateTempSubdirectory("pasto-copy-feedback-");
        var path = Path.Combine(directory.FullName, "settings.json");
        new WindowsPreferences { PasteToActiveApp = false }.Save(path);
        const string fixture = "复制提示测试文本";
        await using (var repository = new ClipboardRepository(directory.FullName))
            await repository.SaveAsync(new(ClipboardKind.Text, fixture, "测试应用", new Dictionary<string, byte[]>
            {
                [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(fixture),
                [DataFormats.Rtf] = Encoding.UTF8.GetBytes(@"{\rtf1\ansi\b Copy feedback sample}")
            }));
        var controller = new AppController(application, directory.FullName, allowLaunchAtLogin: false);
        try
        {
            await controller.StartAsync();
            var panel = application.Windows.OfType<PanelWindow>().Single();
            panel.ApplyPanelAppearance(dark: false);
            var cards = (ListBox)panel.FindName("_cards");
            async Task OpenPanelAsync()
            {
                await WaitUntilAsync(() => !panel.IsVisible);
                SendChord(0x10, 0x12, 0x56);
                await WaitUntilAsync(() => cards.IsKeyboardFocusWithin && cards.SelectedItem is CardSlot);
            }
            async Task<SettingsWindow> OpenSettingsAsync()
            {
                await OpenPanelAsync();
                SendChord(0x11, 0xbc);
                await WaitUntilAsync(() => application.Windows.OfType<SettingsWindow>().Any(window => window.IsActive));
                return application.Windows.OfType<SettingsWindow>().Single();
            }
            PanelFeedbackOverlay? Feedback() => application.Windows.OfType<PanelFeedbackOverlay>()
                .SingleOrDefault(window => window.IsVisible && window.Title == "已复制" && window.ActualWidth > 0);
            static void Click(FrameworkElement element) => ClickScreen(element.PointToScreen(
                new Point(element.ActualWidth / 2, element.ActualHeight / 2)));

            SettingsWindow reopened;
            using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var settings = await OpenSettingsAsync();
                var plainText = (CheckBox)settings.FindName("PlainText");
                var status = (TextBlock)settings.FindName("Status");
                plainText.BringIntoView();
                var settingsFrame = await MeasureFrameAsync(() => Click(plainText), () => plainText.IsChecked == true);
                await WaitUntilAsync(() => status.IsVisible && status.Text.StartsWith("未能保存通用设置", StringComparison.Ordinal));
                Require(!WindowsPreferences.Read(path).PlainText, "设置文件被占用时，纯文本开关仍先更新会话");
                SaveScreenshot((Grid)settings.FindName("SettingsContent"), "copy-feedback-general-locked");
                settings.Close();

                await OpenPanelAsync();
                var copyFrame = await MeasureFrameAsync(() => SendChord(0x11, 0x43), () => Feedback() is not null);
                var normal = Feedback()!;
                Require(!normal.IsActive && !normal.IsHitTestVisible && Clipboard.GetText() == fixture &&
                    Clipboard.ContainsData(DataFormats.Rtf), "显式复制保留已存格式，浮层不抢焦点且可穿透");
                SaveScreenshot(normal, "copy-feedback-explicit");
                await WaitUntilAsync(() => !normal.IsVisible);

                panel.ApplyPanelAppearance(dark: true);
                await OpenPanelAsync();
                var pasteFrame = await MeasureFrameAsync(() => SendChord(0x0d), () => Feedback() is not null);
                var interactive = Feedback()!;
                Require(ReferenceEquals(normal, interactive) && interactive.IsHitTestVisible && !interactive.IsActive &&
                    Clipboard.GetText() == fixture && !Clipboard.ContainsData(DataFormats.Rtf), "到剪贴板模式遵循纯文本设置并显示启用入口");
                SaveScreenshot(interactive, "copy-feedback-enable");
                var sequence = NativeMethods.GetClipboardSequenceNumber();
                Click(interactive);
                await WaitUntilAsync(() => !interactive.IsHitTestVisible);
                Require(NativeMethods.GetClipboardSequenceNumber() == sequence && !WindowsPreferences.Read(path).PasteToActiveApp,
                    "点击启用入口改变会话选项，保留剪贴板内容及占用中的设置文件");
                reopened = await OpenSettingsAsync();
                Require(((RadioButton)reopened.FindName("PasteToActiveApp")).IsChecked == true &&
                    ((CheckBox)reopened.FindName("PlainText")).IsChecked == true, "重新打开设置可见当前会话的选项");
                Console.WriteLine(FormattableString.Invariant($"General setting / explicit copy / clipboard-destination feedback first frame: {settingsFrame:F2} / {copyFrame:F2} / {pasteFrame:F2} ms."));
            }

            var sounds = (CheckBox)reopened.FindName("PlaySounds");
            sounds.BringIntoView();
            Click(sounds);
            await WaitUntilAsync(() => WindowsPreferences.Read(path) is { PasteToActiveApp: true, PlainText: true, PlaySounds: true });
            SaveScreenshot((Grid)reopened.FindName("SettingsContent"), "copy-feedback-general-enabled");
        }
        finally
        {
            await controller.ExitAsync();
            directory.Delete(recursive: true);
        }
    }
}
