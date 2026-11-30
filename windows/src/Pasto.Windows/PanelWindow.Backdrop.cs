using System.Runtime.InteropServices;
using System.ComponentModel;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using global::Windows.UI.ViewManagement;

namespace Pasto.Windows;

internal sealed partial class PanelWindow
{
    // A white tint approaches the Mac's light surface over bright content and still follows darker content.
    private static readonly Brush TranslucentPanelBrush = MakeBackdropBrush(176, 255);
    private static readonly Brush OpaquePanelBrush = MakeBackdropBrush(255, 250);
    private static readonly Brush DarkTranslucentPanelBrush = MakeBackdropBrush(235, 44);
    private static readonly Brush DarkOpaquePanelBrush = MakeBackdropBrush(255, 44);
    private static readonly Brush AcrylicLightTint = MakeBackdropBrush(112, 255);
    private static readonly Brush AcrylicDarkTint = MakeBackdropBrush(112, 44);
    private static readonly Uri LightPanelColors = new("/Pasto;component/PanelLightColors.xaml", UriKind.Relative);
    private static readonly Uri DarkPanelColors = new("/Pasto;component/PanelDarkColors.xaml", UriKind.Relative);
    private UISettings? _backdropSettings;
    private ResourceDictionary? _darkPanelColors;
    private bool _darkPanel;
    private bool _translucentPanel = true;
    private int _surfaceReadScheduled;
    private bool _useNativeBackdrop;
    private bool _calibratedBackdropRequested;
    private DispatcherOperation<Task>? _nativeBackdropRefresh;
    private PanelAcrylicBackdrop? _nativeBackdrop;
    internal IntPtr NativeBackdropHandle => _nativeBackdrop is { Visible: true } host ? host.Handle : IntPtr.Zero;
    internal bool IsCalibratedBackdropPrepared => _nativeBackdrop is { IsCalibrated: true, IsPrepared: true };
    internal Task NativeBackdropDisposal { get; private set; } = Task.CompletedTask;
    internal event Action<bool, bool>? SurfaceAppearanceChanged;
    internal (bool Dark, bool Transparency) SurfaceAppearance => (_darkPanel, _translucentPanel);

    private void RegisterPanelColors()
    {
        // The toolbar style is also used by the separate editor and preview windows.
        var defaults = (Application.Current?.Resources ?? Resources).MergedDictionaries;
        var light = defaults.FirstOrDefault(resource => resource.Source == LightPanelColors);
        if (light is null)
        {
            light = new ResourceDictionary { Source = LightPanelColors };
            defaults.Add(light);
        }
        CardPreview.Resources.MergedDictionaries.Add(Resources);
    }

    internal void FollowSystemAppearance()
    {
        if (_backdropSettings is not null) return;
        try
        {
            var settings = new UISettings();
            settings.AdvancedEffectsEnabledChanged += OnSystemSurfaceChanged;
            settings.ColorValuesChanged += OnSystemSurfaceChanged;
            _backdropSettings = settings;
            Closed += (_, _) =>
            {
                settings.AdvancedEffectsEnabledChanged -= OnSystemSurfaceChanged;
                settings.ColorValuesChanged -= OnSystemSurfaceChanged;
                _backdropSettings = null;
            };
            ReadSystemSurface();
            switch (Environment.GetEnvironmentVariable("PASTO_QA_NATIVE_BACKDROP"))
            {
                case "1":
                    EnableNativeBackdrop();
                    break;
                case "calibrated":
                    EnableNativeBackdrop(calibrated: true);
                    break;
            }
        }
        catch (Exception error) when (error is COMException or NotSupportedException or UnauthorizedAccessException) { }
    }

    internal void SetTransparencyEffects(bool enabled) => ApplySurfaceAppearance(_darkPanel, enabled);

    internal void ApplyPanelAppearance(bool dark) => ApplySurfaceAppearance(dark, _translucentPanel);

