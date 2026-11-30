using System.ComponentModel;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyRichCardBodyAsync()
    {
        var directory = Directory.CreateTempSubdirectory("pasto-rich-card-");
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            for (var index = 1; index <= 80; index++)
            {
                var sample = $"滚动对照文本 {index:000}";
                await repository.SaveAsync(new(ClipboardKind.Text, sample, "测试应用",
                    new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(sample) }));
            }
            const string first = "蓝色粗体卡片正文";
            const string second = "斜体下划线和高亮";
            var fullText = first + "\r\n" + second;
            const string palette = @"{\rtf1\ansi\uc1\deff0{\fonttbl{\f0 Segoe UI;}}{\colortbl;\red31\green71\blue173;\red0\green0\blue0;\red255\green234\blue120;}\f0\fs26 ";
            var source = Encoding.ASCII.GetBytes(palette + @"\cf1\b " + EncodeRtfText(first) +
                @"\b0\par\cf2\highlight3\cb3\i\ul " + EncodeRtfText(second) + "}");
            var id = await repository.SaveAsync(new(ClipboardKind.Text, fullText, "测试应用",
                new Dictionary<string, byte[]>
                {
                    [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(fullText),
                    [DataFormats.Rtf] = source
                }));

            var panel = new PanelWindow(repository);
            try
            {
                var cards = (ListBox)panel.FindName("_cards");
                RichTextCardBody? Body() => Descendants<RichTextCardBody>(cards).FirstOrDefault(view => view.Entry?.Id == id);
                bool Styled() => Body()?.Inlines.OfType<Run>().Any(run => run.Text == first && run.FontWeight == FontWeights.Bold &&
                    Math.Abs(run.FontSize - 13) < 0.05 &&
                    run.Foreground is SolidColorBrush { Color: { R: 31, G: 71, B: 173 } }) == true;
                var firstFrame = await MeasureFrameAsync(() => panel.OpenOnMonitor(NativeMethods.GetForegroundWindow()),
                    () => cards.IsKeyboardFocusWithin && Styled());
                var marked = Body()!.Inlines.OfType<Run>().Single(run => run.Text == second);
                Require(marked.FontStyle == FontStyles.Italic &&
                    marked.TextDecorations.Any(decoration => decoration.Location == TextDecorationLocation.Underline) &&
                    marked.Background is SolidColorBrush { Color: { R: 255, G: 234, B: 120 } },
                    "可见卡片正文保留粗体、斜体、下划线、文字色与高亮");
                SaveScreenshot(panel, "rich-card-authored-style");
                panel.ApplyPanelAppearance(true);
                await WaitUntilAsync(() => Styled() &&
                    Body()?.SurfaceBrush is SolidColorBrush { Color: { R: 255, G: 255, B: 255 } });
                SaveScreenshot(panel, "rich-card-authored-style-dark");
                panel.ApplyPanelAppearance(false);

                SendChord(0x23);
                await WaitUntilAsync(() => cards.SelectedItem is CardSlot last && last.Entry.Preview == "滚动对照文本 001" &&
                    Body()?.IsVisible != true);
                SaveScreenshot(panel, "rich-card-style-scrolled-away");
                var revisitFrame = await MeasureFrameAsync(() => SendChord(0x24),
                    () => cards.SelectedItem is CardSlot firstCard && firstCard.Entry.Id == id && Styled());
                SaveScreenshot(panel, "rich-card-style-reused");
                Console.WriteLine(FormattableString.Invariant($"Rich card first / revisit frame: {firstFrame:F2} / {revisitFrame:F2} ms."));

                var body = Body()!;
                var rich = body.Entry!;
                body.SetCurrentValue(RichTextCardBody.EntryProperty,
                    rich with { RichTextPath = null, Preview = "普通文本", TextLength = 4 });
                Require(!body.HasAuthoredSurface && body.SurfaceBrush is null && body.FadeBrush is null && body.DetailBrush is null &&
                    body.Text == "普通文本", "切换到普通文本时清理上一张卡片的格式和配色");
                var footer = DependencyPropertyDescriptor.FromProperty(RichTextCardBody.FooterTextProperty, typeof(RichTextCardBody));
                var changes = new List<string?>();
                EventHandler observe = (_, _) => changes.Add(body.FooterText);
                footer.AddValueChanged(body, observe);
                try { body.SetCurrentValue(RichTextCardBody.EntryProperty, rich with { TextLength = 30000 }); }
                finally { footer.RemoveValueChanged(body, observe); }
                Require(Styled() && changes.Count == 1 && changes[0] == body.FooterText && body.FooterText != $"{30000:N0} 个字符",
                    "缓存中的富文本同步换绑，仅提交格式化后的页脚");
                body.SetCurrentValue(RichTextCardBody.EntryProperty, rich);

                var draft = (await repository.ReadTextEditAsync(id))!;
                var replacement = Encoding.ASCII.GetBytes(palette + @"\cf2\i " + EncodeRtfText(first) +
                    @"\i0\par " + EncodeRtfText(second) + "}");
                Require(await repository.UpdateTextEditAsync(draft, fullText, replacement), "正文不变，仅编辑富文本样式");
                panel.RefreshHistory();
                await WaitUntilAsync(() => Body()?.Inlines.OfType<Run>().Any(run =>
                    run.Text == first && run.FontStyle == FontStyles.Italic && run.FontWeight == FontWeights.Normal) == true);
                Require((await repository.ReadFormatsAsync(id))[DataFormats.Rtf].SequenceEqual(replacement),
                    "缓存随源内容更换，读取卡片和滚动不会改写已保存的 RTF");
                SaveScreenshot(panel, "rich-card-style-after-edit");
            }
            finally { panel.CloseForExit(); }
        }
        finally { directory.Delete(recursive: true); }
    }

    private static async Task VerifyRtfOnlyCaptureAsync(Application application)
    {
        var directory = Directory.CreateTempSubdirectory("pasto-rtf-only-");
        var controller = new AppController(application, directory.FullName, allowLaunchAtLogin: false);
        const string firstLine = "仅富文本的卡片正文";
        const string secondLine = "跨行检索与原格式";
        var rtf = @"{\rtf1\ansi\uc1\b " + EncodeRtfText(firstLine) + @"\b0\par " + EncodeRtfText(secondLine) + "}";
        try
        {
            await controller.StartAsync();
            await using var repository = new ClipboardRepository(directory.FullName);
            var source = new DataObject();
            source.SetData(DataFormats.Rtf, rtf, autoConvert: false);
            Require(!source.GetDataPresent(DataFormats.UnicodeText, autoConvert: false), "输入仅有 RTF 表示");
            Clipboard.SetDataObject(source, copy: true);
            var panel = application.Windows.OfType<PanelWindow>().Single();
            var cards = (ListBox)panel.FindName("_cards");
            var fullText = firstLine + "\r\n" + secondLine;
            await WaitUntilAsync(async () => (await repository.SearchAsync(secondLine)).Items.Count == 1);
            var entry = (await repository.SearchAsync(secondLine)).Items.Single();
            var originals = await repository.ReadFormatsAsync(entry.Id);
            Require(entry.Preview == fullText && entry.HasPlainText && Encoding.UTF8.GetString(originals[DataFormats.Rtf]) == rtf,
                "自动采集同时保存正文索引和原始 RTF");
            SendChord(0x10, 0x12, 0x56);
            await WaitUntilAsync(() => cards.IsKeyboardFocusWithin && FirstCardShows(cards, fullText));
            SaveScreenshot(panel, "rtf-only-card");

            SendChord(0x11, 0x46);
            await WaitUntilAsync(() => ((TextBox)panel.FindName("_search")).IsKeyboardFocusWithin);
            SendUnicodeText(secondLine);
            await WaitUntilAsync(() => cards.Items.Count == 1 && FirstCardShows(cards, fullText) &&
                ((TextBox)panel.FindName("_search")).Text == secondLine);
            SaveScreenshot(panel, "rtf-only-search");
            SendChord(0x28);
            await WaitUntilAsync(() => cards.IsKeyboardFocusWithin && cards.SelectedItem is CardSlot);
            SendChord(0x11, 0x43);
            await WaitUntilAsync(() => !panel.IsVisible && Equals(Clipboard.GetData(DataFormats.Rtf), rtf));

            SendChord(0x10, 0x12, 0x56);
            await WaitUntilAsync(() => panel.IsPanelOpen &&
                (cards.IsKeyboardFocusWithin || ((TextBox)panel.FindName("_search")).IsKeyboardFocusWithin));
            if (!cards.IsKeyboardFocusWithin) SendChord(0x28);
            await WaitUntilAsync(() => cards.IsKeyboardFocusWithin && cards.SelectedItem is CardSlot);
            SendChord(0x11, 0x10, 0x43);
            await WaitUntilAsync(() => !panel.IsVisible && Clipboard.GetText() == fullText && !Clipboard.ContainsData(DataFormats.Rtf));
        }
        finally
        {
            await controller.ExitAsync();
            directory.Delete(recursive: true);
        }
    }

    private static async Task VerifyRichPreviewAppearanceAsync(PanelWindow panel, ClipboardRepository repository,
        Action<bool, string> check)
    {
        const string prefix = @"{\rtf1\ansi\uc1\deff0{\fonttbl{\f0 Segoe UI;}}{\colortbl;\red31\green71\blue173;\red0\green0\blue0;\red255\green234\blue120;\red255\green255\blue255;}\f0\fs26 ";
        const string blueText = "蓝色正文保留其色相";
        const string markedText = "标注";
        var samples = new[]
        {
            (Name: "palette", Text: blueText + "\n" + markedText,
                Rtf: @"\cf1\b " + EncodeRtfText(blueText) + @"\par\cf2\highlight3\b0 " + EncodeRtfText(markedText),
                DarkCanvas: Color.FromRgb(50, 50, 50)),
            (Name: "highlight", Text: "高亮覆盖整段文字",
                Rtf: @"\cf2\highlight3 " + EncodeRtfText("高亮覆盖整段文字"), DarkCanvas: Color.FromRgb(148, 132, 40)),
            (Name: "uncolored", Text: "粗体使用默认颜色",
                Rtf: @"\b " + EncodeRtfText("粗体使用默认颜色"), DarkCanvas: Color.FromRgb(232, 232, 232)),
            (Name: "white", Text: "白色原文使用深色底",
                Rtf: @"\cf4\b " + EncodeRtfText("白色原文使用深色底"), DarkCanvas: Color.FromRgb(232, 232, 232))
        };
        foreach (var (name, text, encoded, darkCanvas) in samples)
        {
            panel.ApplyPanelAppearance(false);
            var sourceRtf = Encoding.ASCII.GetBytes(prefix + encoded + "}");
            var id = await repository.SaveAsync(new(ClipboardKind.Text, text, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(text), [DataFormats.Rtf] = sourceRtf }));
            panel.ShowStandaloneCardPreview((await repository.ReadEntryAsync(id))!);
            var window = Application.Current.Windows.OfType<CardPreviewWindow>().Single();
            var body = (System.Windows.Controls.ContentControl)window.FindName("PreviewBody");
            await WaitUntilAsync(() => body.Content is RichCardPreview && window.IsActive);
            var preview = (RichCardPreview)body.Content;
            SaveScreenshot(window.Surface, $"preview-detached-rich-{name}-light");

            if (name == "palette")
            {
                var blue = FindTextRun(preview.Document, blueText);
                var marked = FindTextRun(preview.Document, markedText);
                preview.Focus();
                preview.Selection.Select(blue.ContentStart, marked.ContentEnd);
                var first = preview.Selection.Start;
                var last = preview.Selection.End;
                var firstFrame = await MeasureFrameAsync(() => panel.ApplyPanelAppearance(true), () =>
                    preview.Background is SolidColorBrush brush && brush.Color == darkCanvas &&
                    blue.Foreground is SolidColorBrush { Color: { R: 127, G: 158, B: 240 } });
                check(ReferenceEquals(body.Content, preview) && preview.IsKeyboardFocusWithin &&
                    preview.Selection.Start.CompareTo(first) == 0 &&
                    preview.Selection.End.CompareTo(last) == 0 &&
                    marked.Background is SolidColorBrush { Color: { R: 148, G: 132, B: 40 } },
                    "富文本换色复用正文、焦点及选区，调整蓝色字和黄色高亮");
                Console.WriteLine(FormattableString.Invariant($"Rich preview theme switch to WPF frame: {firstFrame:F2} ms"));
                Clipboard.SetText("复制富文本前的测试值");
                SendChord(0x11, 0x43);
                await WaitUntilAsync(() => Clipboard.ContainsData(DataFormats.Rtf));
                bool HasSourceColors(string? rtf)
                {
                    if (rtf is null) return false;
                    using var bytes = new MemoryStream(Encoding.ASCII.GetBytes(rtf));
                    var exported = new FlowDocument();
                    new TextRange(exported.ContentStart, exported.ContentEnd).Load(bytes, DataFormats.Rtf);
                    return FindTextRun(exported, blueText).Foreground is SolidColorBrush { Color: { R: 31, G: 71, B: 173 } } &&
                        FindTextRun(exported, markedText).Background is SolidColorBrush { Color: { R: 255, G: 234, B: 120 } };
                }
                check(HasSourceColors(Clipboard.GetData(DataFormats.Rtf) as string) &&
                    blue.Foreground is SolidColorBrush { Color: { R: 127, G: 158, B: 240 } } &&
                    (await repository.ReadFormatsAsync(id))[DataFormats.Rtf].SequenceEqual(sourceRtf),
                    "Ctrl+C 复制原始字色和高亮，同时保持深色预览与已保存的原始 RTF");
                var dragged = new DataObject(DataFormats.Rtf, "测试拖出的富文本");
                preview.RaiseEvent(new DataObjectCopyingEventArgs(dragged, isDragDrop: true));
                check(HasSourceColors(dragged.GetData(DataFormats.Rtf) as string), "从预览拖出选区时输出原始字色和高亮");
                preview.Selection.Select(blue.ContentStart, blue.ContentStart);
            }
            else panel.ApplyPanelAppearance(true);

            check(preview.Background is SolidColorBrush actual && actual.Color == darkCanvas,
                $"富文本 {name} 的深色正文底板使用 macOS 采样配色");
            SaveScreenshot(window.Surface, $"preview-detached-rich-{name}-dark");
            window.Close();
        }
    }

    private static string EncodeRtfText(string text) =>
        string.Concat(text.Select(character => FormattableString.Invariant($@"\u{unchecked((short)character)}?")));

    private static Run FindTextRun(FlowDocument document, string text)
    {
        for (TextPointer? cursor = document.ContentStart; cursor is not null;
            cursor = cursor.GetNextContextPosition(LogicalDirection.Forward))
        {
            if (cursor.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.Text &&
                cursor.Parent is Run run && run.Text.StartsWith(text, StringComparison.Ordinal)) return run;
        }
        throw new InvalidOperationException($"缺少富文本内容 {text}");
    }
}
