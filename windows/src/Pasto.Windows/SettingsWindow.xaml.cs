using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Pasto.Windows;

internal sealed partial class SettingsWindow : Window
{
    private readonly Action<WindowsPreferences> _save;
    private readonly Func<Task> _clearHistory;
    private readonly Func<CancellationToken, Task<bool>>? _hasHistory;
    private readonly FrameworkElement[] _pages;
    private WindowsPreferences _preferences;
    private Func<Task>? _confirmedAction;
    private IInputElement? _confirmationSource;
    private bool _confirming;
    private CancellationTokenSource? _historyCheck;
    private bool _updatingShortcuts;
    private Button? _recording;
    private readonly Func<string, Task>? _copyConfiguration;
    private readonly Func<KeyChord, bool>? _isGlobalShortcutRegistered;
    private readonly string? _mcpConfiguration;
    private int _mcpCopyRequest;
    private DispatcherOperation? _mcpInitialFocus;
    private static readonly SemaphoreSlim ApplicationIconSlots = new(2, 2);
    private static readonly ModifierChoice[] Modifiers =
    [
        new("Ctrl", ModifierKeys.Control), new("Shift", ModifierKeys.Shift),
        new("Alt", ModifierKeys.Alt), new("未设置", ModifierKeys.None)
    ];

    internal SettingsWindow(WindowsPreferences preferences, bool allowLaunchAtLogin,
        Action<WindowsPreferences> save, Func<Task> clearHistory,
        string? dataDirectory = null, Func<string, Task>? copyConfiguration = null,
        Func<KeyChord, bool>? isGlobalShortcutRegistered = null, Func<CancellationToken, Task<bool>>? hasHistory = null)
    {
        _preferences = preferences;
        _save = save;
        _clearHistory = clearHistory;
        _hasHistory = hasHistory;
        _copyConfiguration = copyConfiguration;
        _isGlobalShortcutRegistered = isGlobalShortcutRegistered;
        var executable = Path.Combine(AppContext.BaseDirectory, "pasto-mcp.exe");
        if (dataDirectory is not null && File.Exists(executable))
            _mcpConfiguration = JsonSerializer.Serialize(new
            {
                mcpServers = new { pasto = new { args = new[] { "--data-dir", dataDirectory }, command = executable } }
            }, new JsonSerializerOptions { WriteIndented = true });
        InitializeComponent();
        Retention.DaysCommitted += CommitRetention;
        SourceInitialized += (_, _) =>
        {
            if (PresentationSource.FromVisual(this) is HwndSource source)
                source.AddHook(HandleKeyboardLayoutChange);
        };
        Activated += (_, _) => UpdateShortcutControls();
        Deactivated += (_, _) => CancelHistoryCheck();
        Closed += (_, _) =>
        {
            CancelHistoryCheck();
            _mcpInitialFocus?.Abort();
        };
        ClearHistory.LostKeyboardFocus += (_, _) => CancelHistoryCheck();
        McpStatus.Text = _mcpConfiguration is null ? "MCP 服务暂不可用" : "可连接 AI 工具";
        if (_mcpConfiguration is null)
            McpAvailabilityMark.Data = Geometry.Parse("M 8,4.5 V 8.5 M 8,11 V 11.3");
        ConnectMcpButton.IsEnabled = _mcpConfiguration is not null;
        McpConfigText.Text = _mcpConfiguration ?? "";
        foreach (var selector in new[] { QuickPasteChoice, PlainTextChoice })
        {
            selector.DisplayMemberPath = nameof(ModifierChoice.Label);
            selector.SelectedValuePath = nameof(ModifierChoice.Value);
            selector.ItemsSource = Modifiers;
        }
        foreach (var recorder in ShortcutRecorders)
            recorder.LostKeyboardFocus += (_, _) => { if (ReferenceEquals(_recording, recorder)) StopRecording(); };
        _pages = [GeneralPage, PrivacyPage, ShortcutsPage, McpPage];
        LaunchAtLogin.IsEnabled = allowLaunchAtLogin;
        if (allowLaunchAtLogin)
        {
            try { LaunchAtLogin.IsChecked = LoginLaunch.IsEnabled(); }
            catch (Exception exception)
            {
                LaunchAtLogin.IsEnabled = false;
                SetStatus("无法读取登录启动设置。" + exception.Message);
            }
        }
        else LaunchAtLogin.ToolTip = "隔离数据目录不注册登录启动。";
        UpdateControls();
        Tabs.SelectedIndex = 0;
        FollowSystemAppearance();
    }