    internal void ApplySurfaceAppearance(bool dark, bool transparency)
    {
        var paletteChanged = _darkPanel != dark;
        if (!paletteChanged && _translucentPanel == transparency) return;
        _darkPanel = dark;
        _translucentPanel = transparency;
        if (paletteChanged)
        {
            if (dark)
                Resources.MergedDictionaries.Add(_darkPanelColors ??= new ResourceDictionary { Source = DarkPanelColors });
            else if (_darkPanelColors is not null)
                Resources.MergedDictionaries.Remove(_darkPanelColors);
            UpdateGroupColors(dark);
            foreach (var preview in _previewWindows.Values)
                preview.ApplyPreviewAppearance(dark ? _darkPanelColors : null);
        }
        UpdateBackdropBrush();
        if (!transparency || paletteChanged) HideNativeBackdrop();
        QueueNativeBackdrop();
        SurfaceAppearanceChanged?.Invoke(_darkPanel, _translucentPanel);
    }

    private void UpdateBackdropBrush() => PanelBackground.Background = (_darkPanel, _translucentPanel) switch
    {
        (_, true) when _nativeBackdrop is { Visible: true, IsCalibrated: true } => Brushes.Transparent,
        (true, true) when NativeBackdropHandle != IntPtr.Zero => AcrylicDarkTint,
        (false, true) when NativeBackdropHandle != IntPtr.Zero => AcrylicLightTint,
        (true, true) => DarkTranslucentPanelBrush,
        (true, false) => DarkOpaquePanelBrush,
        (false, true) => TranslucentPanelBrush,
        _ => OpaquePanelBrush
    };

