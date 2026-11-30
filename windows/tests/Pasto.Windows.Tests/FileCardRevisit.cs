using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyFileCardRevisitAsync()
    {
        var directory = Directory.CreateTempSubdirectory("Pasto-FileRevisit-");
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            var path = Path.Combine(directory.FullName, "PDF 首页缩略图.pdf");
            using var fixture = typeof(Program).Assembly.GetManifestResourceStream("Pasto.Windows.Tests.file-preview-pages.pdf")!;
            await using (var output = File.Create(path)) await fixture.CopyToAsync(output);
            var group = await repository.CreateGroupAsync("点击卡片提交");
            await repository.SaveAsync(new(ClipboardKind.Text, "分组内排序 A", "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes("分组内排序 A") }), group.Id);
            var capture = new ClipboardCapture(ClipboardKind.Files, path, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.FileDrop] = JsonSerializer.SerializeToUtf8Bytes(new[] { path }) });
            var id = await repository.SaveAsync(capture);
            var panel = new PanelWindow(repository);
            var list = (ListBox)panel.FindName("_cards");
            var slide = (TranslateTransform)((FrameworkElement)panel.Content).RenderTransform;
            panel.ApplyPanelAppearance(false);
            try
            {
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                await WaitUntilAsync(() => slide.Y == 0 && ReadPdfCardBitmap(DrawingFor()?.Drawing) is not null);
                var preview = DrawingFor()!;
                var revision = Card()?.Entry?.CopiedAt ?? throw new InvalidOperationException("缺少文件记录");
                SaveScreenshot(panel, "file-card-revisit-before");
                SaveNativePasteScreenshot(new WindowInteropHelper(panel).Handle, "file-card-revisit-before-desktop");

                list.Focus();
                SendChord(0x11, 0x27);
                await WaitUntilAsync(() => list.Items.Count == 1 &&
                    list.Items[0] is CardSlot slot && slot.Entry.GroupId == group.Id && Card() is null);
                File.Move(path, path + ".moved");

                var frame = await MeasureFrameAsync(() => SendChord(0x11, 0x25), () => ReferenceEquals(DrawingFor(), preview));
                Require(!File.Exists(path) && preview.IsFrozen, "返回历史时直接使用移走前的原始冻结缩略图");
                Console.WriteLine(FormattableString.Invariant($"File card group return to cached WPF thumbnail: {frame:F2} ms"));
                SaveScreenshot(panel, "file-card-revisit-returned");
                SaveNativePasteScreenshot(new WindowInteropHelper(panel).Handle, "file-card-revisit-returned-desktop");

                var (reusedId, isNew) = await repository.CaptureAsync(capture);
                panel.RefreshHistory();
                await WaitUntilAsync(() => Card()?.Entry is { } updated && updated.CopiedAt > revision &&
                    DrawingFor() is { } blank && ReadPdfCardBitmap(blank.Drawing) is null);
                Require(!isNew && reusedId == id, "重新复制后通过新的复制时间区分预览，避免复用旧图");
                SaveScreenshot(panel, "file-card-revisit-recoped-unavailable");
            }
            finally { panel.CloseForExit(); }

            FileCardPreview? Card() => Descendants<FileCardPreview>(panel)
                .FirstOrDefault(view => view.IsVisible && view.Entry?.Id == id);
            DrawingImage? DrawingFor() => (Card()?.Content as Image)?.Source as DrawingImage;
        }
        finally { directory.Delete(recursive: true); }
    }
}