    private void SelectPage(object sender, SelectionChangedEventArgs args)
    {
        if (args.Source != Tabs || Tabs.SelectedItem is not ListBoxItem selected) return;
        CancelHistoryCheck();
        for (var index = 0; index < _pages.Length; index++)
            _pages[index].Visibility = Tabs.SelectedIndex == index ? Visibility.Visible : Visibility.Collapsed;
        PageTitle.Text = System.Windows.Automation.AutomationProperties.GetName(selected);
        Detail.ScrollToTop();
    }

    private void UpdateControls()
    {
        PlaySounds.IsChecked = _preferences.PlaySounds;
        PasteToActiveApp.IsChecked = _preferences.PasteToActiveApp;
        PasteToClipboard.IsChecked = !_preferences.PasteToActiveApp;
        PlainText.IsChecked = _preferences.PlainText;
        Retention.ShowDays(_preferences.HistoryDays);
        ShowDuringCapture.IsChecked = _preferences.ShowDuringCapture;
        ShowLinkPreviews.IsChecked = _preferences.ShowLinkPreviews;
        IgnoreTransientClipboard.IsChecked = _preferences.IgnoreTransientClipboard;
        UpdateShortcutControls();
        IgnorePrivateClipboard.IsChecked = _preferences.IgnorePrivateClipboard;
        UpdateExcludedApplications();
    }

    private void ChangePreferences(object sender, RoutedEventArgs args) => SavePreferences(_preferences with
    {
        PlaySounds = PlaySounds.IsChecked == true,
        PasteToActiveApp = PasteToActiveApp.IsChecked == true,
        PlainText = PlainText.IsChecked == true,
        ShowDuringCapture = ShowDuringCapture.IsChecked == true,
        ShowLinkPreviews = ShowLinkPreviews.IsChecked == true,
        IgnoreTransientClipboard = IgnoreTransientClipboard.IsChecked == true,
        IgnorePrivateClipboard = IgnorePrivateClipboard.IsChecked == true
    });

    internal void ShowPreferenceSaveFailure(string message) => SetStatus(message);

    internal void ShowDirectPasteEnabled()
    {
        _preferences = _preferences with { PasteToActiveApp = true };
        PasteToActiveApp.IsChecked = true;
        PasteToClipboard.IsChecked = false;
        SetStatus("");
    }

    private void SavePreferences(WindowsPreferences preferences)
    {
        SetStatus("");
        try
        {
            _save(preferences);
            var exclusionsChanged = _preferences.ExcludedApplications != preferences.ExcludedApplications;
            _preferences = preferences;
            if (exclusionsChanged) UpdateExcludedApplications();
            UpdateShortcutControls();
        }
        catch (Exception exception)
        {
            UpdateControls();
            SetStatus("未能保存设置。" + exception.Message);
        }
    }

    private void ChangeLaunchAtLogin(object sender, RoutedEventArgs args)
    {
        SetStatus("");
        var enabled = LaunchAtLogin.IsChecked == true;
        try { LoginLaunch.SetEnabled(enabled); }
        catch (Exception exception)
        {
            LaunchAtLogin.IsChecked = !enabled;
            SetStatus("未能更改登录启动设置。" + exception.Message);
        }
    }

    private void CommitRetention(int days)
    {
        if (days == _preferences.HistoryDays || Confirmation.IsVisible) return;
        SavePreferences(_preferences with { HistoryDays = days });
    }