    internal void EnableNativeBackdrop(bool calibrated = false)
    {
        if (_useNativeBackdrop || !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621)) return;
        _useNativeBackdrop = true;
        _calibratedBackdropRequested = calibrated;
        if (calibrated)
        {
            var handle = new WindowInteropHelper(this).Handle;
            if (handle == IntPtr.Zero)
                SourceInitialized += (_, _) => HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)?.AddHook(TrackBackdropBounds);
            else
                HwndSource.FromHwnd(handle)?.AddHook(TrackBackdropBounds);
        }
        else
        {
            LocationChanged += (_, _) => InvalidateNativeBackdrop();
            SizeChanged += (_, _) => InvalidateNativeBackdrop();
        }
        Closed += (_, _) => NativeBackdropDisposal = CloseNativeBackdropAsync();
        QueueNativeBackdrop();
    }

    private IntPtr TrackBackdropBounds(IntPtr panel, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int windowPositionChanged = 0x0047;
        if (message != windowPositionChanged || !_useNativeBackdrop || _allowClose) return IntPtr.Zero;
        // Keep normal WPF move and size processing, while the companion HWND follows the same bounds.
        if (_nativeBackdrop is { IsPrepared: true } backdrop &&
            !backdrop.TryPlaceBehind(panel, PanelSurface.CornerRadius.TopLeft, backdrop.Visible ? _panelSlide.Y : 0))
            InvalidateNativeBackdrop();
        return IntPtr.Zero;
    }

    private void InvalidateNativeBackdrop()
    {
        HideNativeBackdrop();
        _nativeBackdrop?.InvalidatePlacement();
        QueueNativeBackdrop();
    }

    private void QueueNativeBackdrop()
    {
        if (!_useNativeBackdrop || _nativeBackdropRefresh is not null ||
            (!CanShowNativeBackdrop() && !CanPrewarmCalibratedBackdrop())) return;
        _nativeBackdropRefresh = Dispatcher.InvokeAsync(RefreshNativeBackdropAsync, DispatcherPriority.ContextIdle);
    }

    private async Task RefreshNativeBackdropAsync()
    {
        try
        {
            if (!_useNativeBackdrop || (!CanShowNativeBackdrop() && !CanPrewarmCalibratedBackdrop())) return;
            var panel = new WindowInteropHelper(this).Handle;
            if (panel == IntPtr.Zero) return;

            _nativeBackdrop ??= new PanelAcrylicBackdrop(_calibratedBackdropRequested);
            if (await _nativeBackdrop.PrepareBehindAsync(panel, _darkPanel, PanelSurface.CornerRadius.TopLeft, _panelSlide.Y))
            {
                if (!CanShowNativeBackdrop() || !HasVisibleSlideContent()) return;
                if (_nativeBackdrop.ShowPreparedBehind(panel, _panelSlide.Y))
                {
                    UpdateBackdropBrush();
                    return;
                }
            }
            await ReleaseNativeBackdropAsync();
        }
        catch (Exception error) when (IsBackdropUnavailable(error)) { await ReleaseNativeBackdropAsync(); }
        finally { _nativeBackdropRefresh = null; }
    }

    private async Task CloseNativeBackdropAsync()
    {
        _useNativeBackdrop = false;
        HideNativeBackdrop();
        if (_nativeBackdropRefresh is { } refresh && !refresh.Abort())
        {
            try { await refresh.Task.Unwrap(); }
            catch (OperationCanceledException) { }
        }
        await ReleaseNativeBackdropAsync();
    }

    private async Task ReleaseNativeBackdropAsync()
    {
        _useNativeBackdrop = false;
        var backdrop = _nativeBackdrop;
        _nativeBackdrop = null;
        UpdateBackdropBrush();
        if (backdrop is null) return;
        try { await backdrop.DisposeAsync(); }
        catch (Exception error) when (IsBackdropUnavailable(error)) { }
    }

    private static bool IsBackdropUnavailable(Exception error) =>
        error is COMException or InvalidOperationException or Win32Exception or NotSupportedException or
            UnauthorizedAccessException or TypeInitializationException or DllNotFoundException or EntryPointNotFoundException;

    private bool CanPrewarmCalibratedBackdrop() => _calibratedBackdropRequested && _preparedFirstOpen &&
        !_allowClose && !IsVisible && _translucentPanel && ShowPreviewsDuringCapture;

    private bool CanShowNativeBackdrop() => !_allowClose && IsPanelOpen && _translucentPanel && ShowPreviewsDuringCapture &&
        (_calibratedBackdropRequested || (!IsPanelSlideActive && _panelSlide.Y == 0 &&
            _panelResize is null && _panelHeightMotion is null));

    private bool HasVisibleSlideContent() => _panelSlide.Y + 0.5 < ActualHeight;

    private void FollowCalibratedBackdropSlide()
    {
        if (_nativeBackdrop is not { IsCalibrated: true, IsPrepared: true, HasPlacement: true } backdrop)
            return;
        if (backdrop.Visible)
        {
            if (backdrop.TrySetSlideOffset(_panelSlide.Y)) return;
            InvalidateNativeBackdrop();
            return;
        }
        if (!CanShowNativeBackdrop() || !HasVisibleSlideContent()) return;
        if (backdrop.ShowPreparedBehind(new WindowInteropHelper(this).Handle, _panelSlide.Y))
            UpdateBackdropBrush();
        else
            InvalidateNativeBackdrop();
    }

    private void HideNativeBackdrop()
    {
        if (_nativeBackdrop is not { Visible: true } backdrop) return;
        backdrop.Hide();
        UpdateBackdropBrush();
    }

    private void OnSystemSurfaceChanged(UISettings sender, object args)
    {
        if (Dispatcher.HasShutdownStarted || Interlocked.Exchange(ref _surfaceReadScheduled, 1) != 0) return;
        Dispatcher.InvokeAsync(() =>
        {
            // Reset before reading so a change during the system queries can schedule another read.
            Interlocked.Exchange(ref _surfaceReadScheduled, 0);
            ReadSystemSurface();
        }, DispatcherPriority.Background);
    }

    private void ReadSystemSurface()
    {
        try
        {
            if (_backdropSettings is not { } settings) return;
            ApplySurfaceAppearance(SystemAppearance.IsDark(settings), settings.AdvancedEffectsEnabled);
        }
        catch (Exception error) when (error is COMException or NotSupportedException or UnauthorizedAccessException) { }
    }

    private static Brush MakeBackdropBrush(byte alpha, byte brightness)
    {
        var brush = new SolidColorBrush(Color.FromArgb(alpha, brightness, brightness, brightness));
        brush.Freeze();
        return brush;
    }
}
