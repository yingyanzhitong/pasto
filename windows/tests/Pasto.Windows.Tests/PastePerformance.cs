using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms.Integration;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Pasto.Core;
using Pasto.Windows;
using Forms = System.Windows.Forms;

internal static partial class Program
{
    private enum PasteProbe { Latency, Formats, KeyboardDestination, NativeEdit, PressRelease, PressCapture, QuickPasteRelease }

    private static async Task RunPasteProbeAsync(string executable, PasteProbe probe)
    {
        var samples = probe == PasteProbe.Latency ? 100 : 2;
        var verifyPlainText = probe == PasteProbe.Formats;
        var verifyNativeEdit = probe == PasteProbe.NativeEdit;
        var verifyCapture = probe == PasteProbe.PressCapture;
        var verifyRelease = probe is PasteProbe.PressRelease or PasteProbe.PressCapture;
        var verifyQuickRelease = probe == PasteProbe.QuickPasteRelease;
        var restoreNumLock = verifyQuickRelease && !Keyboard.IsKeyToggled(Key.NumLock);
        const string prefix = "before|";
        const string suffix = "after";
        const string pastedText = "QA second card";
        const string otherText = "QA first card must not paste";
        var expected = prefix + pastedText + suffix;
        var directory = Path.Combine(Path.GetTempPath(), "pasto-paste-performance-" + Guid.NewGuid().ToString("N"));
        var editor = new TextBox { Margin = new Thickness(8) };
        var otherEditor = new TextBox { Margin = new Thickness(8), Text = otherText };
        var editors = new StackPanel();
        editors.Children.Add(editor);
        editors.Children.Add(otherEditor);
        Forms.TextBox? nativeEditor = null;
        Forms.TextBox? nativeOtherEditor = null;
        WindowsFormsHost? nativeHost = null;
        if (verifyNativeEdit)
        {
            nativeEditor = new Forms.TextBox { Dock = Forms.DockStyle.Fill };
            nativeOtherEditor = new Forms.TextBox { Dock = Forms.DockStyle.Fill, Text = otherText };
            var layout = new Forms.TableLayoutPanel { RowCount = 2, ColumnCount = 1, Padding = new Forms.Padding(8) };
            layout.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Absolute, 29));
            layout.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Absolute, 29));
            layout.Controls.Add(nativeEditor, 0, 0);
            layout.Controls.Add(nativeOtherEditor, 0, 1);
            nativeHost = new WindowsFormsHost { Child = layout };
        }
        var target = new Window
        {
            Title = verifyNativeEdit ? "Pasto native editor paste test" : "Pasto paste performance target",
            Width = 460, Height = 160, Left = 48, Top = 48, Content = (FrameworkElement?)nativeHost ?? editors
        };
        string EditorText() => nativeEditor?.Text ?? editor.Text;
        string OtherEditorText() => nativeOtherEditor?.Text ?? otherEditor.Text;
        Process? app = null;
        try
        {
            if (restoreNumLock) SendChord(0x90);
            await using var repository = new ClipboardRepository(directory);
            var pasteFormats = new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(pastedText) };
            if (verifyPlainText)
                pasteFormats[DataFormats.Rtf] = Encoding.UTF8.GetBytes(@"{\rtf1\ansi\b QA second card}");
            var pastedId = await repository.SaveAsync(new(ClipboardKind.Text, pastedText, "测试应用", pasteFormats));
            var otherId = await repository.SaveAsync(new(ClipboardKind.Text, otherText, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(otherText) }));
            if (probe == PasteProbe.KeyboardDestination)
            {
                new WindowsPreferences { PasteToActiveApp = false }.Save(Path.Combine(directory, "settings.json"));
                Clipboard.Clear();
            }
            target.Show();
            var targetHandle = new WindowInteropHelper(target).Handle;
            var targetThread = NativeMethods.GetWindowThreadProcessId(targetHandle, out _);
            bool OriginalEditorHasFocus() => NativeMethods.GetForegroundWindow() == targetHandle &&
                (nativeEditor is null ? editor.IsKeyboardFocusWithin :
                    PasteTarget.ReadFocus(targetHandle, targetThread) == nativeEditor.Handle);
            var start = new ProcessStartInfo(Path.GetFullPath(executable)) { UseShellExecute = false };
            start.ArgumentList.Add("--data-dir");
            start.ArgumentList.Add(directory);
            app = Process.Start(start) ?? throw new InvalidOperationException("Pasto did not start.");
            if (!await Task.Run(() => app.WaitForInputIdle(10_000)))
                throw new InvalidOperationException("Pasto did not start processing window messages.");
            var appId = app.Id;
            bool IsAppWindow(IntPtr window) => window != IntPtr.Zero &&
                NativeMethods.GetWindowThreadProcessId(window, out var process) != 0 && process == appId;
            IntPtr ForegroundPanel()
            {
                var foreground = NativeMethods.GetForegroundWindow();
                return IsAppWindow(foreground) ? foreground : IntPtr.Zero;
            }

            var timings = new double[samples];
            var pressTimings = new double[samples];
            var clipboardTimings = new double[samples];
            var activationTimings = new List<(double ReleaseToActivation, double ActivationToText)>();
            using var storageLock = verifyNativeEdit ? PanelStorageMutex(directory) : null;
            for (var index = 0; index < samples; index++)
            {
                // A successful copy or paste promotes its card. Wait for that write before
                // restoring the fixture so the next open still displays the target second.
                if (index != 0)
                {
                    await WaitUntilAsync(async () =>
                        (await repository.SearchAsync("", limit: 2)).Items.Select(item => item.Id)
                            .SequenceEqual([pastedId, otherId]));
                    await repository.MoveItemsToHistoryAsync([otherId]);
                }
                if (!(await repository.SearchAsync("", limit: 2)).Items.Select(item => item.Id)
                    .SequenceEqual([otherId, pastedId]))
                    throw new InvalidOperationException($"Could not restore the test card order for sample {index + 1}.");

                target.Activate();
                if (nativeEditor is { } native)
                {
                    native.Text = prefix + (index == 0 ? "" : "replace me") + suffix;
                    native.Focus();
                    native.Select(prefix.Length, index == 0 ? 0 : "replace me".Length);
                }
                else
                {
                    editor.Text = prefix + suffix;
                    editor.CaretIndex = prefix.Length;
                    editor.Focus();
                }
                if (!OriginalEditorHasFocus())
                    throw new InvalidOperationException("The original editor has no focus before opening Pasto.");
                if (verifyNativeEdit)
                    SaveNativePasteScreenshot(targetHandle, index == 0 ? "native-paste-caret-before" : "native-paste-selection-before");

                // A first hotkey can arrive before the tray app has registered it.
                var open = Stopwatch.StartNew();
                IntPtr panel;
                var attempts = 0;
                do
                {
                    if (app.HasExited) throw new InvalidOperationException("Pasto exited before opening.");
                    attempts++;
                    var sentAt = Stopwatch.GetTimestamp();
                    SendChord(0x10, 0x12, 0x56);
                    await Task.Delay(210);
                    panel = ForegroundPanel();
                    while (panel == IntPtr.Zero && Stopwatch.GetElapsedTime(sentAt) < TimeSpan.FromMilliseconds(700))
                    {
                        await Task.Delay(25);
                        panel = ForegroundPanel();
                    }
                    if (panel != IntPtr.Zero) break;

                    var nativePanel = FindTopLevelWindow(null, "Pasto · Windows 开发版");
                    var created = IsAppWindow(nativePanel);
                    var visible = created && IsWindowVisible(nativePanel);
                    if (visible || index != 0 || open.Elapsed > TimeSpan.FromSeconds(10))
                        throw new InvalidOperationException(
                            $"The Pasto hotkey did not give the panel foreground. Attempt={attempts}, HWND exists={created}, visible={visible}, original editor focused={OriginalEditorHasFocus()}.");
                } while (true);

                await Task.Delay(60);
                if (!NativeMethods.GetWindowRect(panel, out var bounds))
                    throw new InvalidOperationException("The Pasto panel is missing.");
                var scale = NativeMethods.GetDpiForWindow(panel) / 96.0;
                // The caret probe uses the body. In the selection probe the first title click
                // opens editing, and the second press must still send the original content.
                var card = verifyNativeEdit && index == 1
                    ? new Point(bounds.Left + 300 * scale, bounds.Top + 81 * scale)
                    : new Point(bounds.Left + 392 * scale, bounds.Top + 165 * scale);
                if (card.X >= bounds.Right || card.Y >= bounds.Bottom)
                    throw new InvalidOperationException("The desktop is too small to display the second card.");

                if (probe == PasteProbe.KeyboardDestination)
                {
                    ClickScreen(card);
                    if (index == 0)
                    {
                        SendChord(0x0d);
                        await WaitUntilAsync(() => NativeMethods.GetForegroundWindow() != panel && Clipboard.GetText() == pastedText);
                        await Task.Delay(220);
                        if (editor.Text != prefix + suffix || otherEditor.Text != otherText)
                            throw new InvalidOperationException("Enter inserted text with the destination set to the clipboard.");
                        SaveScreenshot(target, "keyboard-paste-clipboard-only");
                        continue;
                    }
                }

                var arrived = new TaskCompletionSource<long>(TaskCreationOptions.RunContinuationsAsynchronously);
                void Receive(object? _, EventArgs args) => arrived.TrySetResult(Stopwatch.GetTimestamp());
                var activated = 0L;
                void ObserveActivation(object? _, EventArgs args) => activated = Stopwatch.GetTimestamp();
                var plainText = verifyPlainText && index == 1;
                target.Activated += ObserveActivation;
                if (nativeEditor is null) editor.TextChanged += Receive;
                else nativeEditor.TextChanged += Receive;
                var storageLocked = false;
                try
                {
                    if (storageLock is not null)
                    {
                        await WaitUntilAsync(() => storageLock.WaitOne(0));
                        storageLocked = true;
                    }
                    long pressed;
                    long released;
                    if (probe == PasteProbe.KeyboardDestination)
                    {
                        pressed = released = Stopwatch.GetTimestamp();
                        SendChord(0x11, 0x56);
                    }
                    else if (verifyQuickRelease)
                    {
                        ushort digit = index == 0 ? (ushort)0x32 : (ushort)0x62; // Row 2 and NumPad 2.
                        var heldState = index == 0 ? "quick-paste-row-held" : "quick-paste-numpad-held";
                        var beforeSequence = NativeMethods.GetClipboardSequenceNumber();
                        pressed = Stopwatch.GetTimestamp();
                        try
                        {
                            SendKeyState((0x11, false), (digit, false));
                            await WaitUntilAsync(() => NativeMethods.GetClipboardSequenceNumber() != beforeSequence);
                            var preparedSequence = NativeMethods.GetClipboardSequenceNumber();
                            SendKeyState((digit, false));
                            await Task.Delay(55);
                            SendKeyState((0x11, true), (digit, false));
                            await Task.Delay(100);
                            if (NativeMethods.GetClipboardSequenceNumber() != preparedSequence || Clipboard.GetText() != pastedText ||
                                NativeMethods.GetForegroundWindow() != panel || arrived.Task.IsCompleted || EditorText() != prefix + suffix)
                                throw new InvalidOperationException("A held or repeated quick-paste digit restarted the action or handed off focus early.");
                            SaveNativePasteScreenshot(panel, heldState);
                            released = Stopwatch.GetTimestamp();
                        }
                        finally { SendKeyState((digit, true), (0x11, true)); }
                    }
                    else
                    {
                        if (plainText) SetShift(released: false);
                        ClickScreen(card);
                        await Task.Delay(65);
                        var originalSequence = verifyRelease ? NativeMethods.GetClipboardSequenceNumber() : 0;
                        pressed = Stopwatch.GetTimestamp();
                        mouse_event(0x0002, 0, 0, 0, IntPtr.Zero);
                        try
                        {
                            if (verifyRelease)
                            {
                                await WaitUntilAsync(() => NativeMethods.GetClipboardSequenceNumber() != originalSequence);
                                clipboardTimings[index] = Stopwatch.GetElapsedTime(pressed).TotalMilliseconds;
                                if (EditorText() != prefix + suffix || NativeMethods.GetForegroundWindow() != panel || arrived.Task.IsCompleted)
                                    throw new InvalidOperationException("Holding the second press must leave focus and the target text alone.");
                                if (verifyCapture && !OwnsMouseCapture(panel))
                                    throw new InvalidOperationException("The panel does not own capture for the held double-click.");
                                if (index == 0)
                                {
                                    var outside = verifyCapture ? target.PointToScreen(new Point(24, 12))
                                        : new Point(bounds.Left + 24 * scale, bounds.Top + 12 * scale);
                                    if (verifyCapture && outside.X >= bounds.Left && outside.X < bounds.Right &&
                                        outside.Y >= bounds.Top && outside.Y < bounds.Bottom)
                                        throw new InvalidOperationException("The external release point is within the panel.");
                                    if (!SetCursorPos((int)outside.X, (int)outside.Y))
                                        throw new InvalidOperationException("Could not leave the card before releasing.");
                                    await Task.Delay(40);
                                    if (verifyCapture)
                                    {
                                        if (!OwnsMouseCapture(panel) || arrived.Task.IsCompleted || !NativeMethods.IsPrimaryMouseButtonDown())
                                            throw new InvalidOperationException("Leaving the panel ended the gesture before the primary button was released.");
                                        SaveNativePasteScreenshot(panel, "double-click-capture-held-panel");
                                    }
                                }
                            }
                            released = Stopwatch.GetTimestamp();
                        }
                        finally { mouse_event(0x0004, 0, 0, 0, IntPtr.Zero); }
                        if (plainText) SetShift(released: true);
                    }
                    var received = await arrived.Task.WaitAsync(TimeSpan.FromSeconds(3));
                    var focused = OriginalEditorHasFocus();
                    if (EditorText() != expected || OtherEditorText() != otherText || !focused)
                    {
                        if (verifyNativeEdit)
                            SaveNativePasteScreenshot(targetHandle, index == 0 ? "native-paste-caret-failed" :
                                "native-paste-selection-failed", requireForeground: false);
                        throw new InvalidOperationException($"Paste sample {index + 1} expected {expected}, received {EditorText()}. " +
                            $"Other editor text: {OtherEditorText()}. Original editor focused: {focused}.");
                    }
                    if (verifyCapture && OwnsMouseCapture(panel))
                        throw new InvalidOperationException("Mouse capture was not released after pasting.");
                    timings[index] = Stopwatch.GetElapsedTime(released, received).TotalMilliseconds;
                    pressTimings[index] = Stopwatch.GetElapsedTime(pressed, received).TotalMilliseconds;
                    if (activated >= released && activated <= received)
                        activationTimings.Add((Stopwatch.GetElapsedTime(released, activated).TotalMilliseconds,
                            Stopwatch.GetElapsedTime(activated, received).TotalMilliseconds));
                    if (verifyPlainText)
                    {
                        var hasRtf = Clipboard.GetDataObject()?.GetDataPresent(DataFormats.Rtf, autoConvert: false) == true;
                        if (hasRtf == plainText)
                            throw new InvalidOperationException("The clipboard RTF format does not match the paste gesture.");
                        SaveScreenshot(target, plainText ? "double-click-plain-target" : "double-click-rich-target");
                    }
                }
                finally
                {
                    if (storageLocked) storageLock!.ReleaseMutex();
                    target.Activated -= ObserveActivation;
                    if (nativeEditor is null) editor.TextChanged -= Receive;
                    else nativeEditor.TextChanged -= Receive;
                    if (plainText && (NativeMethods.GetAsyncKeyState(0x10) & 0x8000) != 0)
                        SetShift(released: true);
                }
                await Task.Delay(220);
                if (EditorText() != expected || OtherEditorText() != otherText)
                    throw new InvalidOperationException("The paste inserted additional text or changed the other editor.");
                if (verifyNativeEdit)
                    SaveNativePasteScreenshot(targetHandle, index == 0 ? "native-paste-caret-after" : "native-paste-selection-after");
                if (verifyCapture) SaveScreenshot(target,
                    index == 0 ? "double-click-capture-outside-target" : "double-click-capture-inside-target");
                else if (verifyRelease) SaveScreenshot(target,
                    index == 0 ? "double-click-moved-after-press-pasted" : "double-click-held-release-pasted");
                if (verifyQuickRelease) SaveNativePasteScreenshot(targetHandle,
                    index == 0 ? "quick-paste-row-target" : "quick-paste-numpad-target");
            }

            if (probe == PasteProbe.KeyboardDestination)
            {
                SaveScreenshot(target, "keyboard-paste-original-caret");
                Console.WriteLine("PASS Enter copied to the clipboard and Ctrl+V pasted the selected card at the original caret once.");
                return;
            }
            if (verifyPlainText)
            {
                Console.WriteLine("PASS ordinary double-click retained RTF and Shift+double-click removed RTF. Both reached the original caret once.");
                return;
            }
            if (verifyNativeEdit)
            {
                Console.WriteLine("PASS double-click reached the original caret and selection exactly once while the history writer lock was held, with the unrelated control unchanged.");
                Console.WriteLine(FormattableString.Invariant(
                    $"Release to native editor text changed (caret/selection): {timings[0]:F2}/{timings[1]:F2} ms."));
                return;
            }
            if (verifyRelease)
            {
                Console.WriteLine(FormattableString.Invariant(
                    $"PASS Second press committed the clipboard while held ({clipboardTimings[0]:F2}/{clipboardTimings[1]:F2} ms). Both releases pasted once at the original caret ({timings[0]:F2}/{timings[1]:F2} ms)."));
                if (verifyCapture)
                    Console.WriteLine(JsonSerializer.Serialize(new
                    {
                        activationSamples = activationTimings.Count,
                        releaseToTextMs = timings,
                        releaseToActivationMs = activationTimings.Select(sample => sample.ReleaseToActivation),
                        activationToTextMs = activationTimings.Select(sample => sample.ActivationToText)
                    }));
                return;
            }
            if (verifyQuickRelease)
            {
                Console.WriteLine(FormattableString.Invariant(
                    $"PASS Row and keypad quick paste inserted one item after digit release at the original caret ({timings[0]:F2}/{timings[1]:F2} ms)."));
                return;
            }
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                renderTier = RenderCapability.Tier >> 16,
                remoteSession = SystemParameters.IsRemoteSession,
                endpoint = "second mouse-up injection to TextChanged in the original editor",
                secondCardPaste = Summarize(timings),
                pressToOriginalEditorText = Summarize(pressTimings),
                activationSamples = activationTimings.Count,
                releaseToOriginalWindowActivated = activationTimings.Count == 0 ? null :
                    Summarize(activationTimings.Select(sample => sample.ReleaseToActivation)),
                originalWindowActivatedToEditorText = activationTimings.Count == 0 ? null :
                    Summarize(activationTimings.Select(sample => sample.ActivationToText)),
                samplesMs = timings.Select(value => Math.Round(value, 2)).ToArray()
            }, new JsonSerializerOptions { WriteIndented = true }));
        }
        finally
        {
            if (restoreNumLock && Keyboard.IsKeyToggled(Key.NumLock)) SendChord(0x90);
            target.Close();
            nativeHost?.Dispose();
            if (app is not null)
            {
                using (app)
                {
                    if (!app.HasExited) app.Kill();
                    await app.WaitForExitAsync();
                }
            }
            Clipboard.Clear();
            for (var attempt = 0; Directory.Exists(directory); attempt++)
            {
                try { Directory.Delete(directory, recursive: true); break; }
                catch (IOException error) when (attempt < 10 && (error.HResult & 0xFFFF) is 32 or 33)
                {
                    // A Windows file handle may outlive process exit briefly.
                    await Task.Delay(100);
                }
            }
        }
    }

    private static bool OwnsMouseCapture(IntPtr window)
    {
        var thread = NativeMethods.GetWindowThreadProcessId(window, out _);
        var info = new NativeMethods.GuiThreadInfo { Size = Marshal.SizeOf<NativeMethods.GuiThreadInfo>() };
        return thread != 0 && NativeMethods.GetGUIThreadInfo(thread, ref info) &&
            (info.Capture == window || info.Capture != IntPtr.Zero && NativeMethods.IsChild(window, info.Capture));
    }

    private static void SaveNativePasteScreenshot(IntPtr window, string name, bool requireForeground = true)
    {
        var directory = Environment.GetEnvironmentVariable("PASTO_SCREENSHOT_DIR");
        if (string.IsNullOrWhiteSpace(directory) || requireForeground && NativeMethods.GetForegroundWindow() != window ||
            !NativeMethods.GetWindowRect(window, out var bounds)) return;
        Directory.CreateDirectory(directory);
        var size = new System.Drawing.Size(bounds.Right - bounds.Left, bounds.Bottom - bounds.Top);
        using var image = new System.Drawing.Bitmap(size.Width, size.Height);
        using var graphics = System.Drawing.Graphics.FromImage(image);
        graphics.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, size);
        image.Save(Path.Combine(directory, name + ".png"), System.Drawing.Imaging.ImageFormat.Png);
    }

    private static void SetShift(bool released)
    {
        if (NativeMethods.SendInput(1, [NativeMethods.Key(0x10, released)], Marshal.SizeOf<NativeMethods.Input>()) != 1)
            throw new InvalidOperationException("Could not send the Shift key.");
    }

    private static void SendKeyState(params (ushort Code, bool Released)[] keys)
    {
        var inputs = keys.Select(key => NativeMethods.Key(key.Code, key.Released)).ToArray();
        if (NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeMethods.Input>()) != inputs.Length)
            throw new InvalidOperationException("Could not send the quick-paste test key state.");
    }
}
