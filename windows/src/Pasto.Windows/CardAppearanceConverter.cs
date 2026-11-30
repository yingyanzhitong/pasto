using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using Pasto.Core;

namespace Pasto.Windows;

// Keep the macOS card hierarchy: source color, title/date, content, compact footer.
internal sealed class CardAppearanceConverter : IValueConverter
{
    private static readonly SolidColorBrush DarkSwatchText = CreateBrush("#D9000000");
    private static readonly SolidColorBrush LightSwatchText = CreateBrush("#D9FFFFFF");

    internal Func<int, Brush>? ResolveGroupColor { get; set; }
    internal Func<int, Brush>? ResolveGroupMarkStroke { get; set; }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return (parameter as string) switch
        {
            "GroupColor" when value is ClipboardEntry { GroupColorIndex: int index } =>
                ResolveGroupColor?.Invoke(index) ?? Brushes.Transparent,
            "GroupColor" => Brushes.Transparent,
            "GroupMarkStroke" when value is ClipboardEntry { GroupColorIndex: int index } =>
                ResolveGroupMarkStroke?.Invoke(index) ?? Brushes.Transparent,
            "GroupMarkStroke" => Brushes.Transparent,
            "SourceName" when value is string source => IsUnknownSource(source) ? null! : source,
            "UnknownSource" => value is ClipboardEntry entry && string.IsNullOrEmpty(entry.SourceIconPath) && IsUnknownSource(entry.Source),
            "ImageSize" when value is ClipboardEntry image => ImageSize(image),
            "LinkCaption" when value is ClipboardEntry link => LinkClipboardMetadata.DisplayAddress(link.LinkAddress),
            "Swatch" when value is int rgb => SwatchBrush(rgb),
            "SwatchCode" when value is int rgb => SwatchCode(rgb),
            "SwatchText" when value is int rgb => IsLightSwatch(rgb) ? DarkSwatchText : LightSwatchText,
            "ShortcutHintTone" when value is int rgb => IsLightSwatch(rgb) ? "Light" : "Dark",
            "ShortcutHintTone" when value is SolidColorBrush surface => RichPreviewColors.IsLight(surface.Color) ? "Light" : "Dark",
            "Compact" when value is double side => side < 200,
            "CompactTitleWidth" when value is double side => Math.Max(0, side - 96),
            "HeaderHeight" when value is double side => HeaderHeight(side),
            "SourceIconWidth" when value is double side => HeaderHeight(side) + SourceIconView.EdgeCrop,
            "StackLabel" when value is ClipboardEntry row => row.Kind switch
            {
                ClipboardKind.Files when row.FileCount is > 1 => row.DisplayTitle,
                ClipboardKind.Files => Path.GetFileName(row.FilePath),
                ClipboardKind.Image => "Unknown",
                ClipboardKind.Color when row.ColorRgb is int rgb => SwatchCode(rgb),
                _ => row.Preview
            },
            _ => ""
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();

    private static double HeaderHeight(double side) => side < 200 ? 36 : side < 240 ? 48 : side < 280 ? 52 : 56;

    private static bool IsUnknownSource(string? source) => string.IsNullOrWhiteSpace(source) || source == "未知应用";

    internal static string SwatchCode(int rgb) => $"#{rgb:X6}";

    internal static bool IsLightSwatch(int rgb) =>
        (rgb >> 16) * 299 + (rgb >> 8 & 255) * 587 + (rgb & 255) * 114 > 140250;

    internal static SolidColorBrush SwatchBrush(int rgb)
    {
        var brush = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
        brush.Freeze();
        return brush;
    }

    private static string ImageSize(ClipboardEntry entry)
    {
        if (entry.Kind != ClipboardKind.Image || !entry.Preview.StartsWith("图片 ", StringComparison.Ordinal)) return "";
        var size = entry.Preview[3..].Split(" × ");
        return size.Length == 2
            && int.TryParse(size[0], NumberStyles.None, CultureInfo.InvariantCulture, out var width) && width > 0
            && int.TryParse(size[1], NumberStyles.None, CultureInfo.InvariantCulture, out var height) && height > 0
            ? $"{width} × {height}" : "";
    }

    private static SolidColorBrush CreateBrush(string color)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }

}
