using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyLongTextPreviewAsync()
    {
        const string head = "Pasto 长文本首行\n";
        const string line = "同一条原始内容需要保留。0123456789\r\n";
        const string tail = "Pasto 长文本末尾 🧑🏽‍💻";
        var fixture = head + string.Concat(Enumerable.Repeat(line, 1600)) + tail;
        var summary = new TextPreviewMetrics(36_825, 4, 3202).ToString();
        var folder = Directory.CreateTempSubdirectory("pasto-long-text-preview-");
        try
        {
            await using var repository = new ClipboardRepository(folder.FullName);
            var id = await repository.SaveAsync(new(ClipboardKind.Text, fixture, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(fixture) }));
            var panel = new PanelWindow(repository);
            try
            {
                panel.ApplyPanelAppearance(false);
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                var cards = (ListBox)panel.FindName("_cards");
                var popup = (Popup)panel.FindName("CardPreview");
                var body = (ContentControl)panel.FindName("CardPreviewBody");
                var footer = (TextBlock)panel.FindName("CardPreviewFooter");
                await WaitUntilAsync(() => cards.IsKeyboardFocusWithin && cards.SelectedItem is CardSlot slot && slot.Entry.Id == id);
                var firstFrame = await MeasureFrameAsync(() => SendChord(0x20),
                    () => popup.IsOpen && body.Content is FrameworkElement { IsVisible: true, IsArrangeValid: true });
                await WaitUntilAsync(() => body.Content is LongPlainTextPreview && footer.Text == summary);
                var preview = (LongPlainTextPreview)body.Content;
                var surface = (FrameworkElement)panel.FindName("CardPreviewSurface");
                var maximumHeight = Math.Max(240, (panel.PreviewMonitorSize?.Height ?? SystemParameters.PrimaryScreenHeight) / 2) + 76;
                Require(surface.Width == 390 && surface.Height > 316 && surface.Height <= maximumHeight,
                    "预览以正文样本计算高度，宽度与半屏高度限制符合参考布局");
                SaveScreenshot(surface, "long-text-preview-start");

                ClickScreen(preview.PointToScreen(new Point(40, 25)));
                await WaitUntilAsync(() => preview.IsKeyboardFocusWithin);
                var endFrame = await MeasureFrameAsync(() => SendChord(0x11, 0x23), () => preview.VerticalOffset > 0);
                SendChord(0x10, 0x24);
                await WaitUntilAsync(() => preview.Selection.Text.TrimEnd('\r', '\n') == tail);
                SendChord(0x11, 0x43);
                await WaitUntilAsync(() => Clipboard.ContainsText() && Clipboard.GetText() == tail);
                SaveScreenshot(surface, "long-text-preview-tail");

                var offset = preview.VerticalOffset;
                var header = (FrameworkElement)panel.FindName("CardPreviewHeader");
                var press = header.PointToScreen(new Point(header.ActualWidth / 2, header.ActualHeight / 2));
                await DragScreenToAsync(header, new Point(press.X + 90, press.Y - 16), null);
                await WaitUntilAsync(() => !popup.IsOpen &&
                    Application.Current.Windows.OfType<CardPreviewWindow>().Any(window => window.IsVisible));
                var detached = Application.Current.Windows.OfType<CardPreviewWindow>().Single(window => window.IsVisible);
                panel.ApplyPanelAppearance(true);
                await WaitUntilAsync(() => Math.Abs(preview.VerticalOffset - offset) <= 2);
                Require(ReferenceEquals(((ContentControl)detached.FindName("PreviewBody")).Content, preview) &&
                    preview.Selection.Text.TrimEnd('\r', '\n') == tail &&
                    ((TextBlock)detached.FindName("PreviewFooter")).Text == summary, "拖出长文本预览后保留滚动位置、选区和全文统计");
                SaveScreenshot(detached.Surface, "long-text-preview-detached");

                ClickScreen(preview.PointToScreen(new Point(40, 25)));
                await WaitUntilAsync(() => preview.IsKeyboardFocusWithin);
                SendChord(0x11, 0x41);
                SendChord(0x11, 0x43);
                await WaitUntilAsync(() => Clipboard.ContainsText() && Clipboard.GetText() == fixture);
                detached.Close();
                Console.WriteLine(FormattableString.Invariant(
                    $"Long text preview ({Encoding.UTF8.GetByteCount(fixture)} UTF-8 bytes): first frame {firstFrame:F2} ms, end of document {endFrame:F2} ms."));
            }
            finally { panel.CloseForExit(); }
        }
        finally { folder.Delete(recursive: true); }
    }
}
