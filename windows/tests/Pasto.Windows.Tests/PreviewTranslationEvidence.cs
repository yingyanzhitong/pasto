using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyPreviewTranslationAsync()
    {
        const string english = "The clipboard keeps a history of what you copy.";
        const string chinese = "剪贴板保存你复制过的内容。";
        const string fixture = english + "\n" + chinese;
        var directory = Directory.CreateTempSubdirectory("pasto-preview-translation-");
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            var id = await repository.SaveAsync(new(ClipboardKind.Text, fixture, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(fixture) }));
            var panel = new PanelWindow(repository);
            try
            {
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                panel.ApplyPanelAppearance(false);
                var cards = (ListBox)panel.FindName("_cards");
                var preview = (Popup)panel.FindName("CardPreview");
                var body = (ContentControl)panel.FindName("CardPreviewBody");
                await WaitUntilAsync(() => cards.IsKeyboardFocusWithin && cards.SelectedItem is CardSlot slot && slot.Entry.Id == id);
                SendChord(0x20);
                await WaitUntilAsync(() => preview.IsOpen && body.Content is TextBox { Text: fixture, IsArrangeValid: true });
                var editor = (TextBox)body.Content;
                var sequence = NativeMethods.GetClipboardSequenceNumber();
                var popup = await OpenTranslationAsync(editor, english, "preview-translation-menu");
                await WaitForResultAsync(popup, "剪贴板保存了");
                SaveScreenshot(popup, "preview-translation-anchored");
                var direction = Descendants<Button>(popup).Single(button => AutomationProperties.GetName(button) == "切换翻译方向");
                ClickCenter(direction);
                await WaitUntilAsync(() => Equals(direction.Content, "简体中文  ⇄  英语"));
                SaveScreenshot(popup, "preview-translation-switched");
                ClickCenter(direction);
                await WaitForResultAsync(popup, "剪贴板保存了");
                SendChord(0x1B);
                await WaitUntilAsync(() => TranslationSurface() is null);
                Require(preview.IsOpen && editor.SelectedText == english && sequence == NativeMethods.GetClipboardSequenceNumber(),
                    "关闭翻译后保留正文选区及系统剪贴板");
                SaveScreenshot((FrameworkElement)preview.Child, "preview-translation-dismissed");

                panel.ApplyPanelAppearance(true);
                var entry = await repository.ReadEntryAsync(id) ?? throw new InvalidOperationException();
                panel.ShowStandaloneCardPreview(entry);
                var window = Application.Current.Windows.OfType<CardPreviewWindow>().Single(candidate => candidate.IsVisible);
                var detached = (ContentControl)window.FindName("PreviewBody");
                await WaitUntilAsync(() => detached.Content is TextBox { Text: fixture, IsArrangeValid: true });
                editor = (TextBox)detached.Content;
                popup = await OpenTranslationAsync(editor, chinese);
                await WaitForResultAsync(popup, "Clipboard saves what you copied.");
                SaveScreenshot(popup, "preview-translation-detached");
                var copy = Descendants<Button>(popup).Single(button => Equals(button.Content, "复制译文"));
                ClickCenter(copy);
                await WaitUntilAsync(() => Descendants<TextBlock>(popup).Any(text => text.Text == "已复制译文"));
                Require(Clipboard.GetText() == "Clipboard saves what you copied." && editor.SelectedText == chinese,
                    "只复制译文，保留原文选区");
                SaveScreenshot(popup, "preview-translation-copied");
                window.Close();
                await WaitUntilAsync(() => TranslationSurface() is null);
            }
            finally { panel.CloseForExit(); }
        }
        finally { directory.Delete(recursive: true); }

        static FrameworkElement? TranslationSurface() => PresentationSource.CurrentSources.Cast<PresentationSource>()
            .Where(source => source.RootVisual is not null)
            .SelectMany(source => Descendants<Border>(source.RootVisual!))
            .FirstOrDefault(border => border.IsVisible && border.ActualHeight > 0 &&
                AutomationProperties.GetName(border) == "正文翻译");

        static void ClickCenter(FrameworkElement element) =>
            ClickScreen(element.PointToScreen(new Point(element.ActualWidth / 2, element.ActualHeight / 2)));

        static async Task<FrameworkElement> OpenTranslationAsync(TextBox editor, string text, string? menuScreenshot = null)
        {
            var index = editor.Text.IndexOf(text, StringComparison.Ordinal);
            editor.Focus();
            editor.Select(index, text.Length);
            var location = editor.GetRectFromCharacterIndex(index + 1);
            ClickScreen(editor.PointToScreen(new Point(location.Left + 1, location.Top + location.Height / 2)), rightButton: true);
            await WaitUntilAsync(() => editor.ContextMenu is { IsOpen: true, ActualHeight: > 0 });
            var menu = editor.ContextMenu;
            if (menuScreenshot is not null) SaveScreenshot(menu, menuScreenshot);
            var item = menu.Items.OfType<MenuItem>().Single(candidate => candidate.Header is string label && label.StartsWith("翻译"));
            var frame = await MeasureFrameAsync(() => ClickCenter(item), () => TranslationSurface() is not null);
            Require(editor.SelectedText == text, "显示翻译时保留原文选区");
            Console.WriteLine(FormattableString.Invariant($"Preview translation click to first frame: {frame:F2} ms."));
            return TranslationSurface()!;
        }

        static async Task WaitForResultAsync(FrameworkElement popup, string expected)
        {
            var elapsed = Stopwatch.StartNew();
            while (elapsed.Elapsed < TimeSpan.FromSeconds(31))
            {
                var labels = Descendants<TextBlock>(popup).Select(label => label.Text).ToArray();
                if (labels.Any(label => label.Contains(expected, StringComparison.Ordinal)))
                {
                    Console.WriteLine(FormattableString.Invariant($"Preview translation after first frame: {elapsed.Elapsed.TotalMilliseconds:F2} ms."));
                    return;
                }
                if (labels.Any(label => label.StartsWith("无法运行离线翻译", StringComparison.Ordinal)))
                    throw new IOException("Windows offline translation runtime failed to start or translate.");
                await Task.Delay(12);
            }
            throw new TimeoutException("The translated text did not appear.");
        }
    }
}
