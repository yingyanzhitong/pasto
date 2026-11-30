using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text;
using System.Threading.Channels;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Pasto.Core;
using Forms = System.Windows.Forms;

namespace Pasto.Windows;

internal sealed class AppController
{
    private readonly Application _application;
    private readonly ClipboardRepository _repository;
    private readonly ClipboardService _clipboard;
    private readonly PanelWindow _panel;
    private readonly Forms.NotifyIcon _tray;
    private readonly Icon _trayIcon;
    private readonly Forms.ToolStripMenuItem _pause;
    private readonly Forms.ToolStripMenuItem _open;
    private GlobalShortcuts? _hotkeys;
    private PasteTargetTracker? _pasteTargets;
    private volatile StackWindow? _stack;
    private PasteTarget _stackTarget;
    private abstract record HistoryWrite(long Generation);
    private sealed record CapturedHistory(ClipboardSnapshot Snapshot, ClipboardSource Source, long Generation) : HistoryWrite(Generation);
    private sealed record RestoredHistory(long[] Ids, long Generation) : HistoryWrite(Generation);

    // Both notifications originate on the clipboard STA. A restore queues only IDs,
    // so it can keep its place even when the bitmap capture limit is reached.
    private readonly Channel<HistoryWrite> _historyWrites = Channel.CreateUnbounded<HistoryWrite>(
        new UnboundedChannelOptions { SingleReader = true, SingleWriter = true });
    private readonly Channel<(long Id, DateTimeOffset CopiedAt, string Paths, long Generation)> _filePreviews =
        Channel.CreateBounded<(long, DateTimeOffset, string, long)>(new BoundedChannelOptions(16)
        {
            SingleReader = true, SingleWriter = true, FullMode = BoundedChannelFullMode.DropOldest
        });
    private readonly ClipboardSourceIcons _sourceIcons;
    private readonly Func<ClipboardSnapshot, string, ClipboardCapture> _encodeCapture;
    private readonly SemaphoreSlim _historyGate = new(1, 1);
    private readonly DispatcherTimer _retentionTimer = new() { Interval = TimeSpan.FromHours(1) };
    private readonly DispatcherTimer _capturePauseTimer = new();
    private readonly string _preferencesPath;
    private readonly Action<WindowsPreferences, string> _writePreferences;
    private readonly string _directory;
    private readonly bool _allowLaunchAtLogin;
    private WindowsPreferences _preferences = new();
    private SettingsWindow? _settings;
    private Window? _about;
    private PanelFeedbackOverlay? _panelFeedback;
    private long _historyGeneration;
    private readonly CancellationTokenSource _maintenanceCancellation = new();
    private Task _startupCleanup = Task.CompletedTask;
    private Task _retentionTask = Task.CompletedTask;
    private Task _saveTask = Task.CompletedTask;
    private Task _filePreviewTask = Task.CompletedTask;
    private Task _sourceIconTask = Task.CompletedTask;
    private Task _useTask = Task.CompletedTask;
    private Task _stackUseTask = Task.CompletedTask;
    private readonly HashSet<Task> _panelUses = [];
    private CancellationTokenSource? _panelUseCancellation;
    private bool _panelUseIsDirectPaste;
    private Task _preferencesSaveTask = Task.CompletedTask;
    private PasteTarget _target;
    private bool _exiting;
    private long _queuedBytes;
    private int _queuedCaptures;

    internal Task CurrentClipboardUse => _useTask;

