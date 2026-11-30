using System.Drawing;

namespace Pasto.Windows;

internal sealed record StackPlacement(string Display, double Left, double Top)
{
    internal static Point Resolve(Rectangle workArea, Size window, double scale, StackPlacement? saved)
    {
        var inset = Math.Round(20 * scale);
        var maxX = Math.Max(0, workArea.Width - window.Width);
        var maxY = Math.Max(0, workArea.Height - window.Height);
        var x = saved is { } position && double.IsFinite(position.Left) ? Math.Round(position.Left * scale) : maxX - inset;
        var y = saved is { } offset && double.IsFinite(offset.Top) ? Math.Round(offset.Top * scale) : inset;
        return new Point(workArea.Left + (int)Math.Clamp(x, 0, maxX), workArea.Top + (int)Math.Clamp(y, 0, maxY));
    }
}
