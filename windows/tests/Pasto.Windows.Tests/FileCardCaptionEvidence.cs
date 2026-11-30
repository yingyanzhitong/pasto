using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task RunFileCardCaptionEvidenceAsync()
    {
        var directory = Directory.CreateTempSubdirectory("Pasto-FileCards-");
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            const string shortPath = "Pasto.txt";
            const string name = "归档报告 2026-11.txt";
            var longPath = Path.Combine(directory.FullName, "临时资料", "已经归档", "跨平台验收",
                "剪贴板路径对照", "附件📎", name);
            var multiple = await SaveAsync([shortPath, longPath]);
            var single = await SaveAsync([shortPath]);
            var longFile = await SaveAsync([longPath]);
            var panel = new PanelWindow(repository);
            var slide = (TranslateTransform)((FrameworkElement)panel.Content).RenderTransform;
            panel.ApplyPanelAppearance(false);
            try
            {
                await CaptureAsync("regular", PanelWindow.DefaultPanelHeight);
                var regular = CaptionFor(longFile)!.DisplayedText;
                await CaptureTooltipAsync(CaptionFor(longFile)!, longPath);
                await CaptureAsync("compact", PanelWindow.MinimumPanelHeight);
                Require(CaptionFor(longFile)!.DisplayedText.Length <= regular.Length, "变窄时显示的路径后缀不会变长");
                await CaptureAsync("restored", PanelWindow.DefaultPanelHeight);
                Require(CaptionFor(longFile)!.DisplayedText == regular, "面板复位后恢复原路径显示");
            }
            finally { panel.CloseForExit(); }

            Task<long> SaveAsync(string[] paths) => repository.SaveAsync(new(ClipboardKind.Files, string.Join("\n", paths), "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.FileDrop] = JsonSerializer.SerializeToUtf8Bytes(paths) }));

            FileCardCaption? CaptionFor(long id) => Descendants<FileCardCaption>(panel)
                .FirstOrDefault(view => view.IsVisible && view.Entry?.Id == id);

            async Task CaptureTooltipAsync(FileCardCaption caption, string path)
            {
                var position = caption.PointToScreen(new Point(8, caption.ActualHeight / 2));
                Require(SetCursorPos((int)position.X, (int)position.Y), "鼠标移入省略后的文件路径");
                ToolTip? tooltip = null;
                await WaitUntilAsync(() =>
                {
                    tooltip = PresentationSource.CurrentSources.OfType<PresentationSource>()
                        .Select(source => source.RootVisual).OfType<Visual>()
                        .SelectMany(root => root is ToolTip item ? [item] : Descendants<ToolTip>(root))
                        .FirstOrDefault(item => item.IsOpen && item.ActualWidth > 0 && Equals(item.Content, path));
                    return tooltip is not null;
                });
                SaveScreenshot(tooltip!, "file-card-captions-path-tooltip");
                var toolbar = panel.PointToScreen(new Point(panel.ActualWidth / 2, 12));
                Require(SetCursorPos((int)toolbar.X, (int)toolbar.Y), "鼠标移出文件路径");
                await WaitUntilAsync(() => tooltip?.IsOpen == false);
            }

            async Task CaptureAsync(string state, double height)
            {
                var timer = Stopwatch.StartNew();
                panel.PreferredPanelHeight = height;
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                await WaitUntilAsync(() => slide.Y == 0 && Math.Abs(panel.ActualHeight - height) < 1 &&
                    CaptionFor(multiple)?.DisplayedText == "多个文件" && CaptionFor(longFile)?.DisplayedText.Length > 0);
                var longCaption = CaptionFor(longFile)!;
                Require(longCaption.DisplayedText.StartsWith('…') &&
                    longCaption.DisplayedText.EndsWith(name, StringComparison.Ordinal) &&
                    longCaption.ActualHeight <= 30.1 && Equals(longCaption.ToolTip, longPath),
                    "两行长路径从开头省略，保留末尾文件名并提供完整路径提示");
                Require(CaptionFor(single) is { DisplayedText: shortPath, ToolTip: null } &&
                    CaptionFor(multiple) is { ToolTip: null }, "短路径与多文件标签不显示完整路径提示");
                Console.WriteLine(FormattableString.Invariant($"File cards ({state}) at final size: {timer.Elapsed.TotalMilliseconds:F2} ms"));
                SaveScreenshot(panel, $"file-card-captions-{state}");
                SaveNativePasteScreenshot(new WindowInteropHelper(panel).Handle, $"file-card-captions-{state}-desktop");
            }
        }
        finally { directory.Delete(recursive: true); }
    }
}
