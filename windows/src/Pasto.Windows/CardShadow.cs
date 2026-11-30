using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Pasto.Windows;

internal static class CardShadow
{
    public static ImageBrush Brush { get; } = Create();

    private static ImageBrush Create()
    {
        // The card is fixed at 232 DIP. A shared alpha mask retains its soft 4-DIP
        // fringe without asking WPF to render each scrolling card into an effect surface.
        const int pixels = 480;
        const double halfStraightEdge = 100;
        const double radius = 16;
        var alpha = new byte[pixels * pixels * 4];
        for (var y = 0; y < pixels; y++)
        {
            var vertical = Math.Abs((y + .5) / 2 - 120) - halfStraightEdge;
            for (var x = 0; x < pixels; x++)
            {
                var horizontal = Math.Abs((x + .5) / 2 - 120) - halfStraightEdge;
                var cornerX = Math.Max(0, horizontal);
                var cornerY = Math.Max(0, vertical);
                var distance = Math.Sqrt(cornerX * cornerX + cornerY * cornerY) +
                    Math.Min(0, Math.Max(horizontal, vertical)) - radius;
                if (distance >= 4) continue;
                alpha[(y * pixels + x) * 4 + 3] = distance <= -4
                    ? (byte)20 : (byte)Math.Round(20 / (1 + Math.Exp(1.35 * distance)));
            }
        }
        var result = BitmapSource.Create(pixels, pixels, 192, 192, PixelFormats.Pbgra32, null, alpha, pixels * 4);
        result.Freeze();
        var brush = new ImageBrush(result);
        brush.Freeze();
        return brush;
    }
}
