using System.Windows;
using global::Windows.UI.ViewManagement;

namespace Pasto.Windows;

internal static class SystemAppearance
{
    internal static bool IsDark(UISettings settings)
    {
        var foreground = settings.GetColorValue(UIColorType.Foreground);
        // Windows reports a bright app foreground in dark mode.
        return !SystemParameters.HighContrast && 5 * foreground.G + 2 * foreground.R + foreground.B > 8 * 128;
    }
}
