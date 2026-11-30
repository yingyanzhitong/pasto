using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Pasto.Core;
using Pasto.Windows;
using CaptureBitmap = System.Drawing.Bitmap;
using CaptureColor = System.Drawing.Color;
using CapturePixelFormat = System.Drawing.Imaging.PixelFormat;
using MediaColor = System.Windows.Media.Color;
using Point = System.Windows.Point;

internal static partial class Program
{
    private enum HostBackdropKind { None, Raw, Calibrated }

    private static async Task RunPanelBackdropEvidenceAsync(bool expectContinuous = true, bool compareNative = false,
        bool verifyAppearancePair = false, HostBackdropKind hostBrush = HostBackdropKind.None, bool darkTheme = false,
        bool verifyCalibratedLifecycle = false)
    {
        var temporaryDirectory = Path.Combine(Path.GetTempPath(), "pasto-backdrop-" + Guid.NewGuid().ToString("N"));
        try
        {
            await using var repository = new ClipboardRepository(temporaryDirectory);
            if (verifyAppearancePair || compareNative || verifyCalibratedLifecycle)
            {
                foreach (var text in new[] { "外壳对照 02", "外壳对照 01" })
                    await repository.SaveAsync(new(ClipboardKind.Text, text, "测试应用",
                        new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = System.Text.Encoding.UTF8.GetBytes(text) }));
            }
            var leftBackground = new Border();
            var rightBackground = new Border();
            var background = new Grid();
            background.ColumnDefinitions.Add(new());
            background.ColumnDefinitions.Add(new());
            Grid.SetColumn(rightBackground, 1);
            background.Children.Add(leftBackground);
            background.Children.Add(rightBackground);
            var desktop = new Window
            {
                WindowStyle = WindowStyle.None,
                WindowState = WindowState.Maximized,
                ResizeMode = ResizeMode.NoResize,
                ShowInTaskbar = false,
                Content = background
            };
            var panel = new PanelWindow(repository);
            try
            {
                if (darkTheme) panel.ApplyPanelAppearance(dark: true);
                desktop.Show();
                var monitor = new WindowInteropHelper(desktop).Handle;
                if (verifyCalibratedLifecycle)
                {
                    leftBackground.Background = new SolidColorBrush(MediaColor.FromRgb(20, 70, 150));
                    rightBackground.Background = new SolidColorBrush(MediaColor.FromRgb(180, 120, 60));
                    await WaitUntilAsync(() => NativeMethods.GetForegroundWindow() == monitor);
                    await VerifyCalibratedLifecycleAsync(panel, monitor, leftBackground);
                    return;
                }
                panel.OpenOnMonitor(monitor);
                var panelHandle = new WindowInteropHelper(panel).Handle;
                var surface = (Border)panel.FindName("PanelSurface");
                var slide = (TranslateTransform)surface.RenderTransform;
                await WaitUntilAsync(() => panel.IsPanelOpen && slide.Y == 0 &&
                    surface.IsArrangeValid && NativeMethods.GetForegroundWindow() == panelHandle);
                var continuous = HasContinuousPanelClip(surface);
                if (surface.CornerRadius.TopLeft != 26 || continuous != expectContinuous)
                    throw new InvalidOperationException("The panel does not have the expected 26-DIP corner.");
                var continuousOutline = panel.FindName("PanelOutline") is Border { BorderThickness.Left: 1, IsHitTestVisible: false };
                if (continuousOutline != expectContinuous)
                    throw new InvalidOperationException("The 1-DIP continuous outline is missing.");
                if (!NativeMethods.GetWindowRect(panelHandle, out var bounds))
                    throw new InvalidOperationException("Could not read panel bounds for composited capture.");

                var width = bounds.Right - bounds.Left;
                var scale = NativeMethods.GetDpiForWindow(panelHandle) / 96.0;
                var top = Math.Max(2, (int)Math.Round(8 * scale));
                var dark = MediaColor.FromRgb(16, 16, 16);
                var light = MediaColor.FromRgb(240, 240, 240);
                var blue = MediaColor.FromRgb(20, 70, 150);
                var amber = MediaColor.FromRgb(180, 120, 60);
                var artifacts = Environment.GetEnvironmentVariable("PASTO_SCREENSHOT_DIR");
                if (!string.IsNullOrWhiteSpace(artifacts)) Directory.CreateDirectory(artifacts);
                var samples = new List<object>();

                void SetScene(MediaColor left, MediaColor right)
                {
                    leftBackground.Background = new SolidColorBrush(left);
                    rightBackground.Background = new SolidColorBrush(right);
                }

                async Task CaptureAsync(string name, MediaColor left, MediaColor right)
                {
                    var tint = ((SolidColorBrush)((Border)panel.FindName("PanelBackground")).Background).Color;
                    SetScene(left, right);
                    await WaitUntilAsync(() => Within(CopyDesktopPixel(bounds.Left + 1, bounds.Top + 1), left, 3) &&
                        Within(CopyDesktopPixel(bounds.Right - 2, bounds.Top + 1), right, 3) &&
                        Within(CopyDesktopPixel(bounds.Left + width / 5, bounds.Top + top), Blend(tint, left), 6));
                    if (NativeMethods.GetForegroundWindow() != panelHandle)
                        throw new InvalidOperationException("The test panel lost foreground before capture.");
                    using var bitmap = new CaptureBitmap(width, bounds.Bottom - bounds.Top, CapturePixelFormat.Format24bppRgb);
                    CopyDesktop(bounds.Left, bounds.Top, bitmap);
                    if (!string.IsNullOrWhiteSpace(artifacts)) bitmap.Save(Path.Combine(artifacts, name + ".png"), ImageFormat.Png);
                    var leftCorner = bitmap.GetPixel(1, 1);
                    var rightCorner = bitmap.GetPixel(width - 2, 1);
                    var leftTint = bitmap.GetPixel(width / 5, top);
                    var rightTint = bitmap.GetPixel(width * 4 / 5, top);
                    var boundary = (int)Math.Round(leftBackground.PointToScreen(new Point(leftBackground.ActualWidth, 0)).X) -
                        bounds.Left;
                    var profile = left == right ? null : new[] { -48, -24, -12, -6, -2, 0, 2, 6, 12, 24, 48 }
                        .Select(dip => new { dip, rgb = Hex(bitmap.GetPixel(boundary + (int)Math.Round(dip * scale), top)) })
                        .ToArray();
                    samples.Add(new { name, leftCorner = Hex(leftCorner), rightCorner = Hex(rightCorner),
                        leftTint = Hex(leftTint), rightTint = Hex(rightTint), profile });
                    if (!Within(leftCorner, left, 3) || !Within(rightCorner, right, 3) ||
                        !Within(leftTint, Blend(tint, left), 6) || !Within(rightTint, Blend(tint, right), 6))
                        throw new InvalidOperationException($"Incorrect composed backdrop at {name}: {JsonSerializer.Serialize(samples[^1])}");
                    if (name == "shell-light-neutral-desktop")
                    {
                        Require(Within(leftTint, MediaColor.FromRgb(250, 250, 250), 3),
                            "浅色面板在亮底上应接近白色");
                        Require(Within(rightTint, MediaColor.FromRgb(181, 181, 181), 3),
                            "浅色面板在暗底上应继续透色");
                    }
                }

                if (verifyAppearancePair)
                {
                    await VerifyShellAppearancePairAsync(panel, surface, blue, amber, CaptureAsync);
                    Console.WriteLine(JsonSerializer.Serialize(new { continuous, continuousOutline, samples }));
                    return;
                }
                await CaptureAsync("panel-composed-dark", dark, dark);
                await CaptureAsync("panel-composed-light", light, light);
                await CaptureAsync("panel-composed-split", blue, amber);
                object? native = null;
                if (compareNative)
                {
                    await VerifyTransparencyFallbackAsync(panel, surface, blue, amber, CaptureAsync);
                    var boundary = (int)Math.Round(leftBackground.PointToScreen(new Point(leftBackground.ActualWidth, 0)).X);
                    native = await CompareNativeAcrylicAsync(panel, panelHandle, bounds, scale, top, boundary, artifacts,
                        hostBrush, blue, amber, SetScene);
                }
                Console.WriteLine(JsonSerializer.Serialize(new { width, height = bounds.Bottom - bounds.Top, continuous, continuousOutline, samples, native },
                    new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
            }
            finally
            {
                panel.CloseForExit();
                await panel.NativeBackdropDisposal;
                desktop.Close();
            }
        }
        finally
        {
            if (Directory.Exists(temporaryDirectory)) Directory.Delete(temporaryDirectory, recursive: true);
        }
    }

    private static async Task VerifyCalibratedLifecycleAsync(PanelWindow panel, IntPtr monitor, Border leftBackground)
    {
        var backdrop = (Border)panel.FindName("PanelBackground");
        var cards = (ListBox)panel.FindName("_cards");
        var slide = (TranslateTransform)((Border)panel.FindName("PanelSurface")).RenderTransform;
        panel.EnableNativeBackdrop(calibrated: true);
        panel.PrepareFirstOpen();
        await panel.InitialLayoutPreparation;
        await WaitUntilAsync(() => panel.IsCalibratedBackdropPrepared);
        Require(!panel.IsVisible && panel.NativeBackdropHandle == IntPtr.Zero &&
            NativeMethods.GetForegroundWindow() == monitor, "隐藏预热应保留前台窗口且素材层不可见");

        var panelHandle = new WindowInteropHelper(panel).Handle;
        Require(NativeMethods.GetWindowRect(panelHandle, out var bounds), "应取得面板合成区域");
        var scale = NativeMethods.GetDpiForWindow(panelHandle) / 96.0;
        var top = Math.Max(2, (int)Math.Round(8 * scale));
        var boundary = (int)Math.Round(leftBackground.PointToScreen(new Point(leftBackground.ActualWidth, 0)).X);
        var blue = MediaColor.FromRgb(20, 70, 150);
        var amber = MediaColor.FromRgb(180, 120, 60);
        var artifacts = Environment.GetEnvironmentVariable("PASTO_SCREENSHOT_DIR");
        if (!string.IsNullOrWhiteSpace(artifacts)) Directory.CreateDirectory(artifacts);
        var lightBlue = MediaColor.FromRgb(162, 194, 246);
        var lightAmber = MediaColor.FromRgb(243, 204, 165);
        var (openingReady, openingCapture) = CaptureCalibratedSlide(bounds, artifacts, "panel-calibrated-sliding-in",
            blue, amber, lightBlue, lightAmber);
        await openingReady.WaitAsync(TimeSpan.FromSeconds(2));
        var movingFrame = await MeasureFrameAsync(() => panel.OpenOnMonitor(monitor), () =>
            panel.IsPanelOpen && cards.IsKeyboardFocusWithin && cards.Items.Count == 2);
        await openingCapture;
        await WaitUntilAsync(() => panel.NativeBackdropHandle != IntPtr.Zero && !panel.IsPanelSlideActive &&
            cards.SelectedItem is CardSlot);
        var host = panel.NativeBackdropHandle;
        var selected = cards.SelectedItem;

        async Task CaptureAsync(string phase, MediaColor left, MediaColor right)
        {
            var inset = (bounds.Right - bounds.Left) / 5;
            try
            {
                await WaitUntilAsync(() => panel.NativeBackdropHandle == host &&
                    ReferenceEquals(backdrop.Background, System.Windows.Media.Brushes.Transparent) &&
                    Within(CopyDesktopPixel(bounds.Left + inset, bounds.Top + top), left, 8) &&
                    Within(CopyDesktopPixel(bounds.Right - inset - 1, bounds.Top + top), right, 8));
            }
            finally
            {
                var frame = CaptureNativeAcrylic(host, bounds, scale, top, boundary, artifacts, phase, blue, amber);
                Console.WriteLine(JsonSerializer.Serialize(new { phase, frame }));
                VerifyCalibratedBackdrop(frame, left, right);
            }
            Require(NativeMethods.GetForegroundWindow() == panelHandle &&
                cards.IsKeyboardFocusWithin && ReferenceEquals(selected, cards.SelectedItem), "合成应保留面板焦点和卡片选区");
        }

        await CaptureAsync("panel-calibrated-first-open", lightBlue, lightAmber);
        panel.ApplyPanelAppearance(dark: true);
        await CaptureAsync("panel-calibrated-theme-switch", MediaColor.FromRgb(21, 53, 105), MediaColor.FromRgb(100, 61, 22));
        panel.ApplyPanelAppearance(dark: false);
        await WaitUntilAsync(() => panel.NativeBackdropHandle == host);
        panel.ShowPreviewsDuringCapture = false;
        Require(!IsWindowVisible(host) && backdrop.Background is SolidColorBrush { Color.A: 176 },
            "禁用屏幕共享显示应同步移除辅助材质层");
        panel.ShowPreviewsDuringCapture = true;
        await WaitUntilAsync(() => panel.NativeBackdropHandle == host);
        var (closingReady, closingCapture) = CaptureCalibratedSlide(bounds, artifacts, "panel-calibrated-sliding-out",
            blue, amber, lightBlue, lightAmber);
        await closingReady.WaitAsync(TimeSpan.FromSeconds(2));
        panel.Dismiss();
        Require(IsWindowVisible(host), "开始收起时应保留已显示的材质层");
        await closingCapture;
        await WaitUntilAsync(() => !panel.IsVisible && !IsWindowVisible(host));

        panel.OpenOnMonitor(monitor);
        await WaitUntilAsync(() => panel.NativeBackdropHandle == host && !panel.IsPanelSlideActive);
        panel.Dismiss();
        await WaitUntilAsync(() => IsIntermediateMotion(panel, slide));
        var interrupted = slide.Y;
        Require(panel.NativeBackdropHandle == host && NativeRegionFollowsSlide(host, bounds, interrupted, scale),
            "收起时材质区域应跟随面板的实际位移");
        panel.OpenOnMonitor(monitor);
        Require(Math.Abs(slide.Y - interrupted) < 1 && panel.NativeBackdropHandle == host,
            "反向应保留收起中的位移及材质窗口");
        await WaitUntilAsync(() => !panel.IsPanelSlideActive);
        await CaptureAsync("panel-calibrated-reopened", lightBlue, lightAmber);
        panel.Dismiss();
        await WaitUntilAsync(() => !panel.IsVisible && !IsWindowVisible(host));
        Console.WriteLine(FormattableString.Invariant($"Prewarmed panel open to card readiness: {movingFrame:F2} ms."));
    }

    private static (Task Ready, Task Captured) CaptureCalibratedSlide(NativeMethods.Rect bounds, string? artifacts, string phase,
        MediaColor leftMatte, MediaColor rightMatte, MediaColor leftTint, MediaColor rightTint)
    {
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var captured = Task.Run(async () =>
        {
            using var bitmap = new CaptureBitmap(bounds.Right - bounds.Left, bounds.Bottom - bounds.Top,
                CapturePixelFormat.Format24bppRgb);
            var left = bitmap.Width * 2 / 5;
            var right = bitmap.Width * 4 / 5;
            var started = Stopwatch.GetTimestamp();
            do
            {
                CopyDesktop(bounds.Left, bounds.Top, bitmap);
                ready.TrySetResult();
                var y = 0;
                while (y < bitmap.Height && Within(bitmap.GetPixel(left, y), leftMatte, 4) &&
                    Within(bitmap.GetPixel(right, y), rightMatte, 4)) y++;
                var fraction = y / (double)bitmap.Height;
                if (fraction is > 0.12 and < 0.88 && y + 6 < bitmap.Height &&
                    Within(bitmap.GetPixel(left, y + 6), leftTint, 9) &&
                    Within(bitmap.GetPixel(right, y + 6), rightTint, 9))
                {
                    if (!string.IsNullOrWhiteSpace(artifacts)) bitmap.Save(Path.Combine(artifacts, phase + ".png"), ImageFormat.Png);
                    Console.WriteLine(FormattableString.Invariant(
                        $"{phase}: visible {1 - fraction:P1}, desktop sample at {Stopwatch.GetElapsedTime(started).TotalMilliseconds:F2} ms."));
                    return;
                }
                await Task.Delay(4).ConfigureAwait(false);
            } while (Stopwatch.GetElapsedTime(started) < TimeSpan.FromSeconds(2));
            throw new InvalidOperationException($"未采到 {phase} 中间帧的校准玻璃像素");
        });
        return (ready.Task, captured);
    }

    private static async Task VerifyShellAppearancePairAsync(PanelWindow panel, Border surface,
        MediaColor blue, MediaColor amber, Func<string, MediaColor, MediaColor, Task> capture)
    {
        const double radius = 16;
        var firstSize = new System.Windows.Size(232, 232);
        var secondSize = new System.Windows.Size(232.8, 232);
        var firstShape = ContinuousRoundedRectangle.For(firstSize, radius);
        var secondShape = ContinuousRoundedRectangle.For(secondSize, radius);
        Require(firstShape.IsFrozen && secondShape.IsFrozen && !ReferenceEquals(firstShape, secondShape) &&
            ReferenceEquals(firstShape, ContinuousRoundedRectangle.For(firstSize, radius)) &&
            ReferenceEquals(secondShape, ContinuousRoundedRectangle.For(secondSize, radius)),
            "交替出现的圆角尺寸应分别复用其冻结路径");

        var cards = (ListBox)panel.FindName("_cards");
        await WaitUntilAsync(() => cards.Items.Count == 2 && cards.SelectedItem is CardSlot && cards.IsKeyboardFocusWithin);
        var selection = cards.SelectedItem;
        var clip = surface.Clip;
        var backdrop = (Border)panel.FindName("PanelBackground");
        var observed = new List<(bool Dark, bool Transparency, byte Alpha, MediaColor Foreground)>();
        panel.SurfaceAppearanceChanged += (dark, transparency) => observed.Add((dark, transparency,
            ((SolidColorBrush)backdrop.Background).Color.A, ((SolidColorBrush)panel.FindResource("PanelTextForeground")).Color));
        await capture("shell-light-neutral-desktop", MediaColor.FromRgb(240, 240, 240), MediaColor.FromRgb(16, 16, 16));
        await capture("shell-light-translucent", blue, amber);

        var elapsed = await MeasureFrameAsync(() => panel.ApplySurfaceAppearance(dark: true, transparency: false),
            () => panel.SurfaceAppearance == (true, false) && surface.IsArrangeValid);
        Require(observed.SequenceEqual([(true, false, (byte)255, MediaColor.FromRgb(238, 238, 238))]),
            "深色与实色背景应通过同一次通知同时完成");
        await capture("shell-dark-opaque", blue, amber);
        panel.ApplySurfaceAppearance(dark: true, transparency: false);
        Require(observed.Count == 1, "重复的系统外观状态不应通知下游窗口");
        Console.WriteLine(FormattableString.Invariant($"Shell appearance pair to ready frame: {elapsed:F2} ms."));

        panel.ApplySurfaceAppearance(dark: false, transparency: true);
        Require(observed.Count == 2 && observed[^1] == (false, true, (byte)176, MediaColor.FromRgb(36, 36, 36)),
            "浅色与半透明背景应通过同一次通知同时恢复");
        await capture("shell-light-restored", blue, amber);
        Require(ReferenceEquals(clip, surface.Clip) && ReferenceEquals(selection, cards.SelectedItem) &&
            cards.IsKeyboardFocusWithin, "外观切换应复用轮廓并保留正文、选区及键盘焦点");
    }

    private static bool HasContinuousPanelClip(Border surface) =>
        surface.CornerRadius.TopLeft == 26 && surface.Clip is StreamGeometry { IsFrozen: true } clip &&
        !clip.FillContains(new Point(0.75, 20.5), 0.001, ToleranceType.Absolute) &&
        clip.FillContains(new Point(0.75, 23), 0.001, ToleranceType.Absolute);

    private static async Task VerifyTransparencyFallbackAsync(PanelWindow panel, Border surface,
        MediaColor blue, MediaColor amber, Func<string, MediaColor, MediaColor, Task> capture)
    {
        var clip = surface.Clip;
        var backdrop = (Border)panel.FindName("PanelBackground");
        var translucent = backdrop.Background;
        var expectedOpaque = panel.SurfaceAppearance.Dark ? MediaColor.FromRgb(44, 44, 44) : MediaColor.FromRgb(250, 250, 250);
        panel.SetTransparencyEffects(false);
        if (backdrop.Background is not SolidColorBrush opaque || opaque.Color != expectedOpaque)
            throw new InvalidOperationException("The opaque panel backdrop was not applied.");
        await capture("panel-composed-opaque", blue, amber);
        panel.SetTransparencyEffects(true);
        if (!ReferenceEquals(backdrop.Background, translucent) || !ReferenceEquals(clip, surface.Clip))
            throw new InvalidOperationException("The translucent panel backdrop did not restore without changing its clip.");
        await capture("panel-composed-restored", blue, amber);
    }

    private static async Task<object> CompareNativeAcrylicAsync(PanelWindow panel, IntPtr panelHandle,
        NativeMethods.Rect bounds, double scale, int top, int boundary, string? artifacts, HostBackdropKind hostBrush,
        MediaColor blue, MediaColor amber, Action<MediaColor, MediaColor> setScene)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621))
            return new { state = "system-backdrop-unavailable", build = Environment.OSVersion.Version.Build };
        var cards = (ListBox)panel.FindName("_cards");
        await WaitUntilAsync(() => cards.Items.Count == 2 && cards.SelectedItem is CardSlot && cards.IsKeyboardFocusWithin);
        var selection = cards.SelectedItem;
        var backdrop = (Border)panel.FindName("PanelBackground");
        var translucentFallback = backdrop.Background;
        var foreground = NativeMethods.GetForegroundWindow();
        panel.EnableNativeBackdrop();
        await panel.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        var handle = panel.NativeBackdropHandle;
        Require(handle != IntPtr.Zero, "The system backdrop could not be shown on a supported Windows build.");
        Require(foreground == panelHandle && NativeMethods.GetForegroundWindow() == panelHandle &&
            ReferenceEquals(cards.SelectedItem, selection) && cards.IsKeyboardFocusWithin,
            "系统材质出现时应保留前台窗口、卡片选区及键盘焦点");
        Require(NativeMethods.GetWindowRect(handle, out var host) && host.Equals(bounds) && IsWindowVisible(handle),
            "系统材质应和面板使用相同的原生窗口边界");

        if (hostBrush != HostBackdropKind.None)
        {
            await using var brush = await PanelHostComposition.AttachAsync(handle);
            var calibrated = hostBrush == HostBackdropKind.Calibrated;
            var dark = panel.SurfaceAppearance.Dark;
            var prefix = calibrated ? (dark ? "panel-calibrated-dark-brush" : "panel-calibrated-brush") : "panel-host-brush";
            var controlX = bounds.Left + (bounds.Right - bounds.Left) / 5;
            var control = MediaColor.FromRgb(72, 42, 198);
            brush.UseSolidColor(global::Windows.UI.Color.FromArgb(255, control.R, control.G, control.B));
            var controlColor = Blend(((SolidColorBrush)backdrop.Background).Color, control);
            var probeY = bounds.Top + top;
            try
            {
                await WaitUntilAsync(() => Within(CopyDesktopPixel(controlX, probeY), controlColor, 8));
            }
            finally
            {
                CaptureNativeAcrylic(handle, bounds, scale, top, boundary, artifacts, prefix + "-control", blue, amber);
            }
            var started = Stopwatch.GetTimestamp();
            if (calibrated) brush.UseCalibratedBackdrop(dark);
            else brush.UseRawBackdrop();
            if (calibrated) backdrop.Background = System.Windows.Media.Brushes.Transparent;
            Console.WriteLine(FormattableString.Invariant(
                $"Composition brush creation and attachment: {Stopwatch.GetElapsedTime(started).TotalMilliseconds:F2} ms."));
            if (!calibrated)
            {
                await WaitUntilAsync(() => !Within(CopyDesktopPixel(controlX, probeY), controlColor, 8));
                return CaptureNativeAcrylic(handle, bounds, scale, top, boundary, artifacts, prefix + "-composed", blue, amber);
            }

            var expectedBlue = dark ? MediaColor.FromRgb(21, 53, 105) : MediaColor.FromRgb(162, 194, 246);
            var expectedAmber = dark ? MediaColor.FromRgb(100, 61, 22) : MediaColor.FromRgb(243, 204, 165);
            var initial = await CaptureReadyAsync("-composed", started, blue, amber, expectedBlue, expectedAmber);
            var changed = Stopwatch.GetTimestamp();
            setScene(amber, blue);
            var swapped = await CaptureReadyAsync("-swapped", changed, amber, blue, expectedAmber, expectedBlue);
            Require(NativeMethods.GetForegroundWindow() == panelHandle && cards.IsKeyboardFocusWithin &&
                ReferenceEquals(cards.SelectedItem, selection) && panel.NativeBackdropHandle == handle,
                "The backdrop update must preserve the window, selection and keyboard focus.");
            return new { initial = initial.Frame, swapped = swapped.Frame,
                firstVisibleBackdropMs = initial.ElapsedMs, visibleBackdropChangeMs = swapped.ElapsedMs };

            async Task<(BackdropComposition Frame, double ElapsedMs)> CaptureReadyAsync(string suffix, long requested,
                MediaColor leftMatte, MediaColor rightMatte, MediaColor leftTint, MediaColor rightTint)
            {
                double? elapsedMs = null;
                var rightX = bounds.Right - (controlX - bounds.Left) - 1;
                try
                {
                    await WaitUntilAsync(() => Within(CopyDesktopPixel(controlX, probeY), leftTint, 8) &&
                        Within(CopyDesktopPixel(rightX, probeY), rightTint, 8));
                    elapsedMs = Stopwatch.GetElapsedTime(requested).TotalMilliseconds;
                }
                catch (OperationCanceledException)
                {
                    // Keep the real desktop frame even when the compositor masked or rejected the effect.
                }
                var frame = CaptureNativeAcrylic(handle, bounds, scale, top, boundary, artifacts, prefix + suffix,
                    leftMatte, rightMatte);
                Console.WriteLine(JsonSerializer.Serialize(new { phase = prefix + suffix, elapsedMs, frame },
                    new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
                VerifyCalibratedBackdrop(frame, leftTint, rightTint);
                Require(elapsedMs.HasValue, "Expected backdrop colors did not become visible before the timeout.");
                return (frame, elapsedMs.GetValueOrDefault());
            }
        }

        var composition = CaptureNativeAcrylic(handle, bounds, scale, top, boundary, artifacts,
            "panel-system-acrylic-composed", blue, amber);
        Console.WriteLine(JsonSerializer.Serialize(composition,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));

        panel.SetTransparencyEffects(false);
        Require(!IsWindowVisible(handle) && backdrop.Background is SolidColorBrush { Color.A: 255 },
            "关闭透明效果应同步隐藏系统材质并应用实色主题");
        panel.SetTransparencyEffects(true);
        await WaitUntilAsync(() => panel.NativeBackdropHandle == handle);
        panel.ShowPreviewsDuringCapture = false;
        Require(!IsWindowVisible(handle) && ReferenceEquals(backdrop.Background, translucentFallback),
            "隐藏屏幕共享内容时应同步停用系统材质");
        panel.ShowPreviewsDuringCapture = true;
        await WaitUntilAsync(() => panel.NativeBackdropHandle == handle);
        panel.Dismiss();
        Require(!IsWindowVisible(handle), "面板开始收起时应立即隐藏系统材质");
        await WaitUntilAsync(() => !panel.IsVisible);
        Require(composition.RegionClipped, "The native background window region must exclude its four corners.");
        Require(composition.CornersShowDesktop, "The acrylic composition must leave the original desktop visible at all four corners.");
        Require(composition.State == "softened-edge", "The acrylic composition must soften the split desktop background.");
        return composition;
    }

    private sealed record BackdropSample(int Dip, string Rgb);
    private sealed record BackdropComposition(string State, int EdgeChange, int Intermediate, double? TransitionDips, bool RegionClipped,
        bool CornersShowDesktop, bool RemoteSession, string[] Corners, BackdropSample[] Profile);

    private static void VerifyCalibratedBackdrop(BackdropComposition captured, MediaColor left, MediaColor right)
    {
        Require(captured.CornersShowDesktop && captured.State == "softened-edge",
            "The calibrated brush must retain the desktop at the corners and soften the color boundary.");
        Require(captured.TransitionDips is >= 18 and <= 27,
            "The calibrated brush must reproduce the measured transition width.");
        Require(Within(ColorTranslator.FromHtml(captured.Profile[0].Rgb), left, 8) &&
            Within(ColorTranslator.FromHtml(captured.Profile[^1].Rgb), right, 8),
            "The calibrated brush did not reproduce the measured endpoint colors.");
    }

    private static BackdropComposition CaptureNativeAcrylic(IntPtr handle, NativeMethods.Rect bounds, double scale, int top,
        int boundary, string? artifacts, string screenshot, MediaColor left, MediaColor right)
    {
        DwmFlush();
        using var bitmap = new CaptureBitmap(bounds.Right - bounds.Left, bounds.Bottom - bounds.Top, CapturePixelFormat.Format24bppRgb);
        var regionClipped = NativeRegionClipsCorners(handle, bitmap.Width, bitmap.Height);
        CopyDesktop(bounds.Left, bounds.Top, bitmap);
        if (!string.IsNullOrWhiteSpace(artifacts)) bitmap.Save(Path.Combine(artifacts, screenshot + ".png"), ImageFormat.Png);
        var corners = new[] {
            bitmap.GetPixel(1, 1), bitmap.GetPixel(bitmap.Width - 2, 1),
            bitmap.GetPixel(1, bitmap.Height - 2), bitmap.GetPixel(bitmap.Width - 2, bitmap.Height - 2)
        };
        var cornersShowDesktop = Within(corners[0], left, 3) && Within(corners[1], right, 3) &&
            Within(corners[2], left, 3) && Within(corners[3], right, 3);
        var x = boundary - bounds.Left;
        var distances = new[] { -48, -24, -12, -6, -2, 0, 2, 6, 12, 24, 48 };
        var colors = distances.Select(dip => bitmap.GetPixel(
            Math.Clamp(x + (int)Math.Round(dip * scale), 0, bitmap.Width - 1), Math.Min(top, bitmap.Height - 1))).ToArray();
        int Distance(CaptureColor first, CaptureColor last) =>
            Math.Abs(first.R - last.R) + Math.Abs(first.G - last.G) + Math.Abs(first.B - last.B);
        var edgeChange = Distance(colors[0], colors[^1]);
        var intermediate = colors.Skip(1).SkipLast(1).Count(color =>
            Distance(color, colors[0]) > 3 && Distance(color, colors[^1]) > 3);
        var state = edgeChange <= 8 ? "flat-fallback" : intermediate >= 2 ? "softened-edge" : "sharp-edge";
        var width = state == "flat-fallback" ? null : MeasureBackdropTransition(bitmap, x, top, scale, colors[0], colors[^1]);
        return new(state, edgeChange, intermediate, width, regionClipped, cornersShowDesktop, SystemParameters.IsRemoteSession,
            corners.Select(Hex).ToArray(), distances.Select((dip, index) => new BackdropSample(dip, Hex(colors[index]))).ToArray());
    }

    private static double? MeasureBackdropTransition(CaptureBitmap bitmap, int center, int y, double scale,
        CaptureColor start, CaptureColor end)
    {
        var red = end.R - start.R;
        var green = end.G - start.G;
        var blue = end.B - start.B;
        var denominator = (double)(red * red + green * green + blue * blue);
        var range = (int)Math.Round(48 * scale);
        double? lower = null;
        double previous = 0;
        for (var x = Math.Max(0, center - range); x < Math.Min(bitmap.Width, center + range + 1); x++)
        {
            var pixel = bitmap.GetPixel(x, y);
            var current = ((pixel.R - start.R) * red + (pixel.G - start.G) * green +
                (pixel.B - start.B) * blue) / denominator;
            if (lower is null && previous < 0.1 && current >= 0.1)
                lower = x - 1 + (0.1 - previous) / (current - previous);
            if (lower is not null && previous < 0.9 && current >= 0.9)
                return (x - 1 + (0.9 - previous) / (current - previous) - lower.Value) / scale;
            previous = current;
        }
        return null;
    }

    private static bool NativeRegionClipsCorners(IntPtr handle, int width, int height)
    {
        var region = CreateRectRgn(0, 0, 0, 0);
        if (region == IntPtr.Zero) return false;
        try
        {
            return GetWindowRgn(handle, region) == 3 &&
                !PtInRegion(region, 1, 1) && !PtInRegion(region, width - 2, 1) &&
                !PtInRegion(region, 1, height - 2) && !PtInRegion(region, width - 2, height - 2) &&
                PtInRegion(region, width / 2, height / 2);
        }
        finally { DeleteObject(region); }
    }

    private static bool NativeRegionFollowsSlide(IntPtr handle, NativeMethods.Rect window, double offset, double scale)
    {
        var region = CreateRectRgn(0, 0, 0, 0);
        if (region == IntPtr.Zero) return false;
        try
        {
            var y = (int)Math.Round(offset * scale);
            var width = window.Right - window.Left;
            return GetWindowRgn(handle, region) == 3 &&
                !PtInRegion(region, width / 2, y - 1) &&
                !PtInRegion(region, 1, y + 1) && PtInRegion(region, width / 2, y + 1);
        }
        finally { DeleteObject(region); }
    }

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateRectRgn(int left, int top, int right, int bottom);
    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PtInRegion(IntPtr region, int x, int y);
    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr handle);
    [DllImport("user32.dll")]
    private static extern int GetWindowRgn(IntPtr window, IntPtr region);
    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("dwmapi.dll")]
    private static extern int DwmFlush();

    private static CaptureColor CopyDesktopPixel(int x, int y)
    {
        using var bitmap = new CaptureBitmap(1, 1, CapturePixelFormat.Format24bppRgb);
        CopyDesktop(x, y, bitmap);
        return bitmap.GetPixel(0, 0);
    }

    private static void CopyDesktop(int x, int y, CaptureBitmap bitmap)
    {
        using var graphics = Graphics.FromImage(bitmap);
        var target = graphics.GetHdc();
        var source = GetDC(IntPtr.Zero);
        try
        {
            const uint sourceCopyWithLayers = 0x40CC0020;
            if (source == IntPtr.Zero || !BitBlt(target, 0, 0, bitmap.Width, bitmap.Height, source, x, y, sourceCopyWithLayers))
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        finally
        {
            if (source != IntPtr.Zero) ReleaseDC(IntPtr.Zero, source);
            graphics.ReleaseHdc(target);
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr GetDC(IntPtr window);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr window, IntPtr context);

    [DllImport("gdi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool BitBlt(IntPtr target, int x, int y, int width, int height,
        IntPtr source, int sourceX, int sourceY, uint rasterOperation);

    private static MediaColor Blend(MediaColor tint, MediaColor backdrop)
    {
        byte Channel(int front, int back) => (byte)((front * tint.A + back * (255 - tint.A) + 127) / 255);
        return MediaColor.FromRgb(Channel(tint.R, backdrop.R), Channel(tint.G, backdrop.G), Channel(tint.B, backdrop.B));
    }

    private static bool Within(CaptureColor actual, MediaColor expected, int tolerance) =>
        Math.Abs(actual.R - expected.R) <= tolerance && Math.Abs(actual.G - expected.G) <= tolerance &&
        Math.Abs(actual.B - expected.B) <= tolerance;

    private static string Hex(CaptureColor color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";
}
