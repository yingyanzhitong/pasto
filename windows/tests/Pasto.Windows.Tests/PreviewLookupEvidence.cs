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
    private static async Task VerifyPreviewLookupAsync()
    {
        const string fixture = "Alpha beta gamma\n剪贴板 历史记录。";
        var directory = Directory.CreateTempSubdirectory("pasto-preview-lookup-");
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
                await CheckLookupAsync(editor, "beta", "2nd letter of the Greek alphabet", "preview-lookup-anchored");
                SendChord(0x1B);
                await WaitUntilAsync(() => LookupSurface() is null);
                Require(preview.IsOpen && editor.SelectedText == "beta", "Escape 只关闭词典并保留正文选区");

                await CheckLookupAsync(editor, "Alpha beta gamma", "未找到释义", "preview-lookup-missing");
                ClickScreen(editor.PointToScreen(new Point(editor.ActualWidth - 8, editor.ActualHeight - 8)));
                await WaitUntilAsync(() => LookupSurface() is null);
                Require(preview.IsOpen, "点击释义外关闭释义并保留预览");

                panel.ApplyPanelAppearance(true);
                var entry = await repository.ReadEntryAsync(id) ?? throw new InvalidOperationException();
                panel.ShowStandaloneCardPreview(entry);
                var window = Application.Current.Windows.OfType<CardPreviewWindow>().Single(window => window.IsVisible);
                var detached = (ContentControl)window.FindName("PreviewBody");
                await WaitUntilAsync(() => detached.Content is TextBox { Text: fixture, IsArrangeValid: true });
                editor = (TextBox)detached.Content;
                await CheckLookupAsync(editor, "beta", "WordNet 3.1", "preview-lookup-detached");
                SendChord(0x1B);
                await WaitUntilAsync(() => LookupSurface() is null);
                Require(window.IsVisible && editor.SelectedText == "beta", "独立预览关闭释义后保留正文");
                await CheckLookupAsync(editor, "剪贴板", "clipboard", "preview-lookup-chinese");
                Require(sequence == NativeMethods.GetClipboardSequenceNumber(), "离线查词保持剪贴板序号");
                window.Close();
                await WaitUntilAsync(() => LookupSurface() is null);
            }
            finally { panel.CloseForExit(); }
        }
        finally { directory.Delete(recursive: true); }

        static FrameworkElement? LookupSurface() => PresentationSource.CurrentSources.Cast<PresentationSource>()
            .Where(source => source.RootVisual is not null)
            .SelectMany(source => Descendants<Border>(source.RootVisual!))
            .FirstOrDefault(border => border.IsVisible && border.ActualHeight > 0 && AutomationProperties.GetName(border) == "词典释义");

        static async Task CheckLookupAsync(TextBox editor, string term, string expected, string screenshot)
        {
            var index = editor.Text.IndexOf(term, StringComparison.Ordinal);
            editor.Focus();
            editor.Select(index, term.Length);
            var location = editor.GetRectFromCharacterIndex(index);
            ClickScreen(editor.PointToScreen(new Point(location.Left + 1, location.Top + location.Height / 2)), rightButton: true);
            await WaitUntilAsync(() => editor.ContextMenu is { IsOpen: true, ActualHeight: > 0 });
            var item = editor.ContextMenu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, $"查找“{term}”"));
            var position = item.PointToScreen(new Point(item.ActualWidth / 2, item.ActualHeight / 2));
            var firstFrame = await MeasureFrameAsync(() => ClickScreen(position), () => LookupSurface() is not null);
            await WaitUntilAsync(() => LookupSurface() is { } surface && Descendants<TextBlock>(surface)
                .Any(label => label.Text.Contains(expected, StringComparison.OrdinalIgnoreCase)));
            Require(editor.SelectedText == term, "查词使用当前正文选区");
            Console.WriteLine(FormattableString.Invariant($"Preview lookup click to first frame: {firstFrame:F2} ms."));
            SaveScreenshot(LookupSurface()!, screenshot);
        }
    }
}
