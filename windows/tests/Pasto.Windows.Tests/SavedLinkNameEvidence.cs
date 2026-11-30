using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifySavedLinkNameAsync()
    {
        const string address = "https://www.example.com/pasto?topic=a&view=compact";
        const string display = "example.com/pasto?topic=a&view=compact";
        const string name = "Pasto 文档 & 快速上手";
        var directory = Directory.CreateTempSubdirectory("pasto-saved-link-name-");
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            var html = Encoding.UTF8.GetBytes("""
                <a href="https://www.example.com/pasto?topic=a&amp;view=compact"><strong>Pasto 文档</strong> &amp; 快速上手</a>
                """);
            Task<long> Add(string value) => repository.SaveAsync(new(ClipboardKind.Link, value, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(value), [DataFormats.Html] = html }));
            var unrelated = await Add("https://www.example.com/unrelated");
            var id = await Add(address);
            var entry = (await repository.ReadEntryAsync(id))!;
            var panel = new PanelWindow(repository);
            CardPreviewWindow? preview = null;
            try
            {
                panel.ApplyPanelAppearance(false);
                var cards = (ListBox)panel.FindName("_cards");
                SavedLinkNameLabel? Label(long itemId) => Descendants<SavedLinkNameLabel>(cards).FirstOrDefault(label => label.Entry?.Id == itemId);
                TextBlock? Caption() => Descendants<TextBlock>(cards).FirstOrDefault(text => text.Name == "LinkDomain" &&
                    text.DataContext is ClipboardEntry record && record.Id == id);
                var nameFrame = await MeasureFrameAsync(() => panel.OpenOnMonitor(NativeMethods.GetForegroundWindow()),
                    () => Label(id) is { IsVisible: true, Text: name } && Caption()?.Text == display);
                Require(Label(unrelated) is { Visibility: Visibility.Collapsed }, "另一张卡片复用同一个 HTML 数据时只采用匹配已存网址的名称");
                Require(Descendants<LinkCompassGlyph>(panel).Any(icon => icon.IsVisible), "有名称的链接仍显示指南针占位");
                SaveScreenshot(panel, "saved-link-name-card");

                var existing = Label(id);
                panel.ShowLinkPreviews = false;
                await WaitUntilAsync(() => Caption()?.Text == address && !Descendants<LinkCompassGlyph>(panel).Any(icon => icon.IsVisible));
                Require(ReferenceEquals(existing, Label(id)) && Label(id) is { Text: name }, "关闭图案时继续显示名称和完整 URL，复用原视图");
                SaveScreenshot(panel, "saved-link-name-card-disabled");

                panel.ShowLinkPreviews = true;
                panel.ApplyPanelAppearance(true);
                await WaitUntilAsync(() => Caption()?.Text == display && Label(id) is { IsVisible: true, Text: name });
                SaveScreenshot(panel, "saved-link-name-card-dark");
                panel.ShowStandaloneCardPreview(entry);
                await WaitUntilAsync(() => (preview = Application.Current.Windows.OfType<CardPreviewWindow>().SingleOrDefault()) is { IsVisible: true } &&
                    Descendants<SavedLinkNameLabel>(preview).Any(label => label.Text == name) &&
                    preview.FindName("PreviewFooter") is TextBlock { Text: address });
                SaveScreenshot(preview!.Surface, "saved-link-name-standalone");
                panel.ShowLinkPreviews = false;
                await WaitUntilAsync(() => Descendants<TextBox>(preview.Surface).Any(textBox => textBox.Text == address) &&
                    !Descendants<LinkCompassGlyph>(preview.Surface).Any(icon => icon.IsVisible));
                Require(Descendants<SavedLinkNameLabel>(preview.Surface).Any(label => label.Text == name && label.IsVisible),
                    "独立预览在关闭图案后保留名称和全网址");
                SaveScreenshot(preview.Surface, "saved-link-name-standalone-disabled");
                var saved = await repository.ReadFormatsAsync(id);
                Require(saved[DataFormats.Html].AsSpan().SequenceEqual(html) && Encoding.UTF8.GetString(saved[DataFormats.UnicodeText]) == address,
                    "名称提取不改变纯文本或 HTML 表示");
                Console.WriteLine(FormattableString.Invariant($"First rendered saved link name: {nameFrame:F2} ms."));
            }
            finally
            {
                preview?.Close();
                panel.CloseForExit();
            }
        }
        finally { directory.Delete(recursive: true); }
    }
}
