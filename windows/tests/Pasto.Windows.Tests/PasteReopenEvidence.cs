using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private const string ReopenBefore = "before|";
    private const string ReopenAfter = "after";
    private const string ReopenNewText = "面板重新打开后回贴";
    private enum PendingPasteScenario { Reopen, NewCopy, Escape, Toggle }

    private static async Task RunReopenPasteTargetAsync(string directory)
    {
        var editor = new TextBox { Text = ReopenBefore + ReopenAfter, Margin = new Thickness(12) };
        var otherEditor = new TextBox { Text = "另一个输入框", Margin = new Thickness(12) };
        var window = new Window
        {
            Title = "Pasto 回贴焦点测试", Width = 460, Height = 155, Left = 48, Top = 48,
            Content = new StackPanel { Children = { editor, otherEditor } }
        };
        window.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.V && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
                File.AppendAllText(Path.Combine(directory, "paste-keys.txt"), "V\n");
        };
        void Store(string name, string text)
        {
            var file = Path.Combine(directory, name);
            File.WriteAllText(file + ".tmp", text);
            File.Move(file + ".tmp", file, overwrite: true);
        }
        editor.TextChanged += (_, _) => Store("target-text.txt", editor.Text);
        otherEditor.TextChanged += (_, _) => Store("other-text.txt", otherEditor.Text);
        try
        {
            window.Show();
            window.Activate();
            editor.Focus();
            editor.CaretIndex = ReopenBefore.Length;
            var handle = new WindowInteropHelper(window).Handle;
            await WaitUntilAsync(() => NativeMethods.GetForegroundWindow() == handle && editor.IsKeyboardFocusWithin);
            var ready = Path.Combine(directory, "target-handle.txt");
            File.WriteAllText(ready + ".tmp", handle.ToInt64().ToString());
            File.Move(ready + ".tmp", ready);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            while (!File.Exists(Path.Combine(directory, "target-exit.txt"))) await Task.Delay(25, timeout.Token);
        }
        finally { window.Close(); }
    }

    private static async Task VerifyPasteReopenAsync(Application application, PendingPasteScenario scenario = PendingPasteScenario.Reopen)
    {
        var directory = Directory.CreateTempSubdirectory("pasto-paste-reopen-");
        var targetDirectory = Directory.CreateDirectory(Path.Combine(directory.FullName, "target")).FullName;
        using var release = new ManualResetEventSlim();
        var decodeStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var decodeFinished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var controller = new AppController(application, directory.FullName, allowLaunchAtLogin: false, decodeTransferImage: bytes =>
        {
            decodeStarted.TrySetResult();
            if (!release.Wait(TimeSpan.FromSeconds(20))) throw new TimeoutException("Image decode was not released.");
            var result = ClipboardService.DecodeTransferImage(bytes);
            decodeFinished.TrySetResult();
            return result;
        });
        Process? target = null;
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            var textId = await repository.SaveAsync(new(ClipboardKind.Text, ReopenNewText, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(ReopenNewText) }));
            var fixture = CreateCaptureImageFixture();
            var imageId = await repository.SaveAsync(new(ClipboardKind.Image, "重新打开测试图片", "测试应用",
                new Dictionary<string, byte[]> { [ClipboardService.ImageFormat] = ClipboardService.EncodePng(fixture) },
                ClipboardService.EncodeThumbnail(fixture)));
            const string sentinel = "应用回贴测试的原始剪贴板";
            Clipboard.SetText(sentinel);
            await controller.StartAsync();
            var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, CreateNoWindow = true };
            start.ArgumentList.Add("--reopen-paste-target");
            start.ArgumentList.Add(targetDirectory);
            target = Process.Start(start) ?? throw new InvalidOperationException("无法打开外部输入框测试窗口。");
            var targetHandle = IntPtr.Zero;
            var ready = Path.Combine(targetDirectory, "target-handle.txt");
            var pastedKeys = Path.Combine(targetDirectory, "paste-keys.txt");
            var changedText = Path.Combine(targetDirectory, "target-text.txt");
            await WaitUntilAsync(() => File.Exists(ready) && long.TryParse(File.ReadAllText(ready), out var handle) &&
                NativeMethods.GetForegroundWindow() == (targetHandle = new IntPtr(handle)));
            var screenshotPrefix = scenario switch
            {
                PendingPasteScenario.NewCopy => "panel-paste-superseded",
                PendingPasteScenario.Escape => "panel-paste-dismiss-escape",
                PendingPasteScenario.Toggle => "panel-paste-dismiss-toggle",
                _ => "panel-paste-reopen"
            };
            SaveNativePasteScreenshot(targetHandle, screenshotPrefix + "-target-before");

            var panel = application.Windows.OfType<PanelWindow>().Single();
            var cards = (ListBox)panel.FindName("_cards");
            var slide = (TranslateTransform)((FrameworkElement)panel.FindName("PanelSurface")).RenderTransform;
            var panelHandle = new WindowInteropHelper(panel).Handle;
            SendChord(0x10, 0x12, 0x56);
            await WaitUntilAsync(() => cards.IsKeyboardFocusWithin &&
                cards.SelectedItem is CardSlot selected && selected.Entry.Id == imageId && slide.Y == 0 &&
                cards.ItemContainerGenerator.ContainerFromItem(selected) is ListBoxItem { ActualWidth: > 0 });
            var card = (ListBoxItem)cards.ItemContainerGenerator.ContainerFromItem(cards.SelectedItem);
            var point = card.PointToScreen(new Point(card.ActualWidth / 2, card.ActualHeight / 2));
            ClickScreen(point);
            await Task.Delay(70);
            if (scenario is PendingPasteScenario.Escape or PendingPasteScenario.Toggle)
            {
                var sequenceBefore = NativeMethods.GetClipboardSequenceNumber();
                mouse_event(0x0002, 0, 0, 0, IntPtr.Zero);
                Task pending;
                try
                {
                    await decodeStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
                    pending = controller.CurrentClipboardUse;
                    Require(!pending.IsCompleted && panel.IsPanelOpen, "图片尚在准备，等待用户决定");
                    if (scenario == PendingPasteScenario.Escape) SendChord(0x1b);
                    else SendChord(0x10, 0x12, 0x56);
                    await WaitUntilAsync(() => !panel.IsVisible);
                }
                finally { mouse_event(0x0004, 0, 0, 0, IntPtr.Zero); }
                release.Set();
                await decodeFinished.Task.WaitAsync(TimeSpan.FromSeconds(8));
                await pending.WaitAsync(TimeSpan.FromSeconds(8));
                Require(NativeMethods.GetClipboardSequenceNumber() == sequenceBefore && Clipboard.GetText() == sentinel &&
                    !File.Exists(pastedKeys) && !File.Exists(changedText) && !File.Exists(Path.Combine(targetDirectory, "other-text.txt")),
                    "主动关闭后，迟到的图片不能改写剪贴板或向原输入框派发粘贴");
                await WaitUntilAsync(() => NativeMethods.GetForegroundWindow() == targetHandle);
                SaveNativePasteScreenshot(targetHandle, screenshotPrefix + "-target-after");
                return;
            }
            if (scenario == PendingPasteScenario.NewCopy)
            {
                const string newerCopy = "新复制的文本";
                mouse_event(0x0002, 0, 0, 0, IntPtr.Zero);
                uint newerSequence;
                try
                {
                    await decodeStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
                    var pending = controller.CurrentClipboardUse;
                    Require(!pending.IsCompleted && NativeMethods.IsPrimaryMouseButtonDown(), "图片准备期间仍按住双击的第二下");
                    Clipboard.SetText(newerCopy);
                    newerSequence = NativeMethods.GetClipboardSequenceNumber();
                    release.Set();
                    var started = Stopwatch.GetTimestamp();
                    await pending.WaitAsync(TimeSpan.FromMilliseconds(700));
                    Require(NativeMethods.IsPrimaryMouseButtonDown() && panel.IsPanelOpen &&
                        NativeMethods.GetForegroundWindow() == panelHandle, "旧回贴在松手前结束，焦点留在面板");
                    Console.WriteLine(FormattableString.Invariant($"Superseded paste focus wait ended in {Stopwatch.GetElapsedTime(started).TotalMilliseconds:F2} ms."));
                    await WaitUntilAsync(() => cards.Items.Cast<CardSlot>().Any(slot => slot.Entry.Preview == newerCopy));
                    SaveScreenshot(panel, "panel-paste-superseded-held");
                }
                finally { mouse_event(0x0004, 0, 0, 0, IntPtr.Zero); }
                await Dispatcher.Yield(DispatcherPriority.Input);
                Require(panel.IsPanelOpen && NativeMethods.GetForegroundWindow() == panelHandle &&
                    NativeMethods.GetClipboardSequenceNumber() == newerSequence && Clipboard.GetText() == newerCopy &&
                    !File.Exists(pastedKeys) && !File.Exists(changedText), "松手保留新复制与面板，原输入框未接收旧回贴");
                SaveScreenshot(panel, "panel-paste-superseded-released");
                return;
            }
            ClickScreen(point);
            await decodeStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await WaitUntilAsync(() => !panel.IsVisible && NativeMethods.GetForegroundWindow() == targetHandle);
            var sequence = NativeMethods.GetClipboardSequenceNumber();
            Require(Clipboard.GetText() == sentinel && !File.Exists(pastedKeys), "解码尚未完成，原目标保持在原输入框");

            var reopenFrame = await MeasureFrameAsync(() => SendChord(0x10, 0x12, 0x56),
                () => panel.IsPanelOpen && cards.IsKeyboardFocusWithin && NativeMethods.GetForegroundWindow() == panelHandle);
            SaveScreenshot(panel, "panel-paste-reopen-pending");
            release.Set();
            await decodeFinished.Task.WaitAsync(TimeSpan.FromSeconds(8));
            await Task.Delay(180);
            Require(panel.IsPanelOpen && NativeMethods.GetForegroundWindow() == panelHandle &&
                NativeMethods.GetClipboardSequenceNumber() == sequence && Clipboard.GetText() == sentinel &&
                !File.Exists(pastedKeys) && !File.Exists(changedText), "旧解码完成后不写剪贴板、不发送粘贴、不收起重新打开的面板");
            SaveScreenshot(panel, "panel-paste-reopen-settled");

            SendChord(0x27);
            await WaitUntilAsync(() => cards.SelectedItem is CardSlot text && text.Entry.Id == textId);
            SendChord(0x0d);
            await WaitUntilAsync(() => File.Exists(changedText) &&
                File.ReadAllText(changedText) == ReopenBefore + ReopenNewText + ReopenAfter);
            Require(NativeMethods.GetForegroundWindow() == targetHandle && !panel.IsPanelOpen &&
                File.ReadAllLines(pastedKeys).Length == 1 && !File.Exists(Path.Combine(targetDirectory, "other-text.txt")),
                "新回贴只派发一次，在同一输入框原光标处插入并保留两侧文本");
            SaveNativePasteScreenshot(targetHandle, "panel-paste-reopen-target-after");
            Console.WriteLine(FormattableString.Invariant($"Reopen first frame while an older paste prepares: {reopenFrame:F2} ms."));
        }
        finally
        {
            release.Set();
            if (target is not null)
            {
                File.WriteAllText(Path.Combine(targetDirectory, "target-exit.txt"), "");
                if (!await Task.Run(() => target.WaitForExit(2500))) target.Kill(entireProcessTree: true);
                await target.WaitForExitAsync();
                target.Dispose();
            }
            await controller.ExitAsync();
            directory.Delete(recursive: true);
        }
    }
}
