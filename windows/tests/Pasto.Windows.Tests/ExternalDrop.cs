using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private sealed record ReceivedDrop(string? Text, string? Rtf, string? Html, string[] Files, int Width, int Height, long DataReceivedAt);

    private static async Task ReceiveExternalDropAsync(string directory)
    {
        var work = SystemParameters.WorkArea;
        var result = new TextBlock { Text = "拖动 Pasto 卡片到这里", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(18) };
        var window = new Window
        {
            Title = "Pasto 外部拖放验收", Left = work.Left + 40, Top = work.Top + 20,
            Width = 400, Height = 190, Content = result, AllowDrop = true
        };
        window.PreviewDragOver += (_, args) =>
        {
            args.Effects = new[] { DataFormats.UnicodeText, DataFormats.Rtf, DataFormats.Bitmap, DataFormats.FileDrop }
                .Any(format => args.Data.GetDataPresent(format, autoConvert: false)) ? DragDropEffects.Copy : DragDropEffects.None;
            args.Handled = true;
        };
        var drops = 0;
        window.PreviewDrop += (_, args) =>
        {
            args.Effects = DragDropEffects.Copy;
            args.Handled = true;
            var bitmap = args.Data.GetData(DataFormats.Bitmap) as BitmapSource;
            var received = new ReceivedDrop(args.Data.GetData(DataFormats.UnicodeText, autoConvert: false) as string,
                args.Data.GetData(DataFormats.Rtf, autoConvert: false) as string,
                args.Data.GetData(DataFormats.Html, autoConvert: false) as string,
                args.Data.GetData(DataFormats.FileDrop, autoConvert: false) as string[] ?? [], bitmap?.PixelWidth ?? 0,
                bitmap?.PixelHeight ?? 0, Stopwatch.GetTimestamp());
            result.Text = received.Text ?? (received.Files.Length > 0 ? string.Join(Environment.NewLine, received.Files) :
                $"图片 {received.Width} × {received.Height}");
            window.Content = bitmap is null ? result : new Image { Source = bitmap, Stretch = System.Windows.Media.Stretch.Uniform, Margin = new Thickness(18) };
            var index = ++drops;
            SaveScreenshot(window, $"external-drop-target-{index}");
            var resultFile = Path.Combine(directory, $"drop-{index}.json");
            File.WriteAllText(resultFile + ".tmp", JsonSerializer.Serialize(received));
            File.Move(resultFile + ".tmp", resultFile);
        };
        try
        {
            window.Show();
            File.WriteAllText(Path.Combine(directory, "ready.txt"), new WindowInteropHelper(window).Handle.ToInt64().ToString());
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            while (drops < 4) await Task.Delay(20, timeout.Token);
        }
        finally { window.Close(); }
    }

    private static async Task VerifyExternalDragAsync(string parentDirectory, PanelWindow panel, ListBox list,
        ClipboardRepository repository, string file, ClipboardCapture image, Action<bool, string> check)
    {
        var directory = Path.Combine(parentDirectory, "drag-transfer");
        Directory.CreateDirectory(directory);
        var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, CreateNoWindow = true };
        start.ArgumentList.Add("--external-drop-target");
        start.ArgumentList.Add(directory);
        using var target = Process.Start(start) ?? throw new InvalidOperationException("无法启动外部放置窗口。");
        try
        {
            var ready = Path.Combine(directory, "ready.txt");
            var targetWindow = IntPtr.Zero;
            await WaitUntilAsync(() => File.Exists(ready) && long.TryParse(File.ReadAllText(ready), out var handle) &&
                NativeMethods.IsWindow(targetWindow = new IntPtr(handle)));
            check(NativeMethods.GetWindowThreadProcessId(targetWindow, out var pid) != 0 && pid == target.Id,
                "拖放目标窗口由独立进程持有");
            var content = "拖放整段文本 " + new string('A', 650) + " 结尾";
            const string rtf = @"{\rtf1\ansi \b Synthetic drag}";
            const string html = "<p>Synthetic drag</p>";
            var textId = await repository.SaveAsync(new(ClipboardKind.Text, content, "合成数据",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(content),
                    [DataFormats.Rtf] = Encoding.ASCII.GetBytes(rtf), [DataFormats.Html] = Encoding.ASCII.GetBytes(html) }));
            var fileId = await repository.SaveAsync(new(ClipboardKind.Files, file, "合成数据",
                new Dictionary<string, byte[]> { [DataFormats.FileDrop] = JsonSerializer.SerializeToUtf8Bytes(new[] { file }) }));
            var imageId = await repository.SaveAsync(image);
            var preparationStarted = false;
            var delayed = new ClipboardDragData("Pasto.Windows.Card",
                (await repository.SearchAsync("拖放整段文本")).Items, plainText: false, () =>
                {
                    preparationStarted = true;
                    return Task.FromResult(new DataObject());
                });
            var wrapper = new DataObject(delayed);
            check(wrapper.GetDataPresent(DataFormats.UnicodeText) && wrapper.GetDataPresent(DataFormats.Rtf) &&
                wrapper.GetDataPresent("Pasto.Windows.Card", autoConvert: false) && !preparationStarted,
                "WPF 容器可以即时报出原生格式和内部分组标记，无需读取正文");

            var historyTab = (Button)panel.FindName("HistoryTab");
            var slide = (System.Windows.Media.TranslateTransform)((FrameworkElement)panel.Content).RenderTransform;
            var clipboardSequence = NativeMethods.GetClipboardSequenceNumber();
            async Task<ReceivedDrop> DragAsync(int index, long cardId, bool plainText = false)
            {
                panel.OpenOnMonitor(targetWindow);
                historyTab.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                panel.RefreshHistory();
                CardSlot? slot = null;
                await WaitUntilAsync(() => slide.Y == 0 && (slot = list.Items.OfType<CardSlot>().FirstOrDefault(card => card.Entry.Id == cardId)) is not null);
                list.ScrollIntoView(slot!);
                await WaitUntilAsync(() => list.ItemContainerGenerator.ContainerFromItem(slot) is ListBoxItem);
                var card = (ListBoxItem)list.ItemContainerGenerator.ContainerFromItem(slot);
                if (!NativeMethods.GetWindowRect(targetWindow, out var bounds)) throw new InvalidOperationException("读取外部输入窗口失败。");
                var dropPoint = new Point((bounds.Left + bounds.Right) / 2, (bounds.Top + bounds.Bottom) / 2);
                long releasedAt = 0;
                try
                {
                    if (plainText)
                    {
                        SetShift(released: false);
                        await WaitUntilAsync(() => System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Shift);
                    }
                    await DragScreenToAsync(card, dropPoint, null, timestamp => releasedAt = timestamp);
                }
                finally { if (plainText) SetShift(released: true); }
                var output = Path.Combine(directory, $"drop-{index}.json");
                await WaitUntilAsync(() => File.Exists(output) && new FileInfo(output).Length > 0);
                var outcome = JsonSerializer.Deserialize<ReceivedDrop>(await File.ReadAllTextAsync(output))!;
                var delivery = Stopwatch.GetElapsedTime(releasedAt, outcome.DataReceivedAt);
                if (releasedAt == 0 || delivery < TimeSpan.Zero) throw new InvalidOperationException("外部拖放计时无效。");
                Console.WriteLine($"External drop {index} release to data: {delivery.TotalMilliseconds:F2} ms");
                return outcome;
            }
            var rich = await DragAsync(1, textId);
            check(rich.Text == content && rich.Rtf == rtf && rich.Html == html, "拖到外部进程保留完整文本、RTF 和 HTML");
            var plain = await DragAsync(2, textId, plainText: true);
            check(plain.Text == content && plain.Rtf is null && plain.Html is null, "Shift 拖放只传输纯文本");
            var pickedFile = await DragAsync(3, fileId);
            check(pickedFile.Files.SequenceEqual(new[] { file }), "外部目标可读取标准 FileDrop 路径");
            var pickedImage = await DragAsync(4, imageId);
            check(pickedImage is { Width: 2, Height: 2 }, "外部目标可读取冻结的标准位图");
            check(NativeMethods.GetClipboardSequenceNumber() == clipboardSequence, "跨应用拖放不改写全局剪贴板");
        }
        finally
        {
            if (!target.HasExited) target.Kill();
            await target.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));
        }
    }
}
