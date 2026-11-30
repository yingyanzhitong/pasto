using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task RunFilePreviewArtEvidenceAsync()
    {
        var directory = Directory.CreateTempSubdirectory("Pasto-FilePreviewArt-");
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            var panel = new PanelWindow(repository);
            try { await VerifyFilePreviewAsync(panel, repository, directory.FullName, Require); }
            finally { panel.CloseForExit(); }
        }
        finally { directory.Delete(recursive: true); }
    }

    private static async Task RunFilePreviewSizeEvidenceAsync()
    {
        var directory = Directory.CreateTempSubdirectory("Pasto-FileSize-");
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            var path = Path.Combine(directory.FullName, "单个文件.txt");
            const string original = "文件预览对照\n第二行文本";
            var changed = new string('A', 2048);
            await File.WriteAllTextAsync(path, original);
            var record = await repository.CaptureWithTimestampAsync(new(ClipboardKind.Files, path, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.FileDrop] = JsonSerializer.SerializeToUtf8Bytes(new[] { path }) }));
            var entry = (await repository.ReadEntryAsync(record.Id))!;
            Require(entry.FirstFileSize is null && await repository.SaveFilePreviewSizeAsync(record.Id,
                record.CopiedAt, path, Encoding.UTF8.GetByteCount(original)), "在首屏已有摘要后保存实际采集的文件大小");
            var expected = $"{path}  ·  {Encoding.UTF8.GetByteCount(original)}字节";
            var panel = new PanelWindow(repository);
            panel.ApplyPanelAppearance(false);
            try
            {
                foreach (var (state, content) in new[] { ("before", original), ("changed", changed), ("removed", null) })
                {
                    if (state == "changed") await File.WriteAllTextAsync(path, changed);
                    if (state == "removed") File.Move(path, path + ".moved");
                    CardPreviewWindow? window = null;
                    try
                    {
                        var elapsed = await MeasureFrameAsync(() => panel.ShowStandaloneCardPreview(entry), () =>
                        {
                            window ??= Application.Current.Windows.OfType<CardPreviewWindow>().SingleOrDefault();
                            return window is { IsActive: true } && window.FindName("PreviewFooter") is TextBlock label &&
                                label.Text == expected && window.FindName("PreviewBody") is ContentControl { Content: FilePreviewView body } &&
                                (content is not null ? body.Child is TextBox textBox && textBox.Text == content :
                                    body.Child is Viewbox icon && AutomationProperties.GetName(icon).Contains("文件不可用"));
                        });
                        SaveScreenshot(window!.Surface, $"file-saved-size-{state}");
                        SaveNativePasteScreenshot(new WindowInteropHelper(window).Handle, $"file-saved-size-{state}-desktop");
                        Console.WriteLine(FormattableString.Invariant($"File preview {state} to captured size and live body: {elapsed:F2} ms"));
                    }
                    finally { window?.Close(); }
                }
            }
            finally { panel.CloseForExit(); }
        }
        finally { directory.Delete(recursive: true); }
    }

    private static async Task VerifyFilePreviewAsync(PanelWindow panel, ClipboardRepository repository, string root,
        Action<bool, string> check)
    {
        var directory = Path.Combine(root, "文件预览对照");
        Directory.CreateDirectory(directory);
        var first = Path.Combine(directory, "单个文件.txt");
        var second = Path.Combine(directory, "另一个文件.txt");
        var missing = Path.Combine(directory, "已移动的文件.txt");
        const string text = "文件预览对照\n第二行文本";
        await File.WriteAllTextAsync(first, text, new UTF8Encoding(false));
        await File.WriteAllTextAsync(second, "多项预览对照", new UTF8Encoding(false));
        await File.WriteAllTextAsync(missing, "移动前的数据", new UTF8Encoding(false));

        var states = new[] { ("single", new[] { first }), ("multiple", new[] { first, second }), ("missing", new[] { missing }) };
        await VerifyFileLocatorBeforePathsAsync(panel, repository, [first, second], check);
        IReadOnlyList<string>? requested = null;
        void Observe(IReadOnlyList<string> paths) => requested = paths;
        panel.RevealFilesRequested += Observe;
        try
        {
            foreach (var (name, paths) in states)
            {
                panel.ApplyPanelAppearance(false);
                var id = await repository.SaveAsync(new(ClipboardKind.Files, string.Join("\n", paths), "测试应用",
                    new Dictionary<string, byte[]> { [DataFormats.FileDrop] = JsonSerializer.SerializeToUtf8Bytes(paths) }));
                if (name == "missing") File.Move(missing, missing + ".moved");
                panel.ShowStandaloneCardPreview((await repository.ReadEntryAsync(id))!);
                var window = Application.Current.Windows.OfType<CardPreviewWindow>().Single();
                var body = (ContentControl)window.FindName("PreviewBody");
                var action = (Button)window.FindName("PreviewAction");
                var footer = (TextBlock)window.FindName("PreviewFooter");
                var storageSize = Encoding.UTF8.GetByteCount(text);
                await WaitUntilAsync(() => window.IsActive && action.IsEnabled && body.Content is FilePreviewView file &&
                    (name switch
                    {
                        "single" => file.Child is TextBox editor && editor.Text == text && footer.Text == $"{first}  ·  {storageSize}字节",
                        "multiple" => file.Child is Viewbox && footer.Text == $"多个文件  ·  {storageSize}字节",
                        _ => file.Child is Viewbox icon && AutomationProperties.GetName(icon).Contains("文件不可用") && footer.Text == missing
                    }));
                var state = body.Content;
                var bytes = footer.Text;
                var artwork = ((state as FilePreviewView)?.Child as Viewbox)?.Child as Image;
                if (name is "multiple" or "missing")
                {
                    var multiple = name == "multiple";
                    var expected = multiple ? FileDocumentArtwork.StackedPreview : FileDocumentArtwork.UnavailablePreview;
                    var reopened = new FilePreviewView(multiple);
                    if (!multiple) reopened.ShowUnavailable(Path.GetFileName(paths[0]));
                    var reopenedIcon = (Viewbox)reopened.Child;
                    check(artwork?.Source is DrawingImage { IsFrozen: true } && ReferenceEquals(artwork.Source, expected) &&
                          reopenedIcon.Child is Image next && ReferenceEquals(next.Source, expected),
                        "相同文件状态共享冻结图示");
                    var viewbox = (Viewbox)((FilePreviewView)state).Child;
                    reopened.Measure(new Size(80, 80));
                    reopened.Arrange(new Rect(0, 0, 80, 80));
                    check(viewbox.HorizontalAlignment == HorizontalAlignment.Center &&
                          viewbox.VerticalAlignment == VerticalAlignment.Center && viewbox.StretchDirection == StretchDirection.DownOnly &&
                          reopenedIcon.ActualWidth is > 0 and <= 80 && reopenedIcon.ActualHeight is > 0 and <= 80,
                        "文件图示居中并在窄预览中缩小");
                }
                SaveScreenshot(window.Surface, $"file-preview-{name}-light");
                var frame = await MeasureFrameAsync(() => panel.ApplyPanelAppearance(true),
                    () => footer.Foreground is SolidColorBrush { Color.R: 216 });
                Console.WriteLine(FormattableString.Invariant($"File preview ({name}) theme switch to WPF frame: {frame:F2} ms"));
                check(ReferenceEquals(state, body.Content) && footer.Text == bytes,
                    "文件预览换色复用内容并保留路径与大小");
                if (artwork is not null)
                    check(ReferenceEquals(artwork, (((FilePreviewView)state).Child as Viewbox)?.Child) &&
                          artwork.Source is DrawingImage { IsFrozen: true }, "换色保留文件图示及其冻结绘制");
                SaveScreenshot(window.Surface, $"file-preview-{name}-dark");

                requested = null;
                var target = action.PointToScreen(new Point(action.ActualWidth / 2, action.ActualHeight / 2));
                var clickStarted = Stopwatch.GetTimestamp();
                var closedAt = 0L;
                window.Closed += (_, _) => closedAt = Stopwatch.GetTimestamp();
                ClickScreen(target);
                await WaitUntilAsync(() => requested is not null && !window.IsVisible);
                check(requested!.SequenceEqual(paths), "文件页脚关闭预览并按原顺序派发路径");
                check(closedAt >= clickStarted, "定位按钮触发真实窗口关闭");
                Console.WriteLine(FormattableString.Invariant(
                    $"File preview ({name}) locator input to Closed: {Stopwatch.GetElapsedTime(clickStarted, closedAt).TotalMilliseconds:F2} ms"));
            }
            check(FileCardPreview.TryReadLocalPath(first) is { IsDirectory: false } &&
                FileCardPreview.TryReadLocalPath(missing) is null, "资源管理器打开前能分辨本机文件及已移动路径");
        }
        finally
        {
            panel.RevealFilesRequested -= Observe;
            panel.ApplyPanelAppearance(false);
        }
    }

    private static async Task VerifyFileLocatorBeforePathsAsync(PanelWindow panel, ClipboardRepository repository,
        string[] paths, Action<bool, string> check)
    {
        var id = await repository.SaveAsync(new(ClipboardKind.Files, string.Join("\n", paths), "即时定位测试",
            new Dictionary<string, byte[]> { [DataFormats.FileDrop] = JsonSerializer.SerializeToUtf8Bytes(paths) }));
        var emptyId = await repository.SaveAsync(new(ClipboardKind.Files, "没有保存的路径", "即时定位测试",
            new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes("没有保存的路径") }));
        var action = new Button();
        var content = new CardPreviewContent(repository, new ContentControl(), new TextBlock(), action, panel,
            () => true, _ => { }, _ => { }, _ => { }, _ => { });
        foreach (var (itemId, expected) in new[] { (id, paths), (emptyId, Array.Empty<string>()) })
        {
            var entry = (await repository.ReadEntryAsync(itemId))!;
            var load = content.LoadAsync(entry);
            check(action.IsEnabled && action.Visibility == Visibility.Visible, "文件定位在路径读取完成前可用");
            var closed = false;
            var requested = new List<string>();
            var locate = content.InvokeFooterActionAsync(() =>
            {
                content.Reset();
                closed = true;
            }, items => requested.AddRange(items));
            check(closed, "尚未读到路径时同步收起预览");
            await Task.WhenAll(load, locate);
            check(requested.SequenceEqual(expected), "只派发被点击卡片中实际保存的路径");
        }
    }
}