    private async void ConfirmClearHistory(object sender, RoutedEventArgs args)
    {
        if (_historyCheck is not null || !IsActive || !ClearHistory.IsVisible || Confirmation.IsVisible) return;
        ClearHistory.Focus();
        using var request = new CancellationTokenSource();
        _historyCheck = request;
        try
        {
            if (_hasHistory is not null && !await _hasHistory(request.Token)) return;
            if (!ReferenceEquals(_historyCheck, request) || !ClearHistory.IsVisible || !ClearHistory.IsKeyboardFocused ||
                !IsActive || Confirmation.IsVisible) return;
            _historyCheck = null;
            Ask("您确定要删除剪贴板历史记录吗？",
                "已固定的项目和 Pasto 不会被删除。此操作无法撤销。",
                "删除历史", _clearHistory, clearHistory: true);
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        catch (Exception exception)
        {
            if (ReferenceEquals(_historyCheck, request)) SetStatus("未能读取剪贴板历史。" + exception.Message);
        }
        finally
        {
            if (ReferenceEquals(_historyCheck, request)) _historyCheck = null;
        }
    }

    private void CancelHistoryCheck()
    {
        var request = _historyCheck;
        _historyCheck = null;
        request?.Cancel();
    }

    private void Ask(string title, string message, string action, Func<Task> confirm, bool clearHistory = false)
    {
        SetStatus("");
        _confirmedAction = confirm;
        _confirmationSource = Keyboard.FocusedElement;
        ConfirmationTitle.Text = title;
        ConfirmationMessage.Text = message;
        ConfirmButton.Content = action;
        Confirmation.Tag = clearHistory ? "History" : null;
        SettingsContent.IsEnabled = false;
        Confirmation.Visibility = Visibility.Visible;
        CancelButton.Focus();
    }

    private void DismissConfirmation()
    {
        Confirmation.Visibility = Visibility.Collapsed;
        Confirmation.Tag = null;
        SettingsContent.IsEnabled = true;
        _confirmedAction = null;
        if (_confirmationSource is not null) Keyboard.Focus(_confirmationSource);
        _confirmationSource = null;
    }

    private void CancelConfirmation(object sender, RoutedEventArgs args)
    {
        if (_confirming) return;
        DismissConfirmation();
    }

    private async void ConfirmAction(object sender, RoutedEventArgs args)
    {
        if (_confirming || _confirmedAction is not { } confirm) return;
        _confirming = true;
        ConfirmButton.IsEnabled = CancelButton.IsEnabled = false;
        try { await confirm(); }
        catch (Exception exception) { SetStatus("未能删除历史。" + exception.Message); }
        finally
        {
            _confirming = false;
            ConfirmButton.IsEnabled = CancelButton.IsEnabled = true;
            DismissConfirmation();
        }
    }

    private Button[] ShortcutRecorders => [HistoryRecorder, StackRecorder, NextGroupRecorder, PreviousGroupRecorder];

    private void UpdateShortcutControls()
    {
        var shortcuts = _preferences.Shortcuts;
        var unavailableHistory = shortcuts.History is { } history && _isGlobalShortcutRegistered?.Invoke(history) == false;
        var unavailableStack = shortcuts.Stack is { } stack && _isGlobalShortcutRegistered?.Invoke(stack) == false;
        UpdateRecorder(HistoryRecorder, ClearHistoryShortcut, shortcuts.History, unavailableHistory);
        UpdateRecorder(StackRecorder, ClearStackShortcut, shortcuts.Stack, unavailableStack);
        UpdateRecorder(NextGroupRecorder, ClearNextGroupShortcut, shortcuts.NextGroup);
        UpdateRecorder(PreviousGroupRecorder, ClearPreviousGroupShortcut, shortcuts.PreviousGroup);
        var unavailable = new[]
        {
            unavailableHistory ? "「启动 Pasto」" : null,
            unavailableStack ? "「启动 Pasto Stack」" : null
        }.OfType<string>();
        ShortcutRegistrationStatus.Text = unavailableHistory || unavailableStack
            ? $"{string.Join("、", unavailable)}的快捷键尚未生效。可重新录入或清空。"
            : "";
        ShortcutRegistrationStatus.Visibility = unavailableHistory || unavailableStack ? Visibility.Visible : Visibility.Collapsed;
        _updatingShortcuts = true;
        try
        {
            QuickPasteChoice.SelectedValue = shortcuts.QuickPaste;
            PlainTextChoice.SelectedValue = shortcuts.PlainText;
        }
        finally { _updatingShortcuts = false; }
    }

    internal void RefreshShortcutRegistration() => UpdateShortcutControls();

    private IntPtr HandleKeyboardLayoutChange(IntPtr window, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == NativeMethods.InputLanguageChange) UpdateShortcutControls();
        return IntPtr.Zero;
    }

