using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using global::Windows.UI.ViewManagement;

namespace Pasto.Windows;

internal sealed partial class SettingsWindow
{
    private UISettings? _appearanceSettings;
    private ResourceDictionary? _lightColors;
    private ResourceDictionary? _darkColors;
    private bool _darkAppearance;

    private void FollowSystemAppearance()
    {
        _lightColors = Resources.MergedDictionaries[0];
        SourceInitialized += (_, _) => UpdateTitleBarAppearance();
        try
        {
            var settings = new UISettings();
            settings.ColorValuesChanged += OnSystemColorsChanged;
            _appearanceSettings = settings;
            Closed += (_, _) =>
            {
                settings.ColorValuesChanged -= OnSystemColorsChanged;
                _appearanceSettings = null;
            };
            ReadSystemAppearance();
        }
        catch (Exception error) when (error is COMException or NotSupportedException or UnauthorizedAccessException) { }
    }

    private void OnSystemColorsChanged(UISettings sender, object args)
    {
        if (!Dispatcher.HasShutdownStarted)
            Dispatcher.BeginInvoke((Action)ReadSystemAppearance, DispatcherPriority.Background);
    }

    private void ReadSystemAppearance()
    {
        try
        {
            if (_appearanceSettings is not { } settings) return;
            ApplySettingsAppearance(SystemAppearance.IsDark(settings));
        }
        catch (Exception error) when (error is COMException or NotSupportedException or UnauthorizedAccessException) { }
    }

    internal void ApplySettingsAppearance(bool dark)
    {
        if (_darkAppearance == dark) return;
        Resources.MergedDictionaries[0] = dark
            ? _darkColors ??= new ResourceDictionary { Source = new Uri("/Pasto;component/SettingsDarkColors.xaml", UriKind.Relative) }
            : _lightColors!;
        _darkAppearance = dark;
        UpdateTitleBarAppearance();
    }

    private void UpdateTitleBarAppearance()
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)) return;
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero) return;
        const int useImmersiveDarkMode = 20;
        var enabled = _darkAppearance ? 1 : 0;
        DwmSetWindowAttribute(handle, useImmersiveDarkMode, ref enabled, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr handle, int attribute, ref int value, int valueSize);
}
