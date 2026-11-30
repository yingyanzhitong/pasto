namespace Pasto.Windows;

internal static class SourceIconColor
{
    internal static int FromBgra32(ReadOnlySpan<byte> pixels)
    {
        var colors = new Dictionary<int, int>();
        for (var offset = 0; offset + 3 < pixels.Length; offset += 4)
        {
            if (pixels[offset + 3] != 255) continue;
            int blue = pixels[offset], green = pixels[offset + 1], red = pixels[offset + 2];
            var maximum = Math.Max(red, Math.Max(green, blue));
            var minimum = Math.Min(red, Math.Min(green, blue));
            if ((maximum - minimum) * 4 <= maximum) continue;
            var rgb = (red << 16) | (green << 8) | blue;
            colors[rgb] = colors.GetValueOrDefault(rgb) + 1;
        }
        if (colors.Count == 0) return 0x7F7F7F;
        var winner = colors.MaxBy(color => color.Value).Key;
        return AdjustColor(winner);
    }

    private static int AdjustColor(int rgb)
    {
        var red = rgb >> 16;
        var green = (rgb >> 8) & 255;
        var blue = rgb & 255;
        var maximum = Math.Max(red, Math.Max(green, blue));
        var minimum = Math.Min(red, Math.Min(green, blue));
        var delta = (double)(maximum - minimum);
        var hue = maximum == red ? (green - blue) / delta
            : maximum == green ? 2 + (blue - red) / delta
            : 4 + (red - green) / delta;
        if (hue < 0) hue += 6;
        var brightness = maximum / 255.0;
        if (brightness > 0.4) brightness = Math.Clamp(brightness, 0.75, 0.96);
        var chroma = brightness * Math.Max(delta / maximum, 0.85);
        var secondary = chroma * (1 - Math.Abs(hue % 2 - 1));
        var offset = brightness - chroma;
        var (r, g, b) = (int)hue switch
        {
            0 => (chroma, secondary, 0.0),
            1 => (secondary, chroma, 0.0),
            2 => (0.0, chroma, secondary),
            3 => (0.0, secondary, chroma),
            4 => (secondary, 0.0, chroma),
            _ => (chroma, 0.0, secondary)
        };
        return CalibratedRgbToSrgb(r + offset, g + offset, b + offset);
    }

    private static int CalibratedRgbToSrgb(double red, double green, double blue)
    {
        // The macOS HSV adjustment produces Generic RGB and stores the result as sRGB.
        const double genericRgbGamma = 461.0 / 256;
        var linearRed = Math.Pow(red, genericRgbGamma);
        var linearGreen = Math.Pow(green, genericRgbGamma);
        var linearBlue = Math.Pow(blue, genericRgbGamma);
        var srgbRed = linearRed * 1.02525212 - linearGreen * 0.02656177 + linearBlue * 0.00130063;
        var srgbGreen = linearRed * 0.01940787 + linearGreen * 0.94804288 + linearBlue * 0.03259330;
        var srgbBlue = -linearRed * 0.00176292 - linearGreen * 0.00143645 + linearBlue * 1.00321492;
        return (Encode(srgbRed) << 16) | (Encode(srgbGreen) << 8) | Encode(srgbBlue);

        static int Encode(double linear)
        {
            var value = Math.Clamp(linear, 0, 1);
            var encoded = value <= 0.0031308 ? 12.92 * value : 1.055 * Math.Pow(value, 1.0 / 2.4) - 0.055;
            return (int)(encoded * 255 + 1e-7);
        }
    }
}