    private void UpdateRecorder(Button recorder, Button clear, KeyChord? chord, bool unavailable = false)
    {
        var recording = ReferenceEquals(_recording, recorder);
        recorder.Content = recording ? RecordingLabel() : chord?.Label ?? "无";
        recorder.ToolTip = recording ? "取消录入" : unavailable ? $"Windows 尚未注册 {chord!.Label}" : chord?.Label;
        clear.Visibility = !recording && chord is not null ? Visibility.Visible : Visibility.Collapsed;
    }

    private static string RecordingLabel()
    {
        var modifiers = KeyChord.ModifierLabel(Keyboard.Modifiers);
        return modifiers.Length == 0 ? "按下快捷键" : modifiers;
    }

    private void RecordShortcut(object sender, RoutedEventArgs args)
    {
        if (sender is not Button button) return;
        var cancel = ReferenceEquals(_recording, button);
        StopRecording();
        SetStatus("");
        if (cancel) return;
        button.Focus();
        _recording = button;
        UpdateShortcutControls();
    }

    private void StopRecording()
    {
        if (_recording is null) return;
        _recording = null;
        UpdateShortcutControls();
    }

    internal bool TryRecordGlobalShortcut(KeyChord? chord)
    {
        if (_recording is not { Tag: string command } || chord is null) return false;
        SetShortcut(command, chord);
        return true;
    }

    private void SetShortcut(string command, KeyChord? chord)
    {
        _recording = null;
        var shortcuts = _preferences.Shortcuts;
        SaveShortcutPreferences(command switch
        {
            "History" => shortcuts with { History = chord },
            "Stack" => shortcuts with { Stack = chord },
            "NextGroup" => shortcuts with { NextGroup = chord },
            "PreviousGroup" => shortcuts with { PreviousGroup = chord },
            _ => throw new InvalidOperationException("未知快捷键命令。")
        });
    }

    private void ClearShortcut(object sender, RoutedEventArgs args)
    {
        if (sender is not Button { Tag: string command }) return;
        SetShortcut(command, null);
    }

    private void ChangeShortcutModifier(object sender, SelectionChangedEventArgs args)
    {
        if (_updatingShortcuts || QuickPasteChoice?.SelectedValue is not ModifierKeys quick ||
            PlainTextChoice?.SelectedValue is not ModifierKeys plain) return;
        SaveShortcutPreferences(_preferences.Shortcuts with { QuickPaste = quick, PlainText = plain });
    }

    private void SaveShortcutPreferences(ShortcutPreferences shortcuts)
    {
        if (shortcuts.ValidationError() is { } error)
        {
            UpdateShortcutControls();
            SetStatus(error);
            return;
        }
        SavePreferences(_preferences with { Shortcuts = shortcuts });
    }

    private void ConfirmResetShortcuts(object sender, RoutedEventArgs args) =>
        Ask("将快捷方式重置为默认？", "已录入的快捷键和修饰键将恢复 Windows 默认设置。",
            "重置", () =>
            {
                SaveShortcutPreferences(new());
                return Task.CompletedTask;
            });

    private void ShowMcpConfiguration(object sender, RoutedEventArgs args)
    {
        if (_mcpConfiguration is null || McpConfiguration.IsVisible) return;
        McpCopyStatus.Text = "";
        McpCopyStatus.Visibility = Visibility.Collapsed;
        McpConfigText.Select(0, 0);
        McpConfigText.ScrollToHome();
        McpConfiguration.Visibility = Visibility.Visible;
        CloseMcpButton.Focus();
        SettingsContent.IsEnabled = false;
        if (!McpConfiguration.IsKeyboardFocusWithin)
        {
            _mcpInitialFocus = Dispatcher.InvokeAsync(() =>
            {
                _mcpInitialFocus = null;
                if (IsActive && McpConfiguration.IsVisible && !McpConfiguration.IsKeyboardFocusWithin)
                    CloseMcpButton.Focus();
            }, DispatcherPriority.Loaded);
        }
    }