    internal AppController(Application application, string directory, bool allowLaunchAtLogin,
        Func<ClipboardSource, byte[]?>? readSourceIcon = null, Func<ClipboardSnapshot, string, ClipboardCapture>? encodeCapture = null,
        Action<WindowsPreferences, string>? writePreferences = null, Func<byte[], BitmapSource>? decodeTransferImage = null)
    {
        _application = application;
        _clipboard = new ClipboardService(decodeTransferImage);
        _directory = directory;
        _preferencesPath = Path.Combine(directory, "settings.json");
        _writePreferences = writePreferences ?? ((value, path) => value.Save(path));
        _allowLaunchAtLogin = allowLaunchAtLogin;
        _repository = new ClipboardRepository(directory);
        _panel = new PanelWindow(_repository);
        _encodeCapture = encodeCapture ?? ((snapshot, source) => snapshot.Encode(source));
        _sourceIcons = new ClipboardSourceIcons(_repository, () => Dispatch(() =>
        {
            if (!_exiting) _panel.QueueCaptureRefresh();
        }), readSourceIcon);
        _panel.SurfaceAppearanceChanged += (dark, transparency) => _stack?.ApplyAppearance(dark, transparency);
        _panel.SettingsRequested += ShowSettings;
        _panel.AboutRequested += ShowAbout;
        _panel.QuitRequested += async () => await ExitAsync();
        _panel.CapturePauseRequested += minutes => SetCapturePause(paused: true, minutes);
        _panel.CaptureResumeRequested += () => SetCapturePause(paused: false);
        _panel.IsCapturePaused = CaptureIsPaused;
        _capturePauseTimer.Tick += (_, _) => RefreshCapturePause();
        _panel.HistoryClearRequested += ClearHistoryAsync;
        _panel.ExpiredHistoryContentQueued += () => ScheduleRetentionMaintenance(prune: false);
        _panel.PanelHeightChanged += height => _ = UpdatePanelHeightAsync(height);
        _retentionTimer.Tick += (_, _) => RefreshRetention();
        _panel.UseRequested += StartPanelUse;
        _panel.DismissRequested += CancelPanelPaste;
        _panel.ImageTextCopyRequested += async text => await CopyImageTextAsync(text);
        _panel.WritePreviewTextAsync = text => WritePlainTextAsync(text);
        _panel.CardImageTextCopyRequested += async (text, id) => await CopyImageTextAsync(text, id);
        _panel.RevealFilesRequested += async paths =>
        {
            if (_exiting) return;
            var shown = await Task.Run(() => FilePreviewExplorer.Reveal(paths));
            if (!_exiting && !shown) Notify("无法在文件资源管理器中显示这些文件。");
        };
        _panel.OpenTargetsRequested += async targets =>
        {
            if (_exiting) return;
            var failures = await Task.Run(() =>
            {
                var failed = 0;
                foreach (var target in targets)
                {
                    try { using var process = Process.Start(new ProcessStartInfo(target) { UseShellExecute = true }); }
                    catch (System.ComponentModel.Win32Exception) { failed++; }
                    catch (InvalidOperationException) { failed++; }
                }
                return failed;
            });
            if (failures > 0 && !_exiting) Notify($"有 {failures} 个项目无法打开。");
        };
        _panel.StackRequested += entries =>
        {
            if (_stack is null)
            {
                _stackTarget = _target;
                ShowStack();
            }
            _stack?.AddSelection(entries);
        };
        _clipboard.Captured += (snapshot, source) =>
        {
            if (CaptureIsPaused()) return;
            var generation = Interlocked.Read(ref _historyGeneration);
            var bytes = snapshot.QueuedBytes;
            var queued = Interlocked.Increment(ref _queuedCaptures);
            if (Interlocked.Add(ref _queuedBytes, bytes) > ClipboardSnapshot.MaximumQueuedBytes || queued > 8 ||
                !_historyWrites.Writer.TryWrite(new CapturedHistory(snapshot, source, generation)))
            {
                Interlocked.Decrement(ref _queuedCaptures);
                Interlocked.Add(ref _queuedBytes, -bytes);
                Dispatch(() => Notify("保存队列繁忙，本次内容已跳过。"));
            }
        };
        _clipboard.StatusChanged += message => Dispatch(() => Notify(message));

        var menu = new TrayMenu(((System.Windows.Media.SolidColorBrush)_panel.FindResource("MenuSurfaceBrush")).Color);
        _open = new Forms.ToolStripMenuItem("打开 Pasto", null, (_, _) => OpenPanel());
        menu.Items.Add(_open);
        menu.Items.Add("新建文本…", null, (_, _) =>
        {
            if (!_exiting) _panel.OpenNewTextEditor();
        });
        menu.Items.Add("Pasto Stack", null, (_, _) => ToggleStack());
        _pause = new Forms.ToolStripMenuItem("暂停采集");
        _pause.Click += (_, _) => SetCapturePause(paused: !CaptureIsPaused());
        menu.Items.Add(_pause);
        menu.Items.Add("设置…", null, (_, _) => ShowSettings());
        menu.Items.Add("关于 Pasto", null, (_, _) => ShowAbout());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("退出 Pasto", null, async (_, _) => await ExitAsync());
        _trayIcon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? (Icon)SystemIcons.Application.Clone();
        _tray = new Forms.NotifyIcon
        {
            Text = "Pasto",
            Icon = _trayIcon,
            ContextMenuStrip = menu
        };
        menu.Opening += (_, _) => UpdateTrayShortcuts();
        _tray.DoubleClick += (_, _) => OpenPanel();
    }

    internal async Task StartAsync()
    {
        var preferencesError = false;
        try { _preferences = WindowsPreferences.Read(_preferencesPath, persistInitialDefaults: true); }
        catch (JsonException) { preferencesError = true; }
        _clipboard.UpdatePreferences(_preferences);
        RefreshCapturePause();
        _panel.Shortcuts = _preferences.Shortcuts;
        _panel.PreferredPanelHeight = _preferences.PanelHeight;
        _panel.ShowLinkPreviews = _preferences.ShowLinkPreviews;
        _panel.ShowPreviewsDuringCapture = _preferences.ShowDuringCapture;
        _panel.HistoryDays = _preferences.HistoryDays;
        _panel.FollowSystemAppearance();
        UpdateTrayShortcuts();
        await _repository.InitializeAsync();
        await PruneHistoryAsync();
        _panel.PrepareFirstOpen();
        _saveTask = SaveLoopAsync();
        _filePreviewTask = SaveFilePreviewsAsync(_maintenanceCancellation.Token);
        _sourceIconTask = _sourceIcons.RunAsync(_maintenanceCancellation.Token);
        _tray.Visible = true;
        await _clipboard.StartAsync();
        // Construct the window while starting so normal hotkey activation reuses its HWND.
        var hwnd = new WindowInteropHelper(_panel).EnsureHandle();
        var source = HwndSource.FromHwnd(hwnd) ?? throw new InvalidOperationException("无法注册 Pasto 快捷键。");
        _pasteTargets = new PasteTargetTracker();
        _hotkeys = new GlobalShortcuts(source,
            () =>
            {
                if (_settings?.TryRecordGlobalShortcut(_preferences.Shortcuts.History) != true)
                    Dispatch(OpenPanel, DispatcherPriority.Input);
            },
            () =>
            {
                if (_settings?.TryRecordGlobalShortcut(_preferences.Shortcuts.Stack) != true)
                    Dispatch(ToggleStack, DispatcherPriority.Input);
            });
        _hotkeys.Apply(_preferences.Shortcuts, Notify);
        UpdateTrayShortcuts();
        if (!_preferences.ShowDuringCapture && !ApplyCaptureVisibility(show: false))
            Notify("当前系统未能隐藏录屏中的 Pasto 面板。");
        if (preferencesError) Notify("设置文件无法读取，本次使用默认值。");
        _retentionTimer.Start();
        _tray.ShowBalloonTip(3000, "Pasto 已启动", "复制内容后可从托盘打开历史。", Forms.ToolTipIcon.Info);
        _startupCleanup = CleanupAfterInitialLayoutAsync();
    }

    private async Task CleanupAfterInitialLayoutAsync()
    {
        try
        {
            var token = _maintenanceCancellation.Token;
            await _panel.InitialLayoutPreparation.WaitAsync(token);
            await _repository.CleanupExpiredContentAsync(token);
            await _repository.CleanupOrphansAsync(token);
            var richText = await Task.Run(() => _repository.EnrichLegacyRichTextAsync(ClipboardSelectionFormats.ProjectRichText, token), token);
            var textLengths = await _repository.BackfillTextLengthsAsync(token);
            if ((richText != 0 || textLengths != 0) && !_exiting)
                _panel.QueueCaptureRefresh();
        }
        catch (OperationCanceledException) when (_maintenanceCancellation.IsCancellationRequested) { }
        catch (Exception error) { if (!_exiting) Notify("历史记录后台维护失败。" + error.Message); }
    }

