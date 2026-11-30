using System.Windows.Media;

namespace Pasto.Windows;

internal static class RichPreviewColors
{
    private const int Steps = 17;
    // Each entry contains the sRGB output of AppKit's dark text rendering.
    // Input samples are 0, 16, ..., 240, 255 along each axis.
    private static readonly Lazy<byte[]> DarkTable = new(() =>
    {
        var table = new byte[Steps * Steps * Steps * 3];
        using var stream = typeof(RichPreviewColors).Assembly.GetManifestResourceStream("Pasto.Windows.DarkRichTextSrgb")!;
        stream.ReadExactly(table);
        return table;
    });

    internal static bool IsLight(Color color) =>
        CardAppearanceConverter.IsLightSwatch((color.R << 16) | (color.G << 8) | color.B);

    internal static Color ForDarkAppearance(Color color)
    {
        var table = DarkTable.Value;
        var (red, redWeight) = Bracket(color.R);
        var (green, greenWeight) = Bracket(color.G);
        var (blue, blueWeight) = Bracket(color.B);
        const int greenStride = Steps * 3;
        const int redStride = Steps * greenStride;
        var origin = red * redStride + green * greenStride + blue * 3;

        byte Channel(int channel)
        {
            var low = origin + channel;
            var high = low + redStride;
            var lowRed = Blend(Blend(table[low], table[low + 3], blueWeight),
                Blend(table[low + greenStride], table[low + greenStride + 3], blueWeight), greenWeight);
            var highRed = Blend(Blend(table[high], table[high + 3], blueWeight),
                Blend(table[high + greenStride], table[high + greenStride + 3], blueWeight), greenWeight);
            return (byte)Math.Round(Blend(lowRed, highRed, redWeight));
        }
        return Color.FromArgb(color.A, Channel(0), Channel(1), Channel(2));
    }

    private static (int Index, double Weight) Bracket(byte channel)
    {
        var index = Math.Min(channel / 16, Steps - 2);
        return (index, (channel - index * 16) / (index == Steps - 2 ? 15.0 : 16.0));
    }

    private static double Blend(double low, double high, double weight) => low + (high - low) * weight;
}
