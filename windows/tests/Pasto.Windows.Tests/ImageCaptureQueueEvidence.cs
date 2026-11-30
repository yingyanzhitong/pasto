using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyImageCaptureQueueAsync(Application application)
    {
        var directory = Directory.CreateTempSubdirectory("pasto-image-capture-");
        using var releaseEncoder = new ManualResetEventSlim();
        var pending = new TaskCompletionSource<BitmapSource>(TaskCreationOptions.RunContinuationsAsynchronously);
        var controller = new AppController(application, directory.FullName, allowLaunchAtLogin: false, encodeCapture: (snapshot, source) =>
        {
            if (snapshot.Bitmap is { } bitmap)
            {
                pending.TrySetResult(bitmap);
                if (!releaseEncoder.Wait(TimeSpan.FromSeconds(18))) throw new TimeoutException("Image encoding was not released.");
            }
            return snapshot.Encode(source);
        });
        try
        {
            new WindowsPreferences().Save(Path.Combine(directory.FullName, "settings.json"));
            await using var repository = new ClipboardRepository(directory.FullName);
            const string original = "图像编码对照 · 已有文本";
            var originalId = await repository.SaveAsync(new(ClipboardKind.Text, original, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(original) }));
            await controller.StartAsync();
            var panel = application.Windows.OfType<PanelWindow>().Single();
            var list = (ListBox)panel.FindName("_cards");
            SendChord(0x10, 0x12, 0x56);
            await WaitUntilAsync(() => list.IsKeyboardFocusWithin && FirstCardShows(list, original));

            var fixture = CreateCaptureImageFixture();
            var width = fixture.PixelWidth;
            var height = fixture.PixelHeight;
            Clipboard.SetImage(fixture);
            var accepted = await pending.Task.WaitAsync(TimeSpan.FromSeconds(8));
            Require(accepted.IsFrozen && accepted.PixelWidth == width && accepted.PixelHeight == height && !releaseEncoder.IsSet,
                "剪贴板读取已交付完整的可跨线程位图，编码仍在等待");
            SaveScreenshot(panel, "image-capture-encoding-pending");

            var copyFrame = await MeasureFrameAsync(() => SendChord(0x11, 0x43), () =>
                application.Windows.OfType<PanelFeedbackOverlay>().Any(window => window.IsVisible && window.Title == "已复制"));
            Require(Clipboard.GetText() == original && !releaseEncoder.IsSet, "编码阻塞时仍可立即复制历史卡片到系统剪贴板");
            SaveScreenshot(application.Windows.OfType<PanelFeedbackOverlay>().Single(), "image-capture-history-copy");
            const string next = "图像编码对照 · 后续文本";
            Clipboard.SetText(next);
            await Task.Delay(150);
            Require((await repository.SearchAsync("")).Items.Select(card => card.Id).SequenceEqual([originalId]),
                "后台保存保留接受顺序，数据库可读取且编码尚未完成");

            releaseEncoder.Set();
            await WaitUntilAsync(() => !panel.IsVisible);
            SendChord(0x10, 0x12, 0x56);
            await WaitUntilAsync(() => FirstCardShows(list, next) && list.Items.Count == 3);
            var saved = (await repository.SearchAsync("")).Items;
            Require(saved[0].Preview == next && saved[1].Id == originalId && saved[2].Kind == ClipboardKind.Image,
                "采集和写回按实际剪贴板顺序落库，写回移动原记录而不创建副本");
            var picture = saved[2];
            var formats = await repository.ReadFormatsAsync(picture.Id);
            using var image = new MemoryStream(formats[ClipboardService.ImageFormat]);
            var decoded = BitmapFrame.Create(image, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            Require(decoded.PixelWidth == width && decoded.PixelHeight == height, "后续剪贴板内容没有改变之前的 PNG 像素尺寸");
            static byte[] ReadPixel(BitmapSource source)
            {
                var pixel = new byte[4];
                var rgba = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
                rgba.CopyPixels(new Int32Rect(42, 77, 1, 1), pixel, 4, 0);
                return pixel;
            }
            Require(ReadPixel(decoded).SequenceEqual(ReadPixel(accepted)), "像素快照在后续写回后仍保持内容");
            using var thumbnailFile = File.OpenRead(picture.ThumbnailPath ?? throw new InvalidOperationException("图片缺少缩略图。"));
            var thumbnail = BitmapFrame.Create(thumbnailFile, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            Require(thumbnail.PixelWidth == 360 && thumbnail.PixelHeight == 270, "后台生成等比缩放的 360 点缩略图");
            SaveScreenshot(panel, "image-capture-committed-order");

            SendChord(0x23);
            await WaitUntilAsync(() => list.SelectedItem is CardSlot selected && selected.Entry.Id == picture.Id);
            SaveScreenshot(panel, "history-restore-image-selected");
            SendChord(0x11, 0x43);
            await WaitUntilAsync(async () => !panel.IsVisible &&
                (await repository.SearchAsync("")).Items.Select(entry => entry.Id).SequenceEqual([picture.Id, saved[0].Id, originalId]));
            var restored = Clipboard.GetImage();
            Require(restored is not null && restored.PixelWidth == width && restored.PixelHeight == height &&
                ReadPixel(restored).SequenceEqual(ReadPixel(decoded)), "写回历史图片保留原始像素并将同一卡片置于历史首位");
            SendChord(0x10, 0x12, 0x56);
            await WaitUntilAsync(() => list.IsKeyboardFocusWithin && list.Items.Count == 3 &&
                list.Items[0] is CardSlot promoted && promoted.Entry.Id == picture.Id);
            SaveScreenshot(panel, "history-restore-image-promoted");
            Console.WriteLine(FormattableString.Invariant($"Existing card copy while image encoding waits: {copyFrame:F2} ms to feedback frame."));
        }
        finally
        {
            releaseEncoder.Set();
            await controller.ExitAsync();
            directory.Delete(recursive: true);
        }
    }

    private static BitmapSource CreateCaptureImageFixture()
    {
        const int width = 1600, height = 1200;
        var pixels = new byte[width * height * 4];
        for (var index = 0; index < pixels.Length; index += 4)
        {
            var x = index / 4 % width;
            var y = index / 4 / width;
            pixels[index] = (byte)(x % 256);
            pixels[index + 1] = (byte)(y % 256);
            pixels[index + 2] = (byte)((x + y) % 256);
            pixels[index + 3] = 255;
        }
        return BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4);
    }
}
