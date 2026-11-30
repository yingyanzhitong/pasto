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
    private static async Task VerifyPreviewSpellingAsync()
    {
        const string text = "A reciept and a mispelled word.\nShe go to the library. \"Straight quotes\" -- www.example.invalid.";
        const string first = "reciept", second = "mispelled";
        var directory = Directory.CreateTempSubdirectory("pasto-preview-spelling-");
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            var richId = await repository.SaveAsync(new(ClipboardKind.Text, text, "富文本测试", new Dictionary<string, byte[]>
            {
                [DataFormats.Rtf] = Encoding.UTF8.GetBytes(@"{\rtf1\ansi A reci\b ept\b0  and a mispelled word.\par She go to the library.}")
            }));
            var plainId = await repository.SaveAsync(new(ClipboardKind.Text, text, "纯文本测试",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(text) }));
            Require(richId != plainId, "测试原文格式独立保存");
            var panel = new PanelWindow(repository);
            try
            {
                var clipboard = NativeMethods.GetClipboardSequenceNumber();
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                panel.ApplyPanelAppearance(false);
                var cards = (ListBox)panel.FindName("_cards");
                var preview = (Popup)panel.FindName("CardPreview");
                var body = (ContentControl)panel.FindName("CardPreviewBody");
                await WaitUntilAsync(() => cards.IsKeyboardFocusWithin && cards.SelectedItem is CardSlot slot && slot.Entry.Id == plainId);
                SendChord(0x20);
                await WaitUntilAsync(() => preview.IsOpen && body.Content is TextBox { Text: text, IsArrangeValid: true });
                var plain = (TextBox)body.Content;
                plain.Select(0, 0);
                await CheckAsync(plain, plain.GetRectFromCharacterIndex(0), first, "preview-spelling-first", "preview-spelling-menu");
                await CheckAsync(plain, plain.GetRectFromCharacterIndex(plain.SelectionStart + 1), second, "preview-spelling-next");
                // Check after the final possible spelling error to exercise wrap independently of dictionary entries.
                plain.Select(plain.Text.Length, 0);
                SendChord(0x10, 0x79);
                await WaitUntilAsync(() => plain.ContextMenu is { IsOpen: true });
                await ActivateCheckAsync(plain, first, "preview-spelling-wrapped", menuScreenshot: null);
                Require(plain.Text == text && preview.IsOpen, "检查文稿保留原文和附着预览");

                panel.ApplyPanelAppearance(true);
                var entry = await repository.ReadEntryAsync(richId) ?? throw new InvalidOperationException();
                panel.ShowStandaloneCardPreview(entry);
                var window = Application.Current.Windows.OfType<CardPreviewWindow>().Single(candidate => candidate.IsVisible);
                var detached = (ContentControl)window.FindName("PreviewBody");
                await WaitUntilAsync(() => detached.Content is RichCardPreview { IsArrangeValid: true });
                var rich = (RichCardPreview)detached.Content;
                var originalRtf = new TextRange(rich.Document.ContentStart, rich.Document.ContentEnd).Text;
                var inset = rich.Document.ContentStart.GetNextInsertionPosition(LogicalDirection.Forward)!;
                rich.Selection.Select(inset, inset);
                await CheckAsync(rich, inset.GetCharacterRect(LogicalDirection.Forward), first, "preview-spelling-rich");
                Require(new TextRange(rich.Document.ContentStart, rich.Document.ContentEnd).Text == originalRtf &&
                    NativeMethods.GetClipboardSequenceNumber() == clipboard, "富文本跨格式定位保留正文和剪贴板");
                window.Close();
            }
            finally { panel.CloseForExit(); }
        }
        finally { directory.Delete(recursive: true); }

        static async Task CheckAsync(TextBoxBase editor, Rect bounds, string expected, string screenshot, string? menuScreenshot = null)
        {
            editor.Focus();
            var position = editor.PointToScreen(new Point(bounds.Left + 1, bounds.Top + bounds.Height / 2));
            ClickScreen(position, rightButton: true);
            await WaitUntilAsync(() => editor.ContextMenu is { IsOpen: true, ActualHeight: > 0 });
            await ActivateCheckAsync(editor, expected, screenshot, menuScreenshot);
        }

        static async Task ActivateCheckAsync(TextBoxBase editor, string expected, string screenshot, string? menuScreenshot)
        {
            var menu = editor.ContextMenu;
            var spelling = menu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "拼写与语法"));
            Click(spelling);
            var submenu = (Popup)spelling.Template.FindName("PART_Popup", spelling);
            await WaitUntilAsync(() => submenu.IsOpen && submenu.Child is FrameworkElement { ActualHeight: > 0 });
            if (menuScreenshot is not null) SaveScreenshot((FrameworkElement)submenu.Child, menuScreenshot);
            var check = spelling.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "立即检查文稿"));
            var elapsed = await MeasureFrameAsync(() => Click(check), () =>
                !menu.IsOpen && (editor is TextBox plain ? plain.SelectedText : ((RichTextBox)editor).Selection.Text) == expected);
            Console.WriteLine(FormattableString.Invariant($"Preview spelling command to selected word: {elapsed:F2} ms."));
            var preview = editor.Parent as FrameworkElement;
            SaveScreenshot(preview ?? editor, screenshot);
        }

        static void Click(MenuItem item) =>
            ClickScreen(item.PointToScreen(new Point(item.ActualWidth / 2, item.ActualHeight / 2)));
    }
}
