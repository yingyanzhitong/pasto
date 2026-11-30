using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyPanelResizeAsync(Application application, bool calibrated = false)
    {
        var directory = Directory.CreateTempSubdirectory("pasto-panel-resize-");
        AppController? controller = null;
        Window? desktop = null;
        try
        {
            var path = Path.Combine(directory.FullName, "settings.json");
            await using var repository = new ClipboardRepository(directory.FullName);
            foreach (var text in new[] { "面板高度对照 A", "面板高度对照 B", "面板高度对照 C" })
                await repository.SaveAsync(new(ClipboardKind.Text, text, "测试应用",
                    new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(text) }));
            controller = new AppController(application, directory.FullName, allowLaunchAtLogin: false);
            var panel = application.Windows.OfType<PanelWindow>().Single();
            var blue = Color.FromRgb(20, 70, 150);
            var amber = Color.FromRgb(180, 120, 60);
            var lightBlue = Color.FromRgb(162, 194, 246);
            var lightAmber = Color.FromRgb(243, 204, 165);
            var leftMatte = new Border { Background = new SolidColorBrush(blue) };
            if (calibrated)
            {
                var rightMatte = new Border { Background = new SolidColorBrush(amber) };
                var scene = new Grid();
                scene.ColumnDefinitions.Add(new());
                scene.ColumnDefinitions.Add(new());
                Grid.SetColumn(rightMatte, 1);
                scene.Children.Add(leftMatte);
                scene.Children.Add(rightMatte);
                desktop = new Window
                {
                    WindowStyle = WindowStyle.None, WindowState = WindowState.Maximized,
                    ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Content = scene
                };
                desktop.Show();
                panel.EnableNativeBackdrop(calibrated: true);
            }
            await controller.StartAsync();
            if (calibrated)
            {
                panel.ApplySurfaceAppearance(dark: false, transparency: true);
                await panel.InitialLayoutPreparation;
                await WaitUntilAsync(() => panel.IsCalibratedBackdropPrepared);
            }
            var top = (Border)panel.FindName("PanelResizeHandle");
            var cards = (ListBox)panel.FindName("_cards");
            var handle = new WindowInteropHelper(panel).Handle;
            var surface = (FrameworkElement)panel.FindName("PanelSurface");
            var slide = (System.Windows.Media.TranslateTransform)surface.RenderTransform;
            const double normal = PanelWindow.DefaultPanelHeight;
            const double maximum = PanelWindow.MaximumPanelHeight;
            var material = IntPtr.Zero;
            var changedFrames = 0;
            var detachedFrames = 0;
            double Height() => panel.CardSide + 92;
            bool At(double height) => Math.Abs(Height() - height) <= 1;
            bool MaterialAligned() => !calibrated ||
                (material != IntPtr.Zero && panel.NativeBackdropHandle == material &&
                 NativeMethods.GetWindowRect(handle, out var panelRect) &&
                 NativeMethods.GetWindowRect(material, out var materialRect) && panelRect.Equals(materialRect));

            async Task SaveStateAsync(string key)
            {
                if (!calibrated)
                {
                    SaveScreenshot(panel, "panel-height-" + key);
                    return;
                }
                if (!MaterialAligned() || !NativeMethods.GetWindowRect(handle, out var rect))
                    throw new InvalidOperationException("材质窗口必须贴合面板");
                var scale = NativeMethods.GetDpiForWindow(handle) / 96.0;
                var sampleY = Math.Max(2, (int)Math.Round(8 * scale));
                var width = rect.Right - rect.Left;
                var boundary = (int)Math.Round(leftMatte.PointToScreen(new Point(leftMatte.ActualWidth, 0)).X);
                await WaitUntilAsync(() => Within(CopyDesktopPixel(rect.Left + width / 5, rect.Top + sampleY), lightBlue, 8) &&
                    Within(CopyDesktopPixel(rect.Right - width / 5 - 1, rect.Top + sampleY), lightAmber, 8));
                var result = CaptureNativeAcrylic(material, rect, scale, sampleY, boundary,
                    Environment.GetEnvironmentVariable("PASTO_SCREENSHOT_DIR"), "panel-glass-height-" + key, blue, amber);
                Require(result.RegionClipped, "改变高度后四角仍使用连续圆角裁切");
                VerifyCalibratedBackdrop(result, lightBlue, lightAmber);
            }

            async Task OpenPanelAsync()
            {
                SendChord(0x10, 0x12, 0x56);
                await WaitUntilAsync(() => panel.IsPanelOpen && top.IsVisible && slide.Y == 0 && cards.SelectedItem is not null);
            }

            async Task<(double Drag, double Release)> ResizeAsync(int x, int delta, double liveHeight, double finalHeight,
                string? liveScreenshot = null)
            {
                var scale = NativeMethods.GetDpiForWindow(handle) / 96.0;
                var origin = top.PointToScreen(new Point(x, 5));
                Require(SetCursorPos((int)origin.X, (int)origin.Y), "定位顶部拖动点");
                mouse_event(0x0002, 0, 0, 0, IntPtr.Zero);
                double drag;
                try
                {
                    await WaitUntilAsync(() => top.IsMouseCaptured);
                    drag = await MeasureFrameAsync(() => Require(SetCursorPos((int)origin.X, (int)(origin.Y - delta * scale)),
                        "移动面板顶部"), () => At(liveHeight) && MaterialAligned());
                    if (liveScreenshot is not null) await SaveStateAsync(liveScreenshot);
                }
                catch
                {
                    mouse_event(0x0004, 0, 0, 0, IntPtr.Zero);
                    throw;
                }
                var release = await MeasureFrameAsync(() => mouse_event(0x0004, 0, 0, 0, IntPtr.Zero),
                    () => !top.IsMouseCaptured && At(finalHeight) && MaterialAligned());
                return (drag, release);
            }

            await OpenPanelAsync();
            if (calibrated)
            {
                await WaitUntilAsync(() => panel.NativeBackdropHandle != IntPtr.Zero);
                material = panel.NativeBackdropHandle;
                panel.SizeChanged += (_, args) =>
                {
                    if (!args.HeightChanged || !panel.IsPanelOpen) return;
                    changedFrames++;
                    if (!MaterialAligned()) detachedFrames++;
                };
            }
            Require(NativeMethods.GetWindowRect(handle, out var initial) && At(normal), "读取默认高度和窗口位置");
            var selected = cards.SelectedItem;
            await SaveStateAsync("default");
            using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var (drag, release) = await ResizeAsync(120, 116, maximum + 6, maximum, "overshoot");
                Require(ReferenceEquals(cards.SelectedItem, selected) && NativeMethods.GetForegroundWindow() == handle &&
                    NativeMethods.GetWindowRect(handle, out var expanded) && initial.Bottom == expanded.Bottom,
                    "调整高度后卡片选区、窗口焦点和底边保持");
                Require(WindowsPreferences.Read(path).PanelHeight == normal, "设置文件占用时面板已回落到上限");
                await SaveStateAsync("settled");
                panel.Dismiss();
                await WaitUntilAsync(() => !panel.IsVisible);
                await OpenPanelAsync();
                Require(At(maximum), "设置尚未写入时仍按本次会话高度打开");

                var resetPoint = top.PointToScreen(new Point(160, 5));
                ClickScreen(resetPoint);
                await Task.Delay(65);
                var reset = await MeasureFrameAsync(() => ClickScreen(resetPoint), () => Height() < maximum - 1 && MaterialAligned());
                await WaitUntilAsync(() => At(normal));
                Require(NativeMethods.GetWindowRect(handle, out var restored) && restored.Top == initial.Top &&
                    restored.Bottom == initial.Bottom, "双击顶部恢复默认高度，底边保持不变");
                await SaveStateAsync("reset");
                Console.WriteLine(FormattableString.Invariant($"Height drag / release settle / reset first change: {drag:F2} / {release:F2} / {reset:F2} ms."));
            }

            const double minimum = PanelWindow.MinimumPanelHeight;
            var compact = await ResizeAsync(200, -105, minimum - 5, minimum, "compact-overshoot");
            await WaitUntilAsync(() => WindowsPreferences.Read(path).PanelHeight == minimum);
            await SaveStateAsync("compact-saved");
            if (calibrated)
            {
                Console.WriteLine(FormattableString.Invariant(
                    $"Calibrated height frames: {changedFrames}; misaligned: {detachedFrames}; compact drag / release: {compact.Drag:F2} / {compact.Release:F2} ms."));
                Require(changedFrames >= 4 && detachedFrames == 0, "拖动与回弹期间材质窗口应始终随面板尺寸变化");
            }
        }
        finally
        {
            desktop?.Close();
            if (controller is not null) await controller.ExitAsync();
            directory.Delete(recursive: true);
        }
    }
}
