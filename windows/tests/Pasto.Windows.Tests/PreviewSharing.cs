using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Pasto.Core;
using Pasto.Windows;
using Windows.ApplicationModel.DataTransfer;

internal static partial class Program
{
    private static async Task VerifyPreviewSharingAsync()
    {
        var directory = Path.Combine(Path.GetTempPath(), "pasto-preview-share-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            await using var repository = new ClipboardRepository(directory);
            async Task<ClipboardEntry> Save(ClipboardKind kind, string text, string format, byte[] bytes)
            {
                var id = await repository.SaveAsync(new(kind, text, "合成分享样本", new Dictionary<string, byte[]> { [format] = bytes }));
                return (await repository.ReadEntryAsync(id))!;
            }
            async Task<DataPackageView> PackageFor(ClipboardEntry entry)
            {
                var package = new DataPackage();
                Require(await PreviewShareContent.FillAsync(repository, entry, package), $"无法构建{entry.Kind}分享数据。");
                Require(package.Properties.Title == entry.DisplayTitle &&
                    package.RequestedOperation == DataPackageOperation.Copy, "分享标题与操作类型");
                return package.GetView();
            }

            var sequence = NativeMethods.GetClipboardSequenceNumber();
            var text = new string('长', 900) + " 预览终点 🌱";
            var textEntry = await Save(ClipboardKind.Text, text, DataFormats.UnicodeText, Encoding.UTF8.GetBytes(text));
            Require(textEntry.Preview.Length < text.Length && await (await PackageFor(textEntry)).GetTextAsync() == text,
                "长文本应使用原始内容");
            const string color = "#FF3B30";
            var colorEntry = await Save(ClipboardKind.Color, color, DataFormats.UnicodeText, Encoding.UTF8.GetBytes(color));
            Require(await (await PackageFor(colorEntry)).GetTextAsync() == color, "颜色应作为原始文本分享");
            const string url = "https://example.com/pasto?q=share#anchor";
            var linkEntry = await Save(ClipboardKind.Link, url, DataFormats.UnicodeText, Encoding.UTF8.GetBytes(url));
            var sharedLink = await PackageFor(linkEntry);
            Require(sharedLink.Contains(StandardDataFormats.WebLink) && (await sharedLink.GetWebLinkAsync()).AbsoluteUri == url,
                "链接应作为原始网址分享");
            var image = BitmapSource.Create(2, 2, 96, 96, PixelFormats.Bgra32, null,
                new byte[] { 0, 0, 255, 255, 0, 255, 0, 255, 255, 0, 0, 255, 0, 0, 0, 0 }, 8);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using var encoded = new MemoryStream();
            encoder.Save(encoded);
            var originalPng = encoded.ToArray();
            var imageEntry = await Save(ClipboardKind.Image, "2 × 2", ClipboardService.ImageFormat, originalPng);
            var bitmap = await (await PackageFor(imageEntry)).GetBitmapAsync();
            using (var imageStream = await bitmap.OpenReadAsync())
            using (var reader = imageStream.AsStreamForRead())
            using (var sharedBytes = new MemoryStream())
            {
                await reader.CopyToAsync(sharedBytes);
                Require(sharedBytes.ToArray().SequenceEqual(originalPng), "分享应保留完整的原始 PNG");
            }

            var file = Path.Combine(directory, "分享样本.txt");
            var folder = Directory.CreateDirectory(Path.Combine(directory, "分享目录")).FullName;
            await File.WriteAllTextAsync(file, "QA");
            var paths = new[] { file, folder };
            var filesEntry = await Save(ClipboardKind.Files, string.Join("\n", paths), DataFormats.FileDrop,
                JsonSerializer.SerializeToUtf8Bytes(paths));
            Require(await PreviewShareContent.CanShareFilesAsync(repository, filesEntry, CancellationToken.None), "可访问本地文件允许分享");
            var storage = await (await PackageFor(filesEntry)).GetStorageItemsAsync();
            Require(storage.Select(item => item.Path).SequenceEqual(paths, StringComparer.OrdinalIgnoreCase),
                "文件及目录应以原顺序作为存储项目分享");
            File.Delete(file);
            Require(!await PreviewShareContent.CanShareFilesAsync(repository, filesEntry, CancellationToken.None) &&
                !await PreviewShareContent.FillAsync(repository, filesEntry, new DataPackage()), "缺失文件禁用分享");

            var rich = await Save(ClipboardKind.Text, "仅富文本", DataFormats.Rtf, Encoding.UTF8.GetBytes(@"{\rtf1 test}"));
            Require(!PreviewShareContent.HasShareFormat(rich), "只有 RTF 时没有纯文本分享载荷");
            Require(NativeMethods.GetClipboardSequenceNumber() == sequence, "构造分享数据包无需修改系统剪贴板");
            Console.WriteLine("Windows preview share data passed: complete text, color, URL, original PNG, ordered local items and missing item.");
        }
        finally { Directory.Delete(directory, recursive: true); }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static async Task VerifyPreviewShareSheetAsync()
    {
        var directory = Path.Combine(Path.GetTempPath(), "pasto-preview-share-sheet-" + Guid.NewGuid().ToString("N"));
        try
        {
            await using var repository = new ClipboardRepository(directory);
            const string sample = "Pasto Windows QA share sample";
            var id = await repository.SaveAsync(new(ClipboardKind.Text, sample, "Pasto QA",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(sample) }));
            var entry = (await repository.ReadEntryAsync(id))!;
            var panel = new PanelWindow(repository);
            try
            {
                panel.ShowStandaloneCardPreview(entry);
                var preview = Application.Current.Windows.OfType<CardPreviewWindow>().Single();
                var button = (PreviewShareButton)preview.FindName("PreviewShare");
                await WaitUntilAsync(() => preview.IsActive && button.IsEnabled && button.ActualWidth > 0);
                var hwnd = new WindowInteropHelper(preview).Handle;
                var clip = NativeMethods.GetClipboardSequenceNumber();
                SaveScreenshot(preview.Surface, "card-preview-share-enabled");
                var clicked = System.Diagnostics.Stopwatch.StartNew();
                ClickScreen(button.PointToScreen(new Point(button.ActualWidth / 2, button.ActualHeight / 2)));
                var sheet = IntPtr.Zero;
                await WaitUntilAsync(() =>
                {
                    var window = NativeMethods.GetForegroundWindow();
                    NativeMethods.GetWindowThreadProcessId(window, out var process);
                    if (process == 0 || process == Environment.ProcessId ||
                        !NativeMethods.GetWindowRect(window, out var bounds) || bounds.Right <= bounds.Left || bounds.Bottom <= bounds.Top)
                        return false;
                    sheet = window;
                    return true;
                });
                Console.WriteLine(FormattableString.Invariant($"Preview Share click to native foreground: {clicked.Elapsed.TotalMilliseconds:F2} ms"));
                SaveNativePasteScreenshot(sheet, "card-preview-share-system-sheet");
                SendChord(0x1B);
                await WaitUntilAsync(() => NativeMethods.GetForegroundWindow() == hwnd);
                Require(preview.IsVisible && new WindowInteropHelper(preview).Handle == hwnd &&
                    NativeMethods.GetClipboardSequenceNumber() == clip, "取消分享后保留原预览和剪贴板");
                SaveScreenshot(preview.Surface, "card-preview-share-cancelled");
            }
            finally { panel.CloseForExit(); }
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
    }
}
