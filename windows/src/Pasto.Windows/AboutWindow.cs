using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using DrawingIcon = System.Drawing.Icon;

namespace Pasto.Windows;

internal sealed class AboutWindow : Window
{
    internal AboutWindow(DrawingIcon applicationIcon)
    {
        Title = "关于 Pasto";
        Width = 360;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ShowInTaskbar = false;

        var dark = false;
        try { dark = SystemAppearance.IsDark(new global::Windows.UI.ViewManagement.UISettings()); }
        catch (Exception exception) when (exception is COMException or NotSupportedException or UnauthorizedAccessException) { }
        var colors = new ResourceDictionary { Source = new Uri(
            dark ? "/Pasto;component/SettingsDarkColors.xaml" : "/Pasto;component/SettingsLightColors.xaml", UriKind.Relative) };
        Resources.MergedDictionaries.Add(colors);
        SetResourceReference(BackgroundProperty, SystemParameters.HighContrast ? SystemColors.WindowBrushKey : "SettingsCardBackground");
        SetResourceReference(ForegroundProperty, SystemParameters.HighContrast ? SystemColors.WindowTextBrushKey : "SettingsText");

        var icon = Imaging.CreateBitmapSourceFromHIcon(applicationIcon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromWidthAndHeight(64, 64));
        Icon = icon;
        var version = typeof(AboutWindow).Assembly.GetName().Version?.ToString(3);
        var content = new StackPanel { Margin = new Thickness(20, 28, 20, 29) };
        content.Children.Add(new System.Windows.Controls.Image { Source = icon, Width = 64, Height = 64 });
        content.Children.Add(Label("Pasto", 22, 10, FontWeights.SemiBold));
        content.Children.Add(Label($"当前版本 {version}", 13, 6, FontWeights.Normal));
        content.Children.Add(Label("原生 Windows 剪贴板工具", 12, 8, FontWeights.Normal));
        Content = content;
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape) return;
            e.Handled = true;
            Close();
        };

        static TextBlock Label(string text, double size, double top, FontWeight weight) => new()
        {
            Text = text, FontSize = size, FontWeight = weight, TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, top, 0, 0)
        };
    }
}
