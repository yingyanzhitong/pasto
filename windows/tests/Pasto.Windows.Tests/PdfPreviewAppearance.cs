using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task RunPdfPreviewEvidenceAsync()
    {
        await VerifyFileCardCacheAsync();
        await VerifyFileCardReloadAsync();
        await VerifyFileCardRevisitAsync();
        var directory = Directory.CreateTempSubdirectory("Pasto-Pdf-");
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            var panel = new PanelWindow(repository);
            try { await VerifyPdfPreviewAsync(panel, repository, directory.FullName, Require); }
            finally { panel.CloseForExit(); }
        }
        finally { directory.Delete(recursive: true); }
    }

    private static async Task VerifyPdfPreviewAsync(PanelWindow panel, ClipboardRepository repository, string directory,
        Action<bool, string> check)
    {
        var path = Path.Combine(directory, "PDF 首页缩略图.pdf");
        var invalidPath = Path.Combine(directory, "无法读取的 PDF.pdf");
        using var fixture = typeof(Program).Assembly.GetManifestResourceStream("Pasto.Windows.Tests.file-preview-pages.pdf")!;
        await using (var output = File.Create(path)) await fixture.CopyToAsync(output);
        var invalidEntry = await RecordAsync(invalidPath);
        var entry = await RecordAsync(path);
        var body = (ContentControl?)null;
        PdfFilePreview? reader = null;
        CardPreviewWindow? window = null;

        async Task<ClipboardEntry> RecordAsync(string source)
        {
            var id = await repository.SaveAsync(new(ClipboardKind.Files, source, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.FileDrop] = JsonSerializer.SerializeToUtf8Bytes(new[] { source }) }));
            return (await repository.ReadEntryAsync(id))!;
        }

        BitmapSource? VisiblePage(int index)
        {
            if (reader is null || !reader.IsVisible) return null;
            foreach (var tile in Descendants<PdfPreviewPage>(reader))
            {
                if (tile.PageIndex != index || !tile.IsVisible) continue;
                var top = tile.TranslatePoint(default, reader).Y;
                if (Math.Min(top + tile.ActualHeight, reader.ActualHeight) - Math.Max(top, 0) < reader.ActualHeight * 0.4)
                    continue;
                if (Descendants<Image>(tile).FirstOrDefault()?.Source is BitmapSource image) return image;
            }
            return null;
        }

        static Color ReadMarker(BitmapSource source)
        {
            var bitmap = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
            var pixel = new byte[4];
            bitmap.CopyPixels(new Int32Rect(bitmap.PixelWidth * 7 / 10, bitmap.PixelHeight / 8, 1, 1), pixel, 4, 0);
            return Color.FromRgb(pixel[2], pixel[1], pixel[0]);
        }

        panel.ApplyPanelAppearance(false);
        try
        {
            var list = (ListBox)panel.FindName("_cards");
            var slide = (TranslateTransform)((FrameworkElement)panel.Content).RenderTransform;
            var preferredHeight = panel.PreferredPanelHeight;
            try
            {
                panel.PreferredPanelHeight = PanelWindow.DefaultPanelHeight;
                var thumbnailFrame = await MeasureFrameAsync(() => panel.OpenOnMonitor(NativeMethods.GetForegroundWindow()),
                    () => ThumbnailFor(entry.Id) is not null);
                var thumbnail = ThumbnailFor(entry.Id);
                check(thumbnail is not null &&
                    Math.Max(thumbnail.PixelWidth, thumbnail.PixelHeight) == 256 && ReadMarker(thumbnail).R > 175 &&
                    thumbnail.IsFrozen && CardFor(entry.Id)?.PdfThumbnailSize == 110, "主面板 PDF 卡片显示受尺寸限制的首页位图");
                await WaitUntilAsync(() => slide.Y == 0 && CardFor(invalidEntry.Id)?.Content is Image { Source: DrawingImage });
                check(ThumbnailFor(invalidEntry.Id) is null, "找不到 PDF 时保留折角纸张图示");
                Console.WriteLine(FormattableString.Invariant($"Panel open to PDF thumbnail WPF frame: {thumbnailFrame:F2} ms"));
                SaveScreenshot(panel, "pdf-card-regular");
                SaveNativePasteScreenshot(new WindowInteropHelper(panel).Handle, "pdf-card-regular-desktop");

                panel.PreferredPanelHeight = PanelWindow.MinimumPanelHeight;
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                await WaitUntilAsync(() => slide.Y == 0 && CardFor(entry.Id)?.PdfThumbnailSize == 42 &&
                    ReferenceEquals(ThumbnailFor(entry.Id), thumbnail));
                SaveScreenshot(panel, "pdf-card-compact");
                SaveNativePasteScreenshot(new WindowInteropHelper(panel).Handle, "pdf-card-compact-desktop");
            }
            finally
            {
                panel.PreferredPanelHeight = preferredHeight;
                panel.Dismiss();
            }

            FileCardPreview? CardFor(long id)
            {
                for (var index = 0; index < Math.Min(list.Items.Count, 2); index++)
                    if (list.Items[index] is CardSlot slot && slot.Entry.Id == id &&
                        list.ItemContainerGenerator.ContainerFromIndex(index) is ListBoxItem { IsVisible: true } row)
                        return Descendants<FileCardPreview>(row).SingleOrDefault();
                return null;
            }

            BitmapSource? ThumbnailFor(long id) =>
                ReadPdfCardBitmap(((CardFor(id)?.Content as Image)?.Source as DrawingImage)?.Drawing);

            var openedAt = Stopwatch.GetTimestamp();
            var firstFrame = await MeasureFrameAsync(() =>
            {
                openedAt = Stopwatch.GetTimestamp();
                panel.ShowStandaloneCardPreview(entry);
            }, () =>
            {
                window ??= Application.Current.Windows.OfType<CardPreviewWindow>().SingleOrDefault();
                body ??= window?.FindName("PreviewBody") as ContentControl;
                reader ??= (body?.Content as FilePreviewView)?.Child as PdfFilePreview;
                return VisiblePage(0) is not null;
            });
            check(reader?.PageCount == 4 && VisiblePage(0) is { } first && ReadMarker(first).R > 175 &&
                first.PixelWidth <= 1600 && first.PixelHeight <= 1600, "PDF 首页按尺寸限制渲染并展示正确标记");
            await WaitUntilAsync(() => Descendants<PdfPreviewPage>(reader!).Count() < reader!.PageCount);
            Console.WriteLine(FormattableString.Invariant($"PDF open to first rendered WPF page: {firstFrame:F2} ms"));
            await WaitUntilAsync(() => Descendants<PdfPreviewPage>(reader!).Any(tile =>
                tile.PageIndex == 0 && tile.TextLayout.Glyphs.Count > 0));
            Console.WriteLine(FormattableString.Invariant(
                $"PDF open to observed first-page text readiness: {Stopwatch.GetElapsedTime(openedAt).TotalMilliseconds:F2} ms"));
            var firstText = Descendants<PdfPreviewPage>(reader!).Single(tile => tile.PageIndex == 0).TextLayout;
            var repeatedText = await Task.WhenAll(reader!.GetPageTextAsync(0, CancellationToken.None),
                reader.GetPageTextAsync(0, CancellationToken.None));
            check(repeatedText.All(text => ReferenceEquals(text, firstText)), "界面与并发复制复用同一份首页文字");
            SaveScreenshot(window!.Surface, "file-preview-pdf-first-light");

            var point = reader!.PointToScreen(new Point(reader.ActualWidth / 2, reader.ActualHeight / 2));
            ClickScreen(point);
            await WaitUntilAsync(() => reader.IsKeyboardFocusWithin);
            var scroll = Descendants<ScrollViewer>(reader).Single(view => view.Name == "PageScroll");
            SendWheel(0x0800, -120);
            await WaitUntilAsync(() => scroll.VerticalOffset > 0);
            SaveScreenshot(window.Surface, "file-preview-pdf-wheel");
            SendChord(0x24);
            await WaitUntilAsync(() => scroll.VerticalOffset == 0);
            var secondFrame = await MeasureFrameAsync(() => SendChord(0x22), () => VisiblePage(1) is not null);
            check(VisiblePage(1) is { } second && ReadMarker(second).B > 130 && ReadMarker(second).R < 80,
                "翻页后实际显示第二页的蓝色标记");
            Console.WriteLine(FormattableString.Invariant($"PDF Page Down to second rendered WPF page: {secondFrame:F2} ms"));
            SaveScreenshot(window.Surface, "file-preview-pdf-second-light");

            var fittedWidth = reader.PageWidth;
            var fittedPage = VisiblePage(1)!;
            var zoomTile = Descendants<PdfPreviewPage>(reader).Single(tile => tile.PageIndex == 1);
            const string sample = "Page 2 sample text line 01";
            await WaitUntilAsync(() => zoomTile.TextLayout.Glyphs.Count > 0);
            var glyphCount = sample.Count(ch => !char.IsWhiteSpace(ch));
            var glyphs = zoomTile.TextLayout.Glyphs;
            var start = Enumerable.Range(0, glyphs.Count - glyphCount + 1)
                .First(index => zoomTile.TextLayout.Copy(index, index + glyphCount) == sample);
            Point GlyphPoint(int index, double fraction)
            {
                var glyph = glyphs[index].Bounds;
                return zoomTile.PointToScreen(new Point((glyph.X + glyph.Width * fraction) * zoomTile.ActualWidth,
                    (glyph.Y + glyph.Height / 2) * zoomTile.ActualHeight));
            }
            await DragScreenToAsync(zoomTile, GlyphPoint(start + glyphCount - 1, 0.9), null, startPoint: GlyphPoint(start, 0.12));
            await WaitUntilAsync(() => zoomTile.SelectedText == sample);
            SaveScreenshot(window.Surface, "file-preview-pdf-text-selected");
            string? copied = null;
            void CaptureCopiedText(string text) => copied = text;
            panel.ImageTextCopyRequested += CaptureCopiedText;
            try
            {
                SendChord(0x11, 0x43);
                await WaitUntilAsync(() => copied == sample);
            }
            finally { panel.ImageTextCopyRequested -= CaptureCopiedText; }

            var reusedOnResize = false;
            void CheckDuringResize(object sender, SizeChangedEventArgs args)
            {
                if (args.WidthChanged && args.NewSize.Width > fittedWidth)
                    reusedOnResize |= ReferenceEquals(Descendants<Image>(zoomTile).Single().Source, fittedPage);
            }
            zoomTile.SizeChanged += CheckDuringResize;
            var zoomFrame = await MeasureFrameAsync(() => SendChord(0x11, 0xBB),
                () => reader.PageWidth > fittedWidth && VisiblePage(1) is not null);
            zoomTile.SizeChanged -= CheckDuringResize;
            check(reusedOnResize && Math.Abs(reader.PageWidth / fittedWidth - 1.1892) < 0.01,
                "PDF 缩放首帧按原比例使用当前页位图");
            if (Math.Max(fittedPage.PixelWidth, fittedPage.PixelHeight) < 1600)
                await WaitUntilAsync(() => VisiblePage(1) is { } zoomed && zoomed.PixelWidth > fittedPage.PixelWidth);
            Console.WriteLine(FormattableString.Invariant($"PDF zoom input to enlarged WPF frame: {zoomFrame:F2} ms"));
            SaveScreenshot(window.Surface, "file-preview-pdf-zoom-in");
            check(zoomTile.SelectedText == sample, "缩放保留 PDF 字符选区和可复制原文");
            SaveScreenshot(window.Surface, "file-preview-pdf-text-selected-zoom");
            SendChord(0x11, 0xBD);
            await WaitUntilAsync(() => Math.Abs(reader.PageWidth - fittedWidth) < 0.5 && VisiblePage(1) is not null);
            SaveScreenshot(window.Surface, "file-preview-pdf-zoom-out");
            check(SetCursorPos((int)point.X, (int)point.Y), "定位 PDF 滚轮缩放锚点");
            SendWheel(0x0800, 120, modifier: 0x11);
            await WaitUntilAsync(() => reader.PageWidth > fittedWidth && VisiblePage(1) is not null);
            SaveScreenshot(window.Surface, "file-preview-pdf-wheel-zoom");
            SendWheel(0x0800, -120, modifier: 0x11);
            await WaitUntilAsync(() => Math.Abs(reader.PageWidth - fittedWidth) < 0.5 && VisiblePage(1) is not null);
            var wordPoint = GlyphPoint(start + 1, 0.5);
            ClickScreen(wordPoint);
            ClickScreen(wordPoint);
            await WaitUntilAsync(() => zoomTile.SelectedText == "Page");
            SaveScreenshot(window.Surface, "file-preview-pdf-word-selected");

            var secondPage = VisiblePage(1);
            panel.ApplyPanelAppearance(true);
            check(ReferenceEquals(secondPage, VisiblePage(1)) &&
                reader.Background is SolidColorBrush { Color.R: 36 } && reader.IsKeyboardFocusWithin,
                "PDF 深色切换保留页面、焦点和位图");
            SaveScreenshot(window.Surface, "file-preview-pdf-second-dark");

            SendChord(0x23);
            await WaitUntilAsync(() => VisiblePage(3) is not null);
            check(VisiblePage(3) is { } last && ReadMarker(last) is { R: > 100, B: > 100, G: < 100 },
                "End 跳转到末页并展示其紫色标记");
            SaveScreenshot(window.Surface, "file-preview-pdf-last-dark");

            SendChord(0x24);
            await WaitUntilAsync(() => VisiblePage(0) is { } image && ReadMarker(image).R > 175);
            SaveScreenshot(window.Surface, "file-preview-pdf-first-dark");
            panel.ApplyPanelAppearance(false);
            await VerifyPdfAcrossPagesAsync(panel, window, reader!, scroll, check);
            window.Close();

            await File.WriteAllTextAsync(invalidPath, "invalid document");
            panel.ShowStandaloneCardPreview(invalidEntry);
            window = Application.Current.Windows.OfType<CardPreviewWindow>().Single();
            var invalidBody = (ContentControl)window.FindName("PreviewBody");
            await WaitUntilAsync(() => invalidBody.Content is FilePreviewView { Child: Viewbox });
            SaveScreenshot(window.Surface, "file-preview-pdf-unavailable");
        }
        finally
        {
            if (window?.IsVisible == true) window.Close();
            panel.ApplyPanelAppearance(false);
        }
    }

    private static async Task VerifyPdfAcrossPagesAsync(PanelWindow panel, CardPreviewWindow window, PdfFilePreview reader,
        ScrollViewer scroll, Action<bool, string> check)
    {
        const string startText = "Page 1 sample text line 08";
        const string endText = "SECOND PAGE";
        const string expected = startText + "\n1\n" + endText;
        PdfPreviewPage? Page(int index) => Descendants<PdfPreviewPage>(reader)
            .FirstOrDefault(page => page.PageIndex == index && page.TextLayout.Glyphs.Count > 0);
        static int GlyphCount(string text) => text.Count(ch => !char.IsWhiteSpace(ch));
        static int Offset(PdfPreviewPage page, string text)
        {
            var count = GlyphCount(text);
            return Enumerable.Range(0, page.TextLayout.Glyphs.Count - count + 1)
                .First(index => page.TextLayout.Copy(index, index + count) == text);
        }
        static Point GlyphPoint(PdfPreviewPage page, int index, double fraction)
        {
            var box = page.TextLayout.Glyphs[index].Bounds;
            return page.PointToScreen(new Point((box.X + box.Width * fraction) * page.ActualWidth,
                (box.Y + box.Height / 2) * page.ActualHeight));
        }

        await WaitUntilAsync(() => Page(0) is not null);
        var betweenPages = Page(0)!.ActualHeight / 2;
        scroll.ScrollToVerticalOffset(betweenPages);
        await WaitUntilAsync(() => scroll.VerticalOffset >= betweenPages - 1 && Page(0) is not null && Page(1) is not null);
        var first = Page(0)!;
        var second = Page(1)!;
        var start = Offset(first, startText);
        var end = Offset(second, endText) + GlyphCount(endText);
        var range = new PdfTextRange(new(0, start), new(1, end));
        var from = GlyphPoint(first, start, 0.08);
        var to = GlyphPoint(second, end - 1, 0.92);

        string? copied = null;
        void Capture(string text) => copied = text.ReplaceLineEndings("\n");
        panel.ImageTextCopyRequested += Capture;
        try
        {
            async Task VerifyCopyAsync()
            {
                copied = null;
                SendChord(0x11, 0x43);
                await WaitUntilAsync(() => copied == expected);
            }

            await DragScreenToAsync(first, to, null, startPoint: from);
            await WaitUntilAsync(() => reader.CurrentSelection == range);
            check(first.SelectedText.ReplaceLineEndings("\n") == startText + "\n1" && second.SelectedText == endText,
                "跨页拖选即时绘制两端原文选区");
            await VerifyCopyAsync();
            SaveScreenshot(window.Surface, "file-preview-pdf-text-across-pages");

            await DragScreenToAsync(second, from, null, startPoint: to);
            await WaitUntilAsync(() => reader.CurrentSelection == range);
            await VerifyCopyAsync();
            SaveScreenshot(window.Surface, "file-preview-pdf-text-across-pages-reverse");

            SendChord(0x23);
            await WaitUntilAsync(() => Page(0) is null && Page(3) is not null);
            check(reader.CurrentSelection == range, "回收页面视图后仍保留文档字符范围");
            await VerifyCopyAsync();

            SendChord(0x24);
            await WaitUntilAsync(() => scroll.VerticalOffset == 0 && Page(0) is not null);
            first = Page(0)!;
            var edge = scroll.PointToScreen(new Point(scroll.ViewportWidth / 2, scroll.ViewportHeight - 2));
            await DragScreenToAsync(first, edge, async () =>
            {
                await WaitUntilAsync(() => scroll.VerticalOffset > 0 && reader.CurrentSelection?.End.Page >= 1);
                SaveScreenshot(window.Surface, "file-preview-pdf-text-auto-scroll");
            }, startPoint: GlyphPoint(first, start, 0.08));
        }
        finally { panel.ImageTextCopyRequested -= Capture; }
    }

    private static BitmapSource? ReadPdfCardBitmap(Drawing? drawing) => drawing switch
    {
        ImageDrawing { ImageSource: BitmapSource bitmap } => bitmap,
        DrawingGroup group => group.Children.Select(ReadPdfCardBitmap).FirstOrDefault(bitmap => bitmap is not null),
        _ => null
    };
}
