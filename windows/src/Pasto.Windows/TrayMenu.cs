using System.Drawing;
using System.Drawing.Drawing2D;
using Forms = System.Windows.Forms;

namespace Pasto.Windows;

internal sealed class TrayMenu : Forms.ContextMenuStrip
{
    internal TrayMenu(System.Windows.Media.Color color)
    {
        BackColor = Color.FromArgb(color.R, color.G, color.B);
        ForeColor = Color.FromArgb(38, 38, 38);
        Opacity = color.A / 255d;
        ShowImageMargin = false;
        Padding = new Forms.Padding(5);
        Renderer = new MenuRenderer();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (Width <= 0 || Height <= 0) return;
        using var path = RoundedRectangle(new RectangleF(0, 0, Width, Height), 10 * DeviceDpi / 96f);
        var previous = Region;
        Region = new Region(path);
        previous?.Dispose();
    }

    private static GraphicsPath RoundedRectangle(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        path.AddRoundedRectangle(rect, new SizeF(radius, radius));
        return path;
    }

    private sealed class MenuRenderer : Forms.ToolStripProfessionalRenderer
    {
        protected override void OnRenderToolStripBackground(Forms.ToolStripRenderEventArgs e)
        {
            using var brush = new SolidBrush(e.ToolStrip.BackColor);
            e.Graphics.FillRectangle(brush, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(Forms.ToolStripRenderEventArgs e)
        {
            var rect = new RectangleF(0.5f, 0.5f, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            using var path = RoundedRectangle(rect, 10 * e.ToolStrip.DeviceDpi / 96f);
            using var pen = new Pen(Color.FromArgb(56, 255, 255, 255));
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.DrawPath(pen, path);
        }

        protected override void OnRenderMenuItemBackground(Forms.ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || e.ToolStrip is not { } strip) return;
            using var path = RoundedRectangle(new RectangleF(PointF.Empty, e.Item.Size), 5 * strip.DeviceDpi / 96f);
            using var brush = new SolidBrush(Color.FromArgb(43, 0, 0, 0));
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.FillPath(brush, path);
        }
    }
}
