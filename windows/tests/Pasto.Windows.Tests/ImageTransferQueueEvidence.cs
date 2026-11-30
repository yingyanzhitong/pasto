using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyPanelCopySupersessionAsync(Application application)
    {
        var directory = Directory.CreateTempSubdirectory("pasto-panel-copy-supersession-");
        using var release = new ManualResetEventSlim();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var decoded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var controller = new AppController(application, directory.FullName, allowLaunchAtLogin: false,
            decodeTransferImage: bytes =>
            {
                entered.TrySetResult();
                if (!release.Wait(TimeSpan.FromSeconds(18))) throw new TimeoutException("Panel image decode was not released.");
                var image = ClipboardService.DecodeTransferImage(bytes);
                decoded.TrySetResult();
                return image;
            });
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            const string text = "图像回写对照 · 后发文本";
            var textId = await repository.SaveAsync(new(ClipboardKind.Text, text, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(text) }));
            var fixture = CreateCaptureImageFixture();
            var imageId = await repository.SaveAsync(new(ClipboardKind.Image, "图像回写对照", "测试应用",
                new Dictionary<string, byte[]> { [ClipboardService.ImageFormat] = ClipboardService.EncodePng(fixture) },
                ClipboardService.EncodeThumbnail(fixture)));
            Clipboard.SetText("第一次卡片复制前的测试值");
            await controller.StartAsync();
            var panel = application.Windows.OfType<PanelWindow>().Single();
            var cards = (ListBox)panel.FindName("_cards");
            SendChord(0x10, 0x12, 0x56);
            await WaitUntilAsync(() => cards.IsKeyboardFocusWithin && cards.SelectedItem is CardSlot image && image.Entry.Id == imageId);
            SendChord(0x11, 0x43);
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(6));
            SaveScreenshot(panel, "panel-copy-decode-pending");

            SendChord(0x27);
            await WaitUntilAsync(() => cards.SelectedItem is CardSlot target && target.Entry.Id == textId);
            SaveScreenshot(panel, "panel-copy-new-selection");
            PanelFeedbackOverlay? Feedback() => application.Windows.OfType<PanelFeedbackOverlay>()
                .FirstOrDefault(window => window.IsVisible && window.Title == "已复制");
            var feedbackFrame = await MeasureFrameAsync(() => SendChord(0x11, 0x43), () => Feedback() is not null);
            Require(!release.IsSet && Clipboard.GetText() == text && !Clipboard.ContainsImage(),
                "图片解码仍挂起时，第二次复制已写入文本并显示反馈");
            SaveScreenshot(Feedback()!, "panel-copy-new-feedback");
            var sequence = NativeMethods.GetClipboardSequenceNumber();

            release.Set();
            await decoded.Task.WaitAsync(TimeSpan.FromSeconds(8));
            await WaitUntilAsync(() => !panel.IsVisible);
            SendChord(0x10, 0x12, 0x56);
            await WaitUntilAsync(() => cards.IsKeyboardFocusWithin && FirstCardShows(cards, text));
            Require(Clipboard.GetText() == text && NativeMethods.GetClipboardSequenceNumber() == sequence &&
                (await repository.SearchAsync("")).Items.Select(card => card.Id).SequenceEqual([textId, imageId]),
                "旧解码结束后保留最新剪贴板和历史顺序，重开的面板保持可操作");
            Console.WriteLine(FormattableString.Invariant($"Second panel copy to feedback frame with first decode held: {feedbackFrame:F2} ms."));
        }
        finally
        {
            release.Set();
            await controller.ExitAsync();
            directory.Delete(recursive: true);
        }
    }

    private static async Task VerifyImageTransferQueueAsync()
    {
        var directory = Directory.CreateTempSubdirectory("pasto-image-transfer-");
        using var firstRelease = new ManualResetEventSlim();
        using var secondRelease = new ManualResetEventSlim();
        using var thirdRelease = new ManualResetEventSlim();
        ManualResetEventSlim[] releases = [firstRelease, secondRelease, thirdRelease];
        var decodes = releases.Select(_ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously)).ToArray();
        var decodeCount = 0;
        var clipboard = new ClipboardService(bytes =>
        {
            var index = Interlocked.Increment(ref decodeCount) - 1;
            decodes[index].TrySetResult();
            if (!releases[index].Wait(TimeSpan.FromSeconds(18)))
                throw new TimeoutException("Image decode was not released.");
            return ClipboardService.DecodeTransferImage(bytes);
        });
        PanelWindow? panel = null;
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            var fixture = CreateCaptureImageFixture();
            var id = await repository.SaveAsync(new(ClipboardKind.Image, "图片回写对照", "测试应用",
                new Dictionary<string, byte[]> { [ClipboardService.ImageFormat] = ClipboardService.EncodePng(fixture) },
                ClipboardService.EncodeThumbnail(fixture)));
            var image = (await repository.ReadEntryAsync(id))!;
            await clipboard.StartAsync();
            panel = new PanelWindow(repository);
            var cards = (ListBox)panel.FindName("_cards");
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            await WaitUntilAsync(() => cards.IsKeyboardFocusWithin && cards.Items.Count == 1);
            var pendingWrite = clipboard.WriteEntriesAsync(repository, [image], plainText: false);
            await decodes[0].Task.WaitAsync(TimeSpan.FromSeconds(5));
            SaveScreenshot(panel, "image-restore-decode-pending");

            const string text = "图像回写对照 · 解码期间复制的文本";
            var captured = new TaskCompletionSource<ClipboardCapture>(TaskCreationOptions.RunContinuationsAsynchronously);
            clipboard.Captured += (snapshot, source) =>
            {
                if (snapshot.Text == text) captured.TrySetResult(snapshot.Encode(source.Name));
            };
            Clipboard.SetText(text);
            await repository.SaveAsync(await captured.Task.WaitAsync(TimeSpan.FromSeconds(5)));
            panel.QueueCaptureRefresh(isNew: true);
            await WaitUntilAsync(() => FirstCardShows(cards, text));
            Require(!firstRelease.IsSet && !pendingWrite.IsCompleted && Clipboard.GetText() == text,
                "PNG 解码受阻时，真实剪贴板通知及新增卡片仍能处理");
            SaveScreenshot(panel, "image-restore-capture-during-decode");

            firstRelease.Set();
            var imageSequence = await pendingWrite.WaitAsync(TimeSpan.FromSeconds(8));
            var restored = Clipboard.GetImage();
            Require(restored?.PixelWidth == fixture.PixelWidth && restored.PixelHeight == fixture.PixelHeight &&
                NativeMethods.GetClipboardSequenceNumber() == imageSequence, "解码后提交全尺寸图片和正确系统序列");
            var before = new byte[4];
            var after = new byte[4];
            var sample = new Int32Rect(42, 77, 1, 1);
            fixture.CopyPixels(sample, before, 4, 0);
            new FormatConvertedBitmap(restored!, System.Windows.Media.PixelFormats.Bgra32, null, 0).CopyPixels(sample, after, 4, 0);
            Require(before.AsSpan(0, 3).SequenceEqual(after.AsSpan(0, 3)), "系统剪贴板图片保留原始颜色内容");
            SaveScreenshot(panel, "image-restore-committed");

            var older = clipboard.WriteEntriesAsync(repository, [image], plainText: false);
            await decodes[1].Task.WaitAsync(TimeSpan.FromSeconds(5));
            const string newer = "图像回写对照 · 后发写入";
            var latestSequence = await clipboard.WriteAsync(new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(newer) })
                .WaitAsync(TimeSpan.FromSeconds(5));
            Require(!secondRelease.IsSet && Clipboard.GetText() == newer, "后发写入可在旧图片等待期间完成");
            secondRelease.Set();
            try
            {
                await older.WaitAsync(TimeSpan.FromSeconds(8));
                throw new InvalidOperationException("旧图片覆盖了后发写入。");
            }
            catch (ClipboardWriteSupersededException) { }
            Require(Clipboard.GetText() == newer && NativeMethods.GetClipboardSequenceNumber() == latestSequence,
                "旧解码结束后保留后发文本及其系统序列");

            var committed = false;
            var directPaste = clipboard.WriteEntriesAsync(repository, [image], plainText: false,
                committed: () => committed = true, expectedClipboardSequence: latestSequence);
            await decodes[2].Task.WaitAsync(TimeSpan.FromSeconds(5));
            const string systemCopy = "图片回贴后又从应用复制的文本";
            var systemCapture = new TaskCompletionSource<ClipboardCapture>(TaskCreationOptions.RunContinuationsAsynchronously);
            clipboard.Captured += (snapshot, source) =>
            {
                if (snapshot.Text == systemCopy) systemCapture.TrySetResult(snapshot.Encode(source.Name));
            };
            Clipboard.SetText(systemCopy);
            var systemSequence = NativeMethods.GetClipboardSequenceNumber();
            await repository.SaveAsync(await systemCapture.Task.WaitAsync(TimeSpan.FromSeconds(5)));
            thirdRelease.Set();
            try
            {
                await directPaste.WaitAsync(TimeSpan.FromSeconds(8));
                throw new InvalidOperationException("后台回贴覆盖了来自系统的后发复制。");
            }
            catch (ClipboardWriteSupersededException) { }
            Require(!committed && Clipboard.GetText() == systemCopy && NativeMethods.GetClipboardSequenceNumber() == systemSequence,
                "来自其他剪贴板写入者的更新保留原系统序列，旧回贴没有提交历史");
            panel.QueueCaptureRefresh(isNew: true);
            await WaitUntilAsync(() => FirstCardShows(cards, systemCopy));
            SaveScreenshot(panel, "image-restore-new-system-copy");
        }
        finally
        {
            foreach (var release in releases) release.Set();
            panel?.CloseForExit();
            await clipboard.StopAsync();
            directory.Delete(recursive: true);
        }
    }
}