    private async void CopyMcpConfiguration(object sender, RoutedEventArgs args)
    {
        if (_mcpConfiguration is null || !McpConfiguration.IsVisible) return;
        var request = ++_mcpCopyRequest;
        McpCopyStatus.Visibility = Visibility.Collapsed;
        try
        {
            if (_copyConfiguration is not null) await _copyConfiguration(_mcpConfiguration);
            else Clipboard.SetText(_mcpConfiguration);
        }
        catch (ClipboardWriteSupersededException) { }
        catch (Exception exception)
        {
            if (request != _mcpCopyRequest || !McpConfiguration.IsVisible) return;
            McpCopyStatus.Text = "无法复制配置。" + exception.Message;
            McpCopyStatus.Visibility = Visibility.Visible;
        }
    }

    private void CloseMcpConfiguration(object sender, RoutedEventArgs args)
    {
        ++_mcpCopyRequest;
        _mcpInitialFocus?.Abort();
        _mcpInitialFocus = null;
        SettingsContent.IsEnabled = true;
        ConnectMcpButton.Focus();
        McpConfiguration.Visibility = Visibility.Collapsed;
    }

    private void HandleKey(object sender, KeyEventArgs args)
    {
        if (_recording is { Tag: string command })
        {
            var key = args.Key == Key.System ? args.SystemKey : args.Key;
            args.Handled = true;
            var modifiers = Keyboard.Modifiers;
            if (key == Key.Escape && modifiers == ModifierKeys.None) { StopRecording(); return; }
            if (key is Key.Delete or Key.Back && modifiers == ModifierKeys.None)
            {
                SetShortcut(command, null);
                return;
            }
            if (IsModifierKey(key))
            {
                _recording.Content = RecordingLabel();
                return;
            }
            var chord = new KeyChord(modifiers, key);
            if (!chord.IsValid)
            {
                SetStatus(KeyChord.InvalidMessage);
                return;
            }
            SetShortcut(command, chord);
            return;
        }
        if (McpConfiguration.IsVisible && args.Key is Key.Enter or Key.Escape)
        {
            args.Handled = true;
            if (!args.IsRepeat) CloseMcpConfiguration(sender, args);
            return;
        }
        if (args.Key == Key.Enter && args.IsRepeat && ConnectMcpButton.IsKeyboardFocused)
        {
            args.Handled = true;
            return;
        }
        if (args.Key == Key.Enter && Confirmation.IsVisible && Equals(Confirmation.Tag, "History"))
        {
            CancelConfirmation(sender, args);
            args.Handled = true;
            return;
        }
        if (args.Key != Key.Escape) return;
        args.Handled = true;
        if (args.IsRepeat) return;
        if (Confirmation.IsVisible) CancelConfirmation(sender, args);
        else Close();
    }

    private void HandleKeyUp(object sender, KeyEventArgs args)
    {
        if (_recording is not { } recorder || !IsModifierKey(args.Key == Key.System ? args.SystemKey : args.Key)) return;
        recorder.Content = RecordingLabel();
        args.Handled = true;
    }

    private static bool IsModifierKey(Key key) =>
        key is Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin;

    private void ChooseApplication(object sender, RoutedEventArgs args)
    {
        var picker = new OpenFileDialog
        {
            Title = "选择不记录历史的应用",
            Filter = "Windows 应用 (*.exe)|*.exe",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Multiselect = true
        };
        if (picker.ShowDialog(this) == true) AddExcludedApplications(picker.FileNames);
    }

    internal void AddExcludedApplications(IEnumerable<string> paths)
    {
        var additions = paths.Where(path => Path.IsPathFullyQualified(path) &&
            Path.GetExtension(path).Equals(".exe", StringComparison.OrdinalIgnoreCase));
        var applications = _preferences.ExcludedApplications.Concat(additions)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (applications.Length != _preferences.ExcludedApplications.Length)
            SavePreferences(_preferences with { ExcludedApplications = applications });
    }

