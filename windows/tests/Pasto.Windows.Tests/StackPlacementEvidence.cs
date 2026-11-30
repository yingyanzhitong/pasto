using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using Pasto.Core;
using Pasto.Windows;
using Forms = System.Windows.Forms;

internal static partial class Program
{
    private static async Task VerifyStackPlacementAsync(Application application)
    {
        var directory = Directory.CreateTempSubdirectory("pasto-stack-placement-");
        var editor = new TextBox { Text = "Stack 拖动期间保留此输入焦点" };
        var host = new Window { Content = editor, Width = 400, Height = 140 };
        AppController? controller = null;
        try
        {
            var settingsPath = Path.Combine(directory.FullName, "settings.json");
            controller = new AppController(application, directory.FullName, allowLaunchAtLogin: false);
            await controller.StartAsync();
            host.Show();
            host.Activate();
            editor.Focus();
            var target = new WindowInteropHelper(host).Handle;
            await WaitUntilAsync(() => NativeMethods.GetForegroundWindow() == target && editor.IsKeyboardFocused);
            SendChord(0x10, 0x12, 0x43);
            await WaitUntilAsync(() => application.Windows.OfType<StackWindow>().Any(stack => stack.IsVisible));
            var stack = application.Windows.OfType<StackWindow>().Single();
            var handle = new WindowInteropHelper(stack).Handle;
            var items = (ItemsControl)stack.FindName("StackItems");
            var initial = ReadBounds(handle);
            SaveNativePasteScreenshot(handle, "stack-placement-default", requireForeground: false);
            var first = new ClipboardEntry(1, ClipboardKind.Text, "从队列正文拖动", "测试应用", DateTimeOffset.UtcNow, null);
            stack.AddSelection([first with { Id = 2, Preview = "松手后保存窗口位置" }, first]);
            await WaitUntilAsync(() => items.ActualHeight == 88 && Descendants<Grid>(items).Any(grid => grid.DataContext is StackRow));
            Require(ReadBounds(handle).Top == initial.Top, "增加队列高度时窗口顶边保持");
            var row = Descendants<Grid>(items).First(grid => grid.ContextMenu is not null && grid.DataContext is StackRow { Entry.Id: 1 });
            await WaitUntilAsync(() => row.RenderTransform is not System.Windows.Media.TranslateTransform);
            var start = row.PointToScreen(new Point(row.ActualWidth / 2, row.ActualHeight / 2));
            var scale = NativeMethods.GetDpiForWindow(handle) / 96.0;
            var dx = (int)Math.Round(160 * scale);
            var dy = (int)Math.Round(100 * scale);
            var thresholdMovement = 0L;
            var firstFrame = 0L;
            var releaseAt = 0L;
            StackWindow restored;
            IntPtr restoredHandle;
            NativeMethods.Rect restoredBounds;
            void OnRender(object? sender, EventArgs args)
            {
                if (firstFrame == 0 && ReadBounds(handle).Left != initial.Left)
                    firstFrame = System.Diagnostics.Stopwatch.GetTimestamp();
            }
            using (File.Open(settingsPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                System.Windows.Media.CompositionTarget.Rendering += OnRender;
                try
                {
                    await DragScreenToAsync(row, new Point(start.X - dx, start.Y + dy), () =>
                    {
                        Require(NativeMethods.GetForegroundWindow() == target && editor.IsKeyboardFocused,
                            "从正文拖动时未抢占输入焦点");
                        SaveNativePasteScreenshot(handle, "stack-placement-dragged", requireForeground: false);
                        return Task.CompletedTask;
                    }, beforeRelease: timestamp => Interlocked.Exchange(ref releaseAt, timestamp),
                        beforeThresholdMovement: timestamp => Interlocked.Exchange(ref thresholdMovement, timestamp), startPoint: start);
                }
                finally { System.Windows.Media.CompositionTarget.Rendering -= OnRender; }
                var moved = ReadBounds(handle);
                Require(Math.Abs(moved.Left - (initial.Left - dx)) <= 2 && Math.Abs(moved.Top - (initial.Top + dy)) <= 2 &&
                    editor.IsKeyboardFocused, "松手后按指针位移留在新位置");
                Require(thresholdMovement != 0 && firstFrame >= thresholdMovement && releaseAt != 0,
                    "记录超过拖动阈值后的首帧和松手时间");
                Console.WriteLine(FormattableString.Invariant($"Stack drag first visible frame {System.Diagnostics.Stopwatch.GetElapsedTime(thresholdMovement, firstFrame).TotalMilliseconds:F2} ms."));

                SendChord(0x10, 0x12, 0x43);
                await WaitUntilAsync(() => !stack.IsVisible);
                SendChord(0x10, 0x12, 0x43);
                await WaitUntilAsync(() => application.Windows.OfType<StackWindow>().Any(window => window.IsVisible && !ReferenceEquals(window, stack)));
                restored = application.Windows.OfType<StackWindow>().Single();
                restoredHandle = new WindowInteropHelper(restored).Handle;
                restoredBounds = ReadBounds(restoredHandle);
                Require(restored.IsEmpty && Math.Abs(restoredBounds.Left - moved.Left) <= 1 &&
                    Math.Abs(restoredBounds.Top - moved.Top) <= 1 && NativeMethods.GetForegroundWindow() == target &&
                    editor.IsKeyboardFocused && WindowsPreferences.Read(settingsPath).StackPosition is null,
                    "文件仍被占用时重开也恢复本次拖动位置并保留前台焦点");
                Console.WriteLine(FormattableString.Invariant($"Stack reopen position observed {System.Diagnostics.Stopwatch.GetElapsedTime(releaseAt).TotalMilliseconds:F2} ms after mouse release."));
                SaveNativePasteScreenshot(restoredHandle, "stack-placement-restored", requireForeground: false);
            }

            var surface = (Border)restored.FindName("StackSurface");
            var header = surface.PointToScreen(new Point(52, 16));
            var movedLeft = restoredBounds.Left - (int)Math.Round(36 * scale);
            var movedTop = restoredBounds.Top + (int)Math.Round(32 * scale);
            await DragScreenToAsync(surface, new Point(header.X - (restoredBounds.Left - movedLeft),
                header.Y + (movedTop - restoredBounds.Top)), null, startPoint: header);
            await WaitUntilAsync(() =>
            {
                if (WindowsPreferences.Read(settingsPath).StackPosition is not { } saved) return false;
                var display = Forms.Screen.FromHandle(restoredHandle);
                return saved.Display == display.DeviceName &&
                    Math.Abs(display.WorkingArea.Left + saved.Left * scale - movedLeft) <= 2 &&
                    Math.Abs(display.WorkingArea.Top + saved.Top * scale - movedTop) <= 2;
            });
            Require(NativeMethods.GetForegroundWindow() == target && editor.IsKeyboardFocused,
                "新的位置写入成功后原编辑器仍保有焦点");
            SaveNativePasteScreenshot(restoredHandle, "stack-placement-written", requireForeground: false);
        }
        finally
        {
            if (controller is not null) await controller.ExitAsync();
            if (host.IsVisible) host.Close();
            directory.Delete(recursive: true);
        }

        static NativeMethods.Rect ReadBounds(IntPtr window)
        {
            if (!NativeMethods.GetWindowRect(window, out var bounds)) throw new InvalidOperationException("无法读取 Stack 位置");
            return bounds;
        }
    }
}
