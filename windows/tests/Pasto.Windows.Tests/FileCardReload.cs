using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyFileCardReloadAsync()
    {
        var directory = Directory.CreateTempSubdirectory("Pasto-FileReload-");
        try
        {
            var path = Path.Combine(directory.FullName, "PDF 首页缩略图.pdf");
            var imagePath = Path.Combine(directory.FullName, "预览图片.png");
            var textPath = Path.Combine(directory.FullName, "预览文本.txt");
            using var fixture = typeof(Program).Assembly.GetManifestResourceStream("Pasto.Windows.Tests.file-preview-pages.pdf")!;
            await using (var output = File.Create(path)) await fixture.CopyToAsync(output);
            var bitmap = BitmapSource.Create(2, 1, 96, 96, PixelFormats.Bgra32, null,
                new byte[] { 40, 150, 0, 255, 190, 50, 30, 255 }, 8);
            await File.WriteAllBytesAsync(imagePath, ClipboardService.EncodePng(bitmap));
            const string text = "文件卡片磁盘快照";
            await File.WriteAllTextAsync(textPath, text);
            var data = Path.Combine(directory.FullName, "history");
            var launch = new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "Pasto.exe")) { UseShellExecute = false };
            launch.ArgumentList.Add("--data-dir");
            launch.ArgumentList.Add(data);
            long pdfId, imageId, textId;
            using (var app = Process.Start(launch) ?? throw new InvalidOperationException("无法启动文件卡片采集用例"))
            {
                try
                {
                    await using var observing = new ClipboardRepository(data);
                    textId = await CaptureAsync(textPath);
                    imageId = await CaptureAsync(imagePath);
                    pdfId = await CaptureAsync(path);
                    IntPtr window = IntPtr.Zero;
                    SendChord(0x10, 0x12, 0x56);
                    await WaitUntilAsync(() =>
                    {
                        window = NativeMethods.GetForegroundWindow();
                        NativeMethods.GetWindowThreadProcessId(window, out var process);
                        return process == app.Id;
                    });
                    await Task.Delay(200);
                    SaveNativePasteScreenshot(window, "file-card-reload-before-desktop");

                    async Task<long> CaptureAsync(string file)
                    {
                        ClipboardEntry? stored = null;
                        long nextTry = 0;
                        await WaitUntilAsync(async () =>
                        {
                            stored = (await observing.SearchAsync("", kind: ClipboardKind.Files)).Items.FirstOrDefault(entry => entry.FilePath == file);
                            if (stored is not null) return stored.FirstFileSize == new FileInfo(file).Length &&
                                stored.ThumbnailPath is { } thumbnail && File.Exists(thumbnail);
                            if (Environment.TickCount64 >= nextTry)
                            {
                                Clipboard.SetFileDropList(new StringCollection { file });
                                nextTry = Environment.TickCount64 + 500;
                            }
                            return false;
                        });
                        return stored!.Id;
                    }
                }
                finally
                {
                    if (!app.HasExited) app.Kill();
                    await app.WaitForExitAsync();
                }
            }

            foreach (var source in new[] { path, imagePath, textPath }) File.Move(source, source + ".moved");
            await using var reopened = new ClipboardRepository(data);
            var storedPdf = (await reopened.ReadEntryAsync(pdfId))?.ThumbnailPath ??
                throw new InvalidOperationException("冷打开的文件记录缺少 PDF 快照");
            var panel = new PanelWindow(reopened);
            panel.ApplyPanelAppearance(false);
            try
            {
                var prepare = Stopwatch.GetTimestamp();
                panel.PrepareFirstOpen();
                await panel.InitialLayoutPreparation.WaitAsync(TimeSpan.FromSeconds(10));
                Require(!panel.IsVisible, "预读完成时面板仍应保持隐藏");
                var preparationMs = Stopwatch.GetElapsedTime(prepare).TotalMilliseconds;
                File.Move(storedPdf, storedPdf + ".moved");
                var slide = (TranslateTransform)((FrameworkElement)panel.Content).RenderTransform;
                var ready = await MeasureFrameAsync(() => panel.OpenOnMonitor(NativeMethods.GetForegroundWindow()), () =>
                    panel.IsPanelOpen && slide.Y < panel.ActualHeight - 2 && Card(pdfId) is not null);
                Require(PdfPage() is not null && Card(imageId)?.Content is Image { Source: BitmapSource { PixelWidth: 2 } } &&
                    Card(textId)?.Content is Border { Child: TextBlock { Text: text } },
                    "首个可见 WPF 帧已包含隐藏期间预读的三类预览");
                var page = PdfPage()!;
                var converted = new FormatConvertedBitmap(page, PixelFormats.Bgra32, null, 0);
                var marker = new byte[4];
                converted.CopyPixels(new Int32Rect(page.PixelWidth * 7 / 10, page.PixelHeight / 8, 1, 1), marker, 4, 0);
                Require(marker[2] > 175 && marker[1] < 110 && marker[0] < 110 && !File.Exists(path),
                    "已预读的 PDF 首页来自快照，唤起时无需再次打开源文件或快照文件");
                SaveScreenshot(panel, "file-card-reload-first-visible");
                await WaitUntilAsync(() => slide.Y == 0);
                SaveScreenshot(panel, "file-card-reload-after");
                SaveNativePasteScreenshot(new WindowInteropHelper(panel).Handle, "file-card-reload-after-desktop");
                Console.WriteLine(FormattableString.Invariant($"Hidden layout with saved file previews: {preparationMs:F2} ms; panel open to first visible WPF frame: {ready:F2} ms"));

                FileCardPreview? Card(long id) => Descendants<FileCardPreview>(panel)
                    .FirstOrDefault(view => view.IsVisible && view.Entry?.Id == id);
                BitmapSource? PdfPage() => ReadPdfCardBitmap(((Card(pdfId)?.Content as Image)?.Source as DrawingImage)?.Drawing);
            }
            finally { panel.CloseForExit(); }

            var fallbackPath = Path.Combine(directory.FullName, "损坏快照测试.png");
            await File.WriteAllBytesAsync(fallbackPath, ClipboardService.EncodePng(bitmap));
            var bytes = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new[] { fallbackPath });
            var fallback = await reopened.CaptureWithTimestampAsync(new(ClipboardKind.Files, fallbackPath, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.FileDrop] = bytes }));
            Require(await reopened.SaveFileCardSnapshotAsync(fallback.Id, fallback.CopiedAt, fallbackPath, [0, 1, 2, 3]),
                "损坏快照测试已准备");
            var fallbackPanel = new PanelWindow(reopened);
            try
            {
                fallbackPanel.PrepareFirstOpen();
                await fallbackPanel.InitialLayoutPreparation.WaitAsync(TimeSpan.FromSeconds(10));
                var replacement = BitmapSource.Create(3, 1, 96, 96, PixelFormats.Bgra32, null, new byte[12], 12);
                await File.WriteAllBytesAsync(fallbackPath, ClipboardService.EncodePng(replacement));
                fallbackPanel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                await WaitUntilAsync(() => Descendants<FileCardPreview>(fallbackPanel).Any(view =>
                    view.Entry?.Id == fallback.Id && view.Content is Image { Source: BitmapSource { PixelWidth: 3 } }));
            }
            finally { fallbackPanel.CloseForExit(); }
        }
        finally
        {
            Clipboard.Clear();
            directory.Delete(recursive: true);
        }
    }
}
