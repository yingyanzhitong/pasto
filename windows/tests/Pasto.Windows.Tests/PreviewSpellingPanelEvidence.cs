using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyPreviewSpellingPanelAsync(bool verifyLanguage = false)
    {
        const string text = "A reciept and a mispelled word.";
        var directory = Directory.CreateTempSubdirectory("pasto-preview-spelling-panel-");
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            var id = await repository.SaveAsync(new(ClipboardKind.Text, text, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(text) }));
            var panel = new PanelWindow(repository);
            try
            {
                var clipboard = NativeMethods.GetClipboardSequenceNumber();
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                panel.ApplyPanelAppearance(false);
                var cards = (ListBox)panel.FindName("_cards");
                var preview = (Popup)panel.FindName("CardPreview");
                var body = (ContentControl)panel.FindName("CardPreviewBody");
                await WaitUntilAsync(() => cards.IsKeyboardFocusWithin && cards.SelectedItem is CardSlot slot && slot.Entry.Id == id);
                SendChord(0x20);
                await WaitUntilAsync(() => preview.IsOpen && body.Content is TextBox { Text: text, IsArrangeValid: true });
                var editor = (TextBox)body.Content;
                var popup = await OpenSpellingPanelAsync(editor, verifyLanguage ? null : "preview-spelling-panel-menu");
                await WaitForIssueAsync(popup, editor, "reciept", "receipt");
                if (verifyLanguage)
                {
                    var picker = Descendants<ComboBox>(popup).Single(control => AutomationProperties.GetName(control) == "拼写语言");
                    await WaitUntilAsync(() => picker.IsEnabled && picker.IsArrangeValid);
                    Require(picker.SelectedIndex == 0 && picker.SelectedValue is null, "拼写面板默认按正文识别语言");
                    SaveScreenshot(popup, "preview-spelling-language-automatic");

                    var french = await PreviewSpellingLanguage.DetectAsync(
                        "Bonjour, je voudrais un reçu. Pourriez-vous me donner la facture, s'il vous plaît ?", CancellationToken.None);
                    Require(string.Equals(french.FirstOrDefault(), "fr", StringComparison.OrdinalIgnoreCase),
                        "本机语言检测按文稿识别法语");
                    var available = await PreviewSpelling.InstalledLanguagesAsync(CancellationToken.None);
                    var expected = PreviewSpellingLanguage.Choose(available, ["fr"], "en-US");
                    if (expected?.StartsWith("fr", StringComparison.OrdinalIgnoreCase) == true)
                    {
                        const string phrase = "Bonjour, je voudrais un reçu.";
                        var automatic = await PreviewSpelling.ReadAsync(phrase, expected, CancellationToken.None);
                        var english = await PreviewSpelling.ReadAsync(phrase, "en-US", CancellationToken.None);
                        Require(automatic.Length == 0 && english.Length > 0, "有法语词典时，切换语言会改变文稿的检查结果");
                    }

                    var dropdown = (Popup)picker.Template.FindName("PART_Popup", picker);
                    ClickCenter(picker);
                    await WaitUntilAsync(() => dropdown.Child is FrameworkElement { ActualHeight: > 0 } && dropdown.IsOpen);
                    SaveScreenshot((FrameworkElement)dropdown.Child, "preview-spelling-language-picker");
                    SendChord(0x1B);
                    await WaitUntilAsync(() => !picker.IsDropDownOpen);
                    Require(popup.IsVisible && picker.SelectedValue is null, "Esc 先关闭语言列表并保留原选择");

                    await PickLanguageAsync(picker, dropdown, "en-US");
                    await WaitForIssueAsync(popup, editor, "reciept", "receipt");
                    SaveScreenshot(popup, "preview-spelling-language-explicit");

                    await PickLanguageAsync(picker, dropdown, null);
                    await WaitForIssueAsync(popup, editor, "reciept", "receipt");
                    SaveScreenshot(popup, "preview-spelling-language-restored");
                    Require(editor.Text == text && NativeMethods.GetClipboardSequenceNumber() == clipboard,
                        "切换拼写语言保留预览原文与剪贴板");
                    return;
                }
                SaveScreenshot(popup, "preview-spelling-panel-open");

                ClickCenter(Action(popup, "查找下一处"));
                await WaitForIssueAsync(popup, editor, "mispelled", "misspelled");
                SaveScreenshot(popup, "preview-spelling-panel-next");

                ClickCenter(Action(popup, "忽略"));
                await WaitForIssueAsync(popup, editor, "reciept", "receipt");
                SaveScreenshot(popup, "preview-spelling-panel-ignore");
                ClickCenter(Action(popup, "查找下一处"));
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                await WaitForIssueAsync(popup, editor, "reciept", "receipt");
                Require(editor.Text == text, "忽略仅作用于当前检查会话");

                ClickCenter(Action(popup, "重新建议"));
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                await WaitForIssueAsync(popup, editor, "reciept", "receipt");
                SaveScreenshot(popup, "preview-spelling-panel-guess");
                SendChord(0x1B);
                await WaitUntilAsync(() => SpellingPane() is null);
                Require(preview.IsOpen && editor.SelectedText == "reciept", "Esc 关闭拼写面板并保留选区");
                SaveScreenshot((FrameworkElement)preview.Child, "preview-spelling-panel-closed");

                panel.ApplyPanelAppearance(true);
                var entry = await repository.ReadEntryAsync(id) ?? throw new InvalidOperationException();
                panel.ShowStandaloneCardPreview(entry);
                var window = Application.Current.Windows.OfType<CardPreviewWindow>().Single(candidate => candidate.IsVisible);
                var detached = (ContentControl)window.FindName("PreviewBody");
                await WaitUntilAsync(() => detached.Content is TextBox { Text: text, IsArrangeValid: true });
                editor = (TextBox)detached.Content;
                popup = await OpenSpellingPanelAsync(editor);
                await WaitForIssueAsync(popup, editor, "reciept", "receipt");
                SaveScreenshot(popup, "preview-spelling-panel-detached");
                ClickCenter(Action(popup, "查找下一处"));
                await WaitForIssueAsync(popup, editor, "mispelled", "misspelled");
                Require(NativeMethods.GetClipboardSequenceNumber() == clipboard, "检查和建议保持系统剪贴板");
                window.Close();
                await WaitUntilAsync(() => SpellingPane() is null);
            }
            finally { panel.CloseForExit(); }
        }
        finally { directory.Delete(recursive: true); }

        static FrameworkElement? SpellingPane() => PresentationSource.CurrentSources.Cast<PresentationSource>()
            .Where(source => source.RootVisual is not null)
            .SelectMany(source => Descendants<Border>(source.RootVisual!))
            .FirstOrDefault(border => border.IsVisible && border.ActualHeight > 0 &&
                AutomationProperties.GetName(border) == "正文拼写面板");

        static Button Action(FrameworkElement pane, string title) =>
            Descendants<Button>(pane).Single(button => Equals(button.Content, title));

        static void ClickCenter(FrameworkElement control) =>
            ClickScreen(control.PointToScreen(new Point(control.ActualWidth / 2, control.ActualHeight / 2)));

        static async Task PickLanguageAsync(ComboBox picker, Popup dropdown, string? tag)
        {
            ClickCenter(picker);
            await WaitUntilAsync(() => dropdown.IsOpen);
            var index = 0;
            if (tag is not null)
            {
                var option = picker.Items.OfType<PreviewSpellingPopup.LanguageOption>()
                    .Single(candidate => string.Equals(candidate.Tag, tag, StringComparison.OrdinalIgnoreCase));
                index = picker.Items.IndexOf(option);
            }
            await WaitUntilAsync(() => picker.ItemContainerGenerator.ContainerFromIndex(index) is ComboBoxItem);
            var item = (ComboBoxItem)picker.ItemContainerGenerator.ContainerFromIndex(index);
            item.BringIntoView();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            ClickCenter(item);
            await WaitUntilAsync(() => !dropdown.IsOpen &&
                string.Equals(picker.SelectedValue as string, tag, StringComparison.OrdinalIgnoreCase));
        }

        static Task WaitForIssueAsync(FrameworkElement pane, TextBox editor, string word, string suggestion) =>
            WaitUntilAsync(() => pane.IsVisible && editor.SelectedText == word &&
                Descendants<TextBlock>(pane).Any(label => label.Text.Equals(suggestion, StringComparison.OrdinalIgnoreCase)));

        static async Task<FrameworkElement> OpenSpellingPanelAsync(TextBox editor, string? menuScreenshot = null)
        {
            editor.Focus();
            editor.Select(0, 0);
            var first = editor.GetRectFromCharacterIndex(0);
            ClickScreen(editor.PointToScreen(new Point(first.Left + 1, first.Top + first.Height / 2)), rightButton: true);
            await WaitUntilAsync(() => editor.ContextMenu is { IsOpen: true, ActualHeight: > 0 });
            var spelling = editor.ContextMenu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "拼写与语法"));
            ClickCenter(spelling);
            var submenu = (Popup)spelling.Template.FindName("PART_Popup", spelling);
            await WaitUntilAsync(() => submenu.IsOpen && submenu.Child is FrameworkElement { ActualHeight: > 0 });
            if (menuScreenshot is not null) SaveScreenshot((FrameworkElement)submenu.Child, menuScreenshot);
            var show = spelling.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "显示拼写面板…"));
            var elapsed = await MeasureFrameAsync(() => ClickCenter(show), () => SpellingPane() is not null);
            Console.WriteLine(FormattableString.Invariant($"Preview spelling panel click to first frame: {elapsed:F2} ms."));
            return SpellingPane()!;
        }
    }
}