    private void UpdateExcludedApplications()
    {
        var selected = ExcludedApplications.SelectedItems.OfType<ExcludedApplication>().ToHashSet();
        var existing = ExcludedApplications.Items.OfType<ExcludedApplication>()
            .ToDictionary(row => row.Path, StringComparer.OrdinalIgnoreCase);
        var rows = _preferences.ExcludedApplications.Select(path =>
                existing.TryGetValue(path, out var row) ? row : new ExcludedApplication(path))
            .OrderBy(row => row.Name, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(row => row.Path, StringComparer.OrdinalIgnoreCase).ToArray();
        ExcludedApplications.ItemsSource = rows;
        ExcludedApplications.Height = Math.Clamp(rows.Length * 40d, 40d, 180d);
        NoExcludedApplications.Visibility = rows.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var row in rows.Where(selected.Contains)) ExcludedApplications.SelectedItems.Add(row);
    }

    private async void LoadApplicationDisplay(object sender, RoutedEventArgs args)
    {
        if (sender is not FrameworkElement { DataContext: ExcludedApplication row } || row.IconRequested) return;
        row.IconRequested = true;
        await ApplicationIconSlots.WaitAsync();
        try { row.SetIcon(await Task.Run(() => ReadLocalApplicationIcon(row.Path))); }
        finally { ApplicationIconSlots.Release(); }
    }

    private static ImageSource? ReadLocalApplicationIcon(string path)
    {
        try
        {
            // A disappeared app or one on a network location remains in the exclusion list.
            if (path.Length < 3 || path[1] != ':' || path[2] != '\\' ||
                new DriveInfo(path[..3]).DriveType is not (DriveType.Fixed or DriveType.Removable)) return null;
            using var icon = System.Drawing.Icon.ExtractAssociatedIcon(path);
            if (icon is null) return null;
            var bitmap = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            bitmap.Freeze();
            return bitmap;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or
            InvalidOperationException or NotSupportedException or Win32Exception)
        {
            return null;
        }
    }

    private void SelectApplication(object sender, SelectionChangedEventArgs args) =>
        RemoveExcludedApplication.IsEnabled = ExcludedApplications.SelectedItems.Count != 0;

    private void RemoveApplication(object sender, RoutedEventArgs args)
    {
        var selected = ExcludedApplications.SelectedItems.OfType<ExcludedApplication>()
            .Select(row => row.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (selected.Count == 0) return;
        SavePreferences(_preferences with
        {
            ExcludedApplications = _preferences.ExcludedApplications.Where(path => !selected.Contains(path)).ToArray()
        });
    }

    private void HandleApplicationKey(object sender, KeyEventArgs args)
    {
        if (args.Key != Key.Delete) return;
        RemoveApplication(sender, args);
        args.Handled = true;
    }

    private void OpenHelp(object sender, RoutedEventArgs args)
    {
        try { Process.Start(new ProcessStartInfo("https://yingyanzhitong.github.io/pasto/#faq") { UseShellExecute = true }); }
        catch (Exception exception) { SetStatus("未能打开帮助中心。" + exception.Message); }
    }

    private void SetStatus(string message)
    {
        Status.Text = message;
        Status.Visibility = message.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private sealed record ModifierChoice(string Label, ModifierKeys Value);

    private sealed class ExcludedApplication(string path) : INotifyPropertyChanged
    {
        public string Path { get; } = path;
        public string Name => System.IO.Path.GetFileNameWithoutExtension(Path);
        public ImageSource? Icon { get; private set; }
        public bool IconRequested { get; set; }
        public event PropertyChangedEventHandler? PropertyChanged;

        public void SetIcon(ImageSource? icon)
        {
            if (icon is null) return;
            Icon = icon;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Icon)));
        }
    }
}

internal sealed class ShortcutRecorderWidthConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is double rowWidth ? Math.Clamp(rowWidth - 100, 120, 178) : 120d;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
