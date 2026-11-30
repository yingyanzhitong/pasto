using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifySettingsShortcutRecordingAsync()
    {
        const ushort escape = 0x1b;
        const ushort f9 = 0x78;
        var desired = new WindowsPreferences();
        var saved = 0;
        var settings = new SettingsWindow(desired, false, value => { desired = value; saved++; }, () => Task.CompletedTask);
        try
        {
            settings.Show();
            settings.Activate();
            settings.ApplySettingsAppearance(false);
            ((ListBox)settings.FindName("Tabs")).SelectedIndex = 2;
            var recorder = (Button)settings.FindName("HistoryRecorder");
            var surface = (FrameworkElement)settings.Content;
            await WaitUntilAsync(() => settings.IsActive && recorder.IsVisible && recorder.ActualWidth > 0);
            var original = desired.Shortcuts.History;
            var started = "按下快捷键";
            var frame = Descendants<ClippedBorder>(settings).First(border => border.Name == "RecorderSurface");
            Require(ReferenceEquals(recorder.FocusVisualStyle, settings.FindResource("RecorderKeyboardFocus")),
                "键盘聚焦沿用连续圆角描边");
            var repeatedEscape = false;
            settings.AddHandler(UIElement.PreviewKeyDownEvent, new KeyEventHandler((_, args) =>
            {
                if (args.Key == Key.Escape && args.IsRepeat) repeatedEscape = true;
            }), handledEventsToo: true);

            recorder.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Require(Equals(recorder.Content, started), "显示录入提示");
            settings.UpdateLayout();
            Require(frame.Clip is StreamGeometry { IsFrozen: true } && Math.Abs(frame.ActualHeight - 24) <= 0.5,
                "开始录入保留外框高度和连续圆角");
            SaveScreenshot(surface, "settings-shortcut-recording-prompt");
            SendKeyState((escape, false));
            await WaitUntilAsync(() => Equals(recorder.Content, original?.Label));
            SendKeyState((escape, false));
            await WaitUntilAsync(() => repeatedEscape);
            Require(settings.IsActive && saved == 0 && desired.Shortcuts.History == original,
                "长按 Esc 只取消录入，保留设置窗口及原快捷键");
            settings.UpdateLayout();
            Require(frame.Clip is StreamGeometry { IsFrozen: true } && Math.Abs(frame.ActualHeight - 24) <= 0.5,
                "取消录入保留外框高度和连续圆角");
            SaveScreenshot(surface, "settings-shortcut-recording-cancelled");
            SendKeyState((escape, true));

            recorder.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var labels = new List<string?>();
            var content = DependencyPropertyDescriptor.FromProperty(ContentControl.ContentProperty, typeof(Button));
            EventHandler changed = (_, _) => labels.Add(recorder.Content as string);
            content.AddValueChanged(recorder, changed);
            double milliseconds;
            try
            {
                milliseconds = await MeasureFrameAsync(() => SendKeyState((f9, false)),
                    () => Equals(recorder.Content, "F9"));
            }
            finally { content.RemoveValueChanged(recorder, changed); }
            Require(labels.SequenceEqual(new[] { "F9" }) && saved == 1 && desired.Shortcuts.History == new KeyChord(ModifierKeys.None, Key.F9),
                "F9 按下后直接显示新绑定并生效，期间没有写回旧标签");
            SaveScreenshot(surface, "settings-shortcut-recording-assigned");
            Console.WriteLine($"Settings shortcut key-down to prepared frame: {milliseconds:F2} ms");
            SendKeyState((f9, true));

            SendChord(escape);
            await WaitUntilAsync(() => !settings.IsVisible);
        }
        finally
        {
            SendKeyState((escape, true), (f9, true));
            if (settings.IsVisible) settings.Close();
        }
    }

    private static async Task VerifySettingsShortcutSaveAsync(Application application)
    {
        var directory = Directory.CreateTempSubdirectory("pasto-shortcut-save-");
        var path = Path.Combine(directory.FullName, "settings.json");
        var defaults = new WindowsPreferences();
        defaults.Save(path);
        var first = new KeyChord(ModifierKeys.None, Key.F9);
        var second = new KeyChord(ModifierKeys.None, Key.F10);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release = new ManualResetEventSlim();
        var controller = new AppController(application, directory.FullName, allowLaunchAtLogin: false,
            writePreferences: (value, destination) =>
            {
                if (value.Shortcuts.History == first)
                {
                    started.TrySetResult();
                    if (!release.Wait(TimeSpan.FromSeconds(12))) throw new TimeoutException("Shortcut save wait expired.");
                }
                value.Save(destination);
            });
        try
        {
            await controller.StartAsync();
            var panel = application.Windows.OfType<PanelWindow>().Single();
            var cards = (ListBox)panel.FindName("_cards");
            SendChord(0x10, 0x12, 0x56);
            await WaitUntilAsync(() => panel.IsPanelOpen && cards.IsKeyboardFocusWithin);
            SendChord(0x11, 0xbc);
            await WaitUntilAsync(() => application.Windows.OfType<SettingsWindow>().Any(window => window.IsActive));
            var settings = application.Windows.OfType<SettingsWindow>().Single();
            ((ListBox)settings.FindName("Tabs")).SelectedIndex = 2;
            var recorder = (Button)settings.FindName("HistoryRecorder");
            var status = (TextBlock)settings.FindName("Status");
            var surface = (FrameworkElement)settings.Content;
            await WaitUntilAsync(() => recorder.IsVisible && recorder.ActualWidth > 0 && !panel.IsVisible);
            SaveScreenshot(surface, "settings-shortcut-save-before");

            void Record(ushort key)
            {
                recorder.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                SendChord(key);
            }

            var frame = await MeasureFrameAsync(() => Record(0x78), () => Equals(recorder.Content, first.Label));
            await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Require(!release.IsSet && WindowsPreferences.Read(path).Shortcuts == defaults.Shortcuts,
                "快捷键录入已出帧，后台写入仍在等待");
            SaveScreenshot(surface, "settings-shortcut-save-pending");
            SendChord(0x78);
            await WaitUntilAsync(() => panel.IsPanelOpen && cards.IsKeyboardFocusWithin);
            Require(!release.IsSet, "等待保存期间，新的全局快捷键可以打开面板");
            SendChord(0x11, 0xbc);
            await WaitUntilAsync(() => settings.IsActive && !panel.IsVisible);

            using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                release.Set();
                await WaitUntilAsync(() => status.IsVisible && status.Text.StartsWith("未能保存键盘快捷键设置", StringComparison.Ordinal));
                Require(Equals(recorder.Content, first.Label) && WindowsPreferences.Read(path).Shortcuts == defaults.Shortcuts,
                    "磁盘写入失败时保留已注册的本次会话快捷键");
                SaveScreenshot(surface, "settings-shortcut-save-locked");
            }

            Record(0x79);
            await WaitUntilAsync(() => Equals(recorder.Content, second.Label) && !status.IsVisible &&
                WindowsPreferences.Read(path).Shortcuts.History == second);
            SaveScreenshot(surface, "settings-shortcut-save-recovered");
            Console.WriteLine(FormattableString.Invariant($"Shortcut label first frame with preference write paused: {frame:F2} ms."));
        }
        finally
        {
            release.Set();
            await controller.ExitAsync();
            directory.Delete(recursive: true);
        }
    }

    private static async Task VerifySettingsShortcutPunctuationAsync()
    {
        var samples = new uint[] { 0xBA, 0xBD, 0xBF, 0xDB, 0xDE }
            .Select(code => (Code: code, Symbol: (char)NativeMethods.MapVirtualKey(code, 2)))
            .Where(sample => char.IsPunctuation(sample.Symbol) || char.IsSymbol(sample.Symbol))
            .Take(2).ToArray();
        Require(samples.Length == 2, "当前 Windows 键盘布局至少有两个可显示标点");
        var desired = new WindowsPreferences();
        var settings = new SettingsWindow(desired, false, value => desired = value, () => Task.CompletedTask);
        try
        {
            settings.Show();
            settings.Activate();
            settings.ApplySettingsAppearance(false);
            ((ListBox)settings.FindName("Tabs")).SelectedIndex = 2;
            var history = (Button)settings.FindName("HistoryRecorder");
            var stack = (Button)settings.FindName("StackRecorder");
            var surface = (FrameworkElement)settings.Content;
            await WaitUntilAsync(() => settings.IsActive && history.IsVisible && stack.IsVisible);
            SaveScreenshot(surface, "settings-shortcut-punctuation-before");

            await RecordAsync(history, samples[0], () => desired.Shortcuts.History);
            await RecordAsync(stack, samples[1], () => desired.Shortcuts.Stack);
            SaveScreenshot(surface, "settings-shortcut-punctuation-after");

            async Task RecordAsync(Button recorder, (uint Code, char Symbol) sample, Func<KeyChord?> saved)
            {
                recorder.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                SendChord(0x11, (ushort)sample.Code);
                var chord = new KeyChord(ModifierKeys.Control, KeyInterop.KeyFromVirtualKey((int)sample.Code));
                var expected = "Ctrl+" + char.ToUpperInvariant(sample.Symbol);
                await WaitUntilAsync(() => saved() == chord && Equals(recorder.Content, expected));
                Require(Equals(recorder.ToolTip, expected), "使用键盘布局字符显示组合，保留虚拟键绑定");
            }
        }
        finally { settings.Close(); }
    }

    private static async Task VerifySettingsShortcutLayoutAsync()
    {
        var desired = new WindowsPreferences();
        var settings = new SettingsWindow(desired, false, value => desired = value, () => Task.CompletedTask);
        try
        {
            settings.Show();
            settings.Activate();
            settings.ApplySettingsAppearance(false);
            ((ListBox)settings.FindName("Tabs")).SelectedIndex = 2;
            var recorders = new[] { "HistoryRecorder", "StackRecorder", "NextGroupRecorder", "PreviousGroupRecorder" }
                .Select(name => (Button)settings.FindName(name)).ToArray();
            var clear = (Button)settings.FindName("ClearHistoryShortcut");
            var history = recorders[0];
            Rect BoundsInSettings(FrameworkElement element) => element
                .TransformToAncestor(settings).TransformBounds(new Rect(element.RenderSize));
            TextBlock? Label() => Descendants<TextBlock>(history).FirstOrDefault(text => Equals(text.Text, history.Content));
            bool LabelFits()
            {
                if (Label() is not { ActualWidth: > 0 } text || !clear.IsVisible) return false;
                var label = BoundsInSettings(text);
                var field = BoundsInSettings(history);
                return label.Right <= BoundsInSettings(clear).Left + 0.5 && label.Left >= field.Left &&
                    Math.Abs((label.Left + label.Right) - (field.Left + field.Right)) <= 1.0;
            }
            bool Aligned()
            {
                var right = BoundsInSettings(history).Right;
                return recorders.All(recorder => recorder.IsVisible && Math.Abs(BoundsInSettings(recorder).Right - right) <= 1 &&
                    Math.Abs(recorder.ActualWidth - history.ActualWidth) <= 1);
            }
            bool ContinuousFrames()
            {
                var surfaces = Descendants<ClippedBorder>(settings).Where(border => border.Name == "RecorderSurface").ToArray();
                var outlines = Descendants<ContinuousOutline>(settings).Where(border => border.Name == "RecorderOutline").ToArray();
                return surfaces.Length == 4 && surfaces.All(border => border.IsVisible && border.UseContinuousCorners &&
                    Math.Abs(border.ActualHeight - 24) <= 0.5 && border.CornerRadius.TopLeft == 6 &&
                    border.Clip is StreamGeometry { IsFrozen: true }) &&
                    outlines.Length == 4 && outlines.All(border => border.BorderThickness.Left == 1 &&
                        border.CornerRadius.TopLeft == 6 && !border.IsHitTestVisible);
            }

            await WaitUntilAsync(() => settings.IsActive && LabelFits() && Aligned() && ContinuousFrames());
            var standardWidth = history.ActualWidth;
            var surface = (FrameworkElement)settings.Content;
            SaveScreenshot(surface, "settings-shortcut-layout-default");
            var chord = new KeyChord(ModifierKeys.Control | ModifierKeys.Shift | ModifierKeys.Alt, Key.F10);
            history.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            SendChord(0x11, 0x10, 0x12, 0x79);
            await WaitUntilAsync(() => desired.Shortcuts.History == chord && Equals(history.Content, chord.Label) &&
                history.ActualWidth > standardWidth && LabelFits() && Aligned());
            Require(Equals(history.ToolTip, "Ctrl+Shift+Alt+F10"), "完整显示组合，包括尾部 F10");
            SaveScreenshot(surface, "settings-shortcut-layout-long");

            var wideRecorder = history.ActualWidth;
            settings.Width = settings.MinWidth;
            settings.ApplySettingsAppearance(true);
            await WaitUntilAsync(() => settings.ActualWidth <= settings.MinWidth + 1 &&
                history.ActualWidth < wideRecorder && LabelFits() && Aligned() && ContinuousFrames());
            SaveScreenshot(surface, "settings-shortcut-layout-narrow");
        }
        finally { settings.Close(); }
    }

    private static async Task VerifySettingsShortcutAvailabilityAsync()
    {
        var directory = Directory.CreateTempSubdirectory("pasto-shortcut-availability-");
        try
        {
            var path = Path.Combine(directory.FullName, "settings.json");
            var modifiers = ModifierKeys.Control | ModifierKeys.Shift | ModifierKeys.Alt;
            var blocked = new KeyChord(modifiers, Key.F8);
            var rejected = new KeyChord(modifiers, Key.F7);
            var replacement = new KeyChord(ModifierKeys.None, Key.F9);
            var initial = new WindowsPreferences { Shortcuts = new() { History = blocked, Stack = new(modifiers, Key.F10) } };
            initial.Save(path);

            using var blocker = new HwndSource(new HwndSourceParameters("Pasto QA occupied shortcuts") { ParentWindow = new IntPtr(-3) });
            Require(NativeMethods.RegisterHotKey(blocker.Handle, 1, (uint)modifiers, (uint)KeyInterop.VirtualKeyFromKey(blocked.Key)),
                "另一窗口占用启动 Pasto 快捷键");
            Require(NativeMethods.RegisterHotKey(blocker.Handle, 2, (uint)modifiers, (uint)KeyInterop.VirtualKeyFromKey(rejected.Key)),
                "另一窗口占用尝试修改的组合");
            using var host = new HwndSource(new HwndSourceParameters("Pasto QA shortcut host") { ParentWindow = new IntPtr(-3) });
            SettingsWindow? settings = null;
            var historyCount = 0;
            var stackCount = 0;
            using var hotkeys = new GlobalShortcuts(host, () => historyCount++, () => stackCount++);
            try
            {
                var startupConflicts = new List<string>();
                hotkeys.Apply(initial.Shortcuts, startupConflicts.Add);
                Require(startupConflicts.Count == 1 && !hotkeys.IsRegistered(blocked) &&
                    hotkeys.IsRegistered(initial.Shortcuts.Stack!), "启动冲突只影响实际被占用的组合");
                settings = new SettingsWindow(initial, false, preferences =>
                {
                    hotkeys.Apply(preferences.Shortcuts);
                    preferences.Save(path);
                }, () => Task.CompletedTask,
                    isGlobalShortcutRegistered: hotkeys.IsRegistered);
                settings.Show();
                settings.Activate();
                settings.ApplySettingsAppearance(false);
                ((ListBox)settings.FindName("Tabs")).SelectedIndex = 2;
                var warning = (TextBlock)settings.FindName("ShortcutRegistrationStatus");
                var status = (TextBlock)settings.FindName("Status");
                var surface = (FrameworkElement)settings.Content;
                var stackRecorder = (Button)settings.FindName("StackRecorder");
                await WaitUntilAsync(() => settings.IsActive && warning.IsVisible && stackRecorder.IsVisible);
                Require(warning.Text.Contains("「启动 Pasto」", StringComparison.Ordinal) &&
                    !warning.Text.Contains("Pasto Stack", StringComparison.Ordinal), "只提示被占用的启动快捷键");
                SaveScreenshot(surface, "settings-shortcut-availability-blocked");

                stackRecorder.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                SendChord(0x78);
                await WaitUntilAsync(() => hotkeys.IsRegistered(replacement));
                Require(warning.IsVisible && WindowsPreferences.Read(path).Shortcuts ==
                    initial.Shortcuts with { Stack = replacement }, "Pasto 键被占用时仍可保存 Stack 的 F9");
                SendChord(0x78);
                await WaitUntilAsync(() => stackCount == 1);
                SaveScreenshot(surface, "settings-shortcut-availability-stack-updated");

                stackRecorder.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Require(settings.TryRecordGlobalShortcut(rejected) && status.IsVisible && status.Text.Contains("被系统或其他应用占用") &&
                    hotkeys.IsRegistered(replacement) && WindowsPreferences.Read(path).Shortcuts.Stack == replacement,
                    "新组合写入失败时，保留旧的全局注册和持久化值");
                SaveScreenshot(surface, "settings-shortcut-availability-rejected");

                Require(NativeMethods.UnregisterHotKey(blocker.Handle, 1), "释放原来的唤起快捷键");
                hotkeys.RetryUnavailable();
                settings.RefreshShortcutRegistration();
                Require(!warning.IsVisible && hotkeys.IsRegistered(blocked), "释放组合后可恢复原绑定并撤下提示");
                SendChord(0x11, 0x10, 0x12, 0x77);
                await WaitUntilAsync(() => historyCount == 1);
                stackRecorder.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                SendChord(0x1b);
                await WaitUntilAsync(() => Equals(stackRecorder.Content, replacement.Label));
                SaveScreenshot(surface, "settings-shortcut-availability-recovered");
            }
            finally
            {
                settings?.Close();
                NativeMethods.UnregisterHotKey(blocker.Handle, 1);
                NativeMethods.UnregisterHotKey(blocker.Handle, 2);
            }
        }
        finally { directory.Delete(recursive: true); }
    }
}