    private async Task SaveLoopAsync()
    {
        await foreach (var change in _historyWrites.Reader.ReadAllAsync().ConfigureAwait(false))
        {
            if (change is RestoredHistory restored)
            {
                await SaveRestoredHistoryAsync(restored).ConfigureAwait(false);
                continue;
            }
            var (snapshot, source, generation) = (CapturedHistory)change;
            Interlocked.Decrement(ref _queuedCaptures);
            try
            {
                if (generation != Interlocked.Read(ref _historyGeneration)) continue;
                var capture = _encodeCapture(snapshot, source.Name);
                await _historyGate.WaitAsync().ConfigureAwait(false);
                try
                {
                    if (generation != Interlocked.Read(ref _historyGeneration)) continue;
                    var days = Volatile.Read(ref _preferences).HistoryDays;
                    var cutoff = days > 0 ? DateTimeOffset.UtcNow.AddDays(-days) : (DateTimeOffset?)null;
                    var stack = _stack;
                    var (id, isNew, copiedAt, expired, entry) = await _repository.CaptureForDesktopAsync(capture, cutoff,
                        includeEntry: stack is not null).ConfigureAwait(false);
                    Dispatch(() =>
                    {
                        if (_exiting || generation != Interlocked.Read(ref _historyGeneration)) return;
                        _panel.CloseExpiredHistoryPreviews(expired);
                        _panel.QueueCaptureRefresh(isNew);
                        if (expired.Count != 0) ScheduleRetentionMaintenance(prune: false);
                        if (stack is not null && entry is not null && ReferenceEquals(_stack, stack))
                        {
                            if (!isNew && entry is { Kind: ClipboardKind.Files, FileCount: > 1 })
                                stack.UpdateTitle(id, entry.Title);
                            stack.Add(entry);
                        }
                        if (_preferences.PlaySounds) System.Media.SystemSounds.Asterisk.Play();
                    });
                    _sourceIcons.Queue(source);
                    if (capture.Kind == ClipboardKind.Files)
                        _filePreviews.Writer.TryWrite((id, copiedAt, capture.Text, generation));
                }
                finally { _historyGate.Release(); }
            }
            catch (Exception exception) { Dispatch(() => Notify("保存失败。" + exception.Message)); }
            finally { Interlocked.Add(ref _queuedBytes, -snapshot.QueuedBytes); }
        }
    }

