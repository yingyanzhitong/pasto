using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static void WritePanelOpenStages(string sample, IReadOnlyList<(string Stage, long Time)> stages)
    {
        string[] expected = ["request", "handle", "fit", "show", "activate", "keyboard-hook", "focus", "armed"];
        Require(stages.Select(stage => stage.Stage).SequenceEqual(expected),
            "An open must record all native stages in order.");
        var durations = Enumerable.Range(1, stages.Count - 1).Select(index => FormattableString.Invariant(
            $"{stages[index].Stage}={Stopwatch.GetElapsedTime(stages[index - 1].Time, stages[index].Time).TotalMilliseconds:F2} ms"));
        Console.WriteLine($"{sample} open stages: {string.Join(", ", durations)}");
    }

    private static async Task VerifyGlobalHotkeyPriorityAsync(Application application)
    {
        var directory = Directory.CreateTempSubdirectory("pasto-hotkey-priority-");
        AppController? controller = null;
        try
        {
            await using (var repository = new ClipboardRepository(directory.FullName))
            {
                foreach (var text in new[] { "动画对照 02", "动画对照 01" })
                    await repository.SaveAsync(new(ClipboardKind.Text, text, "测试应用",
                        new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(text) }));
            }
            controller = new AppController(application, directory.FullName, allowLaunchAtLogin: false);
            var panel = application.Windows.OfType<PanelWindow>().Single();
            var frontBeforeWarmup = NativeMethods.GetForegroundWindow();
            var visibleDuringWarmup = false;
            var activatedDuringWarmup = false;
            void ObserveWarmup(object sender, DependencyPropertyChangedEventArgs args)
            {
                if (!panel.IsVisible) return;
                visibleDuringWarmup = true;
                var surface = (Border)panel.FindName("PanelSurface");
                Require(panel.Opacity == 0 && !surface.IsHitTestVisible && !panel.IsPanelOpen &&
                    !panel.ShowActivated && NativeMethods.GetForegroundWindow() == frontBeforeWarmup,
                    "Preparing the native root must remain transparent, keep foreground, and leave input with the original window.");
            }
            void ObserveActivation(object? sender, EventArgs args) => activatedDuringWarmup = true;
            panel.IsVisibleChanged += ObserveWarmup;
            panel.Activated += ObserveActivation;
            try
            {
                await controller.StartAsync();
                await panel.InitialLayoutPreparation;
            }
            finally
            {
                panel.IsVisibleChanged -= ObserveWarmup;
                panel.Activated -= ObserveActivation;
            }
            var handle = new WindowInteropHelper(panel).Handle;
            Require(visibleDuringWarmup && !activatedDuringWarmup && !panel.IsVisible && !IsWindowVisible(handle) &&
                panel.Opacity == 1 && panel.ShowActivated && NativeMethods.GetForegroundWindow() == frontBeforeWarmup &&
                ReferenceEquals(HwndSource.FromHwnd(handle)?.RootVisual, panel),
                "The native root must already be attached, hidden, and ready for the first hotkey without activating.");
            Console.WriteLine("Native root attached before first hotkey; warmup never activated and the original foreground is unchanged.");
            var cards = (ListBox)panel.FindName("_cards");
            var slide = (TranslateTransform)((Border)panel.FindName("PanelSurface")).RenderTransform;

            async Task<double> VerifyOpenAsync(ushort key, Func<bool> opened, Func<bool> frameReady)
            {
                var afterBackground = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                void BeforeNativeDispatch(ref MSG message, ref bool handled)
                {
                    if (handled || message.hwnd != handle || message.message != NativeMethods.HotKey ||
                        (ushort)(message.lParam.ToInt64() >> 16) != key) return;
                    // Queue this before the real HWND processes WM_HOTKEY. Input should pass it.
                    _ = application.Dispatcher.InvokeAsync(() => afterBackground.TrySetResult(opened()),
                        DispatcherPriority.Background);
                }

                ComponentDispatcher.ThreadFilterMessage += BeforeNativeDispatch;
                try
                {
                    var elapsed = await MeasureFrameAsync(() => SendChord(0x10, 0x12, key), frameReady);
                    Require(await afterBackground.Task.WaitAsync(TimeSpan.FromSeconds(5)),
                        "全局热键应在已排队的后台工作之前打开对应窗口");
                    return elapsed;
                }
                finally { ComponentDispatcher.ThreadFilterMessage -= BeforeNativeDispatch; }
            }

            var stages = new List<(string Stage, long Time)>();
            void ObserveOpen(string stage, long time) => stages.Add((stage, time));
            panel.OpenStageMeasured += ObserveOpen;
            double historyFrame;
            try
            {
                historyFrame = await VerifyOpenAsync(0x56, () => panel.IsPanelOpen, () =>
                    panel.IsPanelOpen && cards.IsKeyboardFocusWithin && cards.Items.Count == 2 &&
                    cards.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem card &&
                    card.TranslatePoint(new Point(0, card.ActualHeight / 2), panel).Y < panel.ActualHeight);
            }
            finally { panel.OpenStageMeasured -= ObserveOpen; }
            WritePanelOpenStages("startup hotkey with prepared layout", stages);
            await WaitUntilAsync(() => slide.Y == 0 && !panel.IsPanelSlideActive);
            SaveScreenshot(panel, "hotkey-priority-history");

            panel.Dismiss();
            await WaitUntilAsync(() => !panel.IsVisible);
            StackWindow? stack = null;
            var stackFrame = await VerifyOpenAsync(0x43,
                () => application.Windows.OfType<StackWindow>().Any(window => window.IsVisible),
                () => (stack = application.Windows.OfType<StackWindow>().SingleOrDefault()) is { IsVisible: true, IsArrangeValid: true });
            SaveScreenshot(stack!, "hotkey-priority-stack");
            Console.WriteLine(FormattableString.Invariant($"History and Stack prepared frames: {historyFrame:F2} ms, {stackFrame:F2} ms."));
        }
        finally
        {
            if (controller is not null) await controller.ExitAsync();
            directory.Delete(recursive: true);
        }
    }

    private static async Task VerifyPanelInstantToggleAsync()
    {
        var directory = Directory.CreateTempSubdirectory("pasto-instant-toggle-");
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            foreach (var text in new[] { "动画对照 02", "动画对照 01" })
                await repository.SaveAsync(new(ClipboardKind.Text, text, "测试应用",
                    new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(text) }));
            var panel = new PanelWindow(repository);
            try
            {
                var slide = (TranslateTransform)((Border)panel.FindName("PanelSurface")).RenderTransform;
                var cards = (ListBox)panel.FindName("_cards");
                var search = (TextBox)panel.FindName("_search");
                panel.PrepareFirstOpen();
                await panel.InitialLayoutPreparation;
                var previousWindow = NativeMethods.GetForegroundWindow();

                panel.OpenOnMonitor(previousWindow);
                panel.Dismiss();
                Require(!panel.IsVisible && !panel.IsPanelSlideActive,
                    $"Immediate dismiss must hide before the first reveal frame. Visible={panel.IsVisible}, slide active={panel.IsPanelSlideActive}.");

                var reveal = await MeasureFrameAsync(() =>
                {
                    panel.OpenOnMonitor(previousWindow);
                    var start = slide.Y;
                    panel.OpenOnMonitor(previousWindow);
                    Require(panel.IsPanelOpen && cards.IsKeyboardFocusWithin && panel.IsPanelSlideActive && start > 0 && slide.Y == start,
                        $"A duplicate open must preserve the pending reveal and card focus. Open={panel.IsPanelOpen}, focused={cards.IsKeyboardFocusWithin}, slide active={panel.IsPanelSlideActive}, initial offset={start:F2}, current offset={slide.Y:F2}.");
                }, () => panel.IsPanelOpen && IsIntermediateMotion(panel, slide) && cards.Items.Count == 2);
                await WaitUntilAsync(() => slide.Y == 0 && !panel.IsPanelSlideActive);
                await Task.Delay(80);
                Require(panel.IsPanelOpen && cards.IsKeyboardFocusWithin, "复开后旧关闭回调不得隐藏面板");
                SaveScreenshot(panel, "panel-instant-toggle-reopened");
                Console.WriteLine(FormattableString.Invariant($"Immediate reopen to moving card frame: {reveal:F2} ms."));

                panel.Dismiss();
                await WaitUntilAsync(() => !panel.IsVisible);
                panel.OpenOnMonitor(previousWindow);
                var searchElapsed = await MeasureFrameAsync(() =>
                {
                    SendChord(0x11, 0x46);
                    SendUnicodeText("动画对照 02");
                }, () => search.IsKeyboardFocusWithin && search.Text == "动画对照 02" &&
                    cards.Items.Count == 1 && cards.Items[0] is CardSlot match && match.Entry.Preview == "动画对照 02");
                await WaitUntilAsync(() => slide.Y == 0 && !panel.IsPanelSlideActive);
                SaveScreenshot(panel, "panel-instant-toggle-typeahead");
                Console.WriteLine(FormattableString.Invariant($"Reopen and search to matching frame: {searchElapsed:F2} ms."));
            }
            finally { panel.CloseForExit(); }
        }
        finally { directory.Delete(recursive: true); }
    }
}
