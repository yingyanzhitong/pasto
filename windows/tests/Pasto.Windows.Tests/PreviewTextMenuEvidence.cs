using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyPreviewTextMenuAsync()
    {
        const string fixture = "Alpha beta gamma\n下一行 今日阅读。";
        var directory = Directory.CreateTempSubdirectory("pasto-preview-text-menu-");
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            var richId = await repository.SaveAsync(new(ClipboardKind.Text, "富文本菜单", "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.Rtf] = Encoding.UTF8.GetBytes(@"{\rtf1\ansi Alpha be\b ta\b0  gamma}") }));
            var longText = fixture + "\n" + string.Concat(Enumerable.Repeat("第二段原文\r\n", 4_500));
            var longId = await repository.SaveAsync(new(ClipboardKind.Text, longText, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(longText) }));
            var plainId = await repository.SaveAsync(new(ClipboardKind.Text, fixture, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(fixture) }));
            var panel = new PanelWindow(repository);
            try
            {
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                panel.ApplyPanelAppearance(false);
                var cards = (ListBox)panel.FindName("_cards");
                var popup = (Popup)panel.FindName("CardPreview");
                var body = (ContentControl)panel.FindName("CardPreviewBody");
                await WaitUntilAsync(() => cards.IsKeyboardFocusWithin && cards.SelectedItem is CardSlot slot && slot.Entry.Id == plainId);
                SendChord(0x20);
                await WaitUntilAsync(() => popup.IsOpen && body.Content is TextBox { Text: fixture, IsArrangeValid: true });
                var plain = (TextBox)body.Content;

                async Task<ContextMenu> OpenAtAsync(TextBoxBase target, Point point)
                {
                    var frame = await MeasureFrameAsync(() => ClickScreen(target.PointToScreen(point), rightButton: true),
                        () => target.ContextMenu is { IsOpen: true, IsArrangeValid: true, ActualHeight: > 0 });
                    var menu = target.ContextMenu;
                    var items = menu.Items.OfType<MenuItem>().Where(item =>
                        item.Header is string caption && !caption.StartsWith("查找“") && !caption.StartsWith("翻译")).ToArray();
                    Require(items.Select(item => item.Header).SequenceEqual(new object[] { "剪切", "拷贝", "粘贴", "粘贴并匹配样式", "分享…", "拼写与语法", "语音" }) &&
                        items[1].IsEnabled && items[^1].IsEnabled && !items[0].IsEnabled && !items[2].IsEnabled && !items[3].IsEnabled,
                        "圆角只读菜单可拷贝与分享文本，剪切与粘贴禁用");
                    Console.WriteLine(FormattableString.Invariant($"Preview text context menu first frame: {frame:F2} ms."));
                    return menu;
                }

                async Task CopyAsync(ContextMenu menu, string expected)
                {
                    var copy = menu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "拷贝"));
                    ClickScreen(copy.PointToScreen(new Point(copy.ActualWidth / 2, copy.ActualHeight / 2)));
                    await WaitUntilAsync(() => !menu.IsOpen && Clipboard.ContainsText() && Clipboard.GetText() == expected);
                }

                Point PlainPointAt(int index) => GlyphPoint(plain.GetRectFromCharacterIndex(index));

                plain.Select(0, 0);
                var menu = await OpenAtAsync(plain, PlainPointAt(8));
                Require(plain.SelectedText == "beta" && panel.IsPanelOpen && popup.IsOpen, "从光标状态右键选词且保持预览");
                SaveScreenshot(menu, "preview-text-menu-word");
                await CopyAsync(menu, "beta");

                plain.Select(0, 10);
                menu = await OpenAtAsync(plain, PlainPointAt(8));
                Require(plain.SelectedText == "Alpha beta" && ReferenceEquals(plain.ContextMenu, menu), "选区内右键保留整段并复用菜单");
                SaveScreenshot(menu, "preview-text-menu-selection");
                await CopyAsync(menu, "Alpha beta");

                menu = await OpenAtAsync(plain, PlainPointAt(13));
                Require(plain.SelectedText == "gamma", "选区外右键改选点击词");
                await CopyAsync(menu, "gamma");

                panel.ApplyPanelAppearance(true);
                await VerifyStandaloneAsync(longId, isLong: true, "preview-text-menu-long");
                await VerifyStandaloneAsync(richId, isLong: false, "preview-text-menu-rich");

                async Task VerifyStandaloneAsync(long id, bool isLong, string screenshot)
                {
                    var entry = await repository.ReadEntryAsync(id) ?? throw new InvalidOperationException();
                    panel.ShowStandaloneCardPreview(entry);
                    var window = Application.Current.Windows.OfType<CardPreviewWindow>().Single();
                    var standaloneBody = (ContentControl)window.FindName("PreviewBody");
                    await WaitUntilAsync(() => standaloneBody.Content is RichTextBox { IsArrangeValid: true } preview &&
                        (isLong ? preview is LongPlainTextPreview : preview is RichCardPreview));
                    var text = (RichTextBox)standaloneBody.Content;
                    var position = isLong
                        ? ((Paragraph)text.Document.Blocks.FirstBlock).Inlines.FirstInline.ContentStart.GetPositionAtOffset(8)
                        : RichWordPoint(text);
                    Require(position is not null, "测试文档包含可命中组成词的字符");
                    var current = await OpenAtAsync(text, GlyphPoint(position!.GetCharacterRect(LogicalDirection.Forward)));
                    Require(text.Selection.Text == "beta", "独立长文本或富文本菜单定位相同词");
                    SaveScreenshot(current, screenshot);
                    await CopyAsync(current, "beta");
                    if (!isLong) Require(Clipboard.ContainsData(DataFormats.Rtf), "富文本右键拷贝使用原有富文本导出");
                    window.Close();
                }
            }
            finally { panel.CloseForExit(); }
        }
        finally { directory.Delete(recursive: true); }

        static Point GlyphPoint(Rect bounds) => new(bounds.Left + 1, bounds.Top + bounds.Height / 2);

        static TextPointer? RichWordPoint(RichTextBox text)
        {
            for (TextPointer? position = text.Document.ContentStart; position is not null;
                 position = position.GetNextContextPosition(LogicalDirection.Forward))
            {
                var content = position.GetTextInRun(LogicalDirection.Forward);
                var part = content.IndexOf("ta", StringComparison.Ordinal);
                if (part >= 0) return position.GetPositionAtOffset(part + 1, LogicalDirection.Forward);
            }
            return null;
        }
    }
}
