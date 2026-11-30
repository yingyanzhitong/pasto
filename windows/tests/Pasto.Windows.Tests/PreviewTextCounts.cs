using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyPreviewTextCountsAsync()
    {
        const string plain = "Pasto\t剪贴板\r\n参考行\n";
        const string expected = "14 个字符  ·  2 单词  ·  4 行";
        var folder = Directory.CreateTempSubdirectory("pasto-preview-text-counts-");
        try
        {
            await using var repository = new ClipboardRepository(folder.FullName);
            var richId = await repository.SaveAsync(new(ClipboardKind.Text, "带格式的统计样本", "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.Rtf] = Encoding.UTF8.GetBytes(
                    @"{\rtf1\ansi \b Pasto\b0\tab Clipboard\par second}") }));
            var plainId = await repository.SaveAsync(new(ClipboardKind.Text, plain, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(plain) }));
            var panel = new PanelWindow(repository);
            try
            {
                panel.ApplyPanelAppearance(false);
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                var cards = (ListBox)panel.FindName("_cards");
                var popup = (Popup)panel.FindName("CardPreview");
                var body = (ContentControl)panel.FindName("CardPreviewBody");
                var footer = (TextBlock)panel.FindName("CardPreviewFooter");
                await WaitUntilAsync(() => cards.IsKeyboardFocusWithin &&
                    cards.SelectedItem is CardSlot slot && slot.Entry.Id == plainId);
                var frame = await MeasureFrameAsync(() => SendChord(0x20),
                    () => popup.IsOpen && body.Content is TextBox box && box.Text.Contains("参考行") && footer.Text == expected);
                Require(footer.FontSize == 13 && footer.Margin.Left == 1 &&
                    Typography.GetNumeralAlignment(footer) == FontNumeralAlignment.Tabular,
                    "附着预览使用 13 点等宽数字，页脚距窗口边缘 12 点");
                SaveScreenshot((FrameworkElement)panel.FindName("CardPreviewSurface"), "preview-text-counts-anchored");

                var shownBody = body.Content;
                var header = (FrameworkElement)panel.FindName("CardPreviewHeader");
                var press = header.PointToScreen(new Point(header.ActualWidth / 2, header.ActualHeight / 2));
                await DragScreenToAsync(header, new Point(press.X + 90, press.Y - 16), null);
                await WaitUntilAsync(() => !popup.IsOpen &&
                    Application.Current.Windows.OfType<CardPreviewWindow>().Any(window => window.IsVisible));
                var detached = Application.Current.Windows.OfType<CardPreviewWindow>().Single(window => window.IsVisible);
                panel.ApplyPanelAppearance(true);
                var detachedFooter = (TextBlock)detached.FindName("PreviewFooter");
                Require(ReferenceEquals(shownBody, ((ContentControl)detached.FindName("PreviewBody")).Content) &&
                    detachedFooter.Text == expected && detachedFooter.FontSize == 13,
                    "拖离并切换深色后复用正文，保持页脚统计");
                SaveScreenshot(detached.Surface, "preview-text-counts-detached");
                detached.Close();

                panel.ApplyPanelAppearance(false);
                var richEntry = await repository.ReadEntryAsync(richId) ?? throw new InvalidOperationException();
                var richFrame = await MeasureFrameAsync(() => panel.ShowStandaloneCardPreview(richEntry), () =>
                    Application.Current.Windows.OfType<CardPreviewWindow>().SingleOrDefault() is { IsVisible: true } window &&
                    ((ContentControl)window.FindName("PreviewBody")).Content is RichCardPreview &&
                    ((TextBlock)window.FindName("PreviewFooter")).Text == "22 个字符  ·  2 单词  ·  2 行");
                var rich = Application.Current.Windows.OfType<CardPreviewWindow>().Single(window => window.IsVisible);
                SaveScreenshot(rich.Surface, "preview-text-counts-rich");
                rich.Close();
                Console.WriteLine(FormattableString.Invariant(
                    $"Text preview footer frames: plain {frame:F2} ms, RTF {richFrame:F2} ms."));
            }
            finally { panel.CloseForExit(); }
        }
        finally { folder.Delete(recursive: true); }
    }
}
