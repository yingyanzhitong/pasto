using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyTextCardLengthAsync()
    {
        var buffer = new RichTextCardBody
        {
            Entry = new ClipboardEntry(0, ClipboardKind.Text, new string('x', 499) + "😀尾",
                "测试应用", DateTimeOffset.UtcNow, null)
        };
        Require(buffer.Text.Length == 499 && buffer.FooterText == "502 个字符", "摘要在安全的 UTF-16 边界截断，底部计算全文");

        var directory = Directory.CreateTempSubdirectory("pasto-text-card-length-");
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            const string visible = "全文字符数对照 😀 e\u0301\r\n第二行保留换行";
            var fixture = visible + new string('\u200B', 1560 - visible.Length);
            var expectedFooter = $"{fixture.Length:N0} 个字符";
            await repository.SaveAsync(new(ClipboardKind.Text, fixture, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(fixture) }));
            var panel = new PanelWindow(repository);
            try
            {
                var cards = (ListBox)panel.FindName("_cards");
                RichTextCardBody? Body() => Descendants<RichTextCardBody>(cards).SingleOrDefault();
                TextBlock? Footer() => Descendants<TextBlock>(cards).FirstOrDefault(view => view.Name == "CardDetail");
                var frame = await MeasureFrameAsync(() => panel.OpenOnMonitor(NativeMethods.GetForegroundWindow()),
                    () => Footer() is { IsVisible: true } footer && footer.Text == expectedFooter &&
                          Body() is { Text.Length: 500, TextTrimming: TextTrimming.None });
                var card = Descendants<Border>(cards).Single(view => view.Name == "CardSurface");
                var caption = Footer()!;
                var bottom = caption.TranslatePoint(new Point(0, caption.ActualHeight), card).Y;
                Require(Math.Abs(card.ActualHeight - bottom - 10) <= 1 &&
                    Descendants<Border>(cards).Single(view => view.Name == "TextFade").Height == 32 &&
                    Body()!.Text.StartsWith(visible, StringComparison.Ordinal),
                    "标准卡片显示全文长度，保留换行，计数和渐隐位置与 macOS 对齐");
                SaveScreenshot(panel, "text-card-full-count");

                panel.Dismiss();
                await WaitUntilAsync(() => !panel.IsVisible);
                panel.PreferredPanelHeight = PanelWindow.MinimumPanelHeight;
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                await WaitUntilAsync(() => cards.IsKeyboardFocusWithin && Footer() is { Visibility: Visibility.Collapsed } &&
                    Body() is { Text.Length: 500 });
                SaveScreenshot(panel, "text-card-compact-count-hidden");
                Console.WriteLine(FormattableString.Invariant($"Text sample and full character count first frame: {frame:F2} ms."));
            }
            finally { panel.CloseForExit(); }
        }
        finally { directory.Delete(recursive: true); }
    }
}
