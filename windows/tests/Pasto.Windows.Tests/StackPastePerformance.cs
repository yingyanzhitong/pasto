using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private enum StackPasteProbe { Standard, Burst, FocusChange, RowReservation, FileRows, Scroll, ReverseWithSave }

    private static async Task RunStackPasteAsync(string executable, StackPasteProbe probe = StackPasteProbe.Standard)
    {
        const string first = "Stack older";
        const string middle = "Stack middle";
        const string second = "Stack newer";
        const string ordinary = "Ordinary clipboard";
        var reserveRows = probe == StackPasteProbe.RowReservation;
        var directory = Path.Combine(Path.GetTempPath(), "pasto-stack-paste-" + Guid.NewGuid().ToString("N"));
        var settings = Path.Combine(directory, "settings.json");
        var editor = new TextBox();
        var other = new TextBox { Text = "Other editor" };
        var editors = new StackPanel { Margin = new Thickness(12) };
        editors.Children.Add(editor);
        var target = new Window { Title = "Pasto Stack test target", Width = 460, Height = 160, Left = 48, Top = 48, Content = editors };
        var otherTarget = new Window { Title = "Stack focus change target", Width = 300, Height = 120, Left = 535, Top = 48, Content = other };
        Process? app = null;
        try
        {
            new WindowsPreferences { PasteToActiveApp = false }.Save(settings);
            Clipboard.SetText(ordinary);
            target.Show();
            target.Activate();
            editor.Focus();
            var targetHandle = new WindowInteropHelper(target).Handle;
            await WaitUntilAsync(() => NativeMethods.GetForegroundWindow() == targetHandle && editor.IsKeyboardFocused);

            var start = new ProcessStartInfo(Path.GetFullPath(executable)) { UseShellExecute = false };
            start.ArgumentList.Add("--data-dir");
            start.ArgumentList.Add(directory);
            app = Process.Start(start) ?? throw new InvalidOperationException("Pasto did not start.");
            if (!await Task.Run(() => app.WaitForInputIdle(10_000)))
                throw new InvalidOperationException("Pasto did not start processing window messages.");

            var open = Stopwatch.StartNew();
            IntPtr stack;
            do
            {
                if (app.HasExited || open.Elapsed > TimeSpan.FromSeconds(10))
                    throw new InvalidOperationException("The Stack shortcut did not open the floating window.");
                SendChord(0x10, 0x12, 0x43);
                await Task.Delay(210);
                stack = FindTopLevelWindow(null, "Pasto Stack");
                NativeMethods.GetWindowThreadProcessId(stack, out var process);
                if (process == app.Id) break;
            } while (true);
            if (NativeMethods.GetForegroundWindow() != targetHandle || !editor.IsKeyboardFocused)
                throw new InvalidOperationException("Showing Stack moved the target editor's focus.");
            SendChord(0x11, 0x56);
            await WaitUntilAsync(() => editor.Text == ordinary);

            if (probe == StackPasteProbe.FileRows)
            {
                await VerifyStackFileRowsAsync(stack, directory);
                return;
            }
            if (probe == StackPasteProbe.Scroll)
            {
                await VerifyStackScrollingAsync(editor, targetHandle, stack, directory);
                return;
            }

            await using (var profile = new ClipboardRepository(directory))
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                foreach (var text in reserveRows ? new[] { first, middle } : new[] { first })
                {
                    Clipboard.SetText(text);
                    while (!(await profile.SearchAsync("", limit: 10, cancellationToken: timeout.Token)).Items.Any(item => item.Preview == text))
                        await Task.Delay(20, timeout.Token);
                }
                Clipboard.SetText(second);
            }
            var scale = NativeMethods.GetDpiForWindow(stack) / 96.0;
            bool StackHeight(int dip) => NativeMethods.GetWindowRect(stack, out var bounds) &&
                Math.Abs((bounds.Bottom - bounds.Top) / scale - dip) <= 1;
            await WaitUntilAsync(() => StackHeight(reserveRows ? 164 : 120));

            editor.Text = "before|after";
            editor.CaretIndex = "before|".Length;
            if (probe == StackPasteProbe.Burst)
            {
                await VerifyRapidStackPasteAsync(editor, targetHandle, stack, first, second);
                return;
            }
            if (probe == StackPasteProbe.FocusChange)
            {
                await VerifyStackFocusChangeAsync(editor, other, target, otherTarget, stack, second);
                return;
            }
            if (reserveRows)
            {
                await VerifyStackRowReservationAsync(editor, targetHandle, stack, settings, middle, second);
                return;
            }
            if (probe == StackPasteProbe.ReverseWithSave)
            {
                await VerifyStackReverseWithSaveAsync(editor, targetHandle, stack, settings, first, second);
                return;
            }
            try
            {
                SendStackKeys(NativeMethods.Key(0x11, false), NativeMethods.Key(0x56, false));
                await Task.Delay(35);
                otherTarget.Show();
                otherTarget.Activate();
                other.Focus();
                await WaitUntilAsync(() => NativeMethods.GetForegroundWindow() == new WindowInteropHelper(otherTarget).Handle);
                SendStackKeys(NativeMethods.Key(0x56, true));
            }
            finally { SendStackKeys(NativeMethods.Key(0x11, true)); }
            await Task.Delay(120);
            if (editor.Text != "before|after" || other.Text != "Other editor" || !StackHeight(120))
                throw new InvalidOperationException("Changing focus mid-gesture reached the wrong editor or consumed the queue head.");
            target.Activate();
            editor.Focus();
            await WaitUntilAsync(() => NativeMethods.GetForegroundWindow() == targetHandle && editor.IsKeyboardFocused);

            async Task<double> ObservePasteAsync(Action gesture, string expected)
            {
                var arrived = new TaskCompletionSource<long>(TaskCreationOptions.RunContinuationsAsynchronously);
                void Changed(object? _, EventArgs args) => arrived.TrySetResult(Stopwatch.GetTimestamp());
                editor.TextChanged += Changed;
                try
                {
                    var released = Stopwatch.GetTimestamp();
                    gesture();
                    var observed = await arrived.Task.WaitAsync(TimeSpan.FromSeconds(3));
                    if (editor.Text != expected || other.Text != "Other editor" || !editor.IsKeyboardFocused)
                        throw new InvalidOperationException("The Stack paste did not reach the original caret exactly once.");
                    return Stopwatch.GetElapsedTime(released, observed).TotalMilliseconds;
                }
                finally { editor.TextChanged -= Changed; }
            }

            SaveNativePasteScreenshot(targetHandle, "stack-keyboard-before");
            var releasedControl = await ObservePasteAsync(() => SendChord(0x11, 0x56), "before|" + second + "after");
            await WaitUntilAsync(() => StackHeight(76));
            await Task.Delay(120);
            if (editor.Text != "before|" + second + "after")
                throw new InvalidOperationException("Stack inserted the first gesture more than once.");
            SaveNativePasteScreenshot(targetHandle, "stack-keyboard-first");

            double heldControl;
            try
            {
                SendStackKeys(NativeMethods.Key(0x11, false), NativeMethods.Key(0x56, false));
                heldControl = await ObservePasteAsync(() => SendStackKeys(NativeMethods.Key(0x56, true)),
                    "before|" + second + first + "after");
                if ((NativeMethods.GetAsyncKeyState(0x11) & 0x8000) == 0)
                    throw new InvalidOperationException("The Stack paste released the user's Ctrl modifier.");
            }
            finally { SendStackKeys(NativeMethods.Key(0x11, true)); }
            await WaitUntilAsync(() => !NativeMethods.IsWindow(stack));
            await Task.Delay(120);
            if (editor.Text != "before|" + second + first + "after")
                throw new InvalidOperationException("Stack inserted the second gesture more than once.");
            SaveNativePasteScreenshot(targetHandle, "stack-keyboard-last");
            editor.Clear();
            SendChord(0x11, 0x56);
            await WaitUntilAsync(() => editor.Text == first);
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                checks = "empty normal paste, focus change, two ordered Stack pastes, held Ctrl, normal paste after close",
                chordToEditorMs = releasedControl,
                keyUpToEditorWithHeldCtrlMs = heldControl
            }, new JsonSerializerOptions { WriteIndented = true }));
        }
        finally
        {
            otherTarget.Close();
            target.Close();
            if (app is not null)
            {
                using (app)
                {
                    if (!app.HasExited) app.Kill();
                    await app.WaitForExitAsync();
                }
            }
            Clipboard.Clear();
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    private static async Task VerifyStackFocusChangeAsync(TextBox original, TextBox other, Window target,
        Window otherTarget, IntPtr stack, string newest)
    {
        const string sentinel = "Clipboard must remain untouched";
        var data = new DataObject();
        data.SetText(sentinel);
        data.SetData("Pasto.Windows.OwnWrite", "1");
        Clipboard.SetDataObject(data, copy: true);
        var originalHandle = new WindowInteropHelper(target).Handle;
        var otherHandle = new WindowInteropHelper(otherTarget).EnsureHandle();
        var dpi = NativeMethods.GetDpiForWindow(stack);
        bool StackHeight(int height) => NativeMethods.GetWindowRect(stack, out var bounds) &&
            Math.Abs((bounds.Bottom - bounds.Top) * 96.0 / dpi - height) <= 1;
        other.Text = "other|after";
        other.CaretIndex = "other|".Length;
        async Task FocusAsync(Window window, TextBox editor, IntPtr hwnd)
        {
            if (!window.IsVisible) window.Show();
            window.Activate();
            editor.Focus();
            await WaitUntilAsync(() => NativeMethods.GetForegroundWindow() == hwnd && editor.IsKeyboardFocused);
        }

        SaveNativePasteScreenshot(originalHandle, "stack-focus-before");
        await WaitUntilAsync(() => OpenClipboard(originalHandle));
        try
        {
            SendChord(0x11, 0x56);
            await Task.Delay(20);
            SendChord(0x11, 0x56);
            await Task.Delay(20);
            await FocusAsync(otherTarget, other, otherHandle);
            await Task.Delay(30);
            await FocusAsync(target, original, originalHandle);
        }
        finally { CloseClipboard(); }

        await Task.Delay(250);
        Require(original.Text == "before|after" && other.Text == "other|after" && StackHeight(120) &&
            Clipboard.GetText() == sentinel, "焦点切出再切回后，旧请求未写剪贴板、插入或消费队列");
        SaveNativePasteScreenshot(originalHandle, "stack-focus-returned");
        await FocusAsync(otherTarget, other, otherHandle);
        var newPaste = Stopwatch.StartNew();
        SendChord(0x11, 0x56);
        await WaitUntilAsync(() => other.Text == "other|" + newest + "after");
        var newPasteMs = newPaste.Elapsed.TotalMilliseconds;
        await WaitUntilAsync(() => StackHeight(76));
        Require(original.Text == "before|after" && other.IsKeyboardFocused, "新按键仅向新的前台文本框派发");
        SaveNativePasteScreenshot(otherHandle, "stack-focus-fresh");
        Console.WriteLine(JsonSerializer.Serialize(new { newTargetChordToEditorMs = newPasteMs }));
    }

    private static async Task VerifyRapidStackPasteAsync(TextBox editor, IntPtr target, IntPtr stack, string first, string second)
    {
        var changes = new List<(string Text, long Time)>();
        void TextChanged(object? sender, TextChangedEventArgs args)
        {
            changes.Add((editor.Text, Stopwatch.GetTimestamp()));
            if (changes.Count == 1) SaveScreenshot(editor, "stack-burst-first");
        }
        SaveNativePasteScreenshot(target, "stack-burst-before");
        editor.TextChanged += TextChanged;
        long released;
        try
        {
            await WaitUntilAsync(() => OpenClipboard(target));
            try
            {
                SendStackKeys(NativeMethods.Key(0x11, false), NativeMethods.Key(0x56, false), NativeMethods.Key(0x56, true));
                await Task.Delay(12);
                SendStackKeys(NativeMethods.Key(0x56, false), NativeMethods.Key(0x56, true), NativeMethods.Key(0x11, true));
                await Task.Delay(65);
                Require(changes.Count == 0, "两次按键都在剪贴板仍被占用时提交");
            }
            finally
            {
                released = Stopwatch.GetTimestamp();
                CloseClipboard();
                SendStackKeys(NativeMethods.Key(0x11, true), NativeMethods.Key(0x56, true));
            }
            await WaitUntilAsync(() => !NativeMethods.IsWindow(stack) && changes.Count >= 2);
            Require(changes.Select(change => change.Text).SequenceEqual(["before|" + second + "after", "before|" + second + first + "after"]) &&
                editor.IsKeyboardFocused, "连续两次 Ctrl+V 按队首顺序分别插入原光标一次");
            SaveNativePasteScreenshot(target, "stack-burst-final");
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                clipboardReleaseToFirstMs = Stopwatch.GetElapsedTime(released, changes[0].Time).TotalMilliseconds,
                firstToSecondMs = Stopwatch.GetElapsedTime(changes[0].Time, changes[1].Time).TotalMilliseconds
            }));
        }
        finally { editor.TextChanged -= TextChanged; }
    }

    private static async Task VerifyStackRowReservationAsync(TextBox editor, IntPtr target, IntPtr stack,
        string settings, string middle, string newest)
    {
        var changes = new List<(string Text, long Time)>();
        void OnTextChanged(object? sender, TextChangedEventArgs args) => changes.Add((editor.Text, Stopwatch.GetTimestamp()));
        editor.TextChanged += OnTextChanged;
        try
        {
            SaveNativePasteScreenshot(stack, "stack-reservation-before", requireForeground: false);
            await WaitUntilAsync(() => OpenClipboard(target));
            long released;
            try
            {
                SendChord(0x11, 0x56);
                await Task.Delay(20);
                SendChord(0x11, 0x56);
                await Task.Delay(20);
                Require(NativeMethods.GetWindowRect(stack, out var bounds), "可以定位 Stack 的反转按钮");
                var scale = NativeMethods.GetDpiForWindow(stack) / 96.0;
                ClickScreen(new Point(bounds.Right - 16 * scale, bounds.Top + 16 * scale));
                await WaitUntilAsync(() => WindowsPreferences.Read(settings).StackReversed);
                Require(changes.Count == 0 && NativeMethods.GetForegroundWindow() == target && editor.IsKeyboardFocused,
                    "两次按键发生在队列反转前，剪贴板仍被占用且编辑器保有焦点");
            }
            finally
            {
                released = Stopwatch.GetTimestamp();
                CloseClipboard();
            }
            await WaitUntilAsync(() => changes.Count >= 2 && NativeMethods.GetWindowRect(stack, out var bounds) &&
                Math.Abs((bounds.Bottom - bounds.Top) * 96.0 / NativeMethods.GetDpiForWindow(stack) - 76) <= 1);
            Require(changes.Select(change => change.Text).SequenceEqual(
                ["before|" + newest + "after", "before|" + newest + middle + "after"]),
                "反转后两次请求依然粘贴各自绑定的行");
            SaveNativePasteScreenshot(stack, "stack-reservation-remaining", requireForeground: false);
            SaveNativePasteScreenshot(target, "stack-reservation-result");
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                clipboardReleaseToFirstMs = Stopwatch.GetElapsedTime(released, changes[0].Time).TotalMilliseconds,
                firstToSecondMs = Stopwatch.GetElapsedTime(changes[0].Time, changes[1].Time).TotalMilliseconds
            }));
        }
        finally { editor.TextChanged -= OnTextChanged; }
    }

    private static async Task VerifyStackFileRowsAsync(IntPtr stack, string directory)
    {
        const string fileName = "归档报告 2026-11.txt";
        const string title = "归档资料";
        var source = Path.Combine(directory, new string('p', Math.Max(16, 174 - directory.Length)));
        Directory.CreateDirectory(source);
        var first = Path.Combine(source, fileName);
        var second = Path.Combine(source, "清单.txt");
        File.WriteAllText(first, "Stack file caption fixture");
        File.WriteAllText(second, "Stack second file fixture");
        Require(first.Length > 160, "剪贴板路径覆盖原先的摘要截断位置");

        async Task<double> CaptureAsync(StringCollection paths, string caption, int height, string image, int copies = 1)
        {
            var clock = Stopwatch.StartNew();
            Clipboard.SetFileDropList(paths);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            while (!await Task.Run(() =>
            {
                var matchesHeight = NativeMethods.GetWindowRect(stack, out var bounds) &&
                    Math.Abs((bounds.Bottom - bounds.Top) * 96.0 / NativeMethods.GetDpiForWindow(stack) - height) <= 1;
                return matchesHeight && AutomationElement.FromHandle(stack).FindAll(TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.NameProperty, caption)).Count == copies;
            }, timeout.Token))
                await Task.Delay(20, timeout.Token);
            var ready = clock.Elapsed.TotalMilliseconds;
            await Task.Delay(175, timeout.Token);
            SaveNativePasteScreenshot(stack, image, requireForeground: false);
            return ready;
        }

        var single = await CaptureAsync(new StringCollection { first }, fileName, 76, "stack-file-rows-single");
        var multiple = await CaptureAsync(new StringCollection { first, second }, "2 个文件", 120, "stack-file-rows-multiple");
        await using var profile = new ClipboardRepository(directory);
        var group = (await profile.SearchAsync("", kind: ClipboardKind.Files)).Items.Single(item => item.FileCount == 2);
        Require(await profile.RenameCardAsync(group.Id, null, title), "已保存的多文件卡片可以改名");
        var repeated = await CaptureAsync(new StringCollection { first, second }, title, 164, "stack-file-rows-renamed", copies: 2);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            singleFileClipboardToLabelMs = single,
            multipleFilesClipboardToLabelMs = multiple,
            renamedFilesClipboardToLabelMs = repeated
        }));
    }

    private static async Task VerifyStackScrollingAsync(TextBox editor, IntPtr target, IntPtr stack, string directory)
    {
        const int count = 30;
        const int height = 44;
        const double topInset = 10;
        const double maxOffset = (count - 10) * height + topInset;
        const uint mouseWheel = 0x0800;
        var wheelLines = SystemParameters.WheelScrollLines;
        Require(wheelLines != 0, "滚轮测试环境启用垂直滚动");
        var viewport = new PropertyCondition(AutomationElement.AutomationIdProperty, "StackScrollViewport");
        var newest = $"Stack {count:D2}";
        await using (var profile = new ClipboardRepository(directory))
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            for (var index = 1; index <= count; index++)
            {
                var text = $"Stack {index:D2}";
                Clipboard.SetText(text);
                while (!(await profile.SearchAsync(text, limit: 1, cancellationToken: timeout.Token)).Items
                    .Any(entry => entry.Preview == text))
                    await Task.Delay(12, timeout.Token);
            }
        }

        async Task WaitForViewAsync(double percent, string firstRow)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var condition = new PropertyCondition(AutomationElement.NameProperty, firstRow);
            while (!await Task.Run(() =>
            {
                var window = AutomationElement.FromHandle(stack);
                var view = window.FindFirst(TreeScope.Descendants, viewport);
                var row = window.FindFirst(TreeScope.Descendants, condition);
                return view?.TryGetCurrentPattern(ScrollPattern.Pattern, out var current) == true &&
                    current is ScrollPattern scroll && scroll.Current.VerticallyScrollable &&
                    Math.Abs(scroll.Current.VerticalScrollPercent - percent) <= 0.15 &&
                    row is not null &&
                    (percent != 100 || Math.Abs(scroll.Current.VerticalViewSize - 440 / (440 + maxOffset) * 100) <= 0.19);
            }, timeout.Token))
                await Task.Delay(12, timeout.Token);
        }

        await WaitForViewAsync(0, newest);
        Require(NativeMethods.GetWindowRect(stack, out var bounds), "长队列浮层存在");
        var scale = NativeMethods.GetDpiForWindow(stack) / 96.0;
        Require(Math.Abs((bounds.Bottom - bounds.Top) / scale - 472) <= 1, "Stack 高度限制为标题栏和十行");
        SaveNativePasteScreenshot(stack, "stack-scroll-top", requireForeground: false);

        Require(SetCursorPos(bounds.Left + (int)(80 * scale), bounds.Top + (int)(74 * scale)), "定位 Stack 滚轮输入");
        var wheel = Stopwatch.StartNew();
        SendWheel(mouseWheel, -7);
        SendWheel(mouseWheel, -8);
        var lineDistance = wheelLines < 0 ? 440 : wheelLines * (double)height;
        var fineOffset = Math.Min(maxOffset, lineDistance / 8.0);
        var expectedRow = $"Stack {count - (int)(Math.Max(0, fineOffset - topInset) / height):D2}";
        await WaitForViewAsync(fineOffset / maxOffset * 100, expectedRow);
        var wheelMs = wheel.Elapsed.TotalMilliseconds;
        SaveNativePasteScreenshot(stack, "stack-scroll-fine", requireForeground: false);

        SendWheel(mouseWheel, -3000);
        await WaitForViewAsync(100, "Stack 01");
        Require(NativeMethods.GetForegroundWindow() == target && editor.IsKeyboardFocused, "滚动不抢占原编辑器焦点");
        SaveNativePasteScreenshot(stack, "stack-scroll-end", requireForeground: false);

        editor.Text = "before|after";
        editor.CaretIndex = "before|".Length;
        var paste = Stopwatch.StartNew();
        SendChord(0x11, 0x56);
        await WaitUntilAsync(() => editor.Text == "before|" + newest + "after");
        var pasteMs = paste.Elapsed.TotalMilliseconds;
        await WaitForViewAsync(0, $"Stack {count - 1:D2}");
        Require(editor.IsKeyboardFocused && NativeMethods.GetForegroundWindow() == target, "快捷粘贴后原编辑器保有焦点");
        await Task.Delay(175);
        SaveNativePasteScreenshot(stack, "stack-scroll-paste-head", requireForeground: false);
        SaveNativePasteScreenshot(target, "stack-scroll-paste-target");
        Console.WriteLine(JsonSerializer.Serialize(new { fineWheelOffsetObservedMs = wheelMs, chordToEditorObservedMs = pasteMs }));
    }

    private static async Task VerifyStackReverseWithSaveAsync(TextBox editor, IntPtr target, IntPtr stack, string settings,
        string older, string newer)
    {
        var oldText = new PropertyCondition(AutomationElement.NameProperty, older);
        var newText = new PropertyCondition(AutomationElement.NameProperty, newer);
        async Task WaitForOrderAsync(bool reversed)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            while (!await Task.Run(() =>
            {
                var window = AutomationElement.FromHandle(stack);
                var oldRow = window.FindFirst(TreeScope.Descendants, oldText);
                var newRow = window.FindFirst(TreeScope.Descendants, newText);
                if (oldRow is null || newRow is null) return false;
                var oldBounds = oldRow.Current.BoundingRectangle;
                var newBounds = newRow.Current.BoundingRectangle;
                return !oldBounds.IsEmpty && !newBounds.IsEmpty && oldBounds.Top != newBounds.Top &&
                    (oldBounds.Top < newBounds.Top) == reversed;
            }, timeout.Token))
                await Task.Delay(12, timeout.Token);
        }

        Require(NativeMethods.GetWindowRect(stack, out var bounds), "反转测试能定位 Stack 浮层");
        var scale = NativeMethods.GetDpiForWindow(stack) / 96.0;
        void ClickReverse() => ClickScreen(new Point(bounds.Right - 16 * scale, bounds.Top + 16 * scale));

        await WaitForOrderAsync(false);
        SaveNativePasteScreenshot(stack, "stack-reverse-before", requireForeground: false);
        var clock = Stopwatch.StartNew();
        using (File.Open(settings, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            clock.Restart();
            ClickReverse();
            await WaitForOrderAsync(true);
            clock.Stop();
            Require(!WindowsPreferences.Read(settings).StackReversed, "设置文件仍受占用时可先完成可见反转");
            SaveNativePasteScreenshot(stack, "stack-reverse-reversed", requireForeground: false);
        }

        ClickReverse();
        await WaitForOrderAsync(false);
        ClickReverse();
        await WaitForOrderAsync(true);
        await WaitUntilAsync(() => WindowsPreferences.Read(settings).StackReversed);
        ClickReverse();
        await WaitForOrderAsync(false);
        await WaitUntilAsync(() => !WindowsPreferences.Read(settings).StackReversed);
        Require(editor.IsKeyboardFocused && NativeMethods.GetForegroundWindow() == target,
            "写入失败及恢复后原编辑器仍保有焦点");
        SaveNativePasteScreenshot(stack, "stack-reverse-restored", requireForeground: false);
        Console.WriteLine(JsonSerializer.Serialize(new { lockedClickToVisibleMs = clock.Elapsed.TotalMilliseconds }));
    }

    private static void SendStackKeys(params NativeMethods.Input[] inputs)
    {
        if (NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeMethods.Input>()) != inputs.Length)
            throw new InvalidOperationException("Could not send the Stack shortcut.");
    }

    [DllImport("user32.dll", EntryPoint = "FindWindowW", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindTopLevelWindow(string? type, string title);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool OpenClipboard(IntPtr window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseClipboard();
}
