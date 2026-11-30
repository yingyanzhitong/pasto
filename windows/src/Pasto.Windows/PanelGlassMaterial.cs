namespace Pasto.Windows;

internal static class PanelGlassMaterial
{
    internal static float BlurDeviation(bool dark) => dark ? 8.79f : 8.66f;

    internal static float[] ColorMatrix(bool dark)
    {
        // Fit the neutral and colored macOS reference surfaces in sRGB.
        const float chroma = 0.65f;
        var luminanceAdjustment = dark ? -0.39f : -0.36f;
        var offset = (dark ? 33f : 172.36f) / 255;
        var r = 0.2126f * luminanceAdjustment;
        var g = 0.7152f * luminanceAdjustment;
        var b = 0.0722f * luminanceAdjustment;
        return
        [
            chroma + r, r, r, 0,
            g, chroma + g, g, 0,
            b, b, chroma + b, 0,
            0, 0, 0, 1,
            offset, offset, offset, 0
        ];
    }
}