    private async Task SaveRestoredHistoryAsync(RestoredHistory restored)
    {
        var (ids, generation) = restored;
        await _historyGate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (generation != Interlocked.Read(ref _historyGeneration)) return;
            var days = Volatile.Read(ref _preferences).HistoryDays;
            var cutoff = days > 0 ? DateTimeOffset.UtcNow.AddDays(-days) : (DateTimeOffset?)null;
            var result = await _repository.MoveItemsToHistoryAsync(ids, cutoff).ConfigureAwait(false);
            Dispatch(() =>
            {
                if (!_exiting && generation == Interlocked.Read(ref _historyGeneration))
                    _panel.ApplyHistoryPromotion(result);
            });
        }
        catch (Exception exception) { Dispatch(() => Notify("已复制，未能更新历史。" + exception.Message)); }
        finally { _historyGate.Release(); }
    }

    private async Task SaveFilePreviewsAsync(CancellationToken token)
    {
        try
        {
            await foreach (var (id, copiedAt, paths, generation) in _filePreviews.Reader.ReadAllAsync(token).ConfigureAwait(false))
            {
                if (generation != Interlocked.Read(ref _historyGeneration)) continue;
                try
                {
                    var lineEnd = paths.IndexOf('\n');
                    var firstPath = lineEnd < 0 ? paths : paths[..lineEnd].TrimEnd('\r');
                    var size = await Task.Run(() => FileCardPreview.ReadLocalFileSize(
                        FileCardPreview.TryReadLocalPath(firstPath)), token).ConfigureAwait(false);
                    if (generation != Interlocked.Read(ref _historyGeneration) ||
                        !await _repository.SaveFilePreviewSizeAsync(id, copiedAt, paths, size, token).ConfigureAwait(false) ||
                        !FileCardPreview.SupportsSnapshot(paths)) continue;
                    var snapshot = await FileCardPreview.CreateSnapshotAsync(paths, copiedAt, token).ConfigureAwait(false);
                    if (snapshot is { Length: > 0 and <= ClipboardRepository.MaximumFileCardSnapshotBytes } &&
                        generation == Interlocked.Read(ref _historyGeneration))
                        await _repository.SaveFileCardSnapshotAsync(id, copiedAt, paths, snapshot, token).ConfigureAwait(false);
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or
                    NotSupportedException or FileFormatException or Microsoft.Data.Sqlite.SqliteException) { }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    private void OpenPanel()
    {
        if (_exiting) return;
        if (_panel.IsPanelOpen)
        {
            CancelPanelPaste();
            _panel.Dismiss();
            return;
        }
        _panelUseCancellation?.Cancel();
        var foreground = NativeMethods.GetForegroundWindow();
        _target = _pasteTargets?.Capture() ?? default;
        _panel.OpenOnMonitor(_target.IsValid ? _target.Window : foreground);
    }

    private void CancelPanelPaste()
    {
        if (_panelUseIsDirectPaste) _panelUseCancellation?.Cancel();
    }

    private void UpdateTrayShortcuts()
    {
        var label = _preferences.Shortcuts.History is { } history && _hotkeys?.IsRegistered(history) == true ? history.Label : null;
        var paused = CaptureIsPaused();
        _open.Text = label is null ? "打开 Pasto" : "打开 Pasto  " + label;
        _pause.Text = paused ? "继续采集" : "暂停采集";
        _tray.Text = paused ? "Pasto · 已暂停" : label is null ? "Pasto" : "Pasto · " + label;
    }

    private bool CaptureIsPaused()
    {
        var preferences = Volatile.Read(ref _preferences);
        return preferences.CapturePaused && preferences.IsCapturePaused(DateTimeOffset.UtcNow);
    }

    private void SetCapturePause(bool paused, int? minutes = null, bool showStatus = true)
    {
        if (_exiting) return;
        var state = _preferences with
        {
            CapturePaused = paused,
            CapturePauseUntil = paused && minutes is int length ? DateTimeOffset.UtcNow.AddMinutes(length) : null
        };
        Volatile.Write(ref _preferences, state);
        _clipboard.UpdatePreferences(state);
        _ = PersistCapturePauseAsync(state);
        RefreshCapturePause();
        if (showStatus)
        {
            var foreground = _panel.IsPanelOpen ? new WindowInteropHelper(_panel).Handle : NativeMethods.GetForegroundWindow();
            var appearance = _panel.SurfaceAppearance;
            _panelFeedback ??= new PanelFeedbackOverlay();
            _panelFeedback.ShowPauseState(paused, state.CapturePauseUntil, foreground,
                appearance.Dark, appearance.Transparency, state.ShowDuringCapture);
        }
    }

    private async Task PersistCapturePauseAsync(WindowsPreferences state)
    {
        try { await QueuePreferencesSave(state); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            if (!_exiting && ReferenceEquals(_preferences, state))
                Notify("未能保存暂停状态。本次会话仍使用当前状态。" + error.Message);
        }
    }

    private void RefreshCapturePause()
    {
        _capturePauseTimer.Stop();
        if (_preferences is { CapturePaused: true, CapturePauseUntil: { } until })
        {
            var remaining = until - DateTimeOffset.UtcNow;
            if (remaining <= TimeSpan.Zero)
            {
                SetCapturePause(paused: false, showStatus: false);
                return;
            }
            _capturePauseTimer.Interval = TimeSpan.FromMilliseconds(Math.Clamp(remaining.TotalMilliseconds, 1, 60000));
            _capturePauseTimer.Start();
        }
        UpdateTrayShortcuts();
    }

    private void ToggleStack()
    {
        if (_exiting) return;
        if (_stack is not null) { _stack.Close(); return; }
        _stackTarget = _pasteTargets?.Capture() ?? default;
        ShowStack();
    }

    private readonly record struct StackPasteRequest(StackPasteGesture Gesture, StackRow Row);

    private void ShowStack()
    {
        _panel.Dismiss();
        var stack = new StackWindow(_preferences.StackReversed);
        var (dark, transparency) = _panel.SurfaceAppearance;
        stack.ApplyAppearance(dark, transparency);
        _stack = stack;
        stack.Closed += (_, _) => _stack = null;
        stack.PreviewRequested += _panel.ShowStandaloneCardPreview;
        stack.UseRequested += (row, use) =>
        {
            if (!_useTask.IsCompleted || _exiting) return;
            var currentTarget = _pasteTargets?.Capture() ?? default;
            _useTask = _stackUseTask = UseStackEntryAsync(stack, row, use, currentTarget.IsValid ? currentTarget : _stackTarget);
        };
        stack.ReverseRequested += async () =>
        {
            if (_exiting) return;
            try
            {
                var preferences = _preferences with { StackReversed = !_preferences.StackReversed };
                stack.Reverse();
                _preferences = preferences;
                await QueuePreferencesSave(preferences);
            }
            catch (Exception exception) { if (!_exiting) Notify("未能保存 Stack 顺序。" + exception.Message); }
        };
        stack.PlacementChanged += async position =>
        {
            if (_exiting || position == _preferences.StackPosition) return;
            var preferences = _preferences with { StackPosition = position };
            _preferences = preferences;
            try
            {
                await QueuePreferencesSave(preferences);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                if (!_exiting) Notify("未能保存 Stack 位置。" + error.Message);
            }
        };
        if (!_preferences.ShowDuringCapture &&
            !NativeMethods.SetWindowDisplayAffinity(new WindowInteropHelper(stack).EnsureHandle(), 0x11u))
        {
            stack.Close();
            Notify("当前系统未能隐藏录屏中的 Pasto Stack。");
            return;
        }
        StackPasteObservation? activeStackPaste = null;
        StackRow? activeStackRow = null;
        var reserved = new HashSet<StackRow>();
        var tracker = _pasteTargets;
        bool IsCurrent(StackPasteGesture gesture) => !gesture.Predates(tracker?.LastForegroundChange) &&
            gesture.Target.IsValid && gesture.Target.HasFocus;
        var pasteQueue = new StackPasteQueue<StackPasteRequest>(async request =>
        {
            if (!IsCurrent(request.Gesture) || !stack.Contains(request.Row)) return true;
            using var observation = new StackPasteObservation(request.Gesture);
            activeStackPaste = observation;
            activeStackRow = request.Row;
            try
            {
                // A panel or row-menu operation may already own the clipboard.
                while (!_useTask.IsCompleted) await _useTask.WaitAsync(observation.Token);
                if (_exiting || !ReferenceEquals(_stack, stack)) return false;
                if (observation.Cancelled || !IsCurrent(request.Gesture) || !stack.Contains(request.Row)) return true;
                var task = UseStackEntryAsync(stack, request.Row, CardUse.DirectPaste, request.Gesture.Target, observation);
                _useTask = _stackUseTask = task;
                var sent = await task;
                return observation.Cancelled || sent && observation.Received;
            }
            catch (OperationCanceledException) when (observation.Cancelled) { return true; }
            finally
            {
                activeStackPaste = null;
                activeStackRow = null;
            }
        }, () => Notify("后续 Stack 粘贴已取消，剩余项目仍在队列。"), request => reserved.Remove(request.Row));
        void CancelStalePastes()
        {
            pasteQueue.RemovePending(request => !IsCurrent(request.Gesture));
            if (activeStackPaste is { Cancelled: false } active && !IsCurrent(active.Gesture)) active.Cancel();
        }
        if (tracker is not null) tracker.ForegroundOrFocusChanged += CancelStalePastes;
        var shortcut = new StackPasteShortcut(_application.Dispatcher, gesture =>
        {
            if (_exiting || !ReferenceEquals(_stack, stack) || !IsCurrent(gesture) ||
                stack.NextUnreservedRow(reserved) is not { } row) return;
            reserved.Add(row);
            pasteQueue.Enqueue(new StackPasteRequest(gesture, row));
        }, () => Notify("Stack 无法使用 Ctrl+V，可以从项目菜单粘贴。"));
        stack.QueueChanged += () =>
        {
            shortcut.HasItems = !stack.IsEmpty;
            pasteQueue.RemovePending(request => !stack.Contains(request.Row));
            if (activeStackPaste is { Cancelled: false, Sent: false } active &&
                activeStackRow is { } row && !stack.Contains(row)) active.Cancel();
        };
        stack.Closed += (_, _) =>
        {
            if (tracker is not null) tracker.ForegroundOrFocusChanged -= CancelStalePastes;
            shortcut.Dispose();
            pasteQueue.Clear();
            activeStackPaste?.Cancel();
        };
        stack.ShowOnMonitor(_stackTarget.IsValid ? _stackTarget.Window : NativeMethods.GetForegroundWindow(),
            _preferences.StackPosition);
    }

    private async Task<bool> UseStackEntryAsync(StackWindow stack, StackRow row, CardUse use, PasteTarget target,
        StackPasteObservation? observation = null)
    {
        if (!stack.Contains(row) || !await UseEntryAsync(row.Entry, use, false, target, observation) ||
            use == CardUse.Copy || !ReferenceEquals(_stack, stack))
            return false;
        stack.Remove(row);
        if (stack.IsEmpty) stack.Close();
        else if (observation is not null) stack.ScrollToEdge();
        return true;
    }

    private void ShowSettings()
    {
        if (_exiting) return;
        _panel.Dismiss();
        _hotkeys?.RetryUnavailable();
        UpdateTrayShortcuts();
        if (_settings is null)
        {
            _settings = new SettingsWindow(_preferences, _allowLaunchAtLogin, ApplyPreferences, ClearHistoryAsync,
                _directory, text => WritePlainTextAsync(text, expectedClipboardSequence: NativeMethods.GetClipboardSequenceNumber()),
                key => _hotkeys?.IsRegistered(key) == true, _repository.HasHistoryAsync);
            _settings.Closed += (_, _) => _settings = null;
            _settings.Show();
        }
        else _settings.RefreshShortcutRegistration();
        if (_settings.WindowState == WindowState.Minimized) _settings.WindowState = WindowState.Normal;
        _settings.Activate();
    }

    private void ShowAbout()
    {
        if (_exiting) return;
        _panel.Dismiss();
        if (_about is null)
        {
            _about = new AboutWindow(_trayIcon);
            _about.Closed += (_, _) => _about = null;
            _about.SourceInitialized += (sender, _) =>
            {
                if (!_preferences.ShowDuringCapture && sender is Window window &&
                    !NativeMethods.SetWindowDisplayAffinity(new WindowInteropHelper(window).Handle, 0x11u))
                    Notify("当前系统无法从屏幕共享中隐藏关于窗口。");
            };
            _about.Show();
        }
        if (_about.WindowState == WindowState.Minimized) _about.WindowState = WindowState.Normal;
        _about.Activate();
    }

    private bool ApplyCaptureVisibility(bool show)
    {
        _panelFeedback?.HideFeedback();
        _panel.CloseCardPreview();
        _panel.CloseDragPreview();
        _panel.DismissSearchSuggestions();
        var affinity = show ? 0u : 0x11u;
        var windows = new List<IntPtr> { new WindowInteropHelper(_panel).Handle };
        if (_stack is not null) windows.Add(new WindowInteropHelper(_stack).Handle);
        if (_about is not null) windows.Add(new WindowInteropHelper(_about).Handle);
        windows.AddRange(_panel.PreviewWindowHandles);
        for (var index = 0; index < windows.Count; index++)
        {
            if (NativeMethods.SetWindowDisplayAffinity(windows[index], affinity)) continue;
            for (var applied = 0; applied < index; applied++)
                NativeMethods.SetWindowDisplayAffinity(windows[applied], show ? 0x11u : 0u);
            return false;
        }
        return true;
    }

    private void ApplyPreferences(WindowsPreferences preferences)
    {
        if (_exiting) return;
        var previous = _preferences;
        preferences = preferences with
        {
            StackReversed = previous.StackReversed, StackPosition = previous.StackPosition, PanelHeight = previous.PanelHeight,
            CapturePaused = previous.CapturePaused, CapturePauseUntil = previous.CapturePauseUntil
        };
        if (preferences == previous) return;
        var generalChanged = previous.PlaySounds != preferences.PlaySounds || previous.PlainText != preferences.PlainText ||
            previous.PasteToActiveApp != preferences.PasteToActiveApp || previous.HistoryDays != preferences.HistoryDays;
        var page = previous.Shortcuts != preferences.Shortcuts ? "键盘快捷键" : generalChanged ? "通用" : "隐私";
        if (preferences.Shortcuts.ValidationError() is { } error) throw new InvalidOperationException(error);
        var visibilityChanged = previous.ShowDuringCapture != preferences.ShowDuringCapture;
        if (visibilityChanged && !ApplyCaptureVisibility(preferences.ShowDuringCapture))
            throw new InvalidOperationException("Windows 未能更新屏幕共享中的面板可见性。");
        try
        {
            if (_hotkeys is not null && (previous.Shortcuts.History != preferences.Shortcuts.History ||
                previous.Shortcuts.Stack != preferences.Shortcuts.Stack))
                _hotkeys.Apply(preferences.Shortcuts);
        }
        catch
        {
            if (visibilityChanged) ApplyCaptureVisibility(previous.ShowDuringCapture);
            throw;
        }
        Volatile.Write(ref _preferences, preferences);
        _clipboard.UpdatePreferences(preferences);
        _panel.Shortcuts = preferences.Shortcuts;
        _panel.ShowLinkPreviews = preferences.ShowLinkPreviews;
        _panel.ShowPreviewsDuringCapture = preferences.ShowDuringCapture;
        _panel.HistoryDays = preferences.HistoryDays;
        UpdateTrayShortcuts();
        if (previous.HistoryDays != preferences.HistoryDays) RefreshRetention();
        _ = PersistSessionPreferencesAsync(preferences, page);
    }

    private async Task PersistSessionPreferencesAsync(WindowsPreferences preferences, string page)
    {
        try { await QueuePreferencesSave(preferences); }
        catch (Exception exception)
        {
            if (_exiting || !ReferenceEquals(_preferences, preferences)) return;
            var message = $"未能保存{page}设置。本次会话仍使用当前选项。" + exception.Message;
            if (_settings is { } settings) settings.ShowPreferenceSaveFailure(message);
            else Notify(message);
        }
    }

    private async Task UpdatePanelHeightAsync(double height)
    {
        if (_exiting) return;
        var state = _preferences with { PanelHeight = height };
        Volatile.Write(ref _preferences, state);
        try { await QueuePreferencesSave(state); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            if (!_exiting && ReferenceEquals(_preferences, state)) Notify("未能保存面板高度。" + error.Message);
        }
    }

    // The dispatcher enqueues each immutable snapshot before another handler can prepare a write.
    private Task QueuePreferencesSave(WindowsPreferences preferences) =>
        _preferencesSaveTask = _preferencesSaveTask.ContinueWith(_ => _writePreferences(preferences, _preferencesPath), TaskScheduler.Default);

    private void RefreshRetention()
    {
        if (_preferences.HistoryDays > 0) ScheduleRetentionMaintenance(prune: true);
    }

    private void ScheduleRetentionMaintenance(bool prune)
    {
        if (_exiting) return;
        var next = RunRetentionMaintenanceAsync(prune);
        _retentionTask = _retentionTask.IsCompleted ? next : Task.WhenAll(_retentionTask, next);
    }

    private async Task RunRetentionMaintenanceAsync(bool prune)
    {
        if (prune) await PruneHistoryAsync();
        try { await _repository.CleanupExpiredContentAsync(_maintenanceCancellation.Token); }
        catch (OperationCanceledException) when (_maintenanceCancellation.IsCancellationRequested) { }
        catch (Exception exception) { if (!_exiting) Notify("未能清理过期内容文件。" + exception.Message); }
    }

    private async Task PruneHistoryAsync()
    {
        await _historyGate.WaitAsync();
        try
        {
            if (!_exiting && _preferences.HistoryDays > 0)
            {
                var expired = await _repository.ExpireHistoryAndReadIdsAsync(DateTimeOffset.UtcNow.AddDays(-_preferences.HistoryDays));
                _panel.RefreshAfterHistoryExpiry(expired);
            }
        }
        catch (Exception exception) { if (!_exiting) Notify("未能清理过期历史。" + exception.Message); }
        finally { _historyGate.Release(); }
    }

    private async Task ClearHistoryAsync()
    {
        await _historyGate.WaitAsync();
        try
        {
            if (_exiting) return;
            Interlocked.Increment(ref _historyGeneration);
            var result = await _repository.ClearHistoryAndQueueCleanupAsync();
            if (_exiting) return;
            _panel.ApplyHistoryClear(result);
            if (result.DeletedIds.Count != 0) ScheduleRetentionMaintenance(prune: false);
        }
        finally { _historyGate.Release(); }
    }

    private void StartPanelUse(IReadOnlyList<ClipboardEntry> entries, CardUse use, bool plainText, int quickPasteVirtualKey)
    {
        if (_exiting || entries.Count == 0) return;
        _panelUseCancellation?.Cancel();
        _panelUses.RemoveWhere(operation => operation.IsCompleted);
        var cancellation = _panelUseCancellation = new CancellationTokenSource();
        _panelUseIsDirectPaste = !CopiesToClipboardOnly(use, _preferences);
        var operation = UsePanelEntriesAsync(entries, use, plainText, _target, cancellation, quickPasteVirtualKey);
        _useTask = operation;
        _panelUses.Add(operation);
    }

    private async Task UsePanelEntriesAsync(IReadOnlyList<ClipboardEntry> entries, CardUse use, bool plainText,
        PasteTarget target, CancellationTokenSource cancellation, int quickPasteVirtualKey)
    {
        var token = cancellation.Token;
        try
        {
            // An already dispatched Stack paste keeps the clipboard until its target reads it.
            await _stackUseTask.WaitAsync(token);
            token.ThrowIfCancellationRequested();
            _panelUseIsDirectPaste = !CopiesToClipboardOnly(use, _preferences);
            await UseEntriesAsync(entries, use, plainText, target, cancellationToken: token, quickPasteVirtualKey: quickPasteVirtualKey);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        finally
        {
            if (ReferenceEquals(_panelUseCancellation, cancellation))
            {
                _panelUseCancellation = null;
                _panelUseIsDirectPaste = false;
            }
            cancellation.Dispose();
        }
    }

    private Task<bool> UseEntryAsync(ClipboardEntry entry, CardUse use, bool plainText, PasteTarget target,
        StackPasteObservation? observation = null) => UseEntriesAsync([entry], use, plainText, target, observation);

    private async Task<uint> WriteEntriesWithFeedbackAsync(IReadOnlyList<ClipboardEntry> entries, bool usePlainText,
        StackPasteObservation? observation, CancellationToken token, uint? expectedClipboardSequence)
    {
        var committed = QueueHistoryRestore(entries.Select(entry => entry.Id).ToArray());
        var sequence = await _clipboard.WriteEntriesAsync(_repository, entries, usePlainText, observation, committed, token,
            expectedClipboardSequence);
        if (!_exiting && !token.IsCancellationRequested && _preferences.PlaySounds) System.Media.SystemSounds.Asterisk.Play();
        return sequence;
    }

    private Action QueueHistoryRestore(long[] ids)
    {
        var generation = Interlocked.Read(ref _historyGeneration);
        return () => _historyWrites.Writer.TryWrite(new RestoredHistory(ids, generation));
    }

    private async Task CopyImageTextAsync(string text, long? id = null)
    {
        if (_exiting) return;
        try
        {
            var committed = id is long itemId ? QueueHistoryRestore([itemId]) : null;
            await WritePlainTextAsync(text, committed);
        }
        catch (ClipboardWriteSupersededException) { }
        catch (Exception error) { if (!_exiting) Notify("未能复制图中文字。" + error.Message); }
    }

    private Task WritePlainTextAsync(string text, Action? committed = null, uint? expectedClipboardSequence = null) => _clipboard.WriteAsync(
        new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(text) }, committed, expectedClipboardSequence);

    private void EnableDirectPasteFromFeedback()
    {
        if (_exiting || _preferences.PasteToActiveApp) return;
        ApplyPreferences(_preferences with { PasteToActiveApp = true });
        _settings?.ShowDirectPasteEnabled();
    }

    private async Task<bool> UseEntriesAsync(IReadOnlyList<ClipboardEntry> entries, CardUse use, bool plainText,
        PasteTarget target, StackPasteObservation? observation = null, CancellationToken cancellationToken = default,
        int quickPasteVirtualKey = 0)
    {
        if (_exiting || entries.Count == 0) return false;
        var token = observation?.Token ?? cancellationToken;
        var preferences = _preferences;
        var fromStackShortcut = observation is not null;
        try
        {
            token.ThrowIfCancellationRequested();
            var usePlainText = plainText || (use != CardUse.Copy && preferences.PlainText);
            var copyOnly = CopiesToClipboardOnly(use, preferences);
            uint? expectedClipboardSequence = !copyOnly && !fromStackShortcut ? NativeMethods.GetClipboardSequenceNumber() : null;
            var write = WriteEntriesWithFeedbackAsync(entries, usePlainText, observation, token, expectedClipboardSequence);
            if (copyOnly)
            {
                await write;
                token.ThrowIfCancellationRequested();
                if (_exiting) return false;
                var referenceWindow = target.IsValid ? target.Window : new WindowInteropHelper(_panel).Handle;
                _panel.Dismiss();
                var appearance = _panel.SurfaceAppearance;
                _panelFeedback ??= new PanelFeedbackOverlay();
                _panelFeedback.ShowCopied(referenceWindow, appearance.Dark, appearance.Transparency,
                    _preferences.ShowDuringCapture, use == CardUse.Paste && !_preferences.PasteToActiveApp ? EnableDirectPasteFromFeedback : null);
                return true;
            }
            // Activate the original app while clipboard work is in progress. Sending the
            // paste still requires both the original focus and the new clipboard sequence.
            using var focusCancellation = fromStackShortcut ? null : CancellationTokenSource.CreateLinkedTokenSource(token);
            var focus = focusCancellation is null ? null : ReturnToPasteTargetAsync(target, focusCancellation.Token, quickPasteVirtualKey, write);
            uint clipboardSequence;
            try { clipboardSequence = await write; }
            catch
            {
                if (focus is not null)
                {
                    focusCancellation!.Cancel();
                    try { await focus; }
                    catch (OperationCanceledException) when (focusCancellation.IsCancellationRequested) { }
                }
                throw;
            }
            token.ThrowIfCancellationRequested();
            if (focus is not null && await focus is { } fallback) return CopyFallback(fallback);
            if (observation is not null && !await WaitForPasteGestureReleaseAsync(allowControl: true, observation.Token))
                return false;
            if (token.IsCancellationRequested || _exiting) return false;
            if (!target.IsValid || PasteGestureIsHeld(allowControl: fromStackShortcut, quickPasteVirtualKey) ||
                NativeMethods.GetClipboardSequenceNumber() != clipboardSequence || !target.HasFocus)
                return CopyFallback("输入位置或剪贴板已改变，请手动粘贴。");
            // Reuse a held Ctrl for sequential Stack pastes so the user's modifier is not released.
            var useHeldControl = fromStackShortcut && NativeMethods.IsKeyDown(0x11);
            var marker = StackPasteShortcut.PasteInputMarker;
            var inputs = useHeldControl
                ? new[] { NativeMethods.Key(0x56, false, marker), NativeMethods.Key(0x56, true, marker) }
                : new[] { NativeMethods.Key(0x11, false, marker), NativeMethods.Key(0x56, false, marker),
                    NativeMethods.Key(0x56, true, marker), NativeMethods.Key(0x11, true, marker) };
            observation?.Arm();
            var sent = NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeMethods.Input>());
            if (sent != inputs.Length)
            {
                if (sent > 0)
                {
                    var release = useHeldControl ? new[] { NativeMethods.Key(0x56, true, marker) } :
                        new[] { NativeMethods.Key(0x56, true, marker), NativeMethods.Key(0x11, true, marker) };
                    NativeMethods.SendInput((uint)release.Length, release, Marshal.SizeOf<NativeMethods.Input>());
                }
                Notify("已复制。系统阻止了自动粘贴，请在目标应用手动粘贴。管理员窗口可能存在权限限制。");
                return false;
            }
            if (observation is not null)
            {
                observation.Sent = true;
                await observation.WaitForReadAsync();
            }
            return true;
        }
        catch (ClipboardWriteSupersededException) { return false; }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { return false; }
        catch (Exception exception)
        {
            if (!_exiting && !token.IsCancellationRequested) Notify("复制失败。" + exception.Message);
            return false;
        }
        finally
        {
            try
            {
                if (observation is not null) await _clipboard.PersistStackPasteAsync(observation);
            }
            catch (COMException exception) { if (!_exiting) Notify("未能持久保存剪贴板。" + exception.Message); }
        }
    }

    private async Task<string?> ReturnToPasteTargetAsync(PasteTarget target, CancellationToken token, int quickPasteVirtualKey,
        Task pendingWrite)
    {
        token.ThrowIfCancellationRequested();
        if (!target.IsValid) return "目标窗口不可用，请手动粘贴。";
        if (!await WaitForPasteGestureReleaseAsync(allowControl: false, token, quickPasteVirtualKey))
            return "请释放按键后手动粘贴。";
        token.ThrowIfCancellationRequested();
        if (pendingWrite.IsFaulted || pendingWrite.IsCanceled) return null;
        var foreground = NativeMethods.GetForegroundWindow();
        if (IsOtherApplication(foreground, target)) return "目标窗口已切换，请手动粘贴。";
        // Transfer activation while Pasto can still give up the foreground.
        var activated = foreground == target.Window || NativeMethods.SetForegroundWindow(target.Window);
        token.ThrowIfCancellationRequested();
        _panel.Dismiss();
        if (!activated)
        {
            await Dispatcher.Yield(DispatcherPriority.Input);
            token.ThrowIfCancellationRequested();
            foreground = NativeMethods.GetForegroundWindow();
            if (target.IsValid && foreground != target.Window && !IsOtherApplication(foreground, target))
                NativeMethods.SetForegroundWindow(target.Window);
        }
        return await WaitForPasteFocusAsync(target, token) ? null : "未能回到原来的输入位置，请手动粘贴。";
    }

    private static bool CopiesToClipboardOnly(CardUse use, WindowsPreferences preferences) =>
        use == CardUse.Copy || (use == CardUse.Paste && !preferences.PasteToActiveApp);

    private async Task<bool> WaitForPasteGestureReleaseAsync(bool allowControl, CancellationToken token, int quickPasteVirtualKey = 0)
    {
        if (!PasteGestureIsHeld(allowControl, quickPasteVirtualKey)) return true;
        var released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        MouseButtonEventHandler onMouseUp = (_, _) => released.TrySetResult();
        KeyEventHandler onKeyUp = (_, _) => released.TrySetResult();
        _panel.AddHandler(Mouse.PreviewMouseUpEvent, onMouseUp, handledEventsToo: true);
        _panel.AddHandler(Keyboard.PreviewKeyUpEvent, onKeyUp, handledEventsToo: true);
        try
        {
            var wait = Stopwatch.StartNew();
            while (PasteGestureIsHeld(allowControl, quickPasteVirtualKey))
            {
                token.ThrowIfCancellationRequested();
                if (wait.ElapsedMilliseconds > 1000) return false;
                // A release outside the panel may only be visible to the Win32 key state.
                if (await Task.WhenAny(released.Task, Task.Delay(10, token)) == released.Task)
                    released = new(TaskCreationOptions.RunContinuationsAsynchronously);
            }
            return true;
        }
        finally
        {
            _panel.RemoveHandler(Mouse.PreviewMouseUpEvent, onMouseUp);
            _panel.RemoveHandler(Keyboard.PreviewKeyUpEvent, onKeyUp);
        }
    }

    private async Task<bool> WaitForPasteFocusAsync(PasteTarget target, CancellationToken token)
    {
        if (target.HasFocus) return true;
        var tracker = _pasteTargets;
        var changed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnFocusChanged() => changed.TrySetResult();
        if (tracker is not null) tracker.ForegroundOrFocusChanged += OnFocusChanged;
        try
        {
            var wait = Stopwatch.StartNew();
            while (!target.HasFocus)
            {
                token.ThrowIfCancellationRequested();
                if (wait.ElapsedMilliseconds > 650 || !target.IsValid ||
                    IsOtherApplication(NativeMethods.GetForegroundWindow(), target)) return false;
                // Events wake the waiter as soon as Windows reports the change. Polling also
                // covers apps that do not publish every child focus change.
                if (await Task.WhenAny(changed.Task, Task.Delay(12, token)) == changed.Task)
                    changed = new(TaskCreationOptions.RunContinuationsAsynchronously);
            }
            return true;
        }
        finally
        {
            if (tracker is not null) tracker.ForegroundOrFocusChanged -= OnFocusChanged;
        }
    }

    private bool CopyFallback(string message)
    {
        _panel.Dismiss();
        Notify("已写入剪贴板。" + message);
        return false;
    }

    private static bool IsOtherApplication(IntPtr foreground, PasteTarget target)
    {
        if (foreground == IntPtr.Zero || foreground == target.Window) return false;
        NativeMethods.GetWindowThreadProcessId(foreground, out var process);
        return process != Environment.ProcessId;
    }

    private static bool PasteGestureIsHeld(bool allowControl, int quickPasteVirtualKey) =>
        (quickPasteVirtualKey != 0 && NativeMethods.IsKeyDown(quickPasteVirtualKey)) ||
        (!allowControl && NativeMethods.IsKeyDown(0x11)) ||
        NativeMethods.IsPrimaryMouseButtonDown() ||
        NativeMethods.IsKeyDown(0x10) || NativeMethods.IsKeyDown(0x12) ||
        NativeMethods.IsKeyDown(0x5B) || NativeMethods.IsKeyDown(0x5C) ||
        NativeMethods.IsKeyDown(0x56) || NativeMethods.IsKeyDown(0x0D);

    private void Notify(string message)
    {
        _panel.SetStatus(message);
        _tray.ShowBalloonTip(4000, "Pasto", message, Forms.ToolTipIcon.Info);
    }

    private void Dispatch(Action action, DispatcherPriority priority = DispatcherPriority.Background)
    {
        if (!_application.Dispatcher.HasShutdownStarted)
            _application.Dispatcher.BeginInvoke(action, priority);
    }

    internal async Task ExitAsync()
    {
        if (_exiting) return;
        _exiting = true;
        _tray.ContextMenuStrip!.Enabled = false;
        _retentionTimer.Stop();
        _capturePauseTimer.Stop();
        _panelFeedback?.Close();
        _panelUseCancellation?.Cancel();
        _maintenanceCancellation.Cancel();
        _hotkeys?.Dispose();
        _pasteTargets?.Dispose();
        _stack?.Close();
        try
        {
            await Task.WhenAll(_panelUses.Append(_stackUseTask));
            await _clipboard.StopAsync();
            _historyWrites.Writer.TryComplete();
            await _saveTask;
            _filePreviews.Writer.TryComplete();
            await _filePreviewTask;
            await _sourceIconTask;
            await _retentionTask;
            await _startupCleanup;
            await _historyGate.WaitAsync();
            _historyGate.Release();
            await _repository.DisposeAsync();
        }
        finally
        {
            try { await _preferencesSaveTask; }
            catch (Exception) { /* The originating handler handles its save failure. */ }
            _maintenanceCancellation.Dispose();
            _tray.Visible = false;
            _tray.ContextMenuStrip?.Dispose();
            _tray.Dispose();
            _trayIcon.Dispose();
            _settings?.Close();
            _about?.Close();
            _panel.CloseForExit();
            try { await _panel.NativeBackdropDisposal; }
            finally { _application.Shutdown(); }
        }
    }
}
