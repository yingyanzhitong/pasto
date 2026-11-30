using System.Runtime.InteropServices;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Data.Sqlite;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    [STAThread]
    private static int Main(string[] arguments)
    {
        if (!OperatingSystem.IsWindows()) return 1;
        var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var result = 1;
        application.Startup += async (_, _) =>
        {
            try
            {
                if (arguments is ["--performance"]) await RunPanelPerformanceAsync();
                else if (arguments is ["--performance-mixed-media"]) await RunPanelPerformanceAsync(mixedMedia: true);
                else if (arguments is ["--performance-mixed-media", "--page-visual-cache"])
                    await RunPanelPerformanceAsync(mixedMedia: true, pageVisualCache: true);
                else if (arguments is ["--performance-mixed-media", "--native-backdrop"])
                    await RunPanelPerformanceAsync(mixedMedia: true, nativeBackdrop: true);
                else if (arguments is ["--verify-panel-backdrop"]) await RunPanelBackdropEvidenceAsync();
                else if (arguments is ["--verify-panel-backdrop", "--baseline"]) await RunPanelBackdropEvidenceAsync(expectContinuous: false);
                else if (arguments is ["--verify-panel-backdrop", "--native-comparison"]) await RunPanelBackdropEvidenceAsync(compareNative: true);
                else if (arguments is ["--verify-panel-backdrop", "--host-brush"])
                    await RunPanelBackdropEvidenceAsync(compareNative: true, hostBrush: HostBackdropKind.Raw);
                else if (arguments is ["--verify-panel-backdrop", "--calibrated-brush"])
                    await RunPanelBackdropEvidenceAsync(compareNative: true, hostBrush: HostBackdropKind.Calibrated);
                else if (arguments is ["--verify-panel-backdrop", "--calibrated-dark-brush"])
                    await RunPanelBackdropEvidenceAsync(compareNative: true, hostBrush: HostBackdropKind.Calibrated, darkTheme: true);
                else if (arguments is ["--verify-panel-backdrop", "--calibrated-lifecycle"])
                    await RunPanelBackdropEvidenceAsync(verifyCalibratedLifecycle: true);
                else if (arguments is ["--verify-shell-appearance-pair"]) await RunPanelBackdropEvidenceAsync(verifyAppearancePair: true);
                else if (arguments is ["--verify-panel-instant-toggle"]) await VerifyPanelInstantToggleAsync();
                else if (arguments is ["--verify-global-hotkey-priority"]) await VerifyGlobalHotkeyPriorityAsync(application);
                else if (arguments is ["--startup-performance"]) await RunStartupPerformanceAsync(application);
                else if (arguments is ["--startup-retention-performance"]) await RunStartupPerformanceAsync(application, withRetention: true);
                else if (arguments is ["--paste-performance", var exe]) await RunPasteProbeAsync(exe, PasteProbe.Latency);
                else if (arguments is ["--verify-plain-text-paste", var plainExe]) await RunPasteProbeAsync(plainExe, PasteProbe.Formats);
                else if (arguments is ["--verify-direct-paste", var directExe]) await RunPasteProbeAsync(directExe, PasteProbe.KeyboardDestination);
                else if (arguments is ["--verify-direct-paste-busy-clipboard"]) await VerifyDirectPasteBusyClipboardAsync();
                else if (arguments is ["--verify-native-paste", var nativeExe]) await RunPasteProbeAsync(nativeExe, PasteProbe.NativeEdit);
                else if (arguments is ["--verify-paste-press-release", var gestureExe]) await RunPasteProbeAsync(gestureExe, PasteProbe.PressRelease);
                else if (arguments is ["--verify-paste-captured-release", var captureReleaseExe]) await RunPasteProbeAsync(captureReleaseExe, PasteProbe.PressCapture);
                else if (arguments is ["--verify-quick-paste-release", var quickExe]) await RunPasteProbeAsync(quickExe, PasteProbe.QuickPasteRelease);
                else if (arguments is ["--verify-quick-paste-selection"]) await VerifyQuickPasteSelectionAsync();
                else if (arguments is ["--verify-saved-link-name"]) await VerifySavedLinkNameAsync();
                else if (arguments is ["--verify-saved-link-artwork"]) await VerifySavedLinkArtworkAsync();
                else if (arguments is ["--verify-search-read-failure"]) await VerifySearchReadFailureAsync();
                else if (arguments is ["--verify-search-suggestion-handoff"]) await VerifySearchSuggestionHandoffAsync();
                else if (arguments is ["--verify-preview-text-counts"]) await VerifyPreviewTextCountsAsync();
                else if (arguments is ["--verify-long-text-preview"]) await VerifyLongTextPreviewAsync();
                else if (arguments is ["--verify-preview-text-menu"]) await VerifyPreviewTextMenuAsync();
                else if (arguments is ["--verify-preview-selection-share"]) await VerifyPreviewSelectionShareAsync();
                else if (arguments is ["--verify-preview-speech"]) await VerifyPreviewSpeechAsync();
                else if (arguments is ["--verify-preview-lookup"]) await VerifyPreviewLookupAsync();
                else if (arguments is ["--verify-preview-translation"]) await VerifyPreviewTranslationAsync();
                else if (arguments is ["--verify-preview-spelling"]) await VerifyPreviewSpellingAsync();
                else if (arguments is ["--verify-preview-spelling-panel"]) await VerifyPreviewSpellingPanelAsync();
                else if (arguments is ["--verify-preview-spelling-language"]) await VerifyPreviewSpellingPanelAsync(verifyLanguage: true);
                else if (arguments is ["--verify-group-wheel"]) await VerifyGroupWheelAsync();
                else if (arguments is ["--verify-group-wheel-handoff"]) await VerifyGroupWheelAsync(verifyHandoff: true);
                else if (arguments is ["--verify-capture-page-changes"]) await VerifyCapturePageChangesAsync();
                else if (arguments is ["--verify-group-page-switch"]) await VerifyGroupPageSwitchAsync();
                else if (arguments is ["--verify-card-shortcut-hints"]) await VerifyCardShortcutHintsAsync();
                else if (arguments is ["--verify-stack-paste", var stackExe]) await RunStackPasteAsync(stackExe);
                else if (arguments is ["--verify-stack-burst", var burstExe]) await RunStackPasteAsync(burstExe, StackPasteProbe.Burst);
                else if (arguments is ["--verify-stack-focus", var focusExe]) await RunStackPasteAsync(focusExe, StackPasteProbe.FocusChange);
                else if (arguments is ["--verify-stack-reservation", var reservationExe]) await RunStackPasteAsync(reservationExe, StackPasteProbe.RowReservation);
                else if (arguments is ["--verify-stack-file-rows", var fileRowsExe]) await RunStackPasteAsync(fileRowsExe, StackPasteProbe.FileRows);
                else if (arguments is ["--verify-stack-scroll", var stackScrollExe]) await RunStackPasteAsync(stackScrollExe, StackPasteProbe.Scroll);
                else if (arguments is ["--verify-stack-reverse-with-save", var stackReverseExe]) await RunStackPasteAsync(stackReverseExe, StackPasteProbe.ReverseWithSave);
                else if (arguments is ["--verify-preview-share"]) await VerifyPreviewSharingAsync();
                else if (arguments is ["--verify-preview-share-sheet"]) await VerifyPreviewShareSheetAsync();
                else if (arguments is ["--verify-file-reveal"]) await VerifyExplorerRevealAsync();
                else if (arguments is ["--verify-file-card-captions"]) await RunFileCardCaptionEvidenceAsync();
                else if (arguments is ["--verify-file-preview-size"]) await RunFilePreviewSizeEvidenceAsync();
                else if (arguments is ["--verify-file-preview-art"]) await RunFilePreviewArtEvidenceAsync();
                else if (arguments is ["--verify-pdf-preview"]) await RunPdfPreviewEvidenceAsync();
                else if (arguments is ["--verify-settings-shortcut-availability"]) await VerifySettingsShortcutAvailabilityAsync();
                else if (arguments is ["--verify-settings-shortcut-save"]) await VerifySettingsShortcutSaveAsync(application);
                else if (arguments is ["--verify-settings-shortcut-recording"]) await VerifySettingsShortcutRecordingAsync();
                else if (arguments is ["--verify-settings-shortcut-layout"]) await VerifySettingsShortcutLayoutAsync();
                else if (arguments is ["--verify-settings-shortcut-punctuation"]) await VerifySettingsShortcutPunctuationAsync();
                else if (arguments is ["--verify-settings-retention"]) await VerifySettingsRetentionAsync();
                else if (arguments is ["--verify-settings-mcp"]) await VerifySettingsMcpAsync();
                else if (arguments is ["--verify-settings-privacy-save"]) await VerifyPrivacySaveAsync(application);
                else if (arguments is ["--verify-settings-exclusion-save"]) await VerifyPrivacySaveAsync(application, exclusionList: true);
                else if (arguments is ["--verify-panel-resize"]) await VerifyPanelResizeAsync(application);
                else if (arguments is ["--verify-panel-resize", "--calibrated-backdrop"])
                    await VerifyPanelResizeAsync(application, calibrated: true);
                else if (arguments is ["--verify-card-menu"]) await VerifyCardMenuAsync();
                else if (arguments is ["--verify-copy-feedback"]) await VerifyCopyFeedbackAsync(application);
                else if (arguments is ["--verify-capture-source-icon"]) await VerifyCaptureSourceIconAsync(application);
                else if (arguments is ["--verify-source-icon-rebind"]) await VerifySourceIconRebindAsync();
                else if (arguments is ["--verify-image-capture-queue"]) await VerifyImageCaptureQueueAsync(application);
                else if (arguments is ["--verify-image-transfer-queue"]) await VerifyImageTransferQueueAsync();
                else if (arguments is ["--verify-panel-copy-supersession"]) await VerifyPanelCopySupersessionAsync(application);
                else if (arguments is ["--verify-panel-paste-reopen"]) await VerifyPasteReopenAsync(application);
                else if (arguments is ["--verify-paste-superseded-focus"]) await VerifyPasteReopenAsync(application, PendingPasteScenario.NewCopy);
                else if (arguments is ["--verify-paste-dismiss", "escape"]) await VerifyPasteReopenAsync(application, PendingPasteScenario.Escape);
                else if (arguments is ["--verify-paste-dismiss", "toggle"]) await VerifyPasteReopenAsync(application, PendingPasteScenario.Toggle);
                else if (arguments is ["--verify-rtf-only-capture"]) await VerifyRtfOnlyCaptureAsync(application);
                else if (arguments is ["--verify-rich-card-body"]) await VerifyRichCardBodyAsync();
                else if (arguments is ["--verify-text-card-length"]) await VerifyTextCardLengthAsync();
                else if (arguments is ["--verify-primary-panel", var scenario]) await VerifyPrimaryPanelAsync(scenario);
                else if (arguments is ["--verify-closed-panel-capture"]) await VerifyClosedPanelCaptureAsync(application);
                else if (arguments is ["--verify-automatic-retention"]) await VerifyAutomaticRetentionAsync(application);
                else if (arguments is ["--verify-history-clear-settings"]) await VerifyHistoryClearSettingsAsync(application);
                else if (arguments is ["--verify-more-menu"]) await VerifyMoreMenuAsync(application);
                else if (arguments is ["--verify-stack-occurrences"]) await VerifyStackOccurrencesAsync();
                else if (arguments is ["--verify-stack-viewport"]) await VerifyStackViewportAsync();
                else if (arguments is ["--verify-stack-placement"]) await VerifyStackPlacementAsync(application);
                else if (arguments is ["--external-drop-target", var directory]) await ReceiveExternalDropAsync(directory);
                else if (arguments is ["--reopen-paste-target", var targetDirectory]) await RunReopenPasteTargetAsync(targetDirectory);
                else if (arguments.Length == 0) await RunAsync();
                else throw new ArgumentException("Optional arguments: --performance, --verify-panel-backdrop, --startup-performance, --paste-performance <Pasto.exe>, --verify-plain-text-paste <Pasto.exe>, --verify-direct-paste <Pasto.exe>, --verify-native-paste <Pasto.exe>, --verify-paste-press-release <Pasto.exe>, --verify-stack-paste <Pasto.exe>, --verify-preview-share, --verify-preview-share-sheet, --verify-file-reveal, --verify-file-preview-size, --verify-file-preview-art, --verify-file-card-captions, --verify-pdf-preview, --verify-settings-shortcut-availability, --verify-settings-shortcut-layout, --verify-settings-shortcut-punctuation, --verify-settings-retention, --verify-primary-panel <group-name|group-keys|tab-shades|group-color|group-menu|group-palette|group-recolor|group-drop|history-drop|history-drop-retention|preview-membership|motion>, --verify-closed-panel-capture, --verify-automatic-retention, or --verify-history-clear-settings");
                result = 0;
            }
            catch (Exception exception) { Console.Error.WriteLine(exception); }
            finally { application.Shutdown(); }
        };
        application.Run();
        return result;
    }

    private static async Task RunAsync()
    {
        Console.OutputEncoding = Encoding.UTF8;
        // This harness writes synthetic clipboard data. Run in a dedicated Windows test session.
        var directory = Path.Combine(Path.GetTempPath(), "pasto-windows-test-" + Guid.NewGuid().ToString("N"));
        var captures = Channel.CreateUnbounded<(ClipboardSnapshot Snapshot, ClipboardSource Source)>();
        async Task<ClipboardCapture> ReadCapturedFixtureAsync()
        {
            var (snapshot, source) = await captures.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
            return snapshot.Encode(source.Name);
        }
        var clipboard = new ClipboardService();
        PanelWindow? panel = null;
        var checks = 0;
        void Check(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException(name);
            checks++;
            Console.WriteLine("PASS " + name);
        }
        try
        {
            await using var repository = new ClipboardRepository(directory);
            clipboard.Captured += (snapshot, source) => captures.Writer.TryWrite((snapshot, source));
            await clipboard.StartAsync();
            Check(Marshal.SizeOf<NativeMethods.Input>() == 40, "x64 SendInput ABI");
            var opened = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var stackOpened = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var shortcutWindow = new HwndSource(new HwndSourceParameters("Pasto QA shortcuts") { ParentWindow = new IntPtr(-3) });
            using var shortcuts = new GlobalShortcuts(shortcutWindow, () => opened.TrySetResult(), () => stackOpened.TrySetResult());
            shortcuts.Apply(new());
            var hotkey = new[]
            {
                NativeMethods.Key(0x10, false), NativeMethods.Key(0x12, false), NativeMethods.Key(0x56, false),
                NativeMethods.Key(0x56, true), NativeMethods.Key(0x12, true), NativeMethods.Key(0x10, true)
            };
            try
            {
                Check(NativeMethods.SendInput((uint)hotkey.Length, hotkey, Marshal.SizeOf<NativeMethods.Input>()) == hotkey.Length,
                    "发送 Shift+Alt+V 合成输入");
                await opened.Task.WaitAsync(TimeSpan.FromSeconds(5));
                Check(opened.Task.IsCompletedSuccessfully, "Shift+Alt+V 实际触发全局快捷键");
            }
            finally
            {
                var release = new[] { NativeMethods.Key(0x56, true), NativeMethods.Key(0x12, true), NativeMethods.Key(0x10, true) };
                NativeMethods.SendInput((uint)release.Length, release, Marshal.SizeOf<NativeMethods.Input>());
            }
            SendChord(0x10, 0x12, 0x43);
            await stackOpened.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Check(stackOpened.Task.IsCompletedSuccessfully, "Shift+Alt+C 实际触发全局 Stack 快捷键");
            var changed = new ShortcutPreferences { History = new(ModifierKeys.Control | ModifierKeys.Shift, Key.F9) };
            shortcuts.Apply(changed);
            opened = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var replacement = new[]
            {
                NativeMethods.Key(0x11, false), NativeMethods.Key(0x10, false), NativeMethods.Key(0x78, false),
                NativeMethods.Key(0x78, true), NativeMethods.Key(0x10, true), NativeMethods.Key(0x11, true)
            };
            try
            {
                NativeMethods.SendInput((uint)replacement.Length, replacement, Marshal.SizeOf<NativeMethods.Input>());
                await opened.Task.WaitAsync(TimeSpan.FromSeconds(5));
                Check(opened.Task.IsCompletedSuccessfully, "修改后实际触发 Ctrl+Shift+F9 全局快捷键");
            }
            finally
            {
                var release = new[] { NativeMethods.Key(0x78, true), NativeMethods.Key(0x10, true), NativeMethods.Key(0x11, true) };
                NativeMethods.SendInput((uint)release.Length, release, Marshal.SizeOf<NativeMethods.Input>());
            }
            var bareFunctionKey = new KeyChord(ModifierKeys.None, Key.F9);
            Check(bareFunctionKey.IsValid && bareFunctionKey.Label == "F9" &&
                !new KeyChord(ModifierKeys.None, Key.V).IsValid, "功能键可以单独录入，普通字母仍需修饰键");
            shortcuts.Apply(changed with { History = bareFunctionKey });
            opened = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            SendChord(0x78);
            await opened.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Check(opened.Task.IsCompletedSuccessfully, "单独按 F9 实际触发全局快捷键");
            shortcuts.Apply(changed);

            var reserved = new KeyChord[]
            {
                new(ModifierKeys.Control, Key.V), new(ModifierKeys.Control, Key.G), new(ModifierKeys.Control, Key.O),
                new(ModifierKeys.Control, Key.R), new(ModifierKeys.Control | ModifierKeys.Shift, Key.A),
                new(ModifierKeys.Control | ModifierKeys.Shift, Key.Down), new(ModifierKeys.Shift, Key.Right),
                new(ModifierKeys.Shift, Key.End), new(ModifierKeys.Control | ModifierKeys.Alt, Key.C),
                new(ModifierKeys.Shift, Key.D1)
            };
            var customizedModifiers = new ShortcutPreferences { QuickPaste = ModifierKeys.Shift, PlainText = ModifierKeys.Alt };
            Check(reserved.All(chord => (customizedModifiers with { NextGroup = chord }).ValidationError() is not null),
                "面板内建及随修饰键设置变化的操作会拒绝冲突");
            var legacySettingsPath = Path.Combine(directory, "legacy-shortcut-settings.json");
            var legacy = new WindowsPreferences
            {
                PlaySounds = true,
                Shortcuts = customizedModifiers with { History = reserved[0], NextGroup = reserved[6],
                    Stack = new(ModifierKeys.Control, Key.F10), PreviousGroup = new(ModifierKeys.Control, Key.F8) }
            };
            legacy.Save(legacySettingsPath);
            var restored = WindowsPreferences.Read(legacySettingsPath);
            Check(restored.PlaySounds && restored.Shortcuts == (legacy.Shortcuts with { History = null, NextGroup = null }),
                "读取旧配置只停用面板冲突组合，保留其余快捷键与设置");

            Clipboard.SetText("Pasto Windows 合成剪贴板记录");
            var text = await ReadCapturedFixtureAsync();
            Check(text.Text == "Pasto Windows 合成剪贴板记录", "系统剪贴板通知与 STA 采集");
            var textId = await repository.SaveAsync(text);
            await clipboard.WriteAsync(await repository.ReadFormatsAsync(textId));
            Check(Clipboard.GetText() == text.Text, "文本格式写回");
            await Task.Delay(150);
            Check(!captures.Reader.TryRead(out _), "应用写回抑制采集");

            clipboard.UpdatePreferences(new WindowsPreferences { CapturePaused = true });
            Clipboard.SetText("暂停期间的合成记录");
            await Task.Delay(150);
            Check(!captures.Reader.TryRead(out _), "暂停采集");
            var deadline = DateTimeOffset.UtcNow.AddSeconds(1);
            var timed = new WindowsPreferences { CapturePaused = true, CapturePauseUntil = deadline };
            timed.Save(legacySettingsPath);
            var reloadedPause = WindowsPreferences.Read(legacySettingsPath);
            Check(reloadedPause.CapturePauseUntil == deadline && reloadedPause.IsCapturePaused(deadline.AddTicks(-1)) &&
                !reloadedPause.IsCapturePaused(deadline), "暂停截止时间持久化，到期立即恢复");
            clipboard.UpdatePreferences(reloadedPause);
            Clipboard.SetText("限时暂停期间的合成记录");
            await Task.Delay(150);
            Check(!captures.Reader.TryRead(out _), "限时暂停停止采集");
            while (DateTimeOffset.UtcNow <= deadline) await Task.Delay(10);
            Clipboard.SetText("限时暂停恢复后的合成记录");
            var resumed = await ReadCapturedFixtureAsync();
            Check(resumed.Text == "限时暂停恢复后的合成记录", "到期后仅采集新的剪贴板通知");
            clipboard.UpdatePreferences(new WindowsPreferences());

            var bitmap = BitmapSource.Create(2, 2, 96, 96, PixelFormats.Bgra32, null,
                new byte[] { 0, 0, 255, 255, 0, 255, 0, 255, 255, 0, 0, 255, 0, 0, 0, 255 }, 8);
            Clipboard.SetImage(bitmap);
            var image = await ReadCapturedFixtureAsync();
            Check(image.Kind == ClipboardKind.Image && image.Thumbnail is { Length: > 0 }, "标准图片采集与缩略图");
            var imageId = await repository.SaveAsync(image);
            await clipboard.WriteAsync(await repository.ReadFormatsAsync(imageId));
            Check(Clipboard.GetImage() is { PixelWidth: 2, PixelHeight: 2 }, "图片恢复");
            await Task.Delay(150);

            var file = Path.Combine(directory, "合成文件.txt");
            await File.WriteAllTextAsync(file, "Synthetic data");
            var data = new DataObject();
            data.SetFileDropList(new System.Collections.Specialized.StringCollection { file });
            Clipboard.SetDataObject(data, true);
            var files = await ReadCapturedFixtureAsync();
            Check(files.Kind == ClipboardKind.Files, "文件路径采集");
            var fileId = await repository.SaveAsync(files);
            await clipboard.WriteAsync(await repository.ReadFormatsAsync(fileId));
            Check(Clipboard.GetFileDropList().Contains(file), "文件路径恢复");

            for (var index = 0; index < 60; index++)
            {
                var content = $"较早页样本 {index:D4}";
                await repository.SaveAsync(new(ClipboardKind.Text, content, "测试应用",
                    new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(content) }));
            }
            for (var index = 0; index < 125; index++)
            {
                var content = $"虚拟卡片合成记录 {index:D4}";
                await repository.SaveAsync(new(ClipboardKind.Text, content, "测试应用",
                    new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(content) }));
            }
            await repository.SaveAsync(files);
            await repository.SaveAsync(new(ClipboardKind.Link, "https://example.com/pasto", "未知应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes("https://example.com/pasto") }));
            var appPath = Path.Combine(AppContext.BaseDirectory, "Pasto.exe");
            using var appIcon = System.Drawing.Icon.ExtractAssociatedIcon(appPath);
            Check(appIcon is not null, "应用程序可读取真实可执行文件图标");
            var iconBitmap = Imaging.CreateBitmapSourceFromHIcon(appIcon!.Handle, Int32Rect.Empty, BitmapSizeOptions.FromWidthAndHeight(64, 64));
            var pngEncoder = new PngBitmapEncoder();
            pngEncoder.Frames.Add(BitmapFrame.Create(iconBitmap));
            using var iconStream = new MemoryStream();
            pngEncoder.Save(iconStream);
            await repository.SaveAsync(image with { Source = "Pasto", SourceIcon = iconStream.ToArray() });
            panel = new PanelWindow(repository);
            var list = (ListBox)panel.FindName("_cards");
            var listChanges = (System.Collections.Specialized.INotifyCollectionChanged)list.Items;
            var initialChanges = 0;
            void TrackInitialChanges(object? _, System.Collections.Specialized.NotifyCollectionChangedEventArgs e) => initialChanges++;
            listChanges.CollectionChanged += TrackInitialChanges;
            panel.PrepareFirstOpen();
            await WaitUntilAsync(() => list.Items.Count == 60);
            listChanges.CollectionChanged -= TrackInitialChanges;
            Check(initialChanges == 1, "首屏以一次集合更新绑定全部卡片");
            var preparedItems = list.ItemsSource;
            Check(!panel.IsVisible, "窗口隐藏时预读首屏");
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            Check(ReferenceEquals(preparedItems, list.ItemsSource), "首次打开立即使用预读卡片");
            (ClipboardEntry Entry, CardUse Use, bool PlainText)? action = null;
            panel.UseRequested += (entries, use, plainText, _) =>
                action = entries.Count == 1 ? (entries[0], use, plainText) : null;
            var slide = (TranslateTransform)((FrameworkElement)panel.Content).RenderTransform;
            await WaitUntilAsync(() => IsIntermediateMotion(panel, slide));
            Check(panel.IsPanelOpen && panel.IsPanelSlideActive, "打开面板时内容从底部滑入");
            SaveMotionScreenshot(panel, "interactions-sliding-in");
            await WaitUntilAsync(() => list.Items.Count == 60);
            await Task.Delay(180); // Capture the settled 150 ms reveal, not an animation frame.
            panel.UpdateLayout();
            var panelSurface = Descendants<Border>(panel).Single(border => border.Name == "PanelSurface");
            Check(HasContinuousPanelClip(panelSurface), "面板内容与遮罩按 26 点连续圆角裁剪");
            var history = Descendants<Button>(panel).Single(button => button.Name == "HistoryTab");
            var historySurface = (Border)history.Template.FindName("Surface", history);
            Check(history.ActualWidth == 78 && history.ActualHeight == 28 && historySurface.CornerRadius.TopLeft == 14
                && historySurface.Background is SolidColorBrush { Color.A: 0x1A }, "剪贴板标签尺寸与选中底色对齐");
            var toolbarButtons = Descendants<Button>(panel);
            var searchTool = toolbarButtons.Single(button => button.Name == "SearchButton");
            var createTool = toolbarButtons.Single(button => button.Name == "CreateGroupButton");
            var moreTool = toolbarButtons.Single(button => button.Name == "MenuButton");
            var historyCenter = history.TranslatePoint(new Point(history.ActualWidth / 2, 0), panel).X;
            Check(searchTool.ActualHeight == 32 && createTool.ActualHeight == 32
                && moreTool.ActualHeight == 44
                && Math.Abs(historyCenter - searchTool.TranslatePoint(new Point(16, 0), panel).X - 90) <= 2
                && Math.Abs(createTool.TranslatePoint(new Point(16, 0), panel).X - historyCenter - 70) <= 1,
                "工具栏按钮按 macOS 尺寸及间距排列");
            Check(createTool.Content is System.Windows.Shapes.Path { StrokeThickness: 1.6, StrokeEndLineCap: PenLineCap.Round } plus &&
                plus.Data.Bounds == new Rect(4, 4, 12, 12) &&
                moreTool.Content is System.Windows.Shapes.Path { Data: GeometryGroup { IsFrozen: true } dots } &&
                dots.Bounds == new Rect(0, 0, 15.5, 3) && dots.Children.Count == 3,
                "加号端点圆润，更多菜单使用固定大小的三个圆点");
            var virtualPanel = Descendants<VirtualizingStackPanel>(list).Single();
            Check(virtualPanel.Orientation == Orientation.Horizontal, "横向虚拟面板");
            var realized = Enumerable.Range(0, list.Items.Count).Count(index => list.ItemContainerGenerator.ContainerFromIndex(index) is not null);
            Check(realized > 0 && realized < 30, "只创建可视区域附近的卡片");
            Check(list.SelectedIndex == 0 && ((CardSlot)list.SelectedItem).Entry.Kind == ClipboardKind.Image, "默认选中最新图片");
            await WaitUntilAsync(() => Descendants<SourceIconView>((ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0))
                .Any(icon => icon.Name == "SourceIcon" && icon.Bitmap is not null));
            Check(((CardSlot)list.SelectedItem).Entry.SourceIconPath is not null, "真实图标与来源标记渲染成功");
            var firstCard = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0);
            var cardSurface = Descendants<Border>(firstCard).Single(border => border.Name == "CardSurface");
            var sizeBadge = Descendants<Border>(firstCard).Single(border => border.Name == "SizeBadge");
            Check(cardSurface.CornerRadius.TopLeft == 16 && cardSurface.Clip is StreamGeometry { IsFrozen: true } corners &&
                !corners.FillContains(new Point(12, .6), .001, ToleranceType.Absolute) &&
                corners.FillContains(new Point(12, .85), .001, ToleranceType.Absolute) &&
                sizeBadge.ActualHeight == 19 && sizeBadge.CornerRadius.TopLeft == 4,
                "卡片内容使用 macOS 的连续圆角，图片尺寸底牌保留原样式");
            var sourceIcon = Descendants<SourceIconView>(firstCard).Single(icon => icon.Name == "SourceIcon");
            var imageThumbnail = Descendants<CardThumbnailView>(firstCard).Single();
            await WaitUntilAsync(() => imageThumbnail.Bitmap is BitmapSource);
            Check(sourceIcon.Bitmap is BitmapSource { PixelWidth: 64, PixelHeight: 64, IsFrozen: true } &&
                imageThumbnail.Bitmap is BitmapSource { PixelWidth: 2, PixelHeight: 2, IsFrozen: true },
                "小图片和应用图标以原生像素解码，绘制时再缩放");
            var originalPanelSelection = list.SelectedItem;
            var originalPanelItems = list.ItemsSource;
            var appearanceBackdrop = (Border)panel.FindName("PanelBackground");
            var darkPanelFrame = await MeasureFrameAsync(() => panel.ApplyPanelAppearance(true), () =>
                cardSurface.Background is SolidColorBrush { Color.R: 20 } &&
                appearanceBackdrop.Background is SolidColorBrush { Color: { R: 44, A: 235 } });
            Check(ReferenceEquals(originalPanelSelection, list.SelectedItem) && ReferenceEquals(originalPanelItems, list.ItemsSource) &&
                ReferenceEquals(firstCard, list.ItemContainerGenerator.ContainerFromIndex(0)) &&
                historySurface.Background is SolidColorBrush { Color: { R: 255, A: 0x25 } }, "深色切换复用卡片、保留选区并更新标签底色");
            Console.WriteLine(FormattableString.Invariant($"Panel theme switch to prepared WPF frame: {darkPanelFrame:F2} ms"));
            SaveScreenshot(panel, "panel-dark-history");
            panel.SetTransparencyEffects(false);
            Check(appearanceBackdrop.Background is SolidColorBrush { Color: { R: 44, A: 255 } }, "深色下关闭透明效果只改变背景不透明度");
            SaveScreenshot(panel, "panel-dark-solid");
            panel.SetTransparencyEffects(true);
            panel.ApplyPanelAppearance(false);
            Check(cardSurface.Background is SolidColorBrush { Color.R: 255 } && ReferenceEquals(originalPanelSelection, list.SelectedItem),
                "切回浅色后卡片背景还原，选区保留");
            var tallThumbnailPath = Path.Combine(directory, "头像缩略图.png");
            var tallBitmap = BitmapSource.Create(125, 500, 96, 96, PixelFormats.Bgra32, null,
                new byte[125 * 500 * 4], 125 * 4);
            var tallEncoder = new PngBitmapEncoder();
            tallEncoder.Frames.Add(BitmapFrame.Create(tallBitmap));
            using (var output = File.Create(tallThumbnailPath)) tallEncoder.Save(output);
            using (var recycle = new CancellationTokenSource())
            {
                var firstRequest = ThumbnailView.LoadAsync(tallThumbnailPath, recycle.Token);
                var retainedRequest = ThumbnailView.LoadAsync(tallThumbnailPath, CancellationToken.None);
                recycle.Cancel();
                try { await firstRequest; }
                catch (OperationCanceledException) { }
                var tallPreview = await retainedRequest;
                Check(tallPreview is { PixelWidth: 90, PixelHeight: 360, IsFrozen: true } &&
                    ReferenceEquals(tallPreview, await ThumbnailView.LoadAsync(tallThumbnailPath, CancellationToken.None)),
                    "并发缩略图按较长边缩放，回收一个容器后另一个仍可获得同一冻结位图");
            }
            var header = Descendants<Border>(firstCard).Single(border => border.Name == "CardHeader");
            var origin = sourceIcon.TranslatePoint(new Point(0, 0), header);
            Check(Math.Abs(sourceIcon.ActualWidth - 62) < 0.6 && Math.Abs(sourceIcon.ActualHeight - 48) < 0.6 && sourceIcon.ClipToBounds
                && Math.Abs(origin.X + sourceIcon.ActualWidth - header.ActualWidth) < 0.6 && Math.Abs(origin.Y) < 0.6
                && SourceIconView.IconBounds(new Size(62, 48)) == new Rect(0, -14, 76, 76),
                "常规来源图标贴齐右缘，并裁进 48 点卡头");
            var unknownCard = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(1);
            Check(Descendants<SourceIconView>(unknownCard).Single(icon => icon.Name == "SourceIcon").Visibility == Visibility.Collapsed,
                "未知来源不占用图标位置");
            var firstShadow = (Grid)firstCard.Template.FindName("CardShadowSurface", firstCard);
            var secondShadow = (Grid)unknownCard.Template.FindName("CardShadowSurface", unknownCard);
            Check(firstShadow.Background is ImageBrush { IsFrozen: true } &&
                ReferenceEquals(firstShadow.Background, secondShadow.Background) &&
                ReferenceEquals(cardSurface.Clip, Descendants<Border>(unknownCard).Single(border => border.Name == "CardSurface").Clip),
                "同尺寸可见卡片共享静态阴影和冻结的裁剪路径");
            var hoverPoint = unknownCard.PointToScreen(new Point(unknownCard.ActualWidth / 2, unknownCard.ActualHeight / 2));
            Check(SetCursorPos((int)hoverPoint.X, (int)hoverPoint.Y), "鼠标移到未选中的卡片");
            await WaitUntilAsync(() => unknownCard.IsMouseOver);
            var primaryOutline = (CardOutline)firstCard.Template.FindName("Selection", firstCard);
            var hoverOutline = (CardOutline)unknownCard.Template.FindName("Selection", unknownCard);
            Check(firstCard.IsSelected && !unknownCard.IsSelected &&
                primaryOutline.BorderThickness == new Thickness(4) &&
                primaryOutline.CornerRadius.TopLeft == 20 &&
                primaryOutline.BorderBrush is SolidColorBrush activeOutline && activeOutline.Color == Color.FromRgb(0, 122, 255) &&
                hoverOutline.BorderBrush is SolidColorBrush { Color.A: 0 }, "只在选中卡片绘制 4 点宽的连续外轮廓");
            SaveScreenshot(panel, "cards-selection-hover");
            await WaitUntilAsync(() => Descendants<FileCardPreview>(panel).Any(view =>
                view.IsVisible && view.Content is Border { Child: TextBlock { Text: "Synthetic data" } }));
            Check(Descendants<Grid>(panel).Any(view => view.Name == "LinkCompass" && view.IsVisible),
                "链接卡显示指南针，文本文件卡读取本地页面内容");
            Check(Descendants<TextBlock>(panel).Any(view => view.IsVisible && view.Text == "example.com/pasto") &&
                Descendants<TextBlock>(panel).Any(view => view.IsVisible && view.Text == "1 个文件") &&
                Descendants<FileCardCaption>(panel).Any(view => view.IsVisible && view.DisplayedText.EndsWith("合成文件.txt", StringComparison.Ordinal)),
                "链接显示路径，文件标题显示数量，文件卡保留文件名");
            Check(!Descendants<TextBlock>(firstCard).Any(view => view.Name == "PreviewText") &&
                !Descendants<FileCardPreview>(firstCard).Any() &&
                !Descendants<Border>(unknownCard).Any(view => view.Name == "ImageBody") &&
                !Descendants<FileCardPreview>(unknownCard).Any(),
                "图片和链接卡只创建各自的正文控件");
            SaveScreenshot(panel, "file-link-previews");
            SaveScreenshot(panel, "history");
            Check(CardThumbnailView.ImageBounds(new Size(160, 150), new Size(2, 2)) == new Rect(0, -5, 160, 160) &&
                CardThumbnailView.ImageBounds(new Size(160, 150), new Size(2, 1)) == new Rect(0, 35, 160, 80),
                "接近卡片比例的图片铺满，宽图按比例完整显示");
            panel.PreferredPanelHeight = PanelWindow.MinimumPanelHeight;
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            await WaitUntilAsync(() => panel.CardSide < 200 && slide.Y == 0);
            panel.UpdateLayout();
            IEnumerable<ListBoxItem> VisibleCards() => Descendants<ListBoxItem>(list).Where(row => row.IsVisible);
            ListBoxItem FindMediaCard(ClipboardKind kind) => VisibleCards().First(row =>
                row.DataContext is CardSlot slot && slot.Entry.Kind == kind);
            static ContentPresenter MediaBody(ListBoxItem row) => Descendants<ContentPresenter>(row).Single(view => view.Name == "CardBody");
            var compactImage = FindMediaCard(ClipboardKind.Image);
            var compactLink = FindMediaCard(ClipboardKind.Link);
            var compactFile = FindMediaCard(ClipboardKind.Files);
            await WaitUntilAsync(() => Descendants<CardThumbnailView>(compactImage).Single().Bitmap is not null &&
                Descendants<FileCardPreview>(compactFile).Single().Content is Border);
            Check(Grid.GetRowSpan(MediaBody(compactImage)) == 2 &&
                Descendants<Border>(compactImage).Single(border => border.Name == "SizeBadge").Visibility == Visibility.Collapsed &&
                Descendants<SourceIconView>(compactImage).Single(view => view.Name == "SourceIcon").ActualWidth == 20,
                "紧凑图片延伸到卡头，隐藏尺寸牌并缩小来源图标");
            Check(Grid.GetRowSpan(MediaBody(compactLink)) == 2 &&
                Descendants<Viewbox>(compactLink).Single(view => view.Name == "LinkCompassPlacement").Margin.Top == 10 &&
                Grid.GetRow(MediaBody(compactFile)) == 1 &&
                Descendants<Border>(compactFile).Single(border => border.Name == "CardHeader").ActualHeight == 36,
                "紧凑链接渐变位于卡头下方并下移指南针，文件正文留在 36 点卡头之下");
            SaveScreenshot(panel, "media-cards-compact");
            panel.ShowLinkPreviews = false;
            panel.UpdateLayout();
            Check(Grid.GetRow(MediaBody(compactLink)) == 1 &&
                Descendants<TextBlock>(compactLink).Any(view => view.Name == "LinkDomain" && view.Text == "https://example.com/pasto"),
                "紧凑链接关闭预览后，在卡头下显示完整网址");
            SaveScreenshot(panel, "media-cards-compact-link-off");
            panel.ShowLinkPreviews = true;
            panel.PreferredPanelHeight = PanelWindow.DefaultPanelHeight;
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            await WaitUntilAsync(() => panel.CardSide >= 200 && slide.Y == 0);
            var scroller = Descendants<ScrollViewer>(list).Single();
            var scrollSelection = list.SelectedItem;
            Check(VirtualizingPanel.GetCacheLengthUnit(list) == VirtualizationCacheLengthUnit.Item &&
                VirtualizingPanel.GetCacheLength(list).Equals(new VirtualizationCacheLength(2)),
                "视口两侧各保留两张卡片的视觉缓存");
            var wheelPoint = list.PointToScreen(new Point(120, 100));
            Check(SetCursorPos((int)wheelPoint.X, (int)wheelPoint.Y), "鼠标置于卡片列表");
            await WaitUntilAsync(() => list.IsMouseOver);
            Console.WriteLine($"Wheel lines={SystemParameters.WheelScrollLines}, scrollable={scroller.ScrollableWidth}");
            SendWheel(0x0800, -120);
            await WaitUntilAsync(() => scroller.HorizontalOffset > 0);
            Check(scroller.VerticalOffset == 0, "真实纵向滚轮映射到卡片横向浏览");
            var verticalWheelOffset = scroller.HorizontalOffset;
            SendWheel(0x1000, 120);
            await WaitUntilAsync(() => scroller.HorizontalOffset > verticalWheelOffset);
            Check(scroller.VerticalOffset == 0, "原生横向滚轮继续生效");
            SaveScreenshot(panel, "wheel-horizontal");
            scroller.ScrollToHorizontalOffset(512);
            await WaitUntilAsync(() => Math.Abs(scroller.HorizontalOffset - 512) <= 1);
            var fineStart = scroller.HorizontalOffset;
            var fineDistance = SystemParameters.WheelScrollLines < 0 ? scroller.ViewportWidth : SystemParameters.WheelScrollLines * 48d;
            SaveScreenshot(panel, "wheel-fine-before");
            SendWheel(0x1000, 1);
            await panel.Dispatcher.InvokeAsync(() => SendWheel(0x1000, 15), System.Windows.Threading.DispatcherPriority.Input);
            var fineTarget = Math.Min(scroller.ScrollableWidth, fineStart + 16 * fineDistance / 120);
            await WaitUntilAsync(() => Math.Abs(scroller.HorizontalOffset - fineTarget) <= 1);
            Check(scroller.VerticalOffset == 0, "分两次到达的细粒度滚轮输入累计到同一目标位置");
            SaveScreenshot(panel, "wheel-fine-after");
            var beforePrefetch = Math.Max(0, scroller.ScrollableWidth - Math.Max(340, scroller.ViewportWidth / 2));
            var originalSelection = list.SelectedItem;
            scroller.ScrollToHorizontalOffset(beforePrefetch);
            await WaitUntilAsync(() => list.Items.Count >= 120);
            Check(ReferenceEquals(originalSelection, list.SelectedItem) && scroller.HorizontalOffset >= beforePrefetch - 1,
                "在进入最后 300 点之前加载下一页并保留滚动位置和选择");
            var expandedSource = list.ItemsSource;
            panel.RefreshHistory();
            await Task.Delay(200);
            Check(ReferenceEquals(expandedSource, list.ItemsSource) && list.Items.Count >= 120,
                "历史未变时保留已经滚到的页");
            SaveScreenshot(panel, "page-prefetch");
            scroller.ScrollToHorizontalOffset(512);
            await WaitUntilAsync(() => scroller.HorizontalOffset > 400);
            Check(Descendants<ListBoxItem>(list).Where(card => card.DataContext is CardSlot { Entry.Kind: ClipboardKind.Text })
                .Any(card => Descendants<TextBlock>(card).Any(text => text.Name == "PreviewText" &&
                        text.Text.StartsWith("虚拟卡片合成记录", StringComparison.Ordinal)) &&
                    !Descendants<Border>(card).Any(view => view.Name is "ImageBody" or "LinkThumbnail") &&
                    !Descendants<FileCardPreview>(card).Any()), "滚动复用后的文本卡只创建文本正文");
            SaveScreenshot(panel, "14-horizontal");
            scroller.ScrollToHorizontalOffset(0);
            await WaitUntilAsync(() => scroller.HorizontalOffset == 0 && list.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem);
            Check(ReferenceEquals(scrollSelection, list.SelectedItem) && list.IsKeyboardFocusWithin,
                "来回滚动和回收卡片容器后保留同一选区和键盘焦点");
            void KeyPress(Key key) => panel.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,
                PresentationSource.FromVisual(panel)!, 0, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent });
            KeyPress(Key.Right);
            Check(list.SelectedIndex == 1 && ((CardSlot)list.SelectedItem).Entry.Kind == ClipboardKind.Link, "右方向键移到下一张卡片");
            Check(Descendants<Border>(panel).Any(item => item.Name == "LinkThumbnail" && item.IsVisible),
                "已保存链接显示预览卡片");
            panel.ShowLinkPreviews = false;
            panel.UpdateLayout();
            Check(!Descendants<Border>(panel).Any(item => item.Name == "LinkThumbnail" && item.IsVisible) &&
                Descendants<TextBlock>(panel).Any(item => item.Name == "LinkDomain" && item.Text == "https://example.com/pasto"),
                "关闭链接预览即时恢复链接文本");
            panel.ShowLinkPreviews = true;
            panel.UpdateLayout();
            Check(Descendants<Border>(panel).Any(item => item.Name == "LinkThumbnail" && item.IsVisible),
                "重新开启链接预览即时恢复指南针和链接页脚");
            SaveScreenshot(panel, "02-card-selection");
            KeyPress(Key.Left);
            Check(list.SelectedIndex == 0, "左方向键移回图片卡片");
            action = null;
            var secondCard = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(1);
            ClickScreen(secondCard.PointToScreen(new Point(secondCard.ActualWidth / 2, secondCard.ActualHeight / 2)));
            ClickScreen(secondCard.PointToScreen(new Point(secondCard.ActualWidth / 2, secondCard.ActualHeight / 2)));
            await WaitUntilAsync(() => action is not null);
            Check(action is { Use: CardUse.Paste, PlainText: false } && action.Value.Entry.Kind == ClipboardKind.Link,
                "真实双击按普通格式派发点击位置对应的卡片");
            action = null;
            var plainPoint = secondCard.PointToScreen(new Point(secondCard.ActualWidth / 4, secondCard.ActualHeight / 2));
            try
            {
                SetShift(released: false);
                await WaitUntilAsync(() => Keyboard.Modifiers == ModifierKeys.Shift);
                ClickScreen(plainPoint);
                ClickScreen(plainPoint);
                await WaitUntilAsync(() => action is not null);
                Check(action is { Use: CardUse.Paste, PlainText: true } && action.Value.Entry.Kind == ClipboardKind.Link,
                    "按住默认纯文本修饰键双击同一张卡片以纯文本派发");
                SaveScreenshot(panel, "double-click-plain-selected");
            }
            finally { SetShift(released: true); }
            await WaitUntilAsync(() => Keyboard.Modifiers == ModifierKeys.None);
            KeyPress(Key.Left);
            KeyPress(Key.Enter);
            Check(action is { Use: CardUse.Paste } && action.Value.Entry.Kind == ClipboardKind.Image, "Enter 粘贴当前选中的卡片");
            ContextMenu? OpenCardMenu() => PresentationSource.CurrentSources.OfType<HwndSource>()
                .Where(source => source.RootVisual is not null)
                .SelectMany(source => Descendants<ContextMenu>(source.RootVisual!))
                .FirstOrDefault(menu => menu.IsOpen);
            var imageCard = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0);
            ClickScreen(imageCard.PointToScreen(new Point(imageCard.ActualWidth / 2, imageCard.ActualHeight / 2)), rightButton: true);
            await WaitUntilAsync(() => OpenCardMenu() is not null);
            var imageMenu = OpenCardMenu()!;
            Check(imageMenu.Items.OfType<MenuItem>().Where(item => Equals(item.Header, "复制为纯文本") || Equals(item.Header, "以纯文本粘贴"))
                .Count(item => !item.IsEnabled) == 2, "图片右键菜单禁用两个纯文本入口");
            SaveScreenshot(imageMenu, "card-menu-image-plain-disabled");
            imageMenu.IsOpen = false;
            await WaitUntilAsync(() => OpenCardMenu() is null);
            ClickScreen(secondCard.PointToScreen(new Point(secondCard.ActualWidth / 2, secondCard.ActualHeight / 2)), rightButton: true);
            await WaitUntilAsync(() => OpenCardMenu() is not null);
            var linkMenu = OpenCardMenu()!;
            var linkActions = linkMenu.Items.OfType<MenuItem>().Take(4).ToArray();
            Check(linkActions.Select(item => (string)item.Header).SequenceEqual(["拷贝", "复制为纯文本", "粘贴", "以纯文本粘贴"]) &&
                linkActions.All(item => item.IsEnabled), "链接右键菜单按 macOS 顺序显示普通和纯文本入口");
            SaveScreenshot(linkMenu, "card-menu-link-plain-enabled");
            action = null;
            linkActions[1].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Check(action is { Use: CardUse.Copy, PlainText: true } && action.Value.Entry.Kind == ClipboardKind.Link,
                "纯文本拷贝派发实际右键卡片");
            action = null;
            linkActions[3].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Check(action is { Use: CardUse.Paste, PlainText: true } && action.Value.Entry.Kind == ClipboardKind.Link,
                "纯文本粘贴派发实际右键卡片");
            linkMenu.IsOpen = false;
            await WaitUntilAsync(() => OpenCardMenu() is null);
            secondCard.Focus();
            action = null;
            SendChord(0x11, 0x43);
            await WaitUntilAsync(() => action is not null);
            Check(action is { Use: CardUse.Copy, PlainText: false } && action.Value.Entry.Kind == ClipboardKind.Link,
                "Ctrl+C 保留所选卡片的原格式");
            action = null;
            SendChord(0x11, 0x10, 0x43);
            await WaitUntilAsync(() => action is not null);
            Check(action is { Use: CardUse.Copy, PlainText: true } && action.Value.Entry.Kind == ClipboardKind.Link,
                "Ctrl 加默认纯文本修饰键和 C 复制所选卡片的纯文本");
            action = null;
            SendChord(0x11, 0x56);
            await WaitUntilAsync(() => action is not null);
            Check(action is { Use: CardUse.DirectPaste, PlainText: false } && action.Value.Entry.Kind == ClipboardKind.Link,
                "卡片聚焦时 Ctrl+V 请求直接回贴");
            SaveScreenshot(panel, "keyboard-card-direct-paste");

            IReadOnlyList<long>? copiedSelection = null;
            var pastedSelection = new List<long>();
            var cardsAtPaste = 0;
            void CaptureSelection(IReadOnlyList<ClipboardEntry> entries, CardUse use, bool plainText, int quickPasteVirtualKey)
            {
                if (use == CardUse.Copy) copiedSelection = entries.Select(entry => entry.Id).ToArray();
                if (use == CardUse.Paste)
                {
                    cardsAtPaste = list.Items.Count;
                    pastedSelection.AddRange(entries.Select(entry => entry.Id));
                }
            }
            panel.UseRequested += CaptureSelection;
            try
            {
                KeyPress(Key.Right);
                Check(list.SelectedIndex == 2, "多选从第三张卡片开始");
                SendChord(0x10, 0x25);
                await WaitUntilAsync(() => list.SelectedItems.Count == 2);
                SendChord(0x10, 0x25);
                await WaitUntilAsync(() => list.SelectedItems.Count == 3);
                SaveScreenshot(panel, "cards-multi-selection-reverse");
                ClickScreen(secondCard.PointToScreen(new Point(secondCard.ActualWidth / 2, secondCard.ActualHeight / 2)), rightButton: true);
                await WaitUntilAsync(() => OpenCardMenu() is not null);
                Check(list.SelectedItems.Count == 3, "右键已选卡片保留范围选择");
                var multiMenu = OpenCardMenu()!;
                SaveScreenshot(multiMenu, "cards-multi-selection-menu");
                multiMenu.Items.OfType<MenuItem>().First().RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                Check(copiedSelection is not null && copiedSelection.SequenceEqual(new[] { 2, 1, 0 }
                    .Select(index => ((CardSlot)list.Items[index]).Entry.Id)), "反向范围按选择顺序派发复制");
                multiMenu.IsOpen = false;
                await WaitUntilAsync(() => OpenCardMenu() is null);
                secondCard.Focus();
                bool SelectedCardIsVisible(int index, long id)
                {
                    if (list.ItemContainerGenerator.ContainerFromIndex(index) is not ListBoxItem
                        { IsSelected: true, ActualWidth: > 0, DataContext: CardSlot slot } card || slot.Entry.Id != id)
                        return false;
                    var left = card.TranslatePoint(new Point(), list).X;
                    return left + card.ActualWidth > 0 && left < list.ActualWidth;
                }
                var endFrame = await MeasureFrameAsync(() => SendChord(0x23), () =>
                    list.Items.Count == 120 && list.SelectedIndex == list.Items.Count - 1 &&
                    SelectedCardIsVisible(list.Items.Count - 1, textId));
                Check(list.SelectedItems.Count == 1, "End 仅用末页窗口定位完整历史末尾");
                SaveScreenshot(panel, "cards-end-of-history");
                SendChord(0x25);
                await WaitUntilAsync(() => list.Items.Count == 120 && list.SelectedIndex == 118);
                var tailStart = (await repository.ReadEndPageAsync(new("", null, null)))!.StartOffset;
                var earlierStart = tailStart - 60;
                var earlierPage = await repository.SearchAsync("", offset: earlierStart);
                var beforeTail = earlierPage.Items[^2].Id;
                list.SelectedItem = list.Items[0];
                list.Focus();
                action = null;
                var backwardPageFrame = await MeasureFrameAsync(() =>
                {
                    KeyPress(Key.Left);
                    KeyPress(Key.Left);
                    KeyPress(Key.Enter);
                }, () => action is { Use: CardUse.Paste } && action.Value.Entry.Id == beforeTail &&
                    panel.CardPageStart <= tailStart - 2 && SelectedCardIsVisible(tailStart - 2 - panel.CardPageStart, beforeTail));
                Check(pastedSelection.SequenceEqual([beforeTail]), "跨上一页的两次左键都生效，Enter 只回贴第二次移动的卡片");
                Check(cardsAtPaste >= 122 && cardsAtPaste < 180, "上一页的回贴在目标卡片就绪后派发");
                SaveScreenshot(panel, "cards-keyboard-cross-page-backward");
                await WaitUntilAsync(() => panel.CardPageStart == earlierStart && list.Items.Count == 180);
                Check(list.Items.Cast<CardSlot>().Take(60).Select(slot => slot.Entry.Id)
                    .SequenceEqual(earlierPage.Items.Select(item => item.Id)), "向前分批插入后完整页面顺序正确");
                SendChord(0x24);
                await WaitUntilAsync(() => list.Items.Count == 60 && SelectedCardIsVisible(0, imageId));

                var nextPage = await repository.SearchAsync("", offset: 60);
                var afterTwoRight = nextPage.Items[1].Id;
                var rightTargetIndex = 61;
                var crossPagePreview = (Popup)panel.FindName("CardPreview");
                var crossPagePreviewBody = (ContentControl)panel.FindName("CardPreviewBody");
                list.SelectedItem = list.Items[59];
                list.Focus();
                action = null;
                pastedSelection.Clear();
                var forwardPageFrame = await MeasureFrameAsync(() =>
                {
                    KeyPress(Key.Right);
                    KeyPress(Key.Right);
                    KeyPress(Key.Space);
                    KeyPress(Key.Enter);
                }, () => action is { Use: CardUse.Paste } && action.Value.Entry.Id == afterTwoRight &&
                    SelectedCardIsVisible(rightTargetIndex, afterTwoRight));
                Check(pastedSelection.SequenceEqual([afterTwoRight]), "跨下一页的两次右键都生效，Enter 只回贴第二次移动的卡片");
                Check(cardsAtPaste >= 62 && cardsAtPaste < 120, "回贴在跨页目标可用后派发，无需等待整页");
                SaveScreenshot(panel, "cards-keyboard-cross-page-forward");
                await WaitUntilAsync(() => crossPagePreview.IsOpen && crossPagePreviewBody.Content is TextBox text &&
                    text.Text == nextPage.Items[1].Preview);
                SaveScreenshot((FrameworkElement)crossPagePreview.Child, "cards-keyboard-cross-page-preview");
                KeyPress(Key.Space);
                await WaitUntilAsync(() => !crossPagePreview.IsOpen);
                await WaitUntilAsync(() => list.Items.Count == 120);
                Check(list.Items.Cast<CardSlot>().Skip(60).Select(slot => slot.Entry.Id)
                    .SequenceEqual(nextPage.Items.Select(item => item.Id)), "余下卡片分批填完后顺序和数量正确");
                Console.WriteLine(FormattableString.Invariant(
                    $"Keyboard cross-page burst to WPF render: forward {forwardPageFrame:F2} ms, backward {backwardPageFrame:F2} ms"));
                KeyPress(Key.Home);
                await WaitUntilAsync(() => list.SelectedItems.Count == 1 && SelectedCardIsVisible(0, imageId));

                action = null;
                SendChord(0x23);
                SendChord(0x0d);
                await WaitUntilAsync(() => action is { Use: CardUse.Paste } && action.Value.Entry.Id == textId);
                Check(list.Items.Count == 120, "End 和 Enter 连续按下时只回贴实际末项");

                var shiftHomeFrame = await MeasureFrameAsync(() => SendChord(0x10, 0x24), () =>
                    list.Items.Count > 120 && list.SelectedItems.Count == list.Items.Count && SelectedCardIsVisible(0, imageId));
                Console.WriteLine(FormattableString.Invariant($"Keyboard to WPF render first sample: End {endFrame:F2} ms, Shift+Home {shiftHomeFrame:F2} ms"));
                copiedSelection = null;
                SendChord(0x11, 0x43);
                await WaitUntilAsync(() => copiedSelection is not null);
                Check(copiedSelection![0] == textId && copiedSelection[^1] == imageId,
                    "Shift+Home 从末尾扩展，复制顺序从旧到新");
                SaveScreenshot(panel, "cards-shift-home-from-end");
                SendChord(0x11, 0x26);
                await WaitUntilAsync(() => list.SelectedItems.Count == 1 && list.SelectedIndex == 0);
                Check(((CardSlot)list.SelectedItem).Entry.Id == imageId, "Ctrl+↑ 回到完整结果首项");
                SendChord(0x11, 0x28);
                await WaitUntilAsync(() => list.SelectedItem is CardSlot last && last.Entry.Id == textId);
                SendChord(0x24);
                await WaitUntilAsync(() => list.SelectedItems.Count == 1 && list.SelectedIndex == 0);
                Check(((CardSlot)list.SelectedItem).Entry.Id == imageId, "Ctrl+↓ 到达末项，Home 回到首项");
                SendChord(0x11, 0x10, 0x41);
                await WaitUntilAsync(() => list.SelectedItems.Count == 0);
                SendChord(0x11, 0x41);
                await WaitUntilAsync(() => list.SelectedItems.Count == list.Items.Count);
                Check(list.SelectedItems.Count > 60, "Ctrl+A 覆盖首屏之后的历史，Ctrl+Shift+A 清除选择");
                list.SelectedItem = list.Items[1];
                scroller.ScrollToHorizontalOffset(0);
                await WaitUntilAsync(() => scroller.HorizontalOffset == 0);
                await WaitUntilAsync(() => list.ItemContainerGenerator.ContainerFromIndex(1) is ListBoxItem);
                secondCard = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(1);
                secondCard.Focus();

                IReadOnlyDictionary<string, byte[]>[] selection =
                [
                    new Dictionary<string, byte[]> { [DataFormats.Rtf] = Encoding.ASCII.GetBytes(@"{\rtf1\ansi \b Bold}") },
                    new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes("Second") }
                ];
                var combined = ClipboardSelectionFormats.Combine(selection, textSelection: true, plainText: false);
                var document = new FlowDocument();
                var range = new TextRange(document.ContentStart, document.ContentEnd);
                using var rtf = new MemoryStream(combined[DataFormats.Rtf]);
                range.Load(rtf, DataFormats.Rtf);
                Check(Encoding.UTF8.GetString(combined[DataFormats.UnicodeText]) == "Bold\r\nSecond" &&
                    document.Blocks.FirstBlock is Paragraph paragraph && paragraph.Inlines.FirstInline?.FontWeight == FontWeights.Bold,
                    "批量富文本保留顺序和粗体，并提供同顺序的纯文本格式");
            }
            finally { panel.UseRequested -= CaptureSelection; }

            var cardPreview = (Popup)panel.FindName("CardPreview");
            var previewSurface = (FrameworkElement)cardPreview.Child;
            var previewBody = (ContentControl)panel.FindName("CardPreviewBody");
            var previewFooter = (TextBlock)panel.FindName("CardPreviewFooter");
            var sharePreviewButton = (PreviewShareButton)panel.FindName("CardPreviewShare");
            SendChord(0x20);
            await WaitUntilAsync(() => cardPreview.IsOpen && previewBody.Content is LinkPreviewView &&
                previewFooter.Text == "https://example.com/pasto");
            Check(PresentationSource.FromVisual(previewSurface) is HwndSource &&
                previewSurface.PointToScreen(new Point(0, previewSurface.ActualHeight)).Y < secondCard.PointToScreen(new Point()).Y,
                "空格打开链接预览并定位到卡片上方");
            Check(sharePreviewButton.IsEnabled, "链接预览显示可用的系统分享入口");
            SaveScreenshot(previewSurface, "card-preview-link");
            var anchoredLink = (LinkPreviewView)previewBody.Content;
            var anchoredAddress = Descendants<TextBox>(anchoredLink).Single();
            anchoredAddress.Select(0, 5);
            var anchoredDarkFrame = await MeasureFrameAsync(() => panel.ApplyPanelAppearance(true), () =>
                anchoredAddress.Foreground is SolidColorBrush { Color: { R: 255, A: 140 } });
            Check(cardPreview.IsOpen && ReferenceEquals(anchoredLink, previewBody.Content) &&
                anchoredAddress.SelectionStart == 0 && anchoredAddress.SelectionLength == 5,
                "附着预览切换深色时复用正文并保留文本选区");
            Console.WriteLine(FormattableString.Invariant($"Anchored preview theme switch to WPF frame: {anchoredDarkFrame:F2} ms"));
            SaveScreenshot(previewSurface, "preview-anchored-link-dark");
            panel.ApplyPanelAppearance(false);
            Check(anchoredAddress.Foreground is SolidColorBrush { Color: { R: 0, A: 128 } },
                "附着链接预览切回浅色后恢复地址字色");
            SendChord(0x25);
            await WaitUntilAsync(() => previewBody.Content is ImagePreviewCanvas { Source: { PixelWidth: 2, PixelHeight: 2 } } &&
                previewFooter.Text == "2 × 2");
            Check(cardPreview.IsOpen && list.SelectedIndex == 0, "预览开启时方向键切到图片并加载该卡片");
            Check(sharePreviewButton.IsEnabled, "原始 PNG 预览可分享");
            SaveScreenshot(previewSurface, "card-preview-image");
            SendChord(0x20);
            await WaitUntilAsync(() => !cardPreview.IsOpen);
            Check(panel.IsPanelOpen && previewBody.Content is null, "再次按空格关闭预览并清空内容");
            var fileCard = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(2);
            ClickScreen(fileCard.PointToScreen(new Point(fileCard.ActualWidth / 2, fileCard.ActualHeight / 2)), rightButton: true);
            await WaitUntilAsync(() => OpenCardMenu() is not null);
            OpenCardMenu()!.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "预览"))
                .RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            await WaitUntilAsync(() => cardPreview.IsOpen &&
                previewBody.Content is FilePreviewView { Child: TextBox { Text: "Synthetic data", IsReadOnly: true } });
            await WaitUntilAsync(() => sharePreviewButton.IsEnabled);
            Check(list.SelectedIndex == 2, "右键预览异步显示单个本地文本文件内容");
            SaveScreenshot(previewSurface, "card-preview-file");
            var fileEdit = (Button)panel.FindName("EditCardPreviewButton");
            var filePreviewContent = previewBody.Content;
            Check(fileEdit.IsVisible && fileEdit.IsEnabled, "文件预览仍显示 macOS 的编辑按钮");
            var fileEditClicked = false;
            void ObserveFileEdit(object? sender, RoutedEventArgs args) => fileEditClicked = true;
            fileEdit.Click += ObserveFileEdit;
            try
            {
                ClickScreen(fileEdit.PointToScreen(new Point(fileEdit.ActualWidth / 2, fileEdit.ActualHeight / 2)));
                await WaitUntilAsync(() => fileEditClicked);
            }
            finally { fileEdit.Click -= ObserveFileEdit; }
            Check(cardPreview.IsOpen && ReferenceEquals(filePreviewContent, previewBody.Content) &&
                !Application.Current.Windows.OfType<CardEditorWindow>().Any(), "文件预览点击编辑保持原位");
            SaveScreenshot(previewSurface, "preview-header-file-edit");
            SendChord(0x1b);
            await WaitUntilAsync(() => !cardPreview.IsOpen);
            Check(panel.IsPanelOpen && previewBody.Content is null, "Esc 关闭预览并保留历史面板");

            scroller.ScrollToLeftEnd();
            await WaitUntilAsync(() => scroller.HorizontalOffset == 0);
            var cardStep = panel.CardSide + 24;
            var edgeIndex = Math.Max(0, (int)Math.Ceiling((scroller.ViewportWidth - 4) / cardStep) - 1);
            list.SelectedIndex = edgeIndex;
            list.Focus();
            SendChord(0x20);
            await WaitUntilAsync(() => cardPreview.IsOpen && previewBody.Content is not null);
            SaveScreenshot(panel, "keyboard-preview-before-reveal");
            var nextPreview = ((CardSlot)list.Items[edgeIndex + 1]).Entry;
            var firstScrollFrame = await MeasureFrameAsync(() => SendChord(0x27), () =>
                list.SelectedIndex == edgeIndex + 1 && scroller.HorizontalOffset > 0);
            await WaitUntilAsync(() =>
                list.ItemContainerGenerator.ContainerFromIndex(edgeIndex + 1) is ListBoxItem nextCard &&
                cardPreview.PlacementRectangle == nextCard.TransformToAncestor(panel).TransformBounds(new Rect(nextCard.RenderSize)) &&
                (nextPreview.Kind != ClipboardKind.Text || previewBody.Content is TextBox text && text.Text == nextPreview.Preview));
            Check(cardPreview.IsOpen && list.IsKeyboardFocusWithin && list.SelectedItems.Count == 1,
                "向右选中视口外的卡片时滚动、保留焦点并将预览切到同一卡片");
            Console.WriteLine(FormattableString.Invariant($"Selection reveal first scrolling frame: {firstScrollFrame:F2} ms"));
            SaveScreenshot(panel, "keyboard-preview-after-reveal");
            SaveScreenshot(previewSurface, "keyboard-preview-after-reveal-content");
            SendChord(0x20);
            await WaitUntilAsync(() => !cardPreview.IsOpen);
            scroller.ScrollToLeftEnd();
            await WaitUntilAsync(() => scroller.HorizontalOffset == 0);

            list.SelectedIndex = edgeIndex;
            list.Focus();
            SendChord(0x27);
            SendChord(0x20);
            await WaitUntilAsync(() => cardPreview.IsOpen && list.SelectedIndex == edgeIndex + 1 &&
                (nextPreview.Kind != ClipboardKind.Text || previewBody.Content is TextBox text && text.Text == nextPreview.Preview));
            Check(list.IsKeyboardFocusWithin, "滚动开始前连续按右键和空格，目标可见后自动打开对应预览");
            SaveScreenshot(previewSurface, "keyboard-preview-open-after-reveal");
            SendChord(0x20);
            await WaitUntilAsync(() => !cardPreview.IsOpen);
            scroller.ScrollToLeftEnd();
            await WaitUntilAsync(() => scroller.HorizontalOffset == 0);

            list.SelectedIndex = edgeIndex + 1;
            KeyPress(Key.Space);
            KeyPress(Key.Left);
            KeyPress(Key.Right);
            await Task.Delay(300);
            Check(!cardPreview.IsOpen && list.SelectedIndex == edgeIndex + 1,
                "等待预览时换卡再返回，旧请求不会打开弹层");
            SaveScreenshot(panel, "keyboard-preview-request-cancelled");
            list.SelectedIndex = 2;
            scroller.ScrollToLeftEnd();
            await WaitUntilAsync(() => scroller.HorizontalOffset == 0 &&
                list.ItemContainerGenerator.ContainerFromIndex(2) is ListBoxItem);

            var search = Descendants<TextBox>(panel).Single();
            Check(!search.IsVisible, "默认工具栏显示剪贴板标签");
            Descendants<Button>(panel).Single(button => button.Name == "SearchButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(search.IsVisible && search.IsKeyboardFocusWithin, "搜索按钮打开并聚焦输入框");
            panel.UpdateLayout();
            var searchChrome = Descendants<Border>(panel).Single(view => view.Name == "SearchChrome");
            var searchRing = Descendants<Border>(panel).Single(view => view.Name == "SearchFocusRing");
            var chromeCenter = searchChrome.TranslatePoint(new Point(searchChrome.ActualWidth / 2, 0), panel).X;
            Check(searchChrome.ActualHeight == 32 && searchChrome.CornerRadius.TopLeft == 16
                && searchRing.IsVisible && searchRing.ActualHeight == 38 && Math.Abs(chromeCenter - panel.ActualWidth / 2) <= 1,
                "搜索条本体居中且焦点环在外侧");
            var selectedCard = (ListBoxItem)list.ItemContainerGenerator.ContainerFromItem(list.SelectedItem);
            var focusOutline = (Border)selectedCard.Template.FindName("Selection", selectedCard);
            Check(focusOutline.BorderBrush is SolidColorBrush searchOutline &&
                searchOutline.Color == Color.FromRgb(124, 124, 124), "搜索聚焦时卡片选中框转灰");
            SaveScreenshot(panel, "03-search-focus");
            var filterButton = Descendants<Button>(panel).Single(button => button.Name == "SearchFilterButton");
            var filterPopup = (Popup)panel.FindName("SearchFilterPopup");
            var filterSurface = (Border)panel.FindName("SearchFilterSurface");
            var filterChips = (StackPanel)panel.FindName("SearchFilterChips");
            Button? FilterOption(string name) => Descendants<Button>(filterSurface).FirstOrDefault(button =>
                System.Windows.Automation.AutomationProperties.GetName(button) == name);
            async Task<Button> OpenFilterOptionAsync(string name)
            {
                if (!filterPopup.IsOpen) filterButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                await WaitUntilAsync(() => filterPopup.IsOpen && FilterOption(name) is not null);
                return FilterOption(name)!;
            }
            SendChord(0x11, 0x46);
            await WaitUntilAsync(() => filterPopup.IsOpen && filterSurface.IsVisible && FilterOption("图片") is not null);
            SaveScreenshot(filterSurface, "search-filter-menu");
            SendChord(0x09);
            await WaitUntilAsync(() => FilterOption("图片")?.IsKeyboardFocused == true);
            SendChord(0x0d);
            await WaitUntilAsync(() => list.Items.Count == 1 && ((CardSlot)list.Items[0]).Entry.Kind == ClipboardKind.Image);
            Check(!filterPopup.IsOpen && filterChips.Children.Count == 1, "Tab、Enter 应用类型筛选并显示独立标签");
            await WaitUntilAsync(() => Descendants<SourceIconView>(panel).Any(icon => icon.Name == "SourceIcon" && icon.Bitmap is not null));
            SaveScreenshot(panel, "search-filter-active");
            var textFilter = await OpenFilterOptionAsync("文本");
            textFilter.Focus();
            SendChord(0x11, 0x0d);
            await WaitUntilAsync(() => filterPopup.IsOpen && filterChips.Children.Count == 2 &&
                list.Items.OfType<CardSlot>().Any(slot => slot.Entry.Kind == ClipboardKind.Text));
            var pastoFilter = await OpenFilterOptionAsync("Pasto");
            pastoFilter.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => !filterPopup.IsOpen && list.Items.Count == 1 && ((CardSlot)list.Items[0]).Entry.Id == imageId);
            var todayFilter = await OpenFilterOptionAsync("今天");
            todayFilter.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => !filterPopup.IsOpen && filterChips.Children.Count == 4 && list.Items.Count == 1);
            Check(((CardSlot)list.Items[0]).Entry.Id == imageId && search.IsKeyboardFocusWithin,
                "同类筛选取并集，应用和日期与类型叠加，Ctrl+Enter 保留筛选弹层");
            SaveScreenshot(panel, "search-filter-combined");
            var clearSearch = Descendants<Button>(panel).Single(button => button.Name == "ClearSearchButton");
            clearSearch.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => list.Items.Count == 60);
            Check(search.IsKeyboardFocusWithin && !clearSearch.IsVisible, "清除筛选并保留搜索焦点");
            SaveScreenshot(panel, "search-cleared-button");
            await clipboard.WriteAsync(new Dictionary<string, byte[]>
                { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes("合成记录 0124") });
            action = null;
            SendChord(0x11, 0x56);
            await WaitUntilAsync(() => search.Text == "合成记录 0124" && list.Items.Count == 1);
            Check(action is null && search.IsKeyboardFocusWithin, "搜索框聚焦时 Ctrl+V 只粘贴到查询");
            SaveScreenshot(panel, "keyboard-search-paste");
            search.Clear();
            await WaitUntilAsync(() => list.Items.Count == 60);
            search.Text = "合成记录 0124";
            action = null;
            KeyPress(Key.Enter);
            Check(action is null, "搜索未应用时 Enter 不粘贴旧卡片");
            await WaitUntilAsync(() => list.Items.Count == 1);
            Check(((CardSlot)list.Items[0]).Entry.Preview.Contains("0124", StringComparison.Ordinal), "输入搜索更新实际卡片");
            Check(list.SelectedItems.Count == 0 && search.IsKeyboardFocusWithin, "原选区未命中时搜索结果保持空选区");
            KeyPress(Key.Enter);
            Check(action is null, "搜索结果有卡片但未选中时 Enter 不执行回贴");
            SaveScreenshot(panel, "search");
            KeyPress(Key.Down);
            Check(list.SelectedItem is CardSlot, "从搜索框按下方向键可明确选中第一张");
            var matchedId = ((CardSlot)list.SelectedItem).Entry.Id;
            search.Focus();
            search.Text = "合成记录";
            await WaitUntilAsync(() => list.Items.Count == 60);
            Check(list.SelectedItem is CardSlot surviving && surviving.Entry.Id == matchedId && search.IsKeyboardFocusWithin,
                "放宽搜索时保留仍在结果中的选中项和输入焦点");
            search.Text = "合成记录 0124";
            await WaitUntilAsync(() => list.Items.Count == 1);
            Check(list.SelectedItem is CardSlot retained && retained.Entry.Id == matchedId, "收窄搜索时按记录身份保留选择");
            await WaitUntilAsync(() => list.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem);
            var matchedCard = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0);
            var searchSelection = (Border)matchedCard.Template.FindName("Selection", matchedCard);
            Check(search.IsKeyboardFocusWithin && searchSelection.BorderBrush is SolidColorBrush inactive &&
                inactive.Color == Color.FromRgb(124, 124, 124), "搜索焦点下选框使用 macOS 默认蓝色的灰阶色");
            SaveScreenshot(panel, "search-selection-retained");
            panel.ApplyPanelAppearance(true);
            Check(list.SelectedItem is CardSlot darkRetained && darkRetained.Entry.Id == matchedId && search.IsKeyboardFocusWithin &&
                searchSelection.BorderBrush is SolidColorBrush darkInactive && darkInactive.Color == Color.FromRgb(124, 124, 124) &&
                panel.FindResource("PanelCompactTimestamp") is SolidColorBrush darkTimestamp && darkTimestamp.Color == Color.FromRgb(171, 171, 171),
                "深色搜索保留选区与灰色选框，紧凑时间文字使用自己的浅灰色");
            panel.ApplyPanelAppearance(false);
            KeyPress(Key.Enter);
            Check(action is { Use: CardUse.Paste } && action.Value.Entry.Id == matchedId, "按 Enter 回贴保留下来的搜索选择");
            search.Text = "不存在的合成记录";
            await WaitUntilAsync(() => list.Items.Count == 0);
            Check(panel.FindName("_empty") is TextBlock { FontSize: 26, Foreground: SolidColorBrush empty } &&
                empty.Color == Color.FromRgb(185, 185, 185), "搜索空态使用 26 点和 macOS 灰色");
            SaveScreenshot(panel, "empty");
            search.Text = "合成记录 0124";
            await WaitUntilAsync(() => list.Items.Count == 1);
            Check(list.SelectedItems.Count == 0, "从空结果返回已有匹配时保持空选区");
            SaveScreenshot(panel, "search-selection-empty-return");
            search.Text = "合成记录 0062";
            await WaitUntilAsync(() => list.Items.Count == 1 && ((CardSlot)list.Items[0]).Entry.Preview.Contains("0062"));
            KeyPress(Key.Down);
            var laterMatch = ((CardSlot)list.SelectedItem).Entry.Id;
            search.Focus();
            search.Text = "合成记录";
            await WaitUntilAsync(() => list.Items.Count == 60);
            Check(list.SelectedItems.Count == 0, "跨页选区无需预先创建后续卡片容器");
            SaveScreenshot(panel, "search-selection-cross-page-before-reveal");
            search.CaretIndex = search.Text.Length;
            var appendedQueryFrame = await MeasureFrameAsync(() => SendUnicodeText(" 00"), () =>
                search.Text == "合成记录 00" && list.Items.Count == 60 && FirstCardShows(list, "0099") &&
                list.SelectedItem is CardSlot narrowed && narrowed.Entry.Id == laterMatch && search.IsKeyboardFocusWithin);
            SaveScreenshot(panel, "search-selection-multipage-narrowed");
            Console.WriteLine(FormattableString.Invariant($"Appended query to retained selection ready frame: {appendedQueryFrame:F2} ms."));
            search.Text = "合成记录";
            await WaitUntilAsync(() => list.Items.Count == 60 && FirstCardShows(list, "0124") && list.SelectedItems.Count == 0);
            action = null;
            KeyPress(Key.Enter);
            Check(action is { Use: CardUse.Paste } && action.Value.Entry.Id == laterMatch,
                "Enter 可回贴仍匹配但位于分页之外的选中记录");
            KeyPress(Key.Down);
            await WaitUntilAsync(() => list.SelectedItem is CardSlot loaded && loaded.Entry.Id == laterMatch);
            SaveScreenshot(panel, "search-selection-cross-page");
            SendChord(0x11, 0x41);
            await WaitUntilAsync(() => list.Items.Count == 125 && list.SelectedItems.Count == 125);
            Check(list.SelectedItems.OfType<CardSlot>().Any(slot => slot.Entry.Preview.Contains("0000")),
                "Ctrl+A 一次覆盖当前搜索的全部页");
            search.Focus();
            KeyPress(Key.Escape);
            Check(!search.IsHitTestVisible && !search.IsKeyboardFocusWithin && search.Text.Length == 0 && panel.IsVisible,
                "有查询时 Esc 清空并返回卡片");
            await WaitUntilAsync(() => list.Items.Count == 60);
            SaveScreenshot(panel, "06-search-cleared");

            SendUnicodeText(" ");
            SendUnicodeText("合成记录 0124");
            await WaitUntilAsync(() => search.Text == "合成记录 0124" && list.Items.Count == 1);
            Check(search.IsKeyboardFocusWithin &&
                ((CardSlot)list.Items[0]).Entry.Preview.Contains("0124", StringComparison.Ordinal),
                "卡片聚焦时直接键入打开搜索，保留首个字符并显示对应结果");
            SaveScreenshot(panel, "search-type-from-cards");
            panel.ApplyPanelAppearance(true);
            Check(search.IsKeyboardFocusWithin && search.Text == "合成记录 0124" &&
                search.Foreground is SolidColorBrush { Color.R: > 220 }, "切换深色保留搜索焦点和查询，更新搜索文字色");
            KeyPress(Key.Down);
            await WaitUntilAsync(() => list.SelectedItem is CardSlot selected && selected.Entry.Id == matchedId);
            search.Focus();
            await WaitUntilAsync(() => search.IsKeyboardFocusWithin &&
                list.ItemContainerGenerator.ContainerFromItem(list.SelectedItem) is ListBoxItem card &&
                card.Template.FindName("Selection", card) is Border { BorderBrush: SolidColorBrush stroke } &&
                stroke.Color == Color.FromRgb(124, 124, 124));
            SaveScreenshot(panel, "panel-dark-search");
            search.Text = "深色空态合成关键词";
            await WaitUntilAsync(() => list.Items.Count == 0);
            SaveScreenshot(panel, "panel-dark-empty");
            panel.ApplyPanelAppearance(false);
            SaveScreenshot(panel, "panel-light-empty");
            KeyPress(Key.Escape);
            await WaitUntilAsync(() => list.Items.Count == 60);
            Descendants<Button>(panel).Single(button => button.Name == "CreateGroupButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => Descendants<TextBox>(panel).Any(editor => editor.Name == "GroupNameEditor"));
            var groupEditor = Descendants<TextBox>(panel).Single(editor => editor.Name == "GroupNameEditor");
            Check(groupEditor.Text == "未命名" && groupEditor.IsKeyboardFocusWithin, "点击加号进入行内命名");
            panel.UpdateLayout();
            var editingSurface = Descendants<Border>(panel).Single(view => view.Name == "GroupEditingSurface");
            var editingRing = Descendants<Border>(panel).Single(view => view.Name == "GroupEditingRing");
            Check(editingSurface.ActualHeight == 28 && editingSurface.CornerRadius.TopLeft == 14
                && editingRing.ActualHeight == 34, "改名焦点环包住整个分组胶囊");
            SaveScreenshot(panel, "07-group-create");
            SendUnicodeText("对照分组");
            await WaitUntilAsync(() => groupEditor.Text == "对照分组");
            SendChord(0x0d);
            Button? NamedGroup() => Descendants<Button>(panel).FirstOrDefault(button =>
                System.Windows.Automation.AutomationProperties.GetName(button) == "对照分组");
            await WaitUntilAsync(() => NamedGroup() is not null);
            SaveScreenshot(panel, "08-group-named");
            var groupTab = NamedGroup()!;
            groupTab.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => list.Items.Count == 0);
            SaveScreenshot(panel, "09-group-empty");
            var group = (await repository.ReadGroupsAsync()).Single();
            await repository.AssignGroupAsync(imageId, group.Id);
            panel.RefreshHistory();
            await WaitUntilAsync(() => list.Items.Count == 1);
            SaveScreenshot(panel, "10-group-member");
            panel.ApplyPanelAppearance(true);
            Check(Selector.GetIsSelected(groupTab) && list.Items.Count == 1, "深色分组保留当前标签及卡片");
            SaveScreenshot(panel, "panel-dark-group");
            panel.ApplyPanelAppearance(false);
            var groupSource = list.ItemsSource;
            var groupCard = list.ItemContainerGenerator.ContainerFromIndex(0);
            SendChord(0x11, 0x25);
            await WaitUntilAsync(() => list.Items.Count == 60);
            panel.UpdateLayout();
            Check(ReferenceEquals(groupSource, list.ItemsSource) &&
                ReferenceEquals(groupCard, list.ItemContainerGenerator.ContainerFromIndex(0)), "切换分组复用已显示的卡片容器");
            SaveScreenshot(panel, "interactions-group-switch-history");
            SendChord(0x11, 0x27);
            await WaitUntilAsync(() => list.Items.Count == 1);
            Check(((CardSlot)list.Items[0]).Entry.Id == imageId && ReferenceEquals(groupTab, NamedGroup()),
                "实际按 Ctrl+方向键双向切换分组，并复用分组标签");
            panel.UpdateLayout();
            Check(Descendants<System.Windows.Shapes.Ellipse>(list).Any(mark => mark.Name == "CardGroupMark" && mark.IsVisible),
                "复用的卡片容器显示当前分组标记");
            SaveScreenshot(panel, "interactions-group-switch-return");
            async Task GuestCommandArrowAsync(ushort arrow, bool goesToHistory)
            {
                const ushort win = 0x5b;
                var inputSize = Marshal.SizeOf<NativeMethods.Input>();
                try
                {
                    Check(NativeMethods.SendInput(2, [NativeMethods.Key(win, false), NativeMethods.Key(arrow, false)],
                        inputSize) == 2, "远程键盘按下 Win 与方向键");
                    await WaitUntilAsync(() => Selector.GetIsSelected(history) == goesToHistory &&
                        list.Items.Count == (goesToHistory ? 60 : 1));
                }
                finally
                {
                    NativeMethods.SendInput(2, [NativeMethods.Key(arrow, true), NativeMethods.Key(win, true)], inputSize);
                }
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Check(panel.IsPanelOpen && panel.IsActive, "松开 Win 后面板仍有焦点，可继续操作");
                SaveScreenshot(panel, goesToHistory ? "guest-command-switch-history" : "guest-command-switch-group");
            }
            await GuestCommandArrowAsync(0x25, goesToHistory: true);
            await GuestCommandArrowAsync(0x27, goesToHistory: false);
            var toolbarViewport = (ScrollViewer)panel.FindName("GroupViewport");
            var toolbarMotion = (TranslateTransform)toolbarViewport.RenderTransform;
            var searchToolbar = (Grid)panel.FindName("SearchToolbar");
            var historyTitle = (TextBlock)panel.FindName("HistoryTitle");
            var groupTitle = Descendants<TextBlock>(groupTab).Single();
            var fullHistoryWidth = history.ActualWidth;
            var fullGroupWidth = groupTab.ActualWidth;
            bool BothSearchControlsAreFading() => searchTool.IsVisible && searchToolbar.IsVisible &&
                searchTool.Opacity is > 0 and < 1 && searchToolbar.Opacity is > 0 and < 1;
            bool TabTitlesAreFading() => historyTitle.IsVisible && groupTitle.IsVisible &&
                historyTitle.Opacity is > 0 and < 1 && groupTitle.Opacity == historyTitle.Opacity &&
                history.ActualWidth == fullHistoryWidth && groupTab.ActualWidth == fullGroupWidth;
            var expandSearchFrame = await MeasureFrameAsync(() => SendChord(0x11, 0x46), () =>
                search.IsKeyboardFocusWithin && search.IsHitTestVisible);
            Check(search.IsKeyboardFocusWithin, "切换前焦点在搜索文本框");
            SendUnicodeText("合成记录 0124");
            if (SystemParameters.ClientAreaAnimation)
            {
                await WaitUntilAsync(() => BothSearchControlsAreFading() && TabTitlesAreFading() && search.Text == "合成记录 0124");
                Check(search.IsKeyboardFocusWithin && search.IsHitTestVisible && !searchTool.IsHitTestVisible &&
                    searchToolbar.ActualWidth > searchTool.ActualWidth && searchToolbar.ActualWidth < (double)searchToolbar.GetAnimationBaseValue(FrameworkElement.WidthProperty),
                    "搜索框在展开和交叉过渡时已能接收按键");
                SaveScreenshot(panel, "search-toolbar-sliding-in");
                var labelPoint = groupTitle.PointToScreen(new Point(groupTitle.ActualWidth / 2, groupTitle.ActualHeight / 2));
                ClickScreen(labelPoint);
                ClickScreen(labelPoint);
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Check(search.IsKeyboardFocusWithin && Descendants<TextBox>(panel).All(box => box.Name != "GroupNameEditor"),
                    "搜索中过渡的名称只参与绘制，双击仍按搜索标签处理");
            }
            await WaitUntilAsync(() => list.Items.Count == 1 && ((CardSlot)list.Items[0]).Entry.Preview.Contains("0124"));
            Check(((CardSlot)list.Items[0]).Entry.Id != imageId, "在分组中输入关键字仍能检索剪贴板历史");
            var searchResult = list.ItemsSource;
            search.CaretIndex = search.Text.Length;
            SendChord(0x11, 0x25);
            await WaitUntilAsync(() => search.CaretIndex < search.Text.Length);
            Check(search.IsVisible && search.IsKeyboardFocusWithin && search.Text == "合成记录 0124" &&
                ReferenceEquals(searchResult, list.ItemsSource) && Selector.GetIsSelected(groupTab),
                "搜索框内 Ctrl+左键移动光标，保留原标签、查询和焦点");
            SaveScreenshot(panel, "group-key-search-caret");
            list.Focus();
            SendChord(0x11, 0x25);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Check(list.IsKeyboardFocusWithin && search.IsVisible && Selector.GetIsSelected(groupTab),
                "搜索栏展开时卡片获得焦点也保留原标签");
            search.Focus();
            await WaitUntilAsync(() => Math.Abs(toolbarMotion.X) < 0.1 && !searchTool.IsVisible);
            Check(history.ActualWidth == fullHistoryWidth && groupTab.ActualWidth == fullGroupWidth &&
                history.IsVisible && groupTab.IsVisible && groupTitle.Visibility == Visibility.Hidden &&
                !((Button)panel.FindName("CreateGroupButton")).IsVisible,
                "搜索时复用标签控件并保留宽度，仅显示图标并隐藏加号");
            var searchRight = searchChrome.TranslatePoint(new Point(searchChrome.ActualWidth, 0), panel).X;
            Check(history.TranslatePoint(new Point(0, 0), panel).X > searchRight &&
                ((Border)groupTab.Template.FindName("Surface", groupTab)).Background is SolidColorBrush { Color.A: 0 },
                "紧凑标签位于搜索框右侧，选中标签没有底色");
            ClickScreen(groupTab.PointToScreen(new Point(groupTab.ActualWidth / 2, groupTab.ActualHeight / 2)));
            await WaitUntilAsync(() => Selector.GetIsSelected(groupTab));
            Check(search.IsKeyboardFocusWithin && search.Text == "合成记录 0124" && ReferenceEquals(searchResult, list.ItemsSource),
                "点击紧凑本地分组保留查询、焦点和结果");
            SaveScreenshot(panel, "interactions-group-switch-search");
            var clickHistoryFrame = await MeasureFrameAsync(
                () => ClickScreen(history.PointToScreen(new Point(history.ActualWidth / 2, history.ActualHeight / 2))),
                () => !search.IsHitTestVisible && search.Text.Length == 0 && Selector.GetIsSelected(history));
            if (SystemParameters.ClientAreaAnimation)
            {
                await WaitUntilAsync(() => BothSearchControlsAreFading() && TabTitlesAreFading());
                Check(!search.IsHitTestVisible && !search.IsKeyboardFocusWithin && searchTool.IsHitTestVisible &&
                    search.Text.Length == 0 && Selector.GetIsSelected(history) && searchToolbar.ActualWidth > searchTool.ActualWidth,
                    "搜索框淡出时焦点已交给历史列表，放大镜可点击");
                SaveScreenshot(panel, "search-toolbar-sliding-out");
            }
            await WaitUntilAsync(() => list.Items.Count == 60 && Math.Abs(toolbarMotion.X) < 0.1 && !search.IsVisible);
            Check(Math.Abs(history.ActualWidth - 78) <= 1 && Descendants<TextBlock>(groupTab).Single().IsVisible,
                "点击紧凑剪贴板清空查询，展开同一组标签的名称");
            Console.WriteLine(FormattableString.Invariant($"Compact tabs to WPF render: Ctrl+F {expandSearchFrame:F2} ms, history selection {clickHistoryFrame:F2} ms"));
            SaveScreenshot(panel, "search-compact-history-click");
            SendChord(0x11, 0x27);
            await WaitUntilAsync(() => Selector.GetIsSelected(groupTab) && list.Items.Count == 1);
            SendChord(0x11, 0x46);
            await WaitUntilAsync(() => search.IsKeyboardFocusWithin);
            search.Text = "合成记录 0124";
            await WaitUntilAsync(() => list.Items.Count == 1 && ((CardSlot)list.Items[0]).Entry.Id != imageId);
            KeyPress(Key.Escape);
            await WaitUntilAsync(() => list.Items.Count == 1 && ((CardSlot)list.Items[0]).Entry.Id == imageId);
            Check(((CardSlot)list.Items[0]).Entry.Id == imageId, "清空搜索后显示当前分组");
            await WaitUntilAsync(() => Math.Abs(toolbarMotion.X) < 0.1);
            SaveScreenshot(panel, "settings-group-shortcut");
            action = null;
            SendChord(0x11, 0x10, 0x31);
            await WaitUntilAsync(() => action is not null);
            Check(action is { Use: CardUse.Paste, PlainText: true } && action.Value.Entry.Id == imageId,
                "快速粘贴和纯文本修饰键同时派发");
            var menuTab = NamedGroup()!;
            var groupMenu = menuTab.ContextMenu!;
            ClickScreen(menuTab.PointToScreen(new Point(menuTab.ActualWidth / 2, menuTab.ActualHeight / 2)), rightButton: true);
            await WaitUntilAsync(() => groupMenu.IsVisible && groupMenu.ActualHeight > 0 &&
                Equals(((MenuItem)groupMenu.Items[1]).Header, "删除…"));
            SaveScreenshot(groupMenu, "group-menu");
            panel.ApplyPanelAppearance(true);
            var darkMenuSurface = (Border)groupMenu.Template.FindName("MenuSurfaceChrome", groupMenu);
            Check(groupMenu.IsOpen && darkMenuSurface.Background is SolidColorBrush { Color.R: 48 },
                "打开的分组菜单随面板换色并保持展开");
            SaveScreenshot(groupMenu, "panel-dark-group-menu");
            panel.ApplyPanelAppearance(false);
            var colors = groupMenu.Items.Cast<object>().OfType<MenuItem>().Single(item => Equals(item.Header, "颜色"));
            Check(colors.Items.Count == 8 && colors.Items.Cast<MenuItem>().Count(item => item.IsChecked) == 1, "分组菜单提供八种颜色，勾选当前色");
            colors.IsSubmenuOpen = true;
            var colorPopup = (Popup)colors.Template.FindName("PART_Popup", colors);
            await WaitUntilAsync(() => colorPopup.IsOpen && colorPopup.Child is FrameworkElement { ActualHeight: > 0 });
            var menuSurface = (Border)groupMenu.Template.FindName("MenuSurfaceChrome", groupMenu);
            Check(colorPopup.Child is Border submenu && submenu.CornerRadius == menuSurface.CornerRadius
                && submenu.CornerRadius.TopLeft == 10 && ReferenceEquals(submenu.Background, menuSurface.Background),
                "菜单和子菜单共享圆角灰底");
            SaveScreenshot((FrameworkElement)colorPopup.Child, "group-color-menu");
            colors.IsSubmenuOpen = false;
            groupMenu.IsOpen = false;
            var currentGroupColor = (await repository.ReadGroupsAsync()).Single().ColorIndex;
            var nextGroupColor = currentGroupColor == 1 ? 0 : 1;
            var nextGroupColorLabel = nextGroupColor == 0 ? "红色" : "蓝色";
            colors.Items.Cast<MenuItem>().Single(item => Equals(item.Header, nextGroupColorLabel))
                .RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            await WaitUntilAsync(() => list.Items.Count == 1 && ((CardSlot)list.Items[0]).Entry.GroupColorIndex == nextGroupColor &&
                !ReferenceEquals(NamedGroup()?.ContextMenu, groupMenu));
            Check((await repository.ReadGroupsAsync()).Single().ColorIndex == nextGroupColor, "从菜单改色后刷新分组标签和卡片");
            SaveScreenshot(panel, "group-color-changed");
            groupMenu = NamedGroup()!.ContextMenu!;
            ((MenuItem)groupMenu.Items[1]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            var confirmation = Descendants<Grid>(panel).Single(view => view.Name == "DeleteConfirmation");
            await WaitUntilAsync(() => confirmation.IsVisible);
            panel.UpdateLayout();
            var confirmationSurface = Descendants<Border>(panel).Single(view => view.Name == "ConfirmationSurface");
            var scrim = Descendants<Border>(panel).Single(view => view.Name == "ConfirmationScrim");
            Check(confirmationSurface.ActualWidth == 360 && confirmationSurface.CornerRadius.TopLeft == 16
                && Math.Abs(scrim.TranslatePoint(new Point(0, 0), panel).Y - 60) <= 1,
                "删除确认框宽 360 点且遮罩从卡片区起始");
            SaveScreenshot(panel, "11-group-delete-confirm");
            KeyPress(Key.Escape);
            Check(!confirmation.IsVisible && list.Items.Count == 1, "Esc 取消删除分组");
            SaveScreenshot(panel, "12-group-delete-cancel");
            ((MenuItem)groupMenu.Items[1]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            await WaitUntilAsync(() => confirmation.IsVisible);
            Descendants<Button>(panel).Single(button => button.Name == "ConfirmDeletionButton")
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => NamedGroup() is null && list.Items.Count == 60);
            Check(list.Items.Cast<CardSlot>().Any(slot => slot.Entry.Id == imageId), "删除分组返回历史且保留卡片");
            SaveScreenshot(panel, "13-group-deleted");
            var adjacentGroups = new List<(ClipboardGroup Group, long CardId)>();
            foreach (var suffix in new[] { "A", "B", "C" })
            {
                var adjacent = await repository.CreateGroupAsync($"删除对照 {suffix}");
                var content = $"分组 {suffix} 的示例卡片";
                var cardId = await repository.SaveAsync(new(ClipboardKind.Text, content, "合成数据",
                    new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(content) }), adjacent.Id);
                adjacentGroups.Add((adjacent, cardId));
            }
            var (firstAdjacent, middleAdjacent, lastAdjacent) = (adjacentGroups[0], adjacentGroups[1], adjacentGroups[2]);
            Button? FindAdjacentTab(long id) => Descendants<Button>(panel).FirstOrDefault(button => Equals(button.Tag, id));
            bool AdjacentSelected((ClipboardGroup Group, long CardId) adjacent) =>
                FindAdjacentTab(adjacent.Group.Id) is { } tab && Selector.GetIsSelected(tab) &&
                list.Items.Count == 1 && list.Items[0] is CardSlot selected && selected.Entry.Id == adjacent.CardId;

            panel.Dismiss();
            await WaitUntilAsync(() => !panel.IsVisible);
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            await WaitUntilAsync(() => slide.Y == 0 && FindAdjacentTab(lastAdjacent.Group.Id) is not null);
            var middleTab = FindAdjacentTab(middleAdjacent.Group.Id)!;
            middleTab.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => AdjacentSelected(middleAdjacent));
            SaveScreenshot(panel, "group-removal-before");
            ((MenuItem)middleTab.ContextMenu.Items[1]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            await WaitUntilAsync(() => confirmation.IsVisible);
            ((Button)panel.FindName("ConfirmDeletionButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => FindAdjacentTab(middleAdjacent.Group.Id) is null && AdjacentSelected(lastAdjacent));
            Check(list.IsKeyboardFocusWithin, "删除选中的中间标签后，原位置的右邻标签及其卡片获得焦点");
            SaveScreenshot(panel, "group-removal-next");

            await using (var groupWriter = new ClipboardRepository(directory))
            {
                panel.Dismiss();
                await WaitUntilAsync(() => !panel.IsVisible);
                await groupWriter.DeleteGroupAsync(lastAdjacent.Group.Id);
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                await WaitUntilAsync(() => slide.Y == 0 && FindAdjacentTab(lastAdjacent.Group.Id) is null &&
                    AdjacentSelected(firstAdjacent));
                Check(list.IsKeyboardFocusWithin, "另一连接删除末尾标签后，重新打开选中左邻标签及其卡片");
                SaveScreenshot(panel, "group-removal-last");
                SendChord(0x11, 0x46);
                await WaitUntilAsync(() => search.IsKeyboardFocusWithin);
                search.Text = "合成记录 0124";
                await WaitUntilAsync(() => list.Items.Count == 1 && list.Items[0] is CardSlot card &&
                    card.Entry.Preview.Contains("合成记录 0124", StringComparison.Ordinal));
                panel.Dismiss();
                await WaitUntilAsync(() => !panel.IsVisible);
                await groupWriter.DeleteGroupAsync(firstAdjacent.Group.Id);
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                await WaitUntilAsync(() => slide.Y == 0 && Selector.GetIsSelected(history) && search.IsKeyboardFocusWithin);
                Check(search.Text == "合成记录 0124" && list.Items.Count == 1,
                    "已删除分组的选择回到剪贴板，同时保留全局查询和输入焦点");
                SaveScreenshot(panel, "group-removal-search-preserved");
                KeyPress(Key.Escape);
                await WaitUntilAsync(() => slide.Y == 0 && FindAdjacentTab(firstAdjacent.Group.Id) is null &&
                    Selector.GetIsSelected(history) && list.Items.Count == 60);
                Check(list.Items.Cast<CardSlot>().Any(slot => slot.Entry.Id == imageId),
                    "最后一个分组消失后选中剪贴板并保留历史项目");
            }
            Descendants<Button>(panel).Single(button => button.Name == "CreateGroupButton")
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => Descendants<TextBox>(panel).Any(editor => editor.Name == "GroupNameEditor"));
            var outsideEditor = Descendants<TextBox>(panel).Single(editor => editor.Name == "GroupNameEditor");
            outsideEditor.Text = "外点提交";
            SaveScreenshot(panel, "interactions-group-edit");
            // The toolbar background is not focusable, so this exercises the explicit outside-click path.
            ClickScreen(panel.PointToScreen(new Point(24, 12)));
            await WaitUntilAsync(() => Descendants<Button>(panel).Any(button =>
                System.Windows.Automation.AutomationProperties.GetName(button) == "外点提交"));
            Check((await repository.ReadGroupsAsync()).Single().Name == "外点提交", "点击工具栏空白后提交分组名称");
            SaveScreenshot(panel, "interactions-group-after-click");
            Button FindGroup(string name) => Descendants<Button>(panel).Single(button =>
                System.Windows.Automation.AutomationProperties.GetName(button) == name);
            var firstGroupTab = FindGroup("外点提交");
            createTool.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => Descendants<TextBox>(panel).Any(editor => editor.Name == "GroupNameEditor"));
            Check(ReferenceEquals(firstGroupTab, FindGroup("外点提交")), "新建标签的编辑状态保留相邻标签控件");
            Descendants<TextBox>(panel).Single(editor => editor.Name == "GroupNameEditor").Text = "点击卡片提交";
            var clickedCard = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(1);
            ClickScreen(clickedCard.PointToScreen(new Point(clickedCard.ActualWidth / 2, clickedCard.ActualHeight / 2)));
            await WaitUntilAsync(() => list.SelectedIndex == 1 && Descendants<Button>(panel).Any(button =>
                System.Windows.Automation.AutomationProperties.GetName(button) == "点击卡片提交"));
            Check((await repository.ReadGroupsAsync()).Any(value => value.Name == "点击卡片提交"),
                "点击卡片提交分组名称，同时保留卡片选中");
            SaveScreenshot(panel, "interactions-group-after-card-click");
            var secondGroupTab = FindGroup("点击卡片提交");
            ((MenuItem)firstGroupTab.ContextMenu.Items[0]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            await WaitUntilAsync(() => Descendants<TextBox>(panel).Any(editor => editor.Name == "GroupNameEditor") &&
                secondGroupTab.IsLoaded);
            Descendants<TextBox>(panel).Single(editor => editor.Name == "GroupNameEditor").Text = "点击相邻标签提交";
            Check(ReferenceEquals(secondGroupTab, FindGroup("点击卡片提交")), "重命名开始时复用相邻标签控件");
            panel.UpdateLayout();
            var tabPress = secondGroupTab.PointToScreen(new Point(secondGroupTab.ActualWidth / 2, secondGroupTab.ActualHeight / 2));
            if (!SetCursorPos((int)tabPress.X, (int)tabPress.Y)) throw new InvalidOperationException("无法定位相邻标签。");
            mouse_event(0x0002, 0, 0, 0, IntPtr.Zero);
            try
            {
                await WaitUntilAsync(() => secondGroupTab.IsPressed);
                Check(Descendants<TextBox>(panel).Any(editor => editor.Name == "GroupNameEditor") &&
                    secondGroupTab.PointToScreen(new Point(secondGroupTab.ActualWidth / 2, secondGroupTab.ActualHeight / 2)) == tabPress,
                    "鼠标按住相邻标签时编辑框继续占位，标签位置保持稳定");
            }
            finally { mouse_event(0x0004, 0, 0, 0, IntPtr.Zero); }
            await WaitUntilAsync(() => Selector.GetIsSelected(secondGroupTab) && list.Items.Count == 0);
            Check((await repository.ReadGroupsAsync()).Any(value => value.Name == "点击相邻标签提交") &&
                ReferenceEquals(secondGroupTab, FindGroup("点击卡片提交")) && list.IsKeyboardFocusWithin,
                "点击相邻标签同时提交名称、切换分组并保留卡片区焦点");
            SaveScreenshot(panel, "interactions-group-after-tab-click");
            history.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => list.Items.Count == 60);
            Descendants<Button>(panel).Single(button => button.Name == "SearchButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            KeyPress(Key.Escape);
            await WaitUntilAsync(() => IsIntermediateMotion(panel, slide));
            Check(panel.IsVisible && !panel.IsPanelOpen, "Esc 先播放收起动画");
            SaveMotionScreenshot(panel, "interactions-sliding-out");
            var interruptedOffset = slide.Y;
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            Check(Math.Abs(slide.Y - interruptedOffset) < 1, "滑出反转从采样的位置接续");
            await WaitUntilAsync(() => panel.IsPanelOpen && slide.Y < interruptedOffset - 2 && slide.Y > 0);
            SaveScreenshot(panel, "interactions-sliding-in-reversed");
            await Task.Delay(230);
            Check(panel.IsPanelOpen && slide.Y == 0 && !panel.IsPanelSlideActive,
                "收起途中重新唤起后保持打开并释放滑动动画");

            var clickThrough = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var underneath = new Window
            {
                WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowActivated = false, ShowInTaskbar = false,
                Background = Brushes.DimGray, Width = panel.ActualWidth, Height = panel.ActualHeight
            };
            underneath.PreviewMouseLeftButtonDown += (_, _) => clickThrough.TrySetResult(panel.IsVisible && !panel.IsPanelOpen);
            try
            {
                underneath.Show();
                var panelHandle = new WindowInteropHelper(panel).Handle;
                if (!NativeMethods.GetWindowRect(panelHandle, out var bounds))
                    throw new InvalidOperationException("未获取滑动面板的位置。");
                NativeMethods.SetWindowPos(new WindowInteropHelper(underneath).Handle, IntPtr.Zero,
                    bounds.Left, bounds.Top, bounds.Right - bounds.Left, bounds.Bottom - bounds.Top, 0x0004 | 0x0010);
                KeyPress(Key.Escape);
                ClickScreen(new Point((bounds.Left + bounds.Right) / 2, (bounds.Top + bounds.Bottom) / 2));
                Check(await clickThrough.Task.WaitAsync(TimeSpan.FromSeconds(4)), "滑出结束前真实鼠标点击已交给下方窗口");
                await WaitUntilAsync(() => !panel.IsVisible);
                Check(!panel.IsVisible, "空搜索时 Esc 直接关闭面板");
            }
            finally { underneath.Close(); }

            var settingsPath = Path.Combine(directory, "settings.json");
            var clears = 0;
            string? copiedConfiguration = null;
            var settings = new SettingsWindow(WindowsPreferences.Read(settingsPath), false,
                preferences => preferences.Save(settingsPath), async () =>
                {
                    await repository.ClearHistoryAsync();
                    clears++;
                }, directory, text =>
                {
                    copiedConfiguration = text;
                    return Task.CompletedTask;
                });
            try
            {
                var settingsRequests = 0;
                panel.SettingsRequested += () =>
                {
                    if (++settingsRequests == 1)
                    {
                        settings.Show();
                        settings.Activate();
                    }
                };
                var more = (Button)panel.FindName("MenuButton");
                var settingsItem = more.ContextMenu.Items.OfType<MenuItem>().Single(item => (string)item.Header == "设置…");
                settingsItem.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                Check(settingsRequests == 1 && settings.IsVisible, "主面板菜单打开设置窗口");
                settings.ApplySettingsAppearance(false);

                T Get<T>(string name) where T : FrameworkElement => (T)settings.FindName(name);
                void Click(string name) => Get<Button>(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                var settingsSurface = (FrameworkElement)settings.Content;
                var tabs = Get<ListBox>("Tabs");
                Check(tabs.SelectedIndex == 0 && Get<Slider>("Retention").Value == HistoryRetention.Position(0) &&
                    Get<RadioButton>("PasteToActiveApp").IsChecked == true, "首次启动通用页保留既有 Windows 行为");
                var destinationIllustration = Get<Border>("PasteDestinationIllustration");
                settings.UpdateLayout();
                Check(destinationIllustration.ActualWidth == 96 && destinationIllustration.ActualHeight == 64 &&
                    destinationIllustration.CornerRadius.TopLeft == 8 && destinationIllustration.VerticalAlignment == VerticalAlignment.Top &&
                    !destinationIllustration.IsHitTestVisible &&
                    Descendants<Canvas>(destinationIllustration).Any(scene => scene.Name == "PasteIntoAppScene"),
                    "活动应用选中时右侧显示 96×64 点插图");
                SaveScreenshot(settingsSurface, "settings-general");
                var destination = Get<RadioButton>("PasteToClipboard");
                destination.Focus();
                await WaitUntilAsync(() => destination.IsKeyboardFocused);
                var destinationFrame = await MeasureFrameAsync(() => SendChord(0x20), () => destination.IsChecked == true &&
                    Descendants<Canvas>(destinationIllustration).Any(scene => scene.Name == "PasteIntoClipboardScene"));
                Check(destinationIllustration.VerticalAlignment == VerticalAlignment.Bottom,
                    "空格选中剪贴板时更换插图并下移至对应选项");
                Console.WriteLine(FormattableString.Invariant($"Paste destination keyboard input to illustration frame: {destinationFrame:F2} ms"));
                var plainText = Get<CheckBox>("PlainText");
                plainText.IsChecked = true;
                plainText.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(WindowsPreferences.Read(settingsPath) is { PasteToActiveApp: false, PlainText: true },
                    "粘贴目标和纯文本设置写入本地");
                SaveScreenshot(settingsSurface, "settings-clipboard-destination");
                settings.Width = settings.MinWidth;
                settings.UpdateLayout();
                var activeDestination = Get<RadioButton>("PasteToActiveApp");
                var activeDestinationTitle = Descendants<TextBlock>(activeDestination)
                    .Single(text => text.Text == "到当前活动应用");
                Check(activeDestinationTitle.TextWrapping == TextWrapping.Wrap &&
                    activeDestination.TranslatePoint(new Point(activeDestination.ActualWidth, 0), settingsSurface).X <=
                    destinationIllustration.TranslatePoint(new Point(0, 0), settingsSurface).X,
                    "窄窗口中的粘贴标题可换行，选项和插图各有自己的列");
                SaveScreenshot(settingsSurface, "settings-clipboard-destination-narrow");
                settings.Width = 648;
                settings.UpdateLayout();
                var activePoint = activeDestination.PointToScreen(new Point(activeDestination.ActualWidth / 2, activeDestination.ActualHeight / 2));
                var activeFrame = await MeasureFrameAsync(() => ClickScreen(activePoint), () => activeDestination.IsChecked == true &&
                    Descendants<Canvas>(destinationIllustration).Any(scene => scene.Name == "PasteIntoAppScene"));
                Check(destinationIllustration.VerticalAlignment == VerticalAlignment.Top &&
                    WindowsPreferences.Read(settingsPath).PasteToActiveApp,
                    "鼠标切回活动应用时恢复顶部插图并保存");
                Console.WriteLine(FormattableString.Invariant($"Paste destination mouse input to illustration frame: {activeFrame:F2} ms"));
                SaveScreenshot(settingsSurface, "settings-active-destination-click");

                var retention = Get<Slider>("Retention");
                retention.Value = HistoryRetention.Position(14);
                Check(!Get<Grid>("Confirmation").IsVisible &&
                    WindowsPreferences.Read(settingsPath).HistoryDays == 14, "中间期限直接写入本地");
                retention.Value = HistoryRetention.Position(7);
                Check(!Get<Grid>("Confirmation").IsVisible &&
                    WindowsPreferences.Read(settingsPath).HistoryDays == 7, "缩短保留期限直接写入本地");
                Click("ClearHistory");
                SaveScreenshot(settingsSurface, "settings-clear-confirmation");
                Click("CancelButton");
                Check(clears == 0, "取消删除历史未触发删除");
                Click("ClearHistory");
                Click("ConfirmButton");
                await WaitUntilAsync(() => clears == 1 && !Get<Grid>("Confirmation").IsVisible);
                Check((await repository.SearchAsync("")).Items.Count == 0, "确认后清空历史");
                SaveScreenshot(settingsSurface, "settings-after-clear");

                foreach (var (index, name, title) in new[]
                {
                    (1, "privacy", "隐私"), (2, "shortcuts", "键盘快捷键"), (3, "mcp", "MCP 与 AI 工具")
                })
                {
                    tabs.SelectedIndex = index;
                    Check(Get<TextBlock>("PageTitle").Text == title, "切换设置页 " + title);
                    SaveScreenshot(settingsSurface, "settings-" + name);
                }
                tabs.SelectedIndex = 1;
                settings.UpdateLayout();
                var ignoredApps = Get<ListBox>("ExcludedApplications");
                var minus = Get<Button>("RemoveExcludedApplication");
                Check(ignoredApps.Height == 40 && !minus.IsEnabled && Get<TextBlock>("NoExcludedApplications").IsVisible,
                    "忽略应用空列表显示提示并禁用减号");
                var ignoreTransient = Get<CheckBox>("IgnoreTransientClipboard");
                Check(ignoreTransient.Focus(), "隐私开关可通过键盘聚焦");
                SendChord(0x20);
                await WaitUntilAsync(() => !WindowsPreferences.Read(settingsPath).IgnoreTransientClipboard);
                Check(ignoreTransient.IsChecked == false && WindowsPreferences.Read(settingsPath).IgnorePrivateClipboard,
                    "切换瞬时内容开关只更新对应设置");
                SaveScreenshot(settingsSurface, "settings-privacy-toggle");
                SendChord(0x20);
                await WaitUntilAsync(() => WindowsPreferences.Read(settingsPath).IgnoreTransientClipboard);
                var firstExcluded = Path.Combine(directory, "对照应用 A.exe");
                var secondExcluded = Path.Combine(directory, "对照应用 B.exe");
                File.Copy(Environment.ProcessPath!, firstExcluded);
                File.Copy(Environment.ProcessPath!, secondExcluded);
                settings.AddExcludedApplications([secondExcluded, firstExcluded, firstExcluded.ToUpperInvariant(), file, "relative.exe"]);
                await WaitUntilAsync(() => Descendants<Image>(ignoredApps).Count(icon => icon.Source is { IsFrozen: true }) == 2);
                Check(ignoredApps.Items.Count == 2 && ignoredApps.Height == 80 && !Get<TextBlock>("NoExcludedApplications").IsVisible &&
                    WindowsPreferences.Read(settingsPath).ExcludedApplications.SequenceEqual([secondExcluded, firstExcluded]),
                    "忽略列表去重、显示图标并按行数调整高度");
                SaveScreenshot(settingsSurface, "settings-privacy-apps");
                ignoredApps.SelectedItems.Add(ignoredApps.Items[0]);
                ignoredApps.SelectedItems.Add(ignoredApps.Items[1]);
                ignoredApps.Focus();
                Check(minus.IsEnabled, "忽略列表允许选择多张应用");
                SaveScreenshot(settingsSurface, "settings-privacy-apps-selected");
                SendChord(0x2e);
                await WaitUntilAsync(() => ignoredApps.Items.Count == 0);
                Check(!minus.IsEnabled && WindowsPreferences.Read(settingsPath).ExcludedApplications.Length == 0,
                    "Delete 成批移除所选应用并恢复空态");
                settings.AddExcludedApplications([firstExcluded, secondExcluded]);
                ignoredApps.SelectAll();
                Click("RemoveExcludedApplication");
                Check(ignoredApps.Items.Count == 0 && !minus.IsEnabled, "点击减号成批移除所选应用");
                SaveScreenshot(settingsSurface, "settings-privacy-apps-empty");
                tabs.SelectedIndex = 3;
                if (Get<Button>("ConnectMcpButton").IsEnabled)
                {
                    Click("ConnectMcpButton");
                    Check(Get<Grid>("McpConfiguration").IsVisible, "随安装包提供 MCP 时显示配置窗口");
                    SaveScreenshot(settingsSurface, "settings-mcp-config");
                    Click("CopyMcpButton");
                    Check(copiedConfiguration is not null &&
                        System.Text.Json.JsonDocument.Parse(copiedConfiguration).RootElement
                            .GetProperty("mcpServers").GetProperty("pasto").GetProperty("command").GetString()?
                            .EndsWith("pasto-mcp.exe", StringComparison.OrdinalIgnoreCase) == true, "复制可用的 Windows MCP 客户端配置");
                    Click("CloseMcpButton");
                }
                tabs.SelectedIndex = 2;
                settings.UpdateLayout();
                Check(Descendants<TextBlock>(Get<ComboBox>("QuickPasteChoice")).Any(label => label.Text == "Ctrl") &&
                    Descendants<TextBlock>(Get<ComboBox>("PlainTextChoice")).Any(label => label.Text == "Shift"),
                    "修饰键选择器显示用户可读的按键名称");
                Click("HistoryRecorder");
                var historyRecorder = Get<Button>("HistoryRecorder");
                var clearHistoryShortcut = Get<Button>("ClearHistoryShortcut");
                Check((string)historyRecorder.Content == "按下快捷键" && !clearHistoryShortcut.IsVisible,
                    "录入时显示提示并隐藏清除按钮");
                SaveScreenshot(settingsSurface, "settings-shortcuts-recording");
                Click("HistoryRecorder");
                Check(clearHistoryShortcut.IsVisible && Equals(historyRecorder.Content, new ShortcutPreferences().History!.Label),
                    "再次点击录入框取消并恢复已分配快捷键");
                Click("HistoryRecorder");
                SendChord(0x41);
                await WaitUntilAsync(() => Get<TextBlock>("Status").IsVisible);
                Check(!clearHistoryShortcut.IsVisible && Equals(historyRecorder.Content, "按下快捷键"), "无修饰键的字母不结束录入");
                SendChord(0x1b);
                await WaitUntilAsync(() => clearHistoryShortcut.IsVisible);
                Check(settings.IsVisible && Equals(historyRecorder.Content, new ShortcutPreferences().History!.Label), "Esc 取消录入并保留设置窗口");
                Click("HistoryRecorder");
                SendChord(0x78);
                await WaitUntilAsync(() => Equals(historyRecorder.Content, "F9"));
                Check(WindowsPreferences.Read(settingsPath).Shortcuts.History == bareFunctionKey,
                    "从设置页实际录入 F9 后正确显示并持久化");
                SaveScreenshot(settingsSurface, "settings-shortcuts-function-key");
                Click("NextGroupRecorder");
                SendChord(0x11, 0x56);
                await WaitUntilAsync(() => Get<TextBlock>("Status").IsVisible);
                Check(WindowsPreferences.Read(settingsPath).Shortcuts.NextGroup == new ShortcutPreferences().NextGroup,
                    "设置页拒绝占用直接回贴 Ctrl+V，分组键保持原值");
                SaveScreenshot(settingsSurface, "settings-shortcuts-panel-conflict");
                Click("HistoryRecorder");
                var recorded = new KeyChord(ModifierKeys.Control | ModifierKeys.Shift, Key.F10);
                Check(settings.TryRecordGlobalShortcut(recorded) && WindowsPreferences.Read(settingsPath).Shortcuts.History == recorded,
                    "录入快捷键后写入新组合");
                Click("StackRecorder");
                settings.TryRecordGlobalShortcut(recorded);
                Check(WindowsPreferences.Read(settingsPath).Shortcuts.Stack == new ShortcutPreferences().Stack &&
                    Get<TextBlock>("Status").IsVisible, "拒绝重复快捷键并保留旧设置");
                SaveScreenshot(settingsSurface, "settings-shortcuts-conflict");
                var clearShortcut = Descendants<Button>(settings).Single(button =>
                    Equals(button.Tag, "History") && Equals(button.Content, "×"));
                clearShortcut.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(WindowsPreferences.Read(settingsPath).Shortcuts.History is null && !clearShortcut.IsVisible &&
                    Equals(historyRecorder.Content, "无"), "清除快捷键后显示无且隐藏清除按钮");
                SaveScreenshot(settingsSurface, "settings-shortcuts-cleared");
                Click("StackRecorder");
                SendChord(0x08);
                await WaitUntilAsync(() => WindowsPreferences.Read(settingsPath).Shortcuts.Stack is null);
                Check(!Get<Button>("ClearStackShortcut").IsVisible, "录入时按 Backspace 可清空组合键");
                Get<ComboBox>("QuickPasteChoice").SelectedValue = ModifierKeys.Alt;
                Check(WindowsPreferences.Read(settingsPath).Shortcuts.QuickPaste == ModifierKeys.Alt, "快速粘贴修饰键可更改");
                Get<ComboBox>("PlainTextChoice").SelectedValue = ModifierKeys.Control;
                Check(WindowsPreferences.Read(settingsPath).Shortcuts.PlainText == ModifierKeys.Control, "纯文本模式修饰键可更改");
                var beforeShortcutReset = WindowsPreferences.Read(settingsPath).Shortcuts;
                Click("ResetShortcutsButton");
                SendChord(0x0d);
                await WaitUntilAsync(() => !Get<Grid>("Confirmation").IsVisible);
                Check(WindowsPreferences.Read(settingsPath).Shortcuts == beforeShortcutReset, "重置提示默认按 Enter 取消并保留配置");
                Click("ResetShortcutsButton");
                SaveScreenshot(settingsSurface, "settings-shortcuts-reset");
                Click("ConfirmButton");
                Check(WindowsPreferences.Read(settingsPath).Shortcuts == new ShortcutPreferences(), "快捷键恢复 Windows 默认值");

                var themePreferences = File.ReadAllBytes(settingsPath);
                var themeTab = tabs.SelectedItem;
                var themeSelector = Get<ComboBox>("QuickPasteChoice");
                themeSelector.Focus();
                themeSelector.IsDropDownOpen = true;
                themeSelector.ApplyTemplate();
                var modifierPopup = (Popup)themeSelector.Template.FindName("PART_Popup", themeSelector);
                var popupBackground = (Border)modifierPopup.Child;
                await WaitUntilAsync(() => modifierPopup.IsOpen && popupBackground.IsVisible);
                var themeFocus = Keyboard.FocusedElement;
                var darkColor = Color.FromRgb(50, 50, 50);
                var appearanceFrame = await MeasureFrameAsync(() => settings.ApplySettingsAppearance(true), () =>
                    ((Grid)settingsSurface).Background is SolidColorBrush brush && brush.Color == darkColor);
                Check(ReferenceEquals(themeTab, tabs.SelectedItem) && modifierPopup.IsOpen &&
                    themeFocus is not null && ReferenceEquals(themeFocus, Keyboard.FocusedElement) &&
                    popupBackground.Background is SolidColorBrush darkPopup && darkPopup.Color == Color.FromRgb(56, 56, 56),
                    "设置页换深色时保留当前页和修饰键菜单，弹层使用深色背景");
                Console.WriteLine(FormattableString.Invariant($"Settings theme switch to prepared WPF frame: {appearanceFrame:F2} ms"));
                SaveScreenshot(popupBackground, "settings-dark-modifiers");
                themeSelector.IsDropDownOpen = false;
                for (var index = 0; index < 4; index++)
                {
                    tabs.SelectedIndex = index;
                    SaveScreenshot(settingsSurface, "settings-dark-" + new[] { "general", "privacy", "shortcuts", "mcp" }[index]);
                }
                if (Get<Button>("ConnectMcpButton").IsEnabled)
                {
                    Click("ConnectMcpButton");
                    var config = Get<TextBox>("McpConfigText");
                    var configuration = config.Text;
                    Check(config.IsVisible && config.Background is SolidColorBrush { Color.R: < 70 } &&
                        config.Foreground is SolidColorBrush { Color.R: > 200 }, "深色 MCP 弹层显示对比清楚的配置文本");
                    SaveScreenshot(settingsSurface, "settings-dark-mcp-config");
                    settings.ApplySettingsAppearance(false);
                    Check(config.IsVisible && config.Text == configuration && config.Background is SolidColorBrush { Color.R: 255 },
                        "切回浅色后 MCP 弹层保持打开和原配置");
                    Click("CloseMcpButton");
                    settings.ApplySettingsAppearance(true);
                }
                tabs.SelectedIndex = 2;
                Click("ResetShortcutsButton");
                Check(Get<Grid>("Confirmation").IsVisible && Get<Button>("CancelButton").IsKeyboardFocused,
                    "深色确认弹层保留取消按钮焦点");
                SaveScreenshot(settingsSurface, "settings-dark-confirmation");
                Click("CancelButton");
                settings.ApplySettingsAppearance(false);
                Check(((Grid)settingsSurface).Background is SolidColorBrush { Color.R: 252 } &&
                    File.ReadAllBytes(settingsPath).SequenceEqual(themePreferences), "切换深浅外观保留已保存的设置");
                SaveScreenshot(settingsSurface, "settings-light-after-theme-switch");
                settings.Hide();
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                var openSettings = new[]
                {
                    NativeMethods.Key(0x11, false), NativeMethods.Key(0xBC, false),
                    NativeMethods.Key(0xBC, true), NativeMethods.Key(0x11, true)
                };
                try
                {
                    NativeMethods.SendInput((uint)openSettings.Length, openSettings, Marshal.SizeOf<NativeMethods.Input>());
                    await WaitUntilAsync(() => settingsRequests == 2);
                    Check(true, "Ctrl+, 实际触发面板的设置命令");
                }
                finally
                {
                    var release = new[] { NativeMethods.Key(0xBC, true), NativeMethods.Key(0x11, true) };
                    NativeMethods.SendInput((uint)release.Length, release, Marshal.SizeOf<NativeMethods.Input>());
                    panel.Hide();
                }
                foreach (var (format, message) in new[]
                {
                    ("ExcludeClipboardContentFromMonitorProcessing", "默认忽略 Windows 标记为机密的剪贴板内容"),
                    ("org.nspasteboard.TransientType", "默认忽略标记为瞬时的剪贴板内容")
                })
                {
                    var privateData = new DataObject();
                    privateData.SetText("不写入历史的合成内容");
                    privateData.SetData(format, new byte[] { 1 });
                    await Task.Delay(150);
                    while (captures.Reader.TryRead(out _)) { }
                    Clipboard.SetDataObject(privateData, true);
                    using var privateCapture = new CancellationTokenSource(TimeSpan.FromMilliseconds(350));
                    try
                    {
                        var unexpected = await captures.Reader.ReadAsync(privateCapture.Token);
                        throw new InvalidOperationException("剪贴板标记内容意外采集：" + unexpected.Snapshot.Kind);
                    }
                    catch (OperationCanceledException) when (privateCapture.IsCancellationRequested) { Check(true, message); }
                }
            }
            finally { settings.Close(); }
            const string stackLink = "https://example.com/stack";
            var stackLinkId = await repository.SaveAsync(new(ClipboardKind.Link, stackLink, "合成数据",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(stackLink) }));
            var second = (await repository.SearchAsync(stackLink)).Items.Single(item => item.Id == stackLinkId);
            var stackTargetEditor = new TextBox { Text = "Stack focus target" };
            var stackTargetWindow = new Window { Width = 320, Height = 140, Content = stackTargetEditor, ShowInTaskbar = false };
            var stack = new StackWindow();
            try
            {
                stackTargetWindow.Show();
                stackTargetWindow.Activate();
                stackTargetEditor.Focus();
                var targetHandle = new WindowInteropHelper(stackTargetWindow).Handle;
                await WaitUntilAsync(() => NativeMethods.GetForegroundWindow() == targetHandle && stackTargetEditor.IsKeyboardFocused);
                stack.ShowOnMonitor(targetHandle);
                Check(NativeMethods.GetForegroundWindow() == targetHandle && stackTargetEditor.IsKeyboardFocused,
                    "打开 Stack 时保留原应用输入焦点");
                Check(stack.ActualWidth == 264 && stack.ActualHeight == 76 &&
                    Descendants<Border>(stack).Any(border => border.Name == "StackSurface" &&
                        border.Clip is RectangleGeometry { RadiusX: 10, RadiusY: 10 }),
                    "Stack 空态使用 264 点宽、76 点高和 10 点圆角");
                SaveScreenshot((FrameworkElement)stack.Content, "stack-empty");
                var first = new ClipboardEntry(-10, ClipboardKind.Text, "Stack 第一项", "合成数据", DateTimeOffset.UtcNow, null);
                stack.Add(first);
                var queue = (ItemsControl)stack.FindName("StackItems");
                await WaitUntilAsync(() => Descendants<Grid>(queue).Any(grid =>
                    grid.DataContext is StackRow firstRow && ReferenceEquals(firstRow.Entry, first) && grid.ContextMenu is not null &&
                    grid.RenderTransform is not TranslateTransform));
                stack.Add(second);
                await WaitUntilAsync(() => stack.ActualHeight == 120);
                if (SystemParameters.ClientAreaAnimation)
                {
                    await WaitUntilAsync(() => Descendants<Grid>(queue).Any(grid =>
                        grid.DataContext is StackRow firstRow && ReferenceEquals(firstRow.Entry, first) && grid.ContextMenu is not null &&
                        grid.RenderTransform is TranslateTransform { HasAnimatedProperties: true, Y: < 0 }));
                    SaveScreenshot((FrameworkElement)stack.Content, "stack-insertion-frame");
                    await WaitUntilAsync(() => Descendants<Grid>(queue).Any(grid =>
                        grid.DataContext is StackRow firstRow && ReferenceEquals(firstRow.Entry, first) && grid.ContextMenu is not null &&
                        grid.RenderTransform is not TranslateTransform));
                    Check(true, "Stack 入栈时原有行滑向新位置并清理动画");
                }
                Check(queue.Items.Cast<StackRow>().Select(row => row.Entry).SequenceEqual(new[] { second, first }),
                    "Stack 新项目排在顶部");
                SaveScreenshot((FrameworkElement)stack.Content, "settings-stack-queue");
                stack.ReverseRequested += stack.Reverse;
                var reverse = (Button)stack.FindName("ReverseStackButton");
                ClickScreen(reverse.PointToScreen(new Point(reverse.ActualWidth / 2, reverse.ActualHeight / 2)));
                await WaitUntilAsync(() => queue.Items[0] is StackRow firstRow && ReferenceEquals(firstRow.Entry, first));
                var third = first with { Id = -12, Preview = "Stack 第三项" };
                stack.Add(third);
                Check(queue.Items.Cast<StackRow>().Select(row => row.Entry).SequenceEqual(new[] { first, second, third }) &&
                    NativeMethods.GetForegroundWindow() == targetHandle,
                    "反转队列后新项追加到底部且编辑框保留焦点");
                SaveScreenshot((FrameworkElement)stack.Content, "stack-reversed");
                (ClipboardEntry Entry, CardUse Use)? requested = null;
                stack.UseRequested += (entry, use) => requested = (entry.Entry, use);
                Grid? row = null;
                await WaitUntilAsync(() => (row = Descendants<Grid>(queue).FirstOrDefault(grid =>
                    grid.DataContext is StackRow secondRow && ReferenceEquals(secondRow.Entry, second) && grid.ContextMenu is not null)) is not null);
                var menu = row!.ContextMenu!;
                ClickScreen(row.PointToScreen(new Point(80, 22)), rightButton: true);
                await WaitUntilAsync(() => menu.IsOpen && menu.DataContext is StackRow secondRow && ReferenceEquals(secondRow.Entry, second));
                SaveScreenshot(menu, "stack-row-menu");
                stack.PreviewRequested += panel.ShowStandaloneCardPreview;
                Check(menu.Items.OfType<MenuItem>().Select(item => item.Header).SequenceEqual(new[] { "复制", "粘贴", "预览", "移除" }),
                    "Stack 行菜单按 macOS 顺序显示动作");
                var previewItem = menu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "预览"));
                ClickScreen(previewItem.PointToScreen(new Point(previewItem.ActualWidth / 2, previewItem.ActualHeight / 2)));
                CardPreviewWindow? standalone = null;
                await WaitUntilAsync(() => (standalone = Application.Current.Windows.OfType<CardPreviewWindow>().SingleOrDefault()) is { IsVisible: true } &&
                    standalone.FindName("PreviewBody") is ContentControl { Content: LinkPreviewView } &&
                    standalone.FindName("PreviewFooter") is TextBlock { Text: stackLink });
                panel.ShowStandaloneCardPreview(second);
                Check(standalone!.Owner is null && queue.Items.Count == 3 &&
                    Application.Current.Windows.OfType<CardPreviewWindow>().Count() == 1,
                    "Stack 预览实际链接、复用同一独立窗口并保留队列");
                SaveScreenshot(standalone.Surface, "stack-row-preview");
                var close = (Button)standalone.FindName("ClosePreview");
                ClickScreen(close.PointToScreen(new Point(close.ActualWidth / 2, close.ActualHeight / 2)));
                await WaitUntilAsync(() => !standalone.IsVisible);
                ClickScreen(row.PointToScreen(new Point(80, 22)), rightButton: true);
                await WaitUntilAsync(() => menu.IsOpen);
                var paste = menu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "粘贴"));
                ClickScreen(paste.PointToScreen(new Point(paste.ActualWidth / 2, paste.ActualHeight / 2)));
                await WaitUntilAsync(() => requested is not null);
                Check(requested == (second, CardUse.Paste), "Stack 右键粘贴派发点击的行");
                ClickScreen(row.PointToScreen(new Point(80, 22)), rightButton: true);
                await WaitUntilAsync(() => menu.IsOpen);
                var remove = menu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "移除"));
                ClickScreen(remove.PointToScreen(new Point(remove.ActualWidth / 2, remove.ActualHeight / 2)));
                await WaitUntilAsync(() => queue.Items.Count == 2);
                Check(queue.Items.Cast<StackRow>().Select(row => row.Entry).SequenceEqual(new[] { first, third }), "Stack 移除点击的行并保留其他行");
                for (var index = 0; index < 12; index++) stack.Add(first with { Id = 100 + index });
                await WaitUntilAsync(() => stack.ActualHeight == 472);
                Check(queue.Items.Count == 14, "Stack 高度最多显示十行，超出项目进入滚动区域");
            }
            finally
            {
                stack.Close();
                stackTargetWindow.Close();
            }
            var localImage = Path.Combine(directory, "合成文件预览.png");
            await File.WriteAllBytesAsync(localImage, iconStream.ToArray());
            var reboundText = Path.Combine(directory, "重绑文件文本.txt");
            await File.WriteAllTextAsync(reboundText, "仅显示本次绑定的文件");
            var secondImage = Path.Combine(directory, "另一张缓存缩略图.png");
            File.Copy(localImage, secondImage);
            var previewDate = DateTimeOffset.UtcNow;
            ClipboardEntry FileSample(string path, int count = 1) =>
                new ClipboardEntry(1, ClipboardKind.Files, path, "测试应用", previewDate, null) { FileCount = count };
            var filePreview = new FileCardPreview { Entry = FileSample(localImage) };
            var thumbnailSource = await ThumbnailView.LoadAsync(localImage, default);
            var nextThumbnailSource = await ThumbnailView.LoadAsync(secondImage, default);
            var warmThumbnail = new ThumbnailView { Path = localImage, Width = 32, Height = 32 };
            var previewFixtures = new StackPanel { Children = { filePreview, warmThumbnail } };
            var filePreviewHost = new Window { Content = previewFixtures, Width = 220, Height = 220, ShowInTaskbar = false };
            try
            {
                filePreviewHost.Show();
                await WaitUntilAsync(() => filePreview.Content is Image { Source: BitmapSource { PixelWidth: 64 } });
                Check(filePreview.Content is Image { Source.IsFrozen: true }, "单个本地图片文件生成冻结缩略图");
                Check(thumbnailSource is not null && nextThumbnailSource is not null &&
                    ReferenceEquals(warmThumbnail.Source, thumbnailSource), "已缓存的缩略图按原实例用于可见控件");
                var sourceChanges = new List<ImageSource?>();
                var descriptor = System.ComponentModel.DependencyPropertyDescriptor.FromProperty(Image.SourceProperty, typeof(ThumbnailView));
                EventHandler observeSource = (_, _) => sourceChanges.Add(warmThumbnail.Source);
                descriptor.AddValueChanged(warmThumbnail, observeSource);
                try { warmThumbnail.Path = secondImage; }
                finally { descriptor.RemoveValueChanged(warmThumbnail, observeSource); }
                Check(sourceChanges is [var imageSource] && ReferenceEquals(imageSource, nextThumbnailSource),
                    "切换到另一张已缓存图片时直接换位图，跳过清空的中间状态");
                SaveScreenshot(filePreviewHost, "file-preview-before-rebind");
                filePreview.Entry = FileSample(localImage, 2);
                Check(filePreview.Content is Image { Source: DrawingImage { Drawing: DrawingGroup { Children.Count: 2 } } },
                    "多个文件使用叠页图标并停止读取单文件");
                var filePlaceholder = filePreview.Content;
                filePreview.Entry = FileSample(Path.Combine(directory, "已移除文件.txt"));
                await Task.Delay(100);
                Check(ReferenceEquals(filePreview.Content, filePlaceholder) && filePreview.Content is Image
                      { Source: DrawingImage { IsFrozen: true, Drawing: DrawingGroup { Children.Count: 1 } } },
                    "文件不可访问时复用文档图标");
                filePreview.Entry = FileSample(localImage);
                filePreview.Entry = FileSample(reboundText);
                await WaitUntilAsync(() => filePreview.Content is Border { Child: TextBlock { Text: "仅显示本次绑定的文件" } });
                Check(filePreview.Entry?.FilePath == reboundText, "同一轮换绑只显示最终文件的预览");
                SaveScreenshot(filePreviewHost, "file-preview-rebound");
            }
            finally { filePreviewHost.Close(); }

            var richId = await repository.SaveAsync(new(ClipboardKind.Text, "合成 RTF 预览", "合成数据",
                new Dictionary<string, byte[]>
                {
                    [DataFormats.Rtf] = Encoding.UTF8.GetBytes(@"{\rtf1\ansi \b Styled\b0  text}")
                }));
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            ((Button)panel.FindName("HistoryTab")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => list.SelectedItem is CardSlot slot && slot.Entry.Id == richId);
            SendChord(0x20);
            await WaitUntilAsync(() => cardPreview.IsOpen && previewBody.Content is RichTextBox);
            var richPreview = previewBody.Content as RichTextBox ?? throw new InvalidOperationException("未显示富文本预览。");
            await WaitUntilAsync(() => previewFooter.Text.Length > 0);
            Check(!sharePreviewButton.IsEnabled, "只有 RTF 的卡片显示禁用的分享入口");
            var documentText = new TextRange(richPreview.Document.ContentStart, richPreview.Document.ContentEnd);
            var styledStart = documentText.Start.GetInsertionPosition(LogicalDirection.Forward);
            Check(richPreview.IsReadOnly && documentText.Text.StartsWith("Styled text", StringComparison.Ordinal) &&
                Equals(new TextRange(styledStart, styledStart.GetPositionAtOffset(6)!).GetPropertyValue(TextElement.FontWeightProperty),
                    FontWeights.Bold) && previewFooter.Text == "11 个字符  ·  2 单词  ·  1 行",
                "仅保存 RTF 的卡片保留粗体并显示字符、词和行数");
            SaveScreenshot(previewSurface, "card-preview-rich-text");
            var closePreview = (Button)panel.FindName("CloseCardPreviewButton");
            ClickScreen(closePreview.PointToScreen(new Point(closePreview.ActualWidth / 2, closePreview.ActualHeight / 2)));
            await WaitUntilAsync(() => !cardPreview.IsOpen);
            Check(panel.IsPanelOpen && list.IsKeyboardFocusWithin, "关闭按钮收起预览并恢复卡片焦点");

            async Task<(CardEditorWindow Window, RichTextBox Content)> OpenEditorAsync(bool useShortcut = false)
            {
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                await WaitUntilAsync(() => panel.IsActive && list.SelectedItem is CardSlot slot && slot.Entry.Id == richId);
                list.Focus();
                SendChord(0x20);
                var editButton = (Button)panel.FindName("EditCardPreviewButton");
                await WaitUntilAsync(() => editButton.IsVisible && editButton.ActualWidth > 0);
                if (useShortcut) SendChord(0x11, 0x45);
                else ClickScreen(editButton.PointToScreen(new Point(editButton.ActualWidth / 2, editButton.ActualHeight / 2)));
                CardEditorWindow? window = null;
                RichTextBox? content = null;
                await WaitUntilAsync(() =>
                {
                    window = Application.Current.Windows.OfType<CardEditorWindow>().SingleOrDefault();
                    content = window?.EditorView.FindName("Editor") as RichTextBox;
                    return window is { IsActive: true } && content is { IsReadOnly: false, IsKeyboardFocusWithin: true };
                });
                Check(!cardPreview.IsOpen && window!.Owner is null, "从卡片预览打开独立编辑窗口并聚焦正文");
                return (window!, content!);
            }
            var cancelled = await OpenEditorAsync();
            new TextRange(cancelled.Content.Document.ContentStart, cancelled.Content.Document.ContentEnd).Text = "取消编辑样本";
            SaveScreenshot((FrameworkElement)cancelled.Window.Content, "card-preview-edit-cancel");
            SendChord(0x1b);
            await WaitUntilAsync(() => !cancelled.Window.IsVisible);
            Check((await repository.ReadTextEditAsync(richId)) is { Text: null, Rtf: not null }, "Esc 取消且保留原有仅 RTF 的记录");

            var savedEditor = await OpenEditorAsync(useShortcut: true);
            var editRange = new TextRange(savedEditor.Content.Document.ContentStart, savedEditor.Content.Document.ContentEnd);
            editRange.Text = "编辑后仍是同一卡片";
            new TextRange(savedEditor.Content.Document.ContentStart, savedEditor.Content.Document.ContentEnd)
                .ApplyPropertyValue(TextElement.FontWeightProperty, FontWeights.Bold);
            await WaitUntilAsync(() => ((Button)savedEditor.Window.EditorView.FindName("SaveEdit")).IsEnabled);
            SaveScreenshot((FrameworkElement)savedEditor.Window.Content, "card-preview-edit-save");
            SendChord(0x11, 0x53);
            await WaitUntilAsync(() => !savedEditor.Window.IsVisible);
            Check((await repository.SearchAsync("编辑后仍是")).Items.Single().Id == richId &&
                (await repository.ReadTextEditAsync(richId)) is { Text: "编辑后仍是同一卡片", Rtf: not null },
                "Ctrl+S 保存富文本并更新相同记录的搜索结果");
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            await WaitUntilAsync(() => list.SelectedItem is CardSlot slot && slot.Entry.Preview == "编辑后仍是同一卡片");
            SaveScreenshot(panel, "card-preview-edit-result");

            list.Focus();
            SendChord(0x20);
            await WaitUntilAsync(() => cardPreview.IsOpen && previewBody.Content is RichTextBox);
            var detachContent = previewBody.Content;
            var previewHeader = (FrameworkElement)panel.FindName("CardPreviewHeader");
            await VerifyPreviewHeaderAsync(panel, previewSurface, sharePreviewButton, (Button)panel.FindName("EditCardPreviewButton"), Check);
            var anchoredTitle = (TextBlock)panel.FindName("CardPreviewTitle");
            TextBox? PreviewTitleInput(DependencyObject surface) => Descendants<TextBox>(surface)
                .SingleOrDefault(editor => editor.Name == "PreviewTitleInput" && editor.IsKeyboardFocusWithin);
            const string previewTitleSample = "预览标题对照";
            var anchoredTitleInputFrame = await MeasureFrameAsync(() => SendChord(0x11, 0x52),
                () => PreviewTitleInput(previewSurface) is { IsArrangeValid: true });
            Console.WriteLine(FormattableString.Invariant($"Anchored preview rename shortcut to editable frame: {anchoredTitleInputFrame:F2} ms"));
            SendUnicodeText(previewTitleSample);
            await WaitUntilAsync(() => PreviewTitleInput(previewSurface)?.Text == previewTitleSample);
            SaveScreenshot(previewSurface, "card-preview-title-edit");
            SendChord(0x0D);
            await WaitUntilAsync(async () => anchoredTitle.Text == previewTitleSample &&
                (await repository.ReadEntryAsync(richId))?.Title == previewTitleSample);
            Check(cardPreview.IsOpen && ReferenceEquals(previewBody.Content, detachContent) &&
                list.SelectedItem is CardSlot { Entry.DisplayTitle: previewTitleSample },
                "附着预览 Ctrl+R 改名后原卡片同步，保留相同的预览正文控件");
            SaveScreenshot(previewSurface, "card-preview-title-saved");
            var grouping = await repository.CreateGroupAsync("预览归类对照");
            await repository.SetGroupColorAsync(grouping.Id, 0);
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            await WaitUntilAsync(() => slide.Y == 0 && Descendants<Button>(panel).Any(tab => Equals(tab.Tag, grouping.Id)));
            var anchorGroupButton = (PreviewGroupButton)panel.FindName("CardPreviewGroup");
            async Task<ContextMenu> OpenPreviewGroupsAsync(PreviewGroupButton button, string label)
            {
                var point = button.PointToScreen(new Point(button.ActualWidth / 2, button.ActualHeight / 2));
                var frame = await MeasureFrameAsync(() => ClickScreen(point),
                    () => button.ContextMenu is { IsOpen: true, IsArrangeValid: true });
                Console.WriteLine(FormattableString.Invariant($"Preview groups ({label}) click to first menu frame: {frame:F2} ms"));
                return button.ContextMenu;
            }
            void ClickPreviewGroupChoice(ContextMenu menu, string title)
            {
                var item = menu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, title));
                menu.UpdateLayout();
                ClickScreen(item.PointToScreen(new Point(item.ActualWidth / 2, item.ActualHeight / 2)));
            }
            SaveScreenshot(previewSurface, "card-preview-group-unpinned");
            var groupPicker = await OpenPreviewGroupsAsync(anchorGroupButton, "anchored");
            Check(groupPicker.Items.OfType<MenuItem>().All(item => !item.IsChecked && !Equals(item.Header, "取消固定")),
                "未固定时菜单显示分组候选和创建项");
            SaveScreenshot(groupPicker, "card-preview-group-menu");
            ClickPreviewGroupChoice(groupPicker, grouping.Name);
            await WaitUntilAsync(async () => !groupPicker.IsOpen && list.SelectedItem is CardSlot slot && slot.Entry.GroupId == grouping.Id &&
                (await repository.ReadEntryAsync(richId))?.GroupId == grouping.Id);
            Check(cardPreview.IsOpen && ReferenceEquals(previewBody.Content, detachContent) &&
                ReferenceEquals(Descendants<System.Windows.Shapes.Ellipse>(anchorGroupButton).Single().Fill, panel.GroupColor(0)),
                "在附着预览归类时亮起分组色且复用同一正文控件");
            SaveScreenshot(previewSurface, "card-preview-group-pinned");
            SaveScreenshot(previewSurface, "card-preview-before-detach");
            var grab = new Point(previewHeader.ActualWidth / 2, previewHeader.ActualHeight / 2);
            var pressed = previewHeader.PointToScreen(grab);
            var detachedStart = previewSurface.PointToScreen(new Point());
            var horizontal = pressed.X + 96 < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth ? 96 : -96;
            var drop = new Point(pressed.X + horizontal, pressed.Y);
            CardPreviewWindow? detachedWindow = null;
            long dragThresholdAt = 0;
            var firstDetachedFrame = new TaskCompletionSource<double>(TaskCreationOptions.RunContinuationsAsynchronously);
            void ObserveDetachedFrame(object? _, EventArgs args)
            {
                var start = Interlocked.Read(ref dragThresholdAt);
                if (start == 0 || cardPreview.IsOpen ||
                    Application.Current.Windows.OfType<CardPreviewWindow>().SingleOrDefault() is not { IsVisible: true } window ||
                    !window.Surface.IsArrangeValid || window.Surface.ActualWidth <= 0) return;
                firstDetachedFrame.TrySetResult(System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            }
            CompositionTarget.Rendering += ObserveDetachedFrame;
            try
            {
                await DragScreenToAsync(previewHeader, drop, null, beforeThresholdMovement: timestamp =>
                    Interlocked.Exchange(ref dragThresholdAt, timestamp));
                var frame = await firstDetachedFrame.Task.WaitAsync(TimeSpan.FromSeconds(5));
                Console.WriteLine(FormattableString.Invariant($"Preview detach movement to first WPF frame: {frame:F2} ms"));
            }
            finally { CompositionTarget.Rendering -= ObserveDetachedFrame; }
            await WaitUntilAsync(() => !cardPreview.IsOpen &&
                (detachedWindow = Application.Current.Windows.OfType<CardPreviewWindow>().SingleOrDefault()) is { IsVisible: true });
            var detached = detachedWindow!;
            var detachedBody = (ContentControl)detached.FindName("PreviewBody");
            var detachedOrigin = detached.Surface.PointToScreen(new Point());
            Check(detached.Owner is null && ReferenceEquals(detachContent, detachedBody.Content) &&
                Math.Abs(detachedOrigin.X - detachedStart.X - horizontal) <= 3,
                "拖离预览跟随指针并直接复用已加载的富文本视图");
            panel.Dismiss();
            Check(detached.IsVisible, "关闭主面板后独立预览保持可见");
            SaveScreenshot(detached.Surface, "card-preview-detached");
            VerifyPreviewHeaderGeometry(detached.Surface, (Button)detached.FindName("PreviewShare"),
                (Button)detached.FindName("EditPreview"), Check);
            SaveScreenshot(detached.Surface, "preview-header-detached-idle");
            var detachedGroupButton = (PreviewGroupButton)detached.FindName("PreviewGroup");
            var detachedGroupDot = Descendants<System.Windows.Shapes.Ellipse>(detachedGroupButton).Single();
            var detachedThemeFrame = await MeasureFrameAsync(() => panel.ApplyPanelAppearance(true), () =>
                ((Border)detached.FindName("ReadOnlySurface")).Background is SolidColorBrush { Color.R: 48 } &&
                ((TextBlock)detached.FindName("PreviewTitle")).Foreground is SolidColorBrush { Color.R: 238 } &&
                ReferenceEquals(detachedGroupDot.Fill, panel.GroupColor(0)) &&
                detachedGroupDot.Fill is SolidColorBrush { Color: { R: 255, G: 66, B: 69 } });
            Check(ReferenceEquals(detachedBody.Content, detachContent) && detached.IsVisible,
                "主面板收起后切换外观，独立预览保持打开并复用富文本");
            Console.WriteLine(FormattableString.Invariant($"Detached preview theme switch to WPF frame: {detachedThemeFrame:F2} ms"));
            SaveScreenshot(detached.Surface, "preview-detached-rich-text-dark");
            panel.ApplyPanelAppearance(false);

            var detachedHandle = new WindowInteropHelper(detached).Handle;
            var detachedGroupMenu = await OpenPreviewGroupsAsync(detachedGroupButton, "detached");
            Check(detachedGroupMenu.Items.OfType<MenuItem>().Single(item => item.IsChecked).Header as string == grouping.Name,
                "拖离后菜单准确勾选原分组");
            ClickPreviewGroupChoice(detachedGroupMenu, "创建 Pasto...");
            long? createdPreviewGroup = null;
            await WaitUntilAsync(async () => !detachedGroupMenu.IsOpen && (createdPreviewGroup =
                (await repository.ReadEntryAsync(richId))?.GroupId) is not null && createdPreviewGroup != grouping.Id);
            var cancellationMenu = await OpenPreviewGroupsAsync(detachedGroupButton, "new group");
            Check(cancellationMenu.Items.OfType<MenuItem>().Single(item => item.IsChecked).Header as string == "未命名",
                "从独立预览创建默认名称的分组并立即归类");
            SaveScreenshot(cancellationMenu, "card-preview-group-detached-menu");
            ClickPreviewGroupChoice(cancellationMenu, "取消固定");
            await WaitUntilAsync(async () => !cancellationMenu.IsOpen &&
                Descendants<System.Windows.Shapes.Ellipse>(detachedGroupButton).Single().Fill is null &&
                (await repository.ReadEntryAsync(richId)) is { GroupId: null, IsInHistory: true });
            Check(new WindowInteropHelper(detached).Handle == detachedHandle && ReferenceEquals(detachedBody.Content, detachContent),
                "取消固定保留历史卡片、同一个独立窗口及正文控件");
            await repository.DeleteGroupAsync(createdPreviewGroup!.Value);
            await repository.DeleteGroupAsync(grouping.Id);
            var detachedTitle = (TextBlock)detached.FindName("PreviewTitle");
            Check(detachedTitle.Text == previewTitleSample, "拖离后独立预览沿用已保存标题");
            var detachedTitleInputFrame = await MeasureFrameAsync(
                () => ClickScreen(detachedTitle.PointToScreen(new Point(4, detachedTitle.ActualHeight / 2))),
                () => PreviewTitleInput(detached.Surface) is { IsArrangeValid: true });
            Console.WriteLine(FormattableString.Invariant($"Detached preview title click to editable frame: {detachedTitleInputFrame:F2} ms"));
            SendChord(0x08);
            await WaitUntilAsync(() => PreviewTitleInput(detached.Surface)?.Text == "");
            var detachedTextBox = (RichTextBox)detachedBody.Content;
            ClickScreen(detachedTextBox.PointToScreen(new Point(35, 35)));
            var kindLabel = (await repository.ReadEntryAsync(richId))!.KindLabel;
            await WaitUntilAsync(async () => detachedTitle.Text == kindLabel &&
                (await repository.ReadEntryAsync(richId)) is { Title: null });
            Check(ReferenceEquals(detachedBody.Content, detachContent) &&
                new WindowInteropHelper(detached).Handle == detachedHandle,
                "点击正文提交空标题，恢复类型名并保留独立窗口和正文控件");
            SaveScreenshot(detached.Surface, "card-preview-title-detached-cleared");
            var editSurface = (ContentControl)detached.FindName("EditSurface");
            async Task<CardEditorView> EditDetachedPreviewAsync(Action begin)
            {
                var frame = await MeasureFrameAsync(begin, () => editSurface.IsVisible &&
                    editSurface.Content is CardEditorView editor &&
                    editor.FindName("Editor") is RichTextBox { IsReadOnly: false, IsKeyboardFocusWithin: true });
                Console.WriteLine(FormattableString.Invariant($"Standalone preview to editable WPF frame: {frame:F2} ms"));
                Check(detached.IsActive && Window.GetWindow(editSurface) == detached &&
                    new WindowInteropHelper(detached).Handle == detachedHandle &&
                    !Application.Current.Windows.OfType<CardEditorWindow>().Any(),
                    "独立预览在同一个 HWND 内编辑并聚焦正文");
                return (CardEditorView)editSurface.Content;
            }

            var detachedCancel = await EditDetachedPreviewAsync(() => SendChord(0x11, 0x45));
            var cancelDraft = (RichTextBox)detachedCancel.FindName("Editor");
            new TextRange(cancelDraft.Document.ContentStart, cancelDraft.Document.ContentEnd).Text = "取消独立编辑样本";
            SaveScreenshot(detached.Surface, "card-preview-detached-edit");
            SendChord(0x1b);
            await WaitUntilAsync(() => !detached.IsEditing && detached.IsActive);
            Check(ReferenceEquals(detachContent, detachedBody.Content) &&
                (await repository.ReadTextEditAsync(richId))?.Text == "编辑后仍是同一卡片",
                "取消编辑后原预览和存储内容都保持原样");
            SaveScreenshot(detached.Surface, "card-preview-detached-cancelled");

            var detachedEdit = (Button)detached.FindName("EditPreview");
            var detachedSave = await EditDetachedPreviewAsync(() => ClickScreen(detachedEdit.PointToScreen(
                new Point(detachedEdit.ActualWidth / 2, detachedEdit.ActualHeight / 2))));
            var detachedEditor = (RichTextBox)detachedSave.FindName("Editor");
            const string detachedText = "独立预览保存后的合成文本";
            new TextRange(detachedEditor.Document.ContentStart, detachedEditor.Document.ContentEnd).Text = detachedText;
            await WaitUntilAsync(() => ((Button)detachedSave.FindName("SaveEdit")).IsEnabled);
            SendChord(0x11, 0x53);
            await WaitUntilAsync(() => !detached.IsEditing && detached.IsActive &&
                detachedBody.Content is RichTextBox changed &&
                new TextRange(changed.Document.ContentStart, changed.Document.ContentEnd).Text.StartsWith(detachedText));
            Check(new WindowInteropHelper(detached).Handle == detachedHandle &&
                detached.Surface.PointToScreen(new Point()) == detachedOrigin &&
                (await repository.ReadTextEditAsync(richId))?.Text == detachedText,
                "保存后同一个 HWND 在原位置显示已保存的文本");
            SaveScreenshot(detached.Surface, "card-preview-detached-saved");
            SendChord(0x11, 0x52);
            await WaitUntilAsync(() => PreviewTitleInput(detached.Surface) is not null);
            SendUnicodeText("取消预览标题");
            await WaitUntilAsync(() => PreviewTitleInput(detached.Surface)?.Text == "取消预览标题");
            SendChord(0x1b);
            await WaitUntilAsync(() => !detached.IsVisible);
            Check(!Application.Current.Windows.OfType<CardPreviewWindow>().Any() &&
                (await repository.ReadEntryAsync(richId)) is { Title: null, Preview: detachedText },
                "Esc 取消标题修改并关闭独立预览，保留已保存正文");
            var groupOnlyOwner = await repository.CreateGroupAsync("仅分组预览对照");
            var groupOnlyId = await repository.SaveAsync(CaptureBurstText("仅保存在分组中的预览样本"), groupOnlyOwner.Id);
            panel.ShowStandaloneCardPreview((await repository.ReadEntryAsync(groupOnlyId))!);
            await WaitUntilAsync(() => Application.Current.Windows.OfType<CardPreviewWindow>().Any(window => window.IsVisible));
            var groupOnlyWindow = Application.Current.Windows.OfType<CardPreviewWindow>().Single();
            var groupOnlyMenu = await OpenPreviewGroupsAsync((PreviewGroupButton)groupOnlyWindow.FindName("PreviewGroup"), "group only");
            ClickPreviewGroupChoice(groupOnlyMenu, "取消固定");
            await WaitUntilAsync(async () => !groupOnlyWindow.IsVisible && await repository.ReadEntryAsync(groupOnlyId) is null);
            Check(true, "仅分组卡片取消固定后删除并关闭预览");
            await repository.DeleteGroupAsync(groupOnlyOwner.Id);
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());

            var resizeHandle = (Border)panel.FindName("PanelResizeHandle");
            var resizedWindowHandle = new WindowInteropHelper(panel).Handle;
            await WaitUntilAsync(() => slide.Y == 0 && resizeHandle.IsVisible);
            var panelScale = NativeMethods.GetDpiForWindow(resizedWindowHandle) / 96.0;
            Check(NativeMethods.GetWindowRect(resizedWindowHandle, out var initialPanelBounds), "读取调整前的面板位置");
            Check(((Border)panel.FindName("PanelBackground")).Background is SolidColorBrush
                { Color: { A: 235, R: 180, G: 180, B: 180 } }, "面板底色保留透明度并使用校准灰色");
            var resizePoint = resizeHandle.PointToScreen(new Point(120, 5));
            var savedHeight = 0.0;
            var selectedBeforeResize = list.SelectedItem;
            panel.PanelHeightChanged += height => savedHeight = height;
            Check(SetCursorPos((int)resizePoint.X, (int)resizePoint.Y), "定位面板顶部拖动区");
            mouse_event(0x0002, 0, 0, 0, IntPtr.Zero);
            try
            {
                await WaitUntilAsync(() => resizeHandle.IsMouseCaptured);
                Check(SetCursorPos((int)resizePoint.X, (int)(resizePoint.Y - 48 * panelScale)), "拖动面板顶部 48 点");
                await WaitUntilAsync(() => Math.Abs(panel.CardSide - 280) < 2);
                Check(NativeMethods.GetWindowRect(resizedWindowHandle, out var resizedPanelBounds) &&
                    resizedPanelBounds.Bottom == initialPanelBounds.Bottom &&
                    resizedPanelBounds.Top < initialPanelBounds.Top &&
                    ReferenceEquals(selectedBeforeResize, list.SelectedItem), "拖动时卡片增大，底边及选择保持原位");
                SaveScreenshot(panel, "panel-resize-drag");
            }
            finally { mouse_event(0x0004, 0, 0, 0, IntPtr.Zero); }
            await WaitUntilAsync(() => Math.Abs(savedHeight - 372) < 2);
            var heightPath = Path.Combine(directory, "panel-size-test.json");
            new WindowsPreferences { PanelHeight = savedHeight }.Save(heightPath);
            Check(WindowsPreferences.Read(heightPath).PanelHeight == savedHeight, "结束拖动后高度可随设置读取");
            panel.Hide();
            panel.PreferredPanelHeight = WindowsPreferences.Read(heightPath).PanelHeight;
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            await WaitUntilAsync(() => slide.Y == 0 && Math.Abs(panel.CardSide - 280) < 2);
            var resetPoint = resizeHandle.PointToScreen(new Point(120, 5));
            ClickScreen(resetPoint);
            await Task.Delay(65);
            ClickScreen(resetPoint);
            await WaitUntilAsync(() => savedHeight == 324 && Math.Abs(panel.CardSide - 232) < 1);
            SaveScreenshot(panel, "panel-resize-reset");
            Check(NativeMethods.GetWindowRect(resizedWindowHandle, out var resetBounds) &&
                resetBounds.Top == initialPanelBounds.Top && resetBounds.Bottom == initialPanelBounds.Bottom,
                "双击顶部恢复默认高度和卡片尺寸");

            var tabStrip = (StackPanel)panel.FindName("GroupTabs");
            var dropTarget = FindGroup("点击卡片提交");
            var dropGroupId = (long)dropTarget.Tag;
            var targetIndex = tabStrip.Children.IndexOf(dropTarget);
            await DragScreenAsync(history, dropTarget, () =>
            {
                Check(PanelWindow.GetIsTabDropTarget(dropTarget), "拖动时目标胶囊出现落点底色");
                var preview = Application.Current.Windows.OfType<DragPreviewWindow>().Single(window => window.IsVisible);
                Check(preview.Content is Image { Source.IsFrozen: true } &&
                    NativeMethods.GetForegroundWindow() == resizedWindowHandle,
                    "拖动缩略图为冻结的源视觉，标签仍然接收落点并保持窗口焦点");
                SaveScreenshot(panel, "group-tab-drop-target");
                SaveScreenshot((FrameworkElement)preview.Content, "group-tab-drag-preview");
            });
            await WaitUntilAsync(() => tabStrip.Children.IndexOf(history) == targetIndex);
            Check(Selector.GetIsSelected(history) && (await repository.ReadTabsAsync()).HistoryIndex == targetIndex &&
                ReferenceEquals(dropTarget, FindGroup("点击卡片提交")),
                "拖动剪贴板标签保留选中状态、复用目标控件并写入顺序");
            SaveScreenshot(panel, "group-tab-reordered");
            var cardToDrag = (ListBoxItem)list.ItemContainerGenerator.ContainerFromItem(list.SelectedItem);
            var draggedId = ((CardSlot)cardToDrag.DataContext).Entry.Id;
            await DragScreenAsync(cardToDrag, dropTarget, () =>
            {
                var preview = Application.Current.Windows.OfType<DragPreviewWindow>().Single(window => window.IsVisible);
                Check(preview.Content is Image { Source: BitmapSource { PixelWidth: > 100 } },
                    "拖动卡片显示当前卡片的缩略图");
                SaveScreenshot((FrameworkElement)preview.Content, "group-card-drag-preview");
            });
            await WaitUntilAsync(async () =>
                (await repository.SearchAsync("", groupId: dropGroupId)).Items.Any(entry => entry.Id == draggedId));
            Check((await repository.SearchAsync("", groupId: dropGroupId)).Items.Any(entry => entry.Id == draggedId),
                "拖卡片到分组后同一记录归类");
            dropTarget.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => list.SelectedItem is CardSlot selected && selected.Entry.Id == draggedId &&
                list.ItemContainerGenerator.ContainerFromItem(selected) is ListBoxItem);
            SaveScreenshot(panel, "group-card-after-drop");
            cardToDrag = (ListBoxItem)list.ItemContainerGenerator.ContainerFromItem(list.SelectedItem);
            await DragScreenAsync(cardToDrag, history);
            await WaitUntilAsync(async () => (await repository.SearchAsync("")).Items[0].Id == draggedId);
            Check((await repository.SearchAsync("")).Items[0].Id == draggedId &&
                (await repository.SearchAsync("", groupId: dropGroupId)).Items.Any(entry => entry.Id == draggedId),
                "拖到剪贴板提升历史顺序并保留原分组");
            SendChord(0x11, 0x27);
            await WaitUntilAsync(() => Selector.GetIsSelected(history));
            Check(Selector.GetIsSelected(history), "重新排序后方向键沿实际显示顺序切换标签");

            await repository.AssignGroupAsync(draggedId, groupId: null);
            foreach (var value in new[] { "分组内排序 C", "分组内排序 B", "分组内排序 A" })
                await repository.SaveAsync(new(ClipboardKind.Text, value, "合成数据",
                    new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(value) }), dropGroupId);
            var reorderBefore = (await repository.SearchAsync("", groupId: dropGroupId)).Items.Select(entry => entry.Id).ToArray();
            Check(reorderBefore.Length == 3, "排序截图使用和 macOS 一致的三个合成卡片");
            dropTarget.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => list.Items.Cast<CardSlot>().Select(slot => slot.Entry.Id).SequenceEqual(reorderBefore) &&
                list.ItemContainerGenerator.ContainerFromIndex(2) is ListBoxItem);
            KeyPress(Key.Right);
            KeyPress(Key.Right);
            await WaitUntilAsync(() => list.SelectedItem is CardSlot selected && selected.Entry.Id == reorderBefore[2]);
            SaveScreenshot(panel, "group-card-order-before");
            var head = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0);
            var thirdGroupCard = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(2);
            using var orderConnection = new SqliteConnection(new SqliteConnectionStringBuilder
                { DataSource = Path.Combine(directory, "history.db") }.ToString());
            orderConnection.Open();
            var between = new[] { reorderBefore[0], reorderBefore[2], reorderBefore[1] };
            using (var busy = orderConnection.BeginTransaction(deferred: false))
            {
                long released = 0;
                await DragScreenToAsync(thirdGroupCard, head.PointToScreen(new Point(head.ActualWidth + 8, head.ActualHeight / 2)),
                    null, beforeRelease: timestamp => released = timestamp);
                await WaitUntilAsync(() => list.Items.Cast<CardSlot>().Select(slot => slot.Entry.Id).SequenceEqual(between));
                Console.WriteLine(FormattableString.Invariant(
                    $"Group reorder release to observed order while commit is locked: {System.Diagnostics.Stopwatch.GetElapsedTime(released).TotalMilliseconds:F2} ms."));
                Check(list.SelectedItem is CardSlot pendingOrder && pendingOrder.Entry.Id == reorderBefore[2],
                    "数据库暂不可写时显示重排并保持被拖卡片的选择");
                SaveScreenshot(panel, "group-card-order-between-writing");
                busy.Rollback();
            }
            Check((await repository.SearchAsync("", groupId: dropGroupId)).Items.Select(item => item.Id).SequenceEqual(between),
                "数据库解除占用后提交相同的组内顺序");
            SaveScreenshot(panel, "group-card-order-between");
            thirdGroupCard = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(1);
            await DragScreenToAsync(thirdGroupCard, head.PointToScreen(new Point(-12, head.ActualHeight / 2)), () =>
            {
                SaveScreenshot(panel, "group-card-order-drag-before");
                return Task.CompletedTask;
            });
            await WaitUntilAsync(() => ((CardSlot)list.Items[0]).Entry.Id == reorderBefore[2]);
            var reorderAfter = new[] { reorderBefore[2], reorderBefore[0], reorderBefore[1] }.Concat(reorderBefore.Skip(3));
            Check((await repository.SearchAsync("", groupId: dropGroupId)).Items.Select(item => item.Id).SequenceEqual(reorderAfter) &&
                list.SelectedItem is CardSlot reordered && reordered.Entry.Id == reorderBefore[2],
                "拖到首张左侧留白时重排分组并保留被拖卡片的选择");
            SaveScreenshot(panel, "group-card-order-after");
            head = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0);
            thirdGroupCard = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(2);
            await DragScreenToAsync(head, thirdGroupCard.PointToScreen(new Point(thirdGroupCard.ActualWidth + 16, thirdGroupCard.ActualHeight / 2)), null);
            await WaitUntilAsync(() => ((CardSlot)list.Items[2]).Entry.Id == reorderBefore[2]);
            Check(list.Items.Cast<CardSlot>().Select(slot => slot.Entry.Id).SequenceEqual(reorderBefore),
                "拖到末张右侧留白时放在卡片之后");
            SaveScreenshot(panel, "group-card-order-restored");
            Check((await repository.SearchAsync("", groupId: dropGroupId)).Items.Select(item => item.Id).SequenceEqual(reorderBefore),
                "尾部落点保存成功");
            using (var reject = orderConnection.CreateCommand())
            {
                reject.CommandText = """
                    CREATE TRIGGER qa_reject_card_order BEFORE UPDATE ON group_item_order
                    BEGIN SELECT RAISE(ABORT, 'Synthetic group reorder failure'); END
                    """;
                reject.ExecuteNonQuery();
                try
                {
                    thirdGroupCard = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(2);
                    head = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0);
                    await DragScreenToAsync(thirdGroupCard, head.PointToScreen(new Point(head.ActualWidth + 8, head.ActualHeight / 2)), null);
                    await WaitUntilAsync(() => panel.FindName("_status") is TextBlock status &&
                        status.IsVisible && status.Text.StartsWith("调整卡片顺序失败。", StringComparison.Ordinal));
                    Check(list.Items.Cast<CardSlot>().Select(slot => slot.Entry.Id).SequenceEqual(reorderBefore) &&
                        list.SelectedItem is CardSlot restoredOrder && restoredOrder.Entry.Id == reorderBefore[2],
                        "保存失败后恢复原顺序并保留被拖卡片的选择");
                    SaveScreenshot(panel, "group-card-order-rollback");
                }
                finally
                {
                    reject.CommandText = "DROP TRIGGER qa_reject_card_order";
                    reject.ExecuteNonQuery();
                }
            }

            for (var index = 0; index < 24; index++) await repository.CreateGroupAsync($"用于边缘拖放的分组 {index:D2}");
            panel.Hide();
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            var groupViewport = (ScrollViewer)panel.FindName("GroupViewport");
            await WaitUntilAsync(() => slide.Y == 0 && groupViewport.ScrollableWidth > 400);
            history.BringIntoView();
            await WaitUntilAsync(() => history.IsVisible && history.IsArrangeValid &&
                new Rect(groupViewport.RenderSize).Contains(history.TranslatePoint(
                    new Point(history.ActualWidth / 2, history.ActualHeight / 2), groupViewport)));
            var initialScroll = groupViewport.HorizontalOffset;
            var savedTabs = await repository.ReadTabsAsync();
            var rightEdge = groupViewport.PointToScreen(new Point(groupViewport.ActualWidth - 3, groupViewport.ActualHeight / 2));
            await DragScreenToAsync(history, rightEdge, async () =>
            {
                await WaitUntilAsync(() => groupViewport.HorizontalOffset >= initialScroll + 50);
                Check(NativeMethods.GetCursorPos(out var cursor) && Math.Abs(cursor.X - rightEdge.X) < 2 &&
                    Math.Abs(cursor.Y - rightEdge.Y) < 2, "光标停在边缘时标签继续自动滚动");
                SaveScreenshot(panel, "group-tab-drag-edge-scroll");
                SendChord(0x1b);
            });
            await WaitUntilAsync(() => !Application.Current.Windows.OfType<DragPreviewWindow>().Any());
            var afterCancelledDrag = await repository.ReadTabsAsync();
            Check(savedTabs.HistoryIndex == afterCancelledDrag.HistoryIndex &&
                savedTabs.Groups.SequenceEqual(afterCancelledDrag.Groups), "取消拖动后关闭预览并保留原排序");

            await VerifyExternalDragAsync(directory, panel, list, repository, file, image, Check);

            long blueId = 0;
            foreach (var value in new[] { "f8e9ac", "#00a3fF" })
            {
                Clipboard.SetText(value);
                ClipboardCapture? color = null;
                await WaitUntilAsync(() =>
                {
                    while (captures.Reader.TryRead(out var captured))
                    {
                        if (captured.Snapshot.Text != value) continue;
                        color = captured.Snapshot.Encode(captured.Source.Name);
                        return true;
                    }
                    return false;
                });
                Check(color!.Kind == ClipboardKind.Color, "系统剪贴板将六位颜色采集为颜色类型");
                blueId = await repository.SaveAsync(color);
            }
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            history.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            panel.RefreshHistory();
            scroller.ScrollToLeftEnd();
            await WaitUntilAsync(() => slide.Y == 0 && list.Items[0] is CardSlot firstColor && firstColor.Entry.Id == blueId &&
                Descendants<TextBlock>(list).Any(text => text is { Name: "ColorCode", Text: "#F8E9AC" }));
            var swatches = Descendants<Border>(list).Where(border => border.Name == "ColorSwatch").ToArray();
            var codes = Descendants<TextBlock>(list).Where(label => label.Name == "ColorCode").ToArray();
            Check(codes[0].Text == "#00A3FF" && codes[1].Text == "#F8E9AC" &&
                swatches[0].Background is SolidColorBrush blue && blue.Color == Color.FromRgb(0, 163, 255) &&
                codes[0].Foreground is SolidColorBrush lightInk && lightInk.Color.R == 255 &&
                codes[1].Foreground is SolidColorBrush darkInk && darkInk.Color.R == 0,
                "颜色卡片显示实际色块、居中大写色值和深浅字色");
            SaveScreenshot(panel, "color-cards");
            list.SelectedIndex = 0;
            list.Focus();
            SendChord(0x20);
            await WaitUntilAsync(() => cardPreview.IsOpen && previewBody.Content is Border
                { Child: TextBlock { Text: "#00A3FF" } });
            Check(previewFooter.Text.StartsWith("RGB 0, 164, 256", StringComparison.Ordinal) &&
                previewFooter.Text.Contains("HSL ", StringComparison.Ordinal) && previewFooter.Text.Contains("HSB ", StringComparison.Ordinal),
                "颜色预览直接显示色块和 RGB、HSL、HSB 数值");
            SaveScreenshot(previewSurface, "color-preview");
            SendChord(0x20);
            await WaitUntilAsync(() => !cardPreview.IsOpen);
            await clipboard.WriteAsync(await repository.ReadFormatsAsync(blueId));
            Check(Clipboard.GetText() == "#00a3fF", "颜色写回保留原始大小写");
            SendChord(0x11, 0x46);
            await WaitUntilAsync(() => search.IsKeyboardFocusWithin);
            var colorsFilter = await OpenFilterOptionAsync("颜色");
            colorsFilter.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => list.Items.Count == 2 && list.Items.OfType<CardSlot>().All(slot => slot.Entry.Kind == ClipboardKind.Color));
            SaveScreenshot(panel, "color-search-filter");

            async Task<(CardEditorWindow Editor, CardColorPickerWindow Picker)> OpenColorEditorAsync()
            {
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                await WaitUntilAsync(() => slide.Y == 0 && list.Items.Count == 2 &&
                    list.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem);
                list.SelectedIndex = 0;
                list.Focus();
                SendChord(0x20);
                var edit = (Button)panel.FindName("EditCardPreviewButton");
                await WaitUntilAsync(() => cardPreview.IsOpen && edit.IsVisible);
                edit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                await WaitUntilAsync(() => Application.Current.Windows.OfType<CardColorPickerWindow>().Any(window => window.IsVisible));
                var picker = Application.Current.Windows.OfType<CardColorPickerWindow>().Single();
                return ((CardEditorWindow)picker.Owner, picker);
            }
            var (colorEditor, picker) = await OpenColorEditorAsync();
            var saveColor = (Button)colorEditor.EditorView.FindName("SaveEdit");
            var colorLabel = (TextBlock)colorEditor.EditorView.FindName("EditColorCode");
            var hexInput = (TextBox)picker.FindName("HexInput");
            Check(!saveColor.IsEnabled && colorLabel.Text == "#00A3FF" &&
                panel.PreviewWindowHandles.Contains(new WindowInteropHelper(picker).Handle),
                "颜色编辑从原色开始并将调色窗口纳入屏幕共享设置");
            SaveScreenshot(colorEditor, "color-edit");
            SaveScreenshot(picker, "color-picker");
            var brightness = (Slider)picker.FindName("Brightness");
            brightness.Value = 0.55;
            Check(brightness.IsDirectionReversed && saveColor.IsEnabled && colorLabel.Text != "#00A3FF",
                "亮度滑块与 macOS 同方向并立即更新颜色");
            SaveScreenshot(picker, "color-picker-brightness");
            var wheel = (Canvas)picker.FindName("Wheel");
            var adjustedBrightness = colorLabel.Text;
            var colorFrame = await MeasureFrameAsync(
                () => ClickScreen(wheel.PointToScreen(new Point(wheel.ActualWidth * 0.75, wheel.ActualHeight / 2))),
                () => saveColor.IsEnabled && colorLabel.Text != adjustedBrightness);
            Console.WriteLine(FormattableString.Invariant($"Color wheel click to WPF render: {colorFrame:F2} ms"));
            Check((await repository.ReadTextEditAsync(blueId))?.Text == "#00a3fF", "色轮调整立即预览且保存前不改历史");
            SendChord(0x1b);
            await WaitUntilAsync(() => !colorEditor.IsVisible && !picker.IsVisible);
            Check((await repository.ReadTextEditAsync(blueId))?.Text == "#00a3fF", "按 Esc 取消颜色编辑");

            (colorEditor, picker) = await OpenColorEditorAsync();
            hexInput = (TextBox)picker.FindName("HexInput");
            saveColor = (Button)colorEditor.EditorView.FindName("SaveEdit");
            colorLabel = (TextBlock)colorEditor.EditorView.FindName("EditColorCode");
            hexInput.Text = "#ABC";
            Check(!saveColor.IsEnabled, "无效色值禁用保存");
            hexInput.Text = "#8A2BE2";
            Check(saveColor.IsEnabled && colorLabel.Text == "#8A2BE2", "输入 HEX 后实时更新色块");
            SaveScreenshot(colorEditor, "color-edit-live");
            SendChord(0x11, 0x53);
            await WaitUntilAsync(() => !colorEditor.IsVisible && !picker.IsVisible);
            Check((await repository.SearchAsync("8A2BE2", kind: ClipboardKind.Color)).Items.Single().Id == blueId,
                "Ctrl+S 更新原卡片并重新索引颜色");
            await clipboard.WriteAsync(await repository.ReadFormatsAsync(blueId));
            Check(Clipboard.GetText() == "#8A2BE2", "编辑后的颜色回贴新色值");

            panel.ShowStandaloneCardPreview((await repository.ReadEntryAsync(blueId))!);
            var standaloneColor = Application.Current.Windows.OfType<CardPreviewWindow>().Single();
            var standaloneColorEdit = (Button)standaloneColor.FindName("EditPreview");
            standaloneColorEdit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => Application.Current.Windows.OfType<CardColorPickerWindow>().Any(window => window.IsActive));
            var inlinePicker = Application.Current.Windows.OfType<CardColorPickerWindow>().Single();
            Check(inlinePicker.Owner == standaloneColor && standaloneColor.IsEditing &&
                panel.PreviewWindowHandles.Contains(new WindowInteropHelper(inlinePicker).Handle),
                "独立窗口内编辑颜色保留原 HWND，并把其调色窗口纳入屏幕共享设置");
            SaveScreenshot(standaloneColor.Surface, "card-preview-inline-color-edit");
            SendChord(0x1b);
            await WaitUntilAsync(() => !inlinePicker.IsVisible && standaloneColor.IsActive && !standaloneColor.IsEditing);
            Check((await repository.ReadTextEditAsync(blueId))?.Text == "#8A2BE2", "关闭调色窗口后返回预览并保留原颜色");
            standaloneColor.Close();

            const int imageWidth = 120, imageHeight = 80;
            var imagePixels = new byte[imageWidth * imageHeight * 4];
            for (var y = 0; y < imageHeight; y++)
            for (var x = 0; x < imageWidth; x++)
            {
                var index = (y * imageWidth + x) * 4;
                if (x >= 60 && y >= 40) continue;
                imagePixels[index + (y >= 40 ? 0 : x >= 60 ? 1 : 2)] = 255;
                imagePixels[index + 3] = 255;
            }
            var imageSample = BitmapSource.Create(imageWidth, imageHeight, 96, 96, PixelFormats.Bgra32, null, imagePixels, imageWidth * 4);
            var imageOriginalPng = ClipboardService.EncodePng(imageSample);
            var editableImageId = await repository.SaveAsync(new(ClipboardKind.Image, "图片 120 × 80", "合成数据",
                new Dictionary<string, byte[]> { [ClipboardService.ImageFormat] = imageOriginalPng },
                ClipboardService.EncodeThumbnail(imageSample)));
            panel.ShowStandaloneCardPreview((await repository.ReadEntryAsync(editableImageId))!);
            var imageWindow = Application.Current.Windows.OfType<CardPreviewWindow>().Single();
            var imageWindowHandle = new WindowInteropHelper(imageWindow).Handle;
            var imagePreview = (ContentControl)imageWindow.FindName("PreviewBody");
            var imageEditor = (ContentControl)imageWindow.FindName("EditSurface");
            await WaitUntilAsync(() => imagePreview.Content is ImagePreviewCanvas { Source: { PixelWidth: imageWidth } });
            SaveScreenshot(imageWindow.Surface, "image-preview-rotation-original");

            async Task<CardEditorView> OpenImageEditorAsync()
            {
                var edit = (Button)imageWindow.FindName("EditPreview");
                ClickScreen(edit.PointToScreen(new Point(edit.ActualWidth / 2, edit.ActualHeight / 2)));
                await WaitUntilAsync(() => imageEditor.Content is CardEditorView view &&
                    ((Button)view.FindName("RotateImageRight")).IsEnabled && imageWindow.IsActive);
                return (CardEditorView)imageEditor.Content;
            }

            var imageEdit = await OpenImageEditorAsync();
            var rotateRight = (Button)imageEdit.FindName("RotateImageRight");
            var imageSave = (Button)imageEdit.FindName("SaveEdit");
            var imageDetails = (TextBlock)imageEdit.FindName("EditStatus");
            var rotatedView = (ImagePreviewCanvas)imageEdit.FindName("EditImage");
            SaveScreenshot(imageWindow.Surface, "image-preview-rotation-tools");
            SendChord(0x11, 0x4c);
            await WaitUntilAsync(() => rotatedView.QuarterTurns == 3 && imageSave.IsEnabled);
            SaveScreenshot(imageWindow.Surface, "image-preview-rotation-left");
            SendChord(0x11, 0x52);
            await WaitUntilAsync(() => !imageSave.IsEnabled && rotatedView.QuarterTurns == 0);
            var rotationFrame = await MeasureFrameAsync(() => ClickScreen(rotateRight.PointToScreen(
                new Point(rotateRight.ActualWidth / 2, rotateRight.ActualHeight / 2))),
                () => imageDetails.Text.EndsWith("80 × 120", StringComparison.Ordinal) && imageSave.IsEnabled);
            Console.WriteLine(FormattableString.Invariant($"Image rotation click to WPF frame: {rotationFrame:F2} ms"));
            SaveScreenshot(imageWindow.Surface, "image-preview-rotation-right");
            SendChord(0x11, 0x5a);
            await WaitUntilAsync(() => !imageSave.IsEnabled && imageDetails.Text.EndsWith("120 × 80", StringComparison.Ordinal));
            SaveScreenshot(imageWindow.Surface, "image-preview-rotation-undo");
            SendChord(0x11, 0x10, 0x5a);
            await WaitUntilAsync(() => imageSave.IsEnabled && imageDetails.Text.EndsWith("80 × 120", StringComparison.Ordinal));
            SendChord(0x1b);
            await WaitUntilAsync(() => !imageWindow.IsEditing);
            Check((await repository.ReadImageEditAsync(editableImageId))!.Png.SequenceEqual(imageOriginalPng),
                "取消图片旋转后原 PNG 字节保持原样");
            SaveScreenshot(imageWindow.Surface, "image-preview-rotation-cancelled");
            imageEdit = await OpenImageEditorAsync();
            imageSave = (Button)imageEdit.FindName("SaveEdit");
            SendChord(0x11, 0x52);
            await WaitUntilAsync(() => imageSave.IsEnabled);
            SendChord(0x11, 0x53);
            await WaitUntilAsync(() => !imageWindow.IsEditing &&
                imagePreview.Content is ImagePreviewCanvas { Source: { PixelWidth: imageHeight, PixelHeight: imageWidth } });
            Check(new WindowInteropHelper(imageWindow).Handle == imageWindowHandle, "保存后原窗口显示旋转后的图片");
            SaveScreenshot(imageWindow.Surface, "image-preview-rotation-saved");
            var savedImageFormats = await repository.ReadFormatsAsync(editableImageId);
            await clipboard.WriteAsync(savedImageFormats);
            Check(Clipboard.GetImage() is BitmapSource { PixelWidth: imageHeight, PixelHeight: imageWidth },
                "复制原卡片可获取旋转后完整分辨率的位图");
            var pixels = new byte[imageWidth * imageHeight * 4];
            using var savedImageStream = new MemoryStream(savedImageFormats[ClipboardService.ImageFormat], writable: false);
            var pngFrame = BitmapFrame.Create(savedImageStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            new FormatConvertedBitmap(pngFrame, PixelFormats.Bgra32, null, 0).CopyPixels(pixels, imageHeight * 4, 0);
            Check(pixels[0] == 255 && pixels[3] == 255 && pixels[(imageHeight - 1) * 4 + 2] == 255 &&
                pixels[(imageWidth - 1) * imageHeight * 4 + 3] == 0,
                "顺时针旋转按原像素变换颜色和透明区域");
            imageWindow.Close();

            const int zoomWidth = 960, zoomHeight = 600;
            var zoomPixels = new byte[zoomWidth * zoomHeight * 4];
            for (var y = 0; y < zoomHeight; y++)
            for (var x = 0; x < zoomWidth; x++)
            {
                var index = (y * zoomWidth + x) * 4;
                if (x >= zoomWidth / 2 && y >= zoomHeight / 2) continue;
                zoomPixels[index + (y >= zoomHeight / 2 ? 0 : x >= zoomWidth / 2 ? 1 : 2)] = 255;
                zoomPixels[index + 3] = 255;
            }
            var zoomBitmap = BitmapSource.Create(zoomWidth, zoomHeight, 96, 96, PixelFormats.Bgra32, null, zoomPixels, zoomWidth * 4);
            var zoomId = await repository.SaveAsync(new(ClipboardKind.Image, "图片缩放 960 × 600", "合成数据",
                new Dictionary<string, byte[]> { [ClipboardService.ImageFormat] = ClipboardService.EncodePng(zoomBitmap) }));
            panel.ShowStandaloneCardPreview((await repository.ReadEntryAsync(zoomId))!);
            var zoomWindow = Application.Current.Windows.OfType<CardPreviewWindow>().Single();
            var zoomBody = (ContentControl)zoomWindow.FindName("PreviewBody");
            await WaitUntilAsync(() => zoomBody.Content is ImagePreviewCanvas zoom &&
                zoom.Source?.PixelWidth == 768 && zoom.ImageBounds.Width > 0 && zoomWindow.IsActive);
            var zoomCanvas = (ImagePreviewCanvas)zoomBody.Content;
            var zoomShot = (FrameworkElement)zoomBody.Parent;
            var fitFrame = zoomCanvas.ImageBounds;
            Check(fitFrame.Width <= zoomCanvas.ActualWidth && fitFrame.Height <= zoomCanvas.ActualHeight,
                "大图初次打开完整显示并先解码较小的位图");
            SaveScreenshot(zoomShot, "image-zoom-initial");
            var zoomAnchor = zoomCanvas.PointToScreen(new Point(zoomCanvas.ActualWidth / 2, zoomCanvas.ActualHeight / 2));
            Check(SetCursorPos((int)zoomAnchor.X, (int)zoomAnchor.Y), "定位图片缩放锚点");
            var zoomFrameTime = await MeasureFrameAsync(() => SendWheel(0x0800, 480, modifier: 0x11),
                () => zoomCanvas.ImageBounds.Width > fitFrame.Width * 2);
            Console.WriteLine(FormattableString.Invariant($"Image wheel zoom to WPF frame: {zoomFrameTime:F2} ms"));
            await WaitUntilAsync(() => zoomCanvas.Source?.PixelWidth == zoomWidth);
            Check(ReferenceEquals(zoomBody.Content, zoomCanvas), "按需使用全分辨率位图并保留当前画布");
            SaveScreenshot(zoomShot, "image-zoom-in");
            var zoomedFrame = zoomCanvas.ImageBounds;
            await DragScreenToAsync(zoomCanvas, new Point(zoomAnchor.X + 55, zoomAnchor.Y + 20), null);
            await WaitUntilAsync(() => zoomCanvas.ImageBounds.X > zoomedFrame.X + 30 &&
                zoomCanvas.ImageBounds.Y > zoomedFrame.Y + 10);
            SaveScreenshot(zoomShot, "image-zoom-pan");
            SendWheel(0x0800, -960, modifier: 0x11);
            await WaitUntilAsync(() => zoomCanvas.ImageBounds == fitFrame);
            SaveScreenshot(zoomShot, "image-zoom-reset");
            zoomWindow.Close();

            if (ImageTextRecognition.IsAvailable || Environment.GetEnvironmentVariable("PASTO_REQUIRE_OCR") == "1")
            {
                Check(ImageTextRecognition.IsAvailable, "测试安装包含图片文字识别程序");
                using var asset = typeof(Program).Assembly.GetManifestResourceStream("Pasto.Windows.Tests.ocr-preview.png")!;
                using var sample = new MemoryStream();
                await asset.CopyToAsync(sample);
                var ocrId = await repository.SaveAsync(new(ClipboardKind.Image, "图片中文字合成样本", "合成数据",
                    new Dictionary<string, byte[]> { [ClipboardService.ImageFormat] = sample.ToArray() }));
                var ocrEntry = (await repository.ReadEntryAsync(ocrId))!;
                CardPreviewWindow? textWindow = null;
                ImagePreviewCanvas? textCanvas = null;
                var recognizedFrame = await MeasureFrameAsync(() => panel.ShowStandaloneCardPreview(ocrEntry), () =>
                    (textWindow = Application.Current.Windows.OfType<CardPreviewWindow>().SingleOrDefault()) is { IsVisible: true } &&
                    textWindow.FindName("PreviewBody") is ContentControl { Content: ImagePreviewCanvas canvas } &&
                    (textCanvas = canvas).TextLayout.Glyphs.Count > 0, TimeSpan.FromSeconds(20));
                Console.WriteLine(FormattableString.Invariant($"Image preview open to recognized text WPF frame: {recognizedFrame:F2} ms"));
                var ocr = textCanvas!;
                var ocrWindow = textWindow!;
                var textLayout = ocr.TextLayout;
                var transcript = textLayout.Selection(0, textLayout.Glyphs.Count);
                var compactTranscript = transcript.Replace(" ", "");
                Check(transcript.Contains("PASTO OCR TEST") &&
                    (compactTranscript.Contains("剪贴板") || compactTranscript.Contains("剪貼板")),
                    "实际 OCR 识别合成图片的中文和英文");
                SaveScreenshot(ocrWindow.Surface, "image-text-recognition");
                var firstWord = Enumerable.Range(0, textLayout.Glyphs.Count).Select(index => textLayout.WordRange(index, index))
                    .First(span => textLayout.Selection(span.Start, span.End) == "PASTO");
                var lastWord = Enumerable.Range(firstWord.End, textLayout.Glyphs.Count - firstWord.End)
                    .Select(index => textLayout.WordRange(index, index))
                    .First(span => textLayout.Selection(span.Start, span.End) == "TEST");
                Point CharacterPoint(int index, double fraction)
                {
                    var bounds = textLayout.Glyphs[index].InFrame(ocr.ImageBounds);
                    return ocr.PointToScreen(new Point(bounds.X + bounds.Width * fraction, bounds.Y + bounds.Height / 2));
                }
                var firstPoint = CharacterPoint(firstWord.Start, 0.2);
                await DragScreenToAsync(ocr, CharacterPoint(lastWord.End - 1, 0.8), null, startPoint: firstPoint);
                await WaitUntilAsync(() => ocr.SelectedImageText == "PASTO OCR TEST");
                ClickScreen(CharacterPoint(firstWord.Start + 2, 0.4));
                await WaitUntilAsync(() => ocr.SelectedImageText == "PASTO");
                SaveScreenshot(ocrWindow.Surface, "image-text-selection");
                var partialStart = firstWord.Start + 1;
                var partialEnd = firstWord.End - 1;
                await DragScreenToAsync(ocr, CharacterPoint(partialEnd - 1, 0.8), null,
                    startPoint: CharacterPoint(partialStart, 0.2));
                await WaitUntilAsync(() => ocr.SelectedImageText == "PASTO");
                SaveScreenshot(ocrWindow.Surface, "image-text-word-snap");
                var preZoom = ocr.ImageBounds;
                var anchorPoint = CharacterPoint(partialStart, 0.2);
                Check(SetCursorPos((int)anchorPoint.X, (int)anchorPoint.Y), "移动到图中文字的缩放锚点");
                SendWheel(0x0800, 268, modifier: 0x11);
                await WaitUntilAsync(() => ocr.ImageBounds.Width > preZoom.Width * 1.4);
                Check(ocr.SelectedImageText == "PASTO", "缩放后保留按单词吸附的选区");
                SaveScreenshot(ocrWindow.Surface, "image-text-word-snap-zoom");
                ClickScreen(CharacterPoint(partialStart, 0.2));
                await WaitUntilAsync(() => ocr.SelectedImageText == "PASTO");
                var copiedText = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                async void WriteOcrText(string text)
                {
                    try
                    {
                        await clipboard.WriteAsync(new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(text) });
                        copiedText.TrySetResult();
                    }
                    catch (Exception exception) { copiedText.TrySetException(exception); }
                }
                panel.ImageTextCopyRequested += WriteOcrText;
                try
                {
                    SendChord(0x11, 0x43);
                    await copiedText.Task.WaitAsync(TimeSpan.FromSeconds(6));
                    Check(Clipboard.GetText() == "PASTO", "在单词内部拖选后 Ctrl+C 复制完整单词");
                }
                finally
                {
                    panel.ImageTextCopyRequested -= WriteOcrText;
                    ocrWindow.Close();
                }

                using var linksAsset = typeof(Program).Assembly.GetManifestResourceStream("Pasto.Windows.Tests.ocr-links.png")!;
                using var linksImage = new MemoryStream();
                await linksAsset.CopyToAsync(linksImage);
                var linksId = await repository.SaveAsync(new(ClipboardKind.Image, "图片网址与邮箱样本", "合成数据",
                    new Dictionary<string, byte[]> { [ClipboardService.ImageFormat] = linksImage.ToArray() }));
                panel.ShowStandaloneCardPreview((await repository.ReadEntryAsync(linksId))!);
                var linksWindow = Application.Current.Windows.OfType<CardPreviewWindow>().Single();
                var linksBody = (ContentControl)linksWindow.FindName("PreviewBody");
                ImagePreviewCanvas? linksCanvas = null;
                await WaitUntilAsync(() => linksBody.Content is ImagePreviewCanvas canvas &&
                    (linksCanvas = canvas).TextLayout.Targets.Count == 2);
                var links = linksCanvas!;
                Point TargetCenter(ImageTextTarget target)
                {
                    var glyph = links.TextLayout.Glyphs[target.Start].InFrame(links.ImageBounds);
                    return links.PointToScreen(new Point(glyph.X + glyph.Width / 2, glyph.Y + glyph.Height / 2));
                }
                var link = links.TextLayout.Targets.Single(target => !target.IsEmail);
                var email = links.TextLayout.Targets.Single(target => target.IsEmail);
                var destination = new List<string>();
                void CollectDestination(IReadOnlyList<string> targets) => destination.AddRange(targets);
                panel.OpenTargetsRequested += CollectDestination;
                try
                {
                    var pointer = TargetCenter(link);
                    Check(SetCursorPos((int)pointer.X, (int)pointer.Y), "移入网址文字区域");
                    await WaitUntilAsync(() => links.HoveredTextAction is not null);
                    SaveScreenshot(linksWindow.Surface, "image-links-hover");
                    var arrow = links.HoveredTextAction!.Value;
                    ClickScreen(links.PointToScreen(new Point(arrow.X + arrow.Width / 2, arrow.Y + arrow.Height / 2)));
                    await WaitUntilAsync(() => links.ContextMenu?.IsOpen == true);
                    var urlMenu = links.ContextMenu!;
                    Check(destination.Count == 0, "打开图中文字菜单时不派发链接");
                    var openWeb = urlMenu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "打开链接"));
                    SaveScreenshot(urlMenu, "image-links-url-menu");
                    ClickScreen(openWeb.PointToScreen(new Point(openWeb.ActualWidth / 2, openWeb.ActualHeight / 2)));
                    await WaitUntilAsync(() => destination.Count == 1 && !urlMenu.IsOpen);
                    ClickScreen(TargetCenter(email), rightButton: true);
                    await WaitUntilAsync(() => links.ContextMenu?.IsOpen == true);
                    var emailMenu = links.ContextMenu!;
                    var openMail = emailMenu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "撰写邮件"));
                    SaveScreenshot(emailMenu, "image-links-email-menu");
                    ClickScreen(openMail.PointToScreen(new Point(openMail.ActualWidth / 2, openMail.ActualHeight / 2)));
                    await WaitUntilAsync(() => destination.Count == 2);
                    Check(destination.SequenceEqual(new[] { "https://example.com/pasto", "mailto:pasto@example.com" }),
                        "图中文字菜单只将原网址与邮箱交给系统的打开入口");
                }
                finally
                {
                    panel.OpenTargetsRequested -= CollectDestination;
                    linksWindow.Close();
                }
            }

            const string previewAppearanceText = "同一张卡片\n切换深浅外观后保留正文。";
            var previewAppearanceId = await repository.SaveAsync(new(ClipboardKind.Text, previewAppearanceText, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(previewAppearanceText) }));
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            history.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => slide.Y == 0 && list.Items[0] is CardSlot slot && slot.Entry.Id == previewAppearanceId);
            list.Focus();
            SendChord(0x24);
            SendChord(0x20);
            await WaitUntilAsync(() => cardPreview.IsOpen && previewBody.Content is TextBox { Text: previewAppearanceText });
            SaveScreenshot(previewSurface, "preview-anchored-text-light");
            panel.ApplyPanelAppearance(true);
            SaveScreenshot(previewSurface, "preview-anchored-text-dark");
            SendChord(0x20);
            await WaitUntilAsync(() => !cardPreview.IsOpen);
            panel.Dismiss();
            panel.ShowStandaloneCardPreview((await repository.ReadEntryAsync(previewAppearanceId))!);
            var appearancePreview = Application.Current.Windows.OfType<CardPreviewWindow>().Single();
            var appearanceBody = (ContentControl)appearancePreview.FindName("PreviewBody");
            await WaitUntilAsync(() => appearanceBody.Content is TextBox { Text: previewAppearanceText } text &&
                text.Foreground is SolidColorBrush { Color.R: 238 });
            var standaloneText = appearanceBody.Content;
            SaveScreenshot(appearancePreview.Surface, "preview-detached-text-dark");
            panel.ApplyPanelAppearance(false);
            Check(ReferenceEquals(standaloneText, appearanceBody.Content) &&
                ((Border)appearanceBody.Parent).Background is SolidColorBrush { Color.R: 255 },
                "在深色打开独立纯文本预览，切回浅色时复用正文并恢复浅色底");
            SaveScreenshot(appearancePreview.Surface, "preview-detached-text-light");
            appearancePreview.Close();

            await VerifyRichPreviewAppearanceAsync(panel, repository, Check);
            await VerifyLinkPreviewAsync(panel, repository, Check);
            await VerifyFilePreviewAsync(panel, repository, directory, Check);
            await VerifyPdfPreviewAsync(panel, repository, directory, Check);

            panel.ShowStandaloneCardPreview((await repository.ReadEntryAsync(imageId))!);
            var imageAppearancePreview = Application.Current.Windows.OfType<CardPreviewWindow>().Single();
            var imageAppearanceBody = (ContentControl)imageAppearancePreview.FindName("PreviewBody");
            await WaitUntilAsync(() => imageAppearanceBody.Content is ImagePreviewCanvas { Source.PixelWidth: 2 });
            var previewCanvas = (ImagePreviewCanvas)imageAppearanceBody.Content;
            var previewImageSource = previewCanvas.Source;
            var imageFrame = (Border)imageAppearanceBody.Parent;
            var darkChecker = imageFrame.Background;
            SaveScreenshot(imageAppearancePreview.Surface, "preview-detached-image-dark");
            panel.ApplyPanelAppearance(false);
            Check(imageFrame.Background is DrawingBrush && !ReferenceEquals(darkChecker, imageFrame.Background) &&
                ReferenceEquals(previewCanvas, imageAppearanceBody.Content) && ReferenceEquals(previewImageSource, previewCanvas.Source),
                "图片预览随外观更换透明网格并复用已解码位图");
            SaveScreenshot(imageAppearancePreview.Surface, "preview-detached-image-light");
            imageAppearancePreview.Close();

            var deleteIds = new List<long>();
            foreach (var value in new[] { "删除对照 C", "删除对照 B", "删除对照 A" })
                deleteIds.Insert(0, await repository.SaveAsync(new(ClipboardKind.Text, value, "合成数据",
                    new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(value) })));
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            history.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => slide.Y == 0 && list.Items.OfType<CardSlot>().Take(3).Select(slot => slot.Entry.Id).SequenceEqual(deleteIds));
            list.Focus();
            SendChord(0x24);
            SendChord(0x10, 0x27);
            await WaitUntilAsync(() => list.SelectedItems.Count == 2);
            SendChord(0x2e);
            await WaitUntilAsync(() => confirmation.IsVisible);
            Check(((TextBlock)panel.FindName("DeleteConfirmationTitle")).Text == "删除选中的项目？", "删除多张卡片显示独立确认文案");
            var confirmingCard = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0);
            Check(confirmingCard.Template.FindName("Selection", confirmingCard) is Border
                { BorderBrush: SolidColorBrush outline } && outline.Color == Color.FromRgb(0, 122, 255),
                "确认覆盖期间选区保留蓝色轮廓");
            SaveScreenshot(panel, "card-deletion-confirmation");
            SendChord(0x1b);
            await WaitUntilAsync(() => !confirmation.IsVisible);
            Check(list.SelectedItems.Count == 2 && list.IsKeyboardFocusWithin, "取消删除保留原多选与卡片焦点");
            SaveScreenshot(panel, "card-deletion-cancelled");
            SendChord(0x24);
            await WaitUntilAsync(() => list.SelectedItems.Count == 1 && list.SelectedIndex == 0);
            var deleteFrame = await MeasureFrameAsync(() => SendChord(0x2e), () =>
                list.SelectedItem is CardSlot next && next.Entry.Id == deleteIds[1] &&
                list.ItemContainerGenerator.ContainerFromItem(next) is ListBoxItem);
            Check(!confirmation.IsVisible && (await repository.SearchAsync("删除对照 A")).Items.Count == 0,
                "Delete 单删，选区自动移到下一张");
            Console.WriteLine(FormattableString.Invariant($"Card deletion key to WPF render: {deleteFrame:F2} ms"));
            SaveScreenshot(panel, "card-deletion-neighbor");
            SendChord(0x10, 0x27);
            await WaitUntilAsync(() => list.SelectedItems.Count == 2 && list.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem);
            var menuCard = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0);
            ClickScreen(menuCard.PointToScreen(new Point(menuCard.ActualWidth / 2, menuCard.ActualHeight / 2)), rightButton: true);
            await WaitUntilAsync(() => OpenCardMenu() is not null);
            var deleteMenu = OpenCardMenu()!;
            SaveScreenshot(deleteMenu, "card-deletion-menu");
            deleteMenu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "删除"))
                .RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            await WaitUntilAsync(() => confirmation.IsVisible);
            SendChord(0x0d);
            await WaitUntilAsync(() => !confirmation.IsVisible && list.Items.OfType<CardSlot>().All(slot => !deleteIds.Contains(slot.Entry.Id)));
            Check((await repository.SearchAsync("删除对照")).Items.Count == 0, "右键删除经 Enter 确认后一次移除两项");

            var originalCardId = await repository.SaveAsync(new(ClipboardKind.Text, "删除对照 B", "合成数据",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes("删除对照 B") }));
            panel.RefreshHistory();
            await WaitUntilAsync(() => list.Items[0] is CardSlot head && head.Entry.Id == originalCardId &&
                list.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem);
            list.SelectedIndex = 0;
            list.Focus();
            SendChord(0x11, 0x52);
            TextBox? titleEditor = null;
            await WaitUntilAsync(() =>
                (titleEditor = Descendants<TextBox>(list).SingleOrDefault(box => box.Name == "CardTitleEditor")) is { IsKeyboardFocused: true });
            var inlineCard = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0);
            Check(inlineCard.Template.FindName("Selection", inlineCard) is Border { BorderBrush: SolidColorBrush inlineOutline } &&
                inlineOutline.Color == Color.FromRgb(124, 124, 124), "编辑标题时卡片保留灰色外框");
            SaveScreenshot(panel, "card-title-inline");
            SendUnicodeText("标题对照");
            await WaitUntilAsync(() => titleEditor!.Text == "标题对照");
            SendChord(0x0d);
            await WaitUntilAsync(async () => (await repository.SearchAsync("标题对照")).Items.Any(card => card.Id == originalCardId));
            Check(((CardSlot)list.Items[0]).Entry.DisplayTitle == "标题对照", "Ctrl+R 行内更新标题");
            SaveScreenshot(panel, "card-title-renamed");

            async Task<ContextMenu> OpenFirstCardMenuAsync()
            {
                await WaitUntilAsync(() => list.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem);
                var card = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0);
                ClickScreen(card.PointToScreen(new Point(card.ActualWidth / 2, card.ActualHeight / 2)), rightButton: true);
                await WaitUntilAsync(() => OpenCardMenu() is not null);
                return OpenCardMenu()!;
            }
            var metadataMenu = await OpenFirstCardMenuAsync();
            var renameItem = metadataMenu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "重命名…"));
            _ = panel.Dispatcher.InvokeAsync(() => renameItem.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)));
            await WaitUntilAsync(() => Application.Current.Windows.OfType<CardRenameWindow>().Any(window => window.IsVisible));
            var renameDialog = Application.Current.Windows.OfType<CardRenameWindow>().Single();
            Check(renameDialog.Input == "标题对照", "右键重命名预填当前标题");
            SaveScreenshot(renameDialog, "card-title-dialog");
            SendChord(0x1b);
            await WaitUntilAsync(() => !renameDialog.IsVisible);
            metadataMenu = await OpenFirstCardMenuAsync();
            metadataMenu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "副本"))
                .RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            await WaitUntilAsync(() => list.Items[0] is CardSlot duplicate && duplicate.Entry.Id != originalCardId &&
                duplicate.Entry.DisplayTitle == "标题对照");
            var duplicateId = ((CardSlot)list.Items[0]).Entry.Id;
            await clipboard.WriteAsync(await repository.ReadFormatsAsync(duplicateId));
            Check(Clipboard.GetText() == "删除对照 B" && ((CardSlot)list.Items[1]).Entry.Id == originalCardId,
                "新副本独立成卡，回贴原始正文");
            SaveScreenshot(panel, "card-duplicate");

            var locationGroup = await repository.CreateGroupAsync("定位对照组");
            await repository.SetGroupColorAsync(locationGroup.Id, 0);
            var locatedId = await repository.SaveAsync(new(ClipboardKind.Text, "定位同组专属", "合成数据",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes("定位同组专属") }), locationGroup.Id);
            for (var index = 0; index < 65; index++)
            {
                var value = $"定位合成记录 {index:D2}";
                await repository.SaveAsync(new(ClipboardKind.Text, value, "合成数据",
                    new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(value) }), locationGroup.Id);
            }
            SendChord(0x11, 0x46);
            await WaitUntilAsync(() => search.IsKeyboardFocusWithin);
            search.Text = "定位同组专属";
            await WaitUntilAsync(() => list.Items.Count == 1 && ((CardSlot)list.Items[0]).Entry.Id == locatedId);
            SendChord(0x28);
            await WaitUntilAsync(() => list.IsKeyboardFocusWithin && list.SelectedItem is CardSlot selected && selected.Entry.Id == locatedId);
            SaveScreenshot(panel, "card-location-before");
            var locationFrame = await MeasureFrameAsync(() => SendChord(0x11, 0x47), () =>
            {
                if (!search.IsVisible || search.Text.Length != 0 || list.SelectedIndex != 65 ||
                    list.SelectedItem is not CardSlot selected || selected.Entry.Id != locatedId ||
                    list.ItemContainerGenerator.ContainerFromItem(selected) is not ListBoxItem { IsVisible: true } card) return false;
                var left = card.TranslatePoint(new Point(0, 0), scroller).X;
                return left >= -1 && left + card.ActualWidth <= scroller.ViewportWidth + 1;
            });
            Check(search.Text.Length == 0 && list.IsKeyboardFocusWithin && Descendants<Button>(panel).Any(button =>
                Equals(button.Tag, locationGroup.Id) && Selector.GetIsSelected(button)),
                "Ctrl+G 保留空搜索框，选中紧凑分组标签和跨页的同一张卡片");
            Console.WriteLine(FormattableString.Invariant($"Card location key to WPF render: {locationFrame:F2} ms"));
            SaveScreenshot(panel, "card-location-after");

            var boardFilter = await OpenFilterOptionAsync("定位对照组");
            boardFilter.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => !filterPopup.IsOpen && filterChips.Children.Count == 1 && list.Items.Count >= 60 &&
                list.Items.OfType<CardSlot>().All(slot => slot.Entry.Preview.StartsWith("定位", StringComparison.Ordinal)));
            Check(search.IsKeyboardFocusWithin && ((CardSlot)list.Items[0]).Entry.Id == locatedId,
                "分组筛选覆盖仅保存在分组中的卡片，并将最早写入的卡片放在首位");
            SaveScreenshot(panel, "search-filter-group");

            var mixedEntries = new[] { "排序对照 历史 A", "排序对照 分组 A", "排序对照 历史 B", "排序对照 分组 B" };
            var mixedIds = new List<long>();
            for (var index = 0; index < mixedEntries.Length; index++)
            {
                var content = mixedEntries[index];
                mixedIds.Add(await repository.SaveAsync(new(ClipboardKind.Text, content, "合成数据",
                    new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(content) }),
                    index % 2 == 0 ? null : locationGroup.Id));
            }
            clearSearch.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            search.Text = "排序对照";
            await WaitUntilAsync(() => list.Items.OfType<CardSlot>().Select(slot => slot.Entry.Id).SequenceEqual(
                [mixedIds[2], mixedIds[0], mixedIds[1], mixedIds[3]]));
            Check(search.IsKeyboardFocusWithin, "混合搜索将有历史的卡片排在仅分组卡片前");
            SaveScreenshot(panel, "search-mixed-order");

            var deepLocationIds = new List<long>();
            for (var index = 0; index < 120; index++)
            {
                var value = $"深度定位组样本 {index:D3}";
                deepLocationIds.Add(await repository.SaveAsync(new(ClipboardKind.Text, value, "合成数据",
                    new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(value) }), locationGroup.Id));
            }
            search.Text = "排序对照 分组 B";
            await WaitUntilAsync(() => list.Items.Count == 1 && ((CardSlot)list.Items[0]).Entry.Id == mixedIds[3]);
            SendChord(0x28);
            await WaitUntilAsync(() => list.IsKeyboardFocusWithin);
            SendChord(0x11, 0x47);
            await WaitUntilAsync(() => search.Text.Length == 0 && list.Items.Count == 120 && list.SelectedIndex == 60);
            scroller.ScrollToRightEnd();
            await WaitUntilAsync(() => list.Items.Count == 128 && ((CardSlot)list.Items[^1]).Entry.Id == locatedId);
            SendChord(0x11, 0x46);
            await WaitUntilAsync(() => search.IsKeyboardFocusWithin);
            search.Text = "定位同组专属";
            await WaitUntilAsync(() => list.Items.Count == 1 && ((CardSlot)list.Items[0]).Entry.Id == locatedId);
            SendChord(0x28);
            await WaitUntilAsync(() => list.IsKeyboardFocusWithin && list.SelectedItem is CardSlot target && target.Entry.Id == locatedId);
            var deepLocationFrame = await MeasureFrameAsync(() => SendChord(0x11, 0x47), () =>
                search.Text.Length == 0 && list.Items.Count == 68 && list.SelectedIndex == 67 &&
                list.SelectedItem is CardSlot target && target.Entry.Id == locatedId && CardFitsInViewport(target));
            SaveScreenshot(panel, "card-deep-location-after");
            action = null;
            SendChord(0x11, 0x31);
            await WaitUntilAsync(() => action is { Use: CardUse.Paste } && action.Value.Entry.Id == deepLocationIds[^1]);
            Check(list.Items.Count == 68, "快速粘贴保持按整组首位编号，并保留已定位的视口");
            list.SelectedIndex = 0;
            SendChord(0x25);
            await WaitUntilAsync(() => list.Items.Count == 128 && list.SelectedItem is CardSlot previous &&
                previous.Entry.Id == deepLocationIds[0] && CardFitsInViewport(previous));
            SaveScreenshot(panel, "card-deep-location-earlier-page");
            SendChord(0x24);
            await WaitUntilAsync(() => list.Items.Count == 60 && list.SelectedItem is CardSlot first &&
                first.Entry.Id == deepLocationIds[^1] && scroller.HorizontalOffset < 1);
            Check(list.IsKeyboardFocusWithin, "前后补页后，Home 回到分组首屏并保留卡片焦点");
            Console.WriteLine(FormattableString.Invariant($"Deep card location key to WPF render: {deepLocationFrame:F2} ms"));

            bool CardFitsInViewport(CardSlot target)
            {
                if (list.ItemContainerGenerator.ContainerFromItem(target) is not ListBoxItem { IsVisible: true } card) return false;
                var left = card.TranslatePoint(new Point(0, 0), scroller).X;
                return left >= -1 && left + card.ActualWidth <= scroller.ViewportWidth + 1;
            }

            var dateFixtures = new (string Label, TimeSpan Age, bool InHistory)[]
            {
                ("秒级", TimeSpan.FromSeconds(13), true), ("昨天", TimeSpan.FromHours(27), true),
                ("上周", TimeSpan.FromHours(196), true), ("月份", TimeSpan.FromDays(35), true),
                ("仅分组", TimeSpan.FromDays(180), false)
            };
            var dateIds = new List<long>();
            foreach (var fixture in dateFixtures)
            {
                var caption = "时间对照 " + fixture.Label;
                var card = await repository.SaveAsync(new(ClipboardKind.Text, caption, "合成数据",
                    new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(caption) }),
                    fixture.InHistory ? null : locationGroup.Id);
                if (fixture.InHistory) await repository.AssignGroupAsync(card, locationGroup.Id);
                dateIds.Add(card);
            }
            using (var connection = new SqliteConnection(new SqliteConnectionStringBuilder
                { DataSource = Path.Combine(directory, "history.db") }.ToString()))
            {
                connection.Open();
                using var update = connection.CreateCommand();
                update.CommandText = "UPDATE items SET copied_at = $time WHERE id = $id";
                var time = update.Parameters.Add("$time", SqliteType.Integer);
                var id = update.Parameters.Add("$id", SqliteType.Integer);
                var now = DateTimeOffset.Now;
                for (var index = 0; index < dateIds.Count; index++)
                {
                    time.Value = (now - dateFixtures[index].Age).ToUnixTimeMilliseconds();
                    id.Value = dateIds[index];
                    update.ExecuteNonQuery();
                }
            }
            SendChord(0x11, 0x46);
            await WaitUntilAsync(() => search.IsKeyboardFocusWithin);
            search.Text = "时间对照";
            await WaitUntilAsync(() => list.Items.OfType<CardSlot>().Select(slot => slot.Entry.Id).SequenceEqual(dateIds));
            async Task<CardDateLabel> DateLabelAsync(int index)
            {
                var slot = (CardSlot)list.Items[index];
                list.ScrollIntoView(slot);
                CardDateLabel? label = null;
                await WaitUntilAsync(() => list.ItemContainerGenerator.ContainerFromItem(slot) is ListBoxItem row &&
                    (label = Descendants<CardDateLabel>(row).SingleOrDefault()) is { Text.Length: > 0 });
                return label!;
            }
            var oldDateLabel = await DateLabelAsync(1);
            Check(oldDateLabel.Text == "昨天" && Equals(oldDateLabel.ToolTip, ClipboardCardTime.Absolute(oldDateLabel.Entry!.CopiedAt)),
                "正常尺寸卡头使用相对日期，悬停提供完整本地时间");
            Check((await DateLabelAsync(2)).Text == "上周" && (await DateLabelAsync(3)).Text == "上个月", "较早的卡片显示上周和上个月");
            var groupDateLabel = await DateLabelAsync(4);
            Check(groupDateLabel.Entry is { IsInHistory: false } && groupDateLabel.Text == "现在" &&
                !Equals(groupDateLabel.ToolTip, ClipboardCardTime.Absolute(groupDateLabel.Entry.CopiedAt)),
                "仅分组卡片从首次呈现计时");
            groupDateLabel.Refresh(DateTimeOffset.Now.AddSeconds(31));
            Check(groupDateLabel.Text.EndsWith("秒钟前", StringComparison.Ordinal), "可见卡头可按共享时钟更新时间");
            groupDateLabel.Refresh(DateTimeOffset.Now);
            scroller.ScrollToLeftEnd();
            await WaitUntilAsync(() => scroller.HorizontalOffset == 0);
            SaveScreenshot(panel, "card-dates-regular");
            panel.PreferredPanelHeight = PanelWindow.MinimumPanelHeight;
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            await WaitUntilAsync(() => panel.CardSide < 200 && slide.Y == 0);
            var compactDateLabel = await DateLabelAsync(1);
            Check(compactDateLabel.Text == "1天" && (await DateLabelAsync(2)).Text == "8天" &&
                (await DateLabelAsync(3)).Text == "1个月", "缩小面板时卡头切换为紧凑日期");
            var compactRow = (ListBoxItem)list.ItemContainerGenerator.ContainerFromItem(list.Items[1])!;
            Check(compactDateLabel.Parent is StackPanel { Orientation: Orientation.Horizontal } &&
                Descendants<Border>(compactRow).Single(border => border.Name == "CardHeader").Background is SolidColorBrush { Color.A: 0 } &&
                Descendants<TextBlock>(compactRow).Single(label => label.Name == "CardDetail").Visibility == Visibility.Collapsed &&
                ReferenceEquals(Descendants<System.Windows.Shapes.Ellipse>(compactRow).Single(dot => dot.Name == "CardGroupMark").Fill,
                    panel.GroupColor(0)),
                "紧凑文本卡标题与日期同排，卡头无色块，显示分组颜色并隐藏字符数");
            scroller.ScrollToLeftEnd();
            await WaitUntilAsync(() => scroller.HorizontalOffset == 0);
            SaveScreenshot(panel, "card-dates-compact");
            panel.PreferredPanelHeight = PanelWindow.DefaultPanelHeight;
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());

            var firstOpenFile = Path.Combine(directory, "第一份.txt");
            var secondOpenFile = Path.Combine(directory, "第二份.txt");
            await File.WriteAllTextAsync(firstOpenFile, "第一份合成文件");
            await File.WriteAllTextAsync(secondOpenFile, "第二份合成文件");
            var openFilesId = await repository.SaveAsync(new(ClipboardKind.Files, firstOpenFile + "\r\n" + secondOpenFile,
                "合成数据", new Dictionary<string, byte[]> { [DataFormats.FileDrop] = JsonSerializer.SerializeToUtf8Bytes(new[] { firstOpenFile, secondOpenFile }) }));
            var missingOpenFile = Path.Combine(directory, "缺失.txt");
            var missingOpenFileId = await repository.SaveAsync(new(ClipboardKind.Files, missingOpenFile,
                "合成数据", new Dictionary<string, byte[]> { [DataFormats.FileDrop] = JsonSerializer.SerializeToUtf8Bytes(new[] { missingOpenFile }) }));
            var openLink = "https://example.invalid/" + new string('a', 700) + "?end=1";
            var openLinkId = await repository.SaveAsync(new(ClipboardKind.Link, openLink, "合成数据",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(openLink) }));
            var ignoredTextId = await repository.SaveAsync(new(ClipboardKind.Text, "打开目标不含普通文本", "合成数据",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes("打开目标不含普通文本") }));
            history.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => !search.IsVisible && list.Items.OfType<CardSlot>().Take(4).Select(slot => slot.Entry.Id)
                .SequenceEqual([ignoredTextId, openLinkId, missingOpenFileId, openFilesId]));
            list.Focus();
            SendChord(0x24);
            await WaitUntilAsync(() => list.SelectedItem is CardSlot selected && selected.Entry.Id == ignoredTextId);
            var openedTargets = new TaskCompletionSource<IReadOnlyList<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
            panel.OpenTargetsRequested += targets => openedTargets.TrySetResult(targets);
            SendChord(0x11, 0x4f);
            await Task.Delay(50);
            Check(!openedTargets.Task.IsCompleted && panel.IsPanelOpen, "单选普通文本时 Ctrl+O 保留面板");
            await WaitUntilAsync(() => Math.Abs(toolbarMotion.X) < 0.1);
            SaveScreenshot(panel, "card-open-unsupported");
            for (var index = 1; index <= 3; index++)
            {
                SendChord(0x10, 0x27);
                var count = index + 1;
                await WaitUntilAsync(() => list.SelectedItems.Count == count);
            }
            SaveScreenshot(panel, "card-open-selection");
            var openTimer = System.Diagnostics.Stopwatch.StartNew();
            SendChord(0x11, 0x4f);
            var resolvedTargets = await openedTargets.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Check(resolvedTargets.SequenceEqual([openLink, firstOpenFile]) && !panel.IsPanelOpen,
                "Ctrl+O 按选区顺序请求打开完整链接与首个文件，跳过普通文本和缺失文件并收起面板");
            Console.WriteLine(FormattableString.Invariant($"Ctrl+O to shell dispatch request: {openTimer.Elapsed.TotalMilliseconds:F2} ms"));

            ClipboardCapture CaptureBurstText(string text) => new(ClipboardKind.Text, text, "合成数据",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(text) });
            var burstBase = new List<long>();
            for (var index = 0; index < 18; index++)
                burstBase.Add(await repository.SaveAsync(CaptureBurstText($"连续复制对照 {index:D2}")));
            await WaitUntilAsync(() => !panel.IsVisible);
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            await WaitUntilAsync(() => slide.Y == 0);
            SendChord(0x11, 0x46);
            await WaitUntilAsync(() => search.IsKeyboardFocusWithin);
            search.Text = "连续复制对照";
            await WaitUntilAsync(() => list.Items.Count == 18 &&
                list.Items[0] is CardSlot head && head.Entry.Id == burstBase[^1]);
            var burstSource = list.ItemsSource;
            var burstSelection = list.Items.OfType<CardSlot>().Single(slot => slot.Entry.Id == burstBase[13]);
            list.SelectedItem = burstSelection;
            scroller.ScrollToHorizontalOffset(512);
            await WaitUntilAsync(() => scroller.HorizontalOffset >= 500);
            var burstOffset = scroller.HorizontalOffset;
            SaveScreenshot(panel, "capture-burst-before");
            var burstIds = new List<long>();
            for (var index = 0; index < 3; index++)
                burstIds.Insert(0, await repository.SaveAsync(CaptureBurstText($"连续复制对照 新项 {index:D2}")));
            var burstChanges = new List<System.Collections.Specialized.NotifyCollectionChangedAction>();
            void TrackBurst(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs change) =>
                burstChanges.Add(change.Action);
            listChanges.CollectionChanged += TrackBurst;
            var refreshTimer = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                for (var index = 0; index < burstIds.Count; index++) panel.QueueCaptureRefresh();
                await WaitUntilAsync(() => list.Items.Count == 21 &&
                    list.Items.OfType<CardSlot>().Take(3).Select(slot => slot.Entry.Id).SequenceEqual(burstIds));
                Check(ReferenceEquals(list.ItemsSource, burstSource) && burstChanges.Count == 3 &&
                    burstChanges.All(change => change == System.Collections.Specialized.NotifyCollectionChangedAction.Add),
                    "连续保存只向原卡片集合插入三项");
                await panel.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.Loaded);
                Check(ReferenceEquals(list.SelectedItem, burstSelection) && search.IsKeyboardFocusWithin &&
                    Math.Abs(scroller.HorizontalOffset - burstOffset) < 1,
                    "连续复制保留记录选区、搜索焦点及浏览位置");
                Console.WriteLine(FormattableString.Invariant($"Burst refresh request to WPF layout: {refreshTimer.Elapsed.TotalMilliseconds:F2} ms"));
                SaveScreenshot(panel, "capture-burst-after");
            }
            finally { listChanges.CollectionChanged -= TrackBurst; }

            var refreshedId = await repository.SaveAsync(CaptureBurstText("连续复制对照 13"));
            panel.QueueCaptureRefresh();
            await WaitUntilAsync(() => ReferenceEquals(list.Items[0], burstSelection));
            Check(refreshedId == burstSelection.Entry.Id && list.Items.Count == 21 && ReferenceEquals(list.SelectedItem, burstSelection),
                "重复复制移动原卡片实例并保留其选择");
            panel.QueueCaptureRefresh();
            search.Text = "连续复制对照 新项 01";
            await WaitUntilAsync(() => list.Items.Count == 1 &&
                list.Items[0] is CardSlot match && match.Entry.Id == burstIds[1]);
            Check(search.IsKeyboardFocusWithin, "搜索输入优先提交且不被待处理的采集刷新覆盖");

            var searchBeforeReopen = list.Items[0];
            panel.Dismiss();
            await WaitUntilAsync(() => !panel.IsVisible);
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            await WaitUntilAsync(() => slide.Y == 0 && search.IsKeyboardFocusWithin);
            Check(search.Text == "连续复制对照 新项 01" && ReferenceEquals(list.Items[0], searchBeforeReopen),
                "无数据变动时重新唤起保留查询、焦点和既有卡片");
            SaveScreenshot(panel, "warm-reopen-unchanged");
            panel.Dismiss();
            await WaitUntilAsync(() => !panel.IsVisible);
            await using (var otherWriter = new ClipboardRepository(directory))
                await otherWriter.SaveAsync(CaptureBurstText("连续复制对照 新项 01 在面板关闭期间写入"));
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            await WaitUntilAsync(() => slide.Y == 0 && list.Items.Count == 2 && search.IsKeyboardFocusWithin);
            Check(search.Text == "连续复制对照 新项 01", "关闭期间其他连接写入后重开，显示新结果且保留查询");
            SaveScreenshot(panel, "warm-reopen-updated");

            var sourcePixels = new byte[64 * 64 * 4];
            for (var row = 0; row < 64; row++)
            for (var column = 0; column < 64; column++)
            {
                var (red, green, sampleBlue, alpha) = column switch
                {
                    < 4 => (30, 30, 180, 255),
                    < 16 => (32, 128, 80, 255),
                    < 48 => (170, 170, 170, 255),
                    _ => (255, 0, 0, 127)
                };
                var pixel = (row * 64 + column) * 4;
                sourcePixels[pixel] = (byte)sampleBlue;
                sourcePixels[pixel + 1] = (byte)green;
                sourcePixels[pixel + 2] = (byte)red;
                sourcePixels[pixel + 3] = (byte)alpha;
            }
            var sourceBitmap = BitmapSource.Create(64, 64, 96, 96, PixelFormats.Bgra32, null, sourcePixels, 64 * 4);
            var sourceEncoder = new PngBitmapEncoder();
            sourceEncoder.Frames.Add(BitmapFrame.Create(sourceBitmap));
            using var sourceStream = new MemoryStream();
            sourceEncoder.Save(sourceStream);
            var appNames = new[] { "Pasto 取色测试 A", "Pasto 取色测试 B", "Chrome", "未知应用" };
            var sampleNames = new[] { "取色 A", "取色 B", "Chrome 固定色", "未知来源" };
            for (var index = appNames.Length - 1; index >= 0; index--)
            {
                var sampleText = "来源颜色对照 " + sampleNames[index];
                await repository.SaveAsync(new(ClipboardKind.Text, sampleText, appNames[index],
                    new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(sampleText) },
                    SourceIcon: index == 3 ? null : sourceStream.ToArray()));
            }
            panel.QueueCaptureRefresh();
            search.Text = "来源颜色对照";
            await WaitUntilAsync(() => list.Items.Count == 4 &&
                ((CardSlot)list.Items[0]).Entry.Source == appNames[0]);
            var expectedAccents = new[] { 0x0EC781, 0x0EC781, 0x4285F4, 0x8E8E93 };
            Border? AccentHeader(int index) => list.ItemContainerGenerator.ContainerFromIndex(index) is ListBoxItem card
                ? Descendants<Border>(card).SingleOrDefault(border => border.Name == "CardHeader") : null;
            bool AccentMatches(int index) => AccentHeader(index)?.Background is SolidColorBrush brush &&
                ((brush.Color.R << 16) | (brush.Color.G << 8) | brush.Color.B) == expectedAccents[index];
            await WaitUntilAsync(() => Enumerable.Range(0, 4).All(AccentMatches));
            Check(ReferenceEquals(AccentHeader(0)!.Background, AccentHeader(1)!.Background) &&
                AccentHeader(0)!.Background.IsFrozen,
                "同一图标复用冻结的取色结果，已知应用保留预设色，未知来源为中性灰");
            SaveScreenshot(panel, "source-icon-accents");

            var suggestionPopup = (Popup)panel.FindName("SearchSuggestionsPopup");
            var suggestionList = (ListBox)panel.FindName("SearchSuggestionList");
            var suggestionSurface = (Border)panel.FindName("SearchSuggestionsSurface");
            var suggestionChips = (StackPanel)panel.FindName("SearchFilterChips");
            var clearSuggestionQuery = (Button)panel.FindName("ClearSearchButton");
            string RowName(ListBoxItem row) => System.Windows.Automation.AutomationProperties.GetName(row);
            bool Suggests(string label) => suggestionPopup.IsOpen &&
                suggestionList.Items.OfType<ListBoxItem>().Any(row => RowName(row) == label);
            void ClearSuggestionsAndFilters() =>
                clearSuggestionQuery.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            search.Focus();
            search.SelectAll();
            var suggestionFrame = await MeasureFrameAsync(() => SendUnicodeText("Tex"), () =>
                Suggests("Text") && suggestionSurface is { ActualWidth: > 0, ActualHeight: > 0, IsVisible: true });
            Console.WriteLine(FormattableString.Invariant($"Search input to suggestion surface frame: {suggestionFrame:F2} ms"));
            Check(search.IsKeyboardFocusWithin && suggestionList.SelectedIndex == -1,
                "搜索建议展开时焦点留在输入框，候选未自动选中");
            SaveScreenshot(suggestionSurface, "search-suggestions-type");
            SendChord(0x28);
            await WaitUntilAsync(() => suggestionList.SelectedIndex == 0);
            SaveScreenshot(suggestionSurface, "search-suggestions-keyboard");
            search.Select(1, 2);
            SendChord(0x09);
            await WaitUntilAsync(() => !suggestionPopup.IsOpen && search.Text.Length == 0 && suggestionChips.Children.Count == 1 &&
                list.Items.Count > 0 && list.Items.OfType<CardSlot>().All(slot => slot.Entry.Kind == ClipboardKind.Text));
            Check(search.IsKeyboardFocusWithin, "Tab 接受建议转成实际筛选并保留搜索焦点");
            SaveScreenshot(panel, "search-suggestions-applied");
            SendChord(0x11, 0x5a);
            await WaitUntilAsync(() => search.Text == "Tex" && suggestionChips.Children.Count == 0);
            Check(search.SelectionStart == 1 && search.SelectionLength == 2 && !suggestionPopup.IsOpen &&
                search.IsKeyboardFocusWithin, "撤销采纳一次恢复查询、原选区及输入焦点");
            SaveScreenshot(panel, "search-history-undo-suggestion");
            SendChord(0x11, 0x10, 0x5a);
            await WaitUntilAsync(() => search.Text.Length == 0 && suggestionChips.Children.Count == 1);
            SaveScreenshot(panel, "search-history-redo-suggestion");
            ((Button)suggestionChips.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(suggestionChips.Children.Count == 0, "点击筛选标签可以移除条件");
            SendChord(0x11, 0x5a);
            await WaitUntilAsync(() => search.Text.Length == 0 && suggestionChips.Children.Count == 1);
            Check(search.IsKeyboardFocusWithin, "撤销移除恢复条件并保留焦点");

            search.Text = "Lin";
            await WaitUntilAsync(() => Suggests("Link"));
            SendChord(0x1b);
            await WaitUntilAsync(() => !suggestionPopup.IsOpen);
            Check(search.Text == "Lin" && search.IsKeyboardFocusWithin && suggestionChips.Children.Count == 1,
                "Esc 关闭建议并保留查询文字与已有筛选");
            search.Select(0, 1);
            ClearSuggestionsAndFilters();
            SendChord(0x11, 0x5a);
            await WaitUntilAsync(() => search.Text == "Lin" && suggestionChips.Children.Count == 1);
            Check(search.SelectionStart == 0 && search.SelectionLength == 1 && search.IsKeyboardFocusWithin,
                "撤销清除同时恢复原查询、标签和选区");
            SaveScreenshot(panel, "search-history-undo-clear");
            SendChord(0x11, 0x59);
            await WaitUntilAsync(() => search.Text.Length == 0 && suggestionChips.Children.Count == 0);
            search.Text = "Chr";
            await WaitUntilAsync(() => Suggests("Chrome"));
            var appSuggestionRow = suggestionList.Items.OfType<ListBoxItem>().Single(row => RowName(row) == "Chrome");
            await WaitUntilAsync(() => appSuggestionRow.ActualWidth > 0 && PresentationSource.FromVisual(appSuggestionRow) is not null);
            SaveScreenshot(suggestionSurface, "search-suggestions-app");
            ClickScreen(appSuggestionRow.PointToScreen(new Point(appSuggestionRow.ActualWidth / 2, appSuggestionRow.ActualHeight / 2)));
            await WaitUntilAsync(() => !suggestionPopup.IsOpen && search.Text.Length == 0 && suggestionChips.Children.Count == 1 &&
                list.Items.Count == 1 && list.Items[0] is CardSlot chromeResult && chromeResult.Entry.Source == "Chrome");
            Check(search.IsKeyboardFocusWithin, "鼠标接受来源建议并按确切的应用名加载记录");
            ClearSuggestionsAndFilters();

            var suggestionGroup = await repository.CreateGroupAsync("建议分组");
            var newSuggestionId = await repository.SaveAsync(CaptureBurstText("建议分组专属记录"), suggestionGroup.Id);
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            await WaitUntilAsync(() => Descendants<Button>(panel).Any(button => Equals(button.Tag, suggestionGroup.Id)));
            search.Text = "建议分";
            await WaitUntilAsync(() => Suggests("建议分组"));
            SaveScreenshot(suggestionSurface, "search-suggestions-group");
            SendChord(0x28);
            SendChord(0x0d);
            await WaitUntilAsync(() => search.Text.Length == 0 && suggestionChips.Children.Count == 1 &&
                list.Items.Count == 1 && list.Items[0] is CardSlot suggestionResult && suggestionResult.Entry.Id == newSuggestionId);
            Check(true, "Enter 接受分组建议并匹配仅保存在分组中的记录");
            ClearSuggestionsAndFilters();
            search.Text = "今";
            await WaitUntilAsync(() => Suggests("今天"));
            SaveScreenshot(suggestionSurface, "search-suggestions-date");
            search.Text = "无任何建议的合成字串";
            await WaitUntilAsync(() => !suggestionPopup.IsOpen && list.Items.Count == 0);
            Check(search.IsKeyboardFocusWithin, "查询改变后旧候选不再可选，输入焦点保留");

            ClipboardGroup? lastGroup = null;
            for (var index = 0; index < 24; index++)
                lastGroup = await repository.CreateGroupAsync($"横向滚动对照分组 {index:D2} 完整名称");
            var lastTabId = lastGroup!.Id;
            history.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            Button? LastTab() => Descendants<Button>(panel).FirstOrDefault(button => Equals(button.Tag, lastTabId));
            var viewport = Descendants<ScrollViewer>(panel).Single(view => view.Name == "GroupViewport");
            await WaitUntilAsync(() => LastTab() is not null && viewport.ScrollableWidth > 0);
            await WaitUntilAsync(() => slide.Y == 0);
            // Return to the first displayed tab even when earlier tests reordered history.
            var groupTabs = Descendants<StackPanel>(panel).Single(row => row.Name == "GroupTabs");
            var firstTab = (Button)groupTabs.Children[0];
            firstTab.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => Selector.GetIsSelected(firstTab) && viewport.HorizontalOffset == 0);
            SaveScreenshot(panel, "interactions-tabs-before-wrap");
            SendChord(0x11, 0x25);
            if (SystemParameters.ClientAreaAnimation)
            {
                await WaitUntilAsync(() => Selector.GetIsSelected(LastTab()) &&
                    viewport.HorizontalOffset > 0 && viewport.HorizontalOffset < viewport.ScrollableWidth);
                SaveScreenshot(panel, "interactions-tabs-wrap-intermediate");
            }
            await WaitUntilAsync(() => Selector.GetIsSelected(LastTab()) &&
                Math.Abs(viewport.HorizontalOffset - viewport.ScrollableWidth) < 1);
            SaveScreenshot(panel, "interactions-tabs-wrap-last");
            SendChord(0x11, 0x27);
            await WaitUntilAsync(() => Selector.GetIsSelected(firstTab) && viewport.HorizontalOffset < 1);
            Check(true, "Ctrl+左右方向键从首尾双向循环，视口滑动露出已选标签");

            CardEditorWindow? FindDraft() => Application.Current.Windows.OfType<CardEditorWindow>()
                .SingleOrDefault(window => window.IsVisible && window.Title == "新建文本" &&
                    window.EditorView.FindName("Editor") is RichTextBox { IsReadOnly: false, IsKeyboardFocusWithin: true });
            var draftFrame = await MeasureFrameAsync(() => SendChord(0x11, 0x4e), () => FindDraft() is not null);
            Console.WriteLine(FormattableString.Invariant($"Create text shortcut to editable frame: {draftFrame:F2} ms"));
            var draft = FindDraft()!;
            Check(draft.Width == 500 && draft.Height == 360 &&
                draft.EditorView.FindName("SaveEdit") is Button { Content: "创建", IsEnabled: false },
                "新建文本以匹配尺寸打开空白编辑窗，创建按钮暂不可用");
            SaveScreenshot(draft.EditorView, "new-text-editor-empty");
            const string discarded = "取消新建合成文本";
            SendUnicodeText(discarded);
            await WaitUntilAsync(() => draft.EditorView.FindName("SaveEdit") is Button { IsEnabled: true });
            SendChord(0x1b);
            await WaitUntilAsync(() => !draft.IsVisible);
            Check((await repository.SearchAsync(discarded)).Items.Count == 0, "取消新建不会产生卡片");

            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            LastTab()!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => list.Items.Count == 0 && Selector.GetIsSelected(LastTab()) && slide.Y == 0);
            var moreButton = (Button)panel.FindName("MenuButton");
            ClickScreen(moreButton.PointToScreen(new Point(moreButton.ActualWidth / 2, moreButton.ActualHeight / 2)));
            await WaitUntilAsync(() => moreButton.ContextMenu.IsOpen);
            var createText = moreButton.ContextMenu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "新文本项"));
            ClickScreen(createText.PointToScreen(new Point(createText.ActualWidth / 2, createText.ActualHeight / 2)));
            await WaitUntilAsync(() => FindDraft() is not null);
            draft = FindDraft()!;
            const string authoredText = "合成文本新建对照";
            SendChord(0x11, 0x42);
            SendUnicodeText(authoredText);
            await WaitUntilAsync(() => draft.EditorView.FindName("SaveEdit") is Button { IsEnabled: true });
            SaveScreenshot(draft.EditorView, "new-text-editor-ready");
            SendChord(0x11, 0x53);
            await WaitUntilAsync(() => !draft.IsVisible);
            var authored = (await repository.SearchAsync(authoredText, groupId: lastTabId)).Items.Single();
            var authoredFormats = await repository.ReadFormatsAsync(authored.Id);
            var authoredDocument = new FlowDocument();
            var authoredRange = new TextRange(authoredDocument.ContentStart, authoredDocument.ContentEnd);
            using (var rtf = new MemoryStream(authoredFormats[DataFormats.Rtf])) authoredRange.Load(rtf, DataFormats.Rtf);
            Check(authored.Title == authoredText && authored.IsInHistory && authored.GroupId == lastTabId &&
                Encoding.UTF8.GetString(authoredFormats[DataFormats.UnicodeText]) == authoredText &&
                Equals(new TextRange(authoredRange.Start.GetInsertionPosition(LogicalDirection.Forward),
                    authoredRange.Start.GetInsertionPosition(LogicalDirection.Forward).GetPositionAtOffset(1)!)
                    .GetPropertyValue(TextElement.FontWeightProperty), FontWeights.Bold),
                "菜单创建保留纯文本、粗体、标题、历史和当前分组");
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            await WaitUntilAsync(() => list.Items.Count == 1 && ((CardSlot)list.Items[0]).Entry.Id == authored.Id && slide.Y == 0);
            SaveScreenshot(panel, "new-text-editor-created");

            var editGroup = await repository.CreateGroupAsync("多选编辑对照");
            const string batchFirst = "多选编辑第一条原文";
            const string batchSecond = "多选编辑第二条原文";
            var firstEditable = await repository.SaveAsync(CaptureBurstText(batchFirst), editGroup.Id);
            var secondEditable = await repository.SaveAsync(CaptureBurstText(batchSecond), editGroup.Id);
            var unsupported = await repository.SaveAsync(new(ClipboardKind.Files, file, "合成编辑样本",
                new Dictionary<string, byte[]> { [DataFormats.FileDrop] = JsonSerializer.SerializeToUtf8Bytes(new[] { file }) }), editGroup.Id);
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            Button? FindEditGroupTab() => Descendants<Button>(panel).FirstOrDefault(button => Equals(button.Tag, editGroup.Id));
            await WaitUntilAsync(() => FindEditGroupTab() is not null);
            FindEditGroupTab()!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await WaitUntilAsync(() => list.Items.Count == 3 && list.Items.OfType<CardSlot>().Any(slot => slot.Entry.Id == unsupported));
            var order = list.Items.OfType<CardSlot>().Where(slot => slot.Entry.CanEdit).Select(slot => slot.Entry.Preview).ToArray();
            CardEditorWindow[] OpenEditWindows() => Application.Current.Windows.OfType<CardEditorWindow>()
                .Where(window => window.IsVisible && window.Title == "编辑卡片").ToArray();
            list.Focus();
            list.SelectedItem = list.Items.OfType<CardSlot>().Single(slot => slot.Entry.Id == unsupported);
            SendChord(0x11, 0x45);
            await panel.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            Check(OpenEditWindows().Length == 0 && panel.IsPanelOpen && list.SelectedItems.Count == 1,
                "仅选文件时直接编辑不打开窗口，原选区保留");
            SaveScreenshot(panel, "card-selection-editor-file-only");
            SendChord(0x11, 0x41);
            await WaitUntilAsync(() => list.SelectedItems.Count == 3);
            SaveScreenshot(panel, "card-selection-editor-mixed-selection");
            RichTextBox Contents(CardEditorWindow window) => (RichTextBox)window.EditorView.FindName("Editor");
            TextRange Body(CardEditorWindow window) => new(Contents(window).Document.ContentStart, Contents(window).Document.ContentEnd);
            var batchFrame = await MeasureFrameAsync(() => SendChord(0x11, 0x45), () =>
                OpenEditWindows().Any(window => Contents(window) is { IsReadOnly: false, IsKeyboardFocusWithin: true }));
            Console.WriteLine(FormattableString.Invariant($"Edit selection shortcut to first editable frame: {batchFrame:F2} ms"));
            await WaitUntilAsync(() => OpenEditWindows().Length == 2 &&
                OpenEditWindows().All(window => !Contents(window).IsReadOnly));
            CardEditorWindow EditorFor(string text) => OpenEditWindows().Single(window => Body(window).Text.StartsWith(text, StringComparison.Ordinal));
            var earlierEditor = EditorFor(order[0]);
            var laterEditor = EditorFor(order[1]);
            Check(earlierEditor.Owner is null && laterEditor.Owner is null && laterEditor.IsActive &&
                Math.Abs(laterEditor.Left - earlierEditor.Left - 30) <= 2 &&
                Math.Abs(laterEditor.Top - earlierEditor.Top - 30) <= 2,
                "从混合选区只打开可编辑项，窗口按选区顺序错开且最后一项获得焦点");
            SaveScreenshot(earlierEditor.EditorView, "card-selection-editor-first");
            SaveScreenshot(laterEditor.EditorView, "card-selection-editor-last");
            var originalEditors = OpenEditWindows();
            panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
            await WaitUntilAsync(() => panel.IsActive && list.SelectedItems.Count == 3);
            SendChord(0x11, 0x45);
            await WaitUntilAsync(() => laterEditor.IsActive);
            Check(OpenEditWindows().ToHashSet().SetEquals(originalEditors), "再次编辑同一选区时复用已有草稿窗口");
            var cancelledBatchEditor = EditorFor(batchSecond);
            cancelledBatchEditor.Activate();
            Body(cancelledBatchEditor).Text = "这条草稿被取消";
            SendChord(0x1B);
            await WaitUntilAsync(() => !cancelledBatchEditor.IsVisible);
            var savedBatchEditor = EditorFor(batchFirst);
            savedBatchEditor.Activate();
            const string afterBatchEdit = "多选编辑第一条已保存";
            Body(savedBatchEditor).Text = afterBatchEdit;
            await WaitUntilAsync(() => savedBatchEditor.EditorView.FindName("SaveEdit") is Button { IsEnabled: true });
            SendChord(0x11, 0x53);
            await WaitUntilAsync(() => !savedBatchEditor.IsVisible);
            Check((await repository.ReadEntryAsync(firstEditable))?.Preview == afterBatchEdit &&
                (await repository.ReadEntryAsync(secondEditable))?.Preview == batchSecond &&
                (await repository.ReadEntryAsync(unsupported))?.Kind == ClipboardKind.Files,
                "多选编辑可独立保存和取消，文件内容保持不变");

            Console.WriteLine($"Windows smoke checks passed: {checks}");
        }
        finally
        {
            panel?.CloseForExit();
            await clipboard.StopAsync();
            Clipboard.Clear();
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    private static void SendChord(params ushort[] keys)
    {
        var input = keys.Select(key => NativeMethods.Key(key, false))
            .Concat(keys.Reverse().Select(key => NativeMethods.Key(key, true))).ToArray();
        var size = Marshal.SizeOf<NativeMethods.Input>();
        if (NativeMethods.SendInput((uint)input.Length, input, size) == input.Length) return;
        var releases = keys.Select(key => NativeMethods.Key(key, true)).ToArray();
        NativeMethods.SendInput((uint)releases.Length, releases, size);
        throw new InvalidOperationException("未能发送合成快捷键。");
    }

    private static void SendUnicodeText(string text)
    {
        var input = new List<NativeMethods.Input>();
        foreach (var character in text)
        {
            var down = new NativeMethods.Input
            {
                Type = 1, Data = new NativeMethods.InputUnion
                {
                    Keyboard = new NativeMethods.KeyboardInput { Scan = character, Flags = 0x0004 }
                }
            };
            var up = down;
            up.Data.Keyboard.Flags |= 0x0002;
            input.Add(down);
            input.Add(up);
        }
        if (NativeMethods.SendInput((uint)input.Count, input.ToArray(), Marshal.SizeOf<NativeMethods.Input>()) != input.Count)
            throw new InvalidOperationException("未能发送合成 Unicode 键盘输入。");
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    private static extern void mouse_event(uint flags, uint x, uint y, uint data, IntPtr extra);

    private static void ClickScreen(Point point, bool rightButton = false)
    {
        if (!SetCursorPos((int)point.X, (int)point.Y)) throw new InvalidOperationException("无法定位合成鼠标输入。");
        mouse_event(rightButton ? 0x0008u | 0x0010u : 0x0002u | 0x0004u, 0, 0, 0, IntPtr.Zero);
    }

    private static Task DragScreenAsync(FrameworkElement source, FrameworkElement destination, Action? duringDrag = null)
    {
        var end = destination.PointToScreen(new Point(destination.ActualWidth / 2, destination.ActualHeight / 2));
        return DragScreenToAsync(source, end, duringDrag is null ? null : () => { duringDrag(); return Task.CompletedTask; });
    }

    private static async Task DragScreenToAsync(FrameworkElement source, Point end, Func<Task>? duringDrag,
        Action<long>? beforeRelease = null, Action<long>? beforeThresholdMovement = null, Point? startPoint = null)
    {
        var start = startPoint ?? source.PointToScreen(new Point(source.ActualWidth / 2, source.ActualHeight / 2));
        var dispatcher = source.Dispatcher;
        if (!SetCursorPos((int)start.X, (int)start.Y)) throw new InvalidOperationException("无法定位拖放起点。");
        mouse_event(0x0002, 0, 0, 0, IntPtr.Zero);
        await Task.Run(async () =>
        {
            try
            {
                await Task.Delay(55);
                beforeThresholdMovement?.Invoke(System.Diagnostics.Stopwatch.GetTimestamp());
                if (!SetCursorPos((int)start.X + 16, (int)start.Y)) throw new InvalidOperationException("无法开始拖放。");
                await Task.Delay(70);
                if (!SetCursorPos((int)end.X, (int)end.Y)) throw new InvalidOperationException("无法定位拖放目标。");
                await Task.Delay(110);
                if (duringDrag is not null)
                    await dispatcher.InvokeAsync(duringDrag).Task.Unwrap().WaitAsync(TimeSpan.FromSeconds(6));
            }
            finally
            {
                beforeRelease?.Invoke(System.Diagnostics.Stopwatch.GetTimestamp());
                mouse_event(0x0004, 0, 0, 0, IntPtr.Zero);
            }
        });
    }

    private static void SendWheel(uint flag, int delta, ushort modifier = 0)
    {
        var input = new NativeMethods.Input
        {
            Type = 0,
            Data = new NativeMethods.InputUnion
            {
                Mouse = new NativeMethods.MouseInput { Flags = flag, Data = unchecked((uint)delta) }
            }
        };
        NativeMethods.Input[] sequence = modifier == 0 ? [input] : [NativeMethods.Key(modifier, false), input, NativeMethods.Key(modifier, true)];
        if (NativeMethods.SendInput((uint)sequence.Length, sequence, Marshal.SizeOf<NativeMethods.Input>()) != sequence.Length)
            throw new InvalidOperationException("未能发送真实滚轮输入。");
    }

    private static bool IsIntermediateMotion(PanelWindow panel, TranslateTransform slide) =>
        panel.IsPanelSlideActive && slide.Y > panel.ActualHeight * 0.12 && slide.Y < panel.ActualHeight * 0.88;

    private static void SaveMotionScreenshot(PanelWindow panel, string name)
    {
        if (SaveScreenshot(panel, name) is not { } bitmap) return;
        const int stride = 4;
        var column = new byte[bitmap.PixelHeight * stride];
        bitmap.CopyPixels(new Int32Rect(bitmap.PixelWidth / 2, 0, 1, bitmap.PixelHeight), column, stride, 0);
        var firstVisible = 0;
        while (firstVisible < bitmap.PixelHeight && column[firstVisible * stride + 3] < 60) firstVisible++;
        var visiblePercent = 100d * (bitmap.PixelHeight - firstVisible) / bitmap.PixelHeight;
        Console.WriteLine(FormattableString.Invariant($"{name}: visible panel {visiblePercent:F1}%"));
        if (visiblePercent is < 10 or > 90)
            throw new InvalidOperationException($"{name} 截图中面板露出 {visiblePercent:F1}%，需要取到滑动中间位置。");
    }

    private static BitmapSource? SaveScreenshot(FrameworkElement panel, string name)
    {
        var directory = Environment.GetEnvironmentVariable("PASTO_SCREENSHOT_DIR");
        if (string.IsNullOrWhiteSpace(directory)) return null;
        Directory.CreateDirectory(directory);
        panel.UpdateLayout();
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(panel.ActualWidth), (int)Math.Ceiling(panel.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(panel);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var output = File.Create(Path.Combine(directory, name + ".png"));
        encoder.Save(output);
        return bitmap;
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is T match) yield return match;
            foreach (var descendant in Descendants<T>(child)) yield return descendant;
        }
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!condition()) await Task.Delay(20, timeout.Token);
    }

    private static async Task WaitUntilAsync(Func<Task<bool>> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!await condition()) await Task.Delay(20, timeout.Token);
    }
}
