using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace Pasto.Windows;

// WPF's Border rounds its paint but clips children to a rectangular layout slot.
internal sealed class ClippedBorder : Border
{
    public static readonly DependencyProperty UseContinuousCornersProperty = DependencyProperty.Register(
        nameof(UseContinuousCorners), typeof(bool), typeof(ClippedBorder),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsArrange));

    public bool UseContinuousCorners
    {
        get => (bool)GetValue(UseContinuousCornersProperty);
        set => SetValue(UseContinuousCornersProperty, value);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (!UseContinuousCorners)
        {
            base.OnRender(drawingContext);
            return;
        }
        drawingContext.DrawRectangle(Background, null, new Rect(RenderSize));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = base.ArrangeOverride(finalSize);
        var radius = CornerRadius.TopLeft;
        if (UseContinuousCorners)
        {
            var geometry = ContinuousRoundedRectangle.For(size, radius);
            if (!ReferenceEquals(Clip, geometry)) Clip = geometry;
            return size;
        }
        if (Clip is RectangleGeometry shape && shape.Rect.Size == size && shape.RadiusX == radius)
            return size;
        var clip = new RectangleGeometry(new Rect(size), radius, radius);
        clip.Freeze();
        Clip = clip;
        return size;
    }
}

internal sealed class CardOutline : Border
{
    protected override void OnRender(DrawingContext drawingContext)
    {
        if (BorderBrush is null or SolidColorBrush { Color.A: 0 }) return;
        drawingContext.DrawGeometry(BorderBrush, null, ContinuousRoundedRectangle.For(RenderSize, CornerRadius.TopLeft));
    }
}

internal sealed class ContinuousOutline : Border
{
    private Pen? _pen;

    protected override void OnRender(DrawingContext drawingContext)
    {
        var thickness = BorderThickness.Left;
        if (BorderBrush is not { } brush || thickness <= 0 ||
            RenderSize.Width <= thickness || RenderSize.Height <= thickness) return;
        if (_pen is null || !ReferenceEquals(_pen.Brush, brush) || _pen.Thickness != thickness)
        {
            _pen = new Pen(brush, thickness);
            if (brush.IsFrozen) _pen.Freeze();
        }
        var inset = thickness / 2;
        var size = new Size(RenderSize.Width - thickness, RenderSize.Height - thickness);
        var shape = ContinuousRoundedRectangle.For(size, Math.Max(0, CornerRadius.TopLeft - inset));
        drawingContext.PushTransform(new TranslateTransform(inset, inset));
        drawingContext.DrawGeometry(null, _pen, shape);
        drawingContext.Pop();
    }
}

internal static class ContinuousRoundedRectangle
{
    private const double Edge = 1.52866495;
    private readonly record struct CornerGeometry(Size Size, Geometry Shape);
    private static readonly Dictionary<double, (CornerGeometry Latest, CornerGeometry? Alternate)> LatestSizes = [];

    internal static bool HasIndependentCorners(double width, double height, double radius) =>
        Math.Min(width, height) > 2 * Edge * radius;

    internal static Geometry For(Size size, double radius)
    {
        var found = LatestSizes.TryGetValue(radius, out var cached);
        if (found)
        {
            if (cached.Latest.Size == size) return cached.Latest.Shape;
            if (cached.Alternate is { } alternate && alternate.Size == size)
            {
                LatestSizes[radius] = (alternate, cached.Latest);
                return alternate.Shape;
            }
        }

        var r = Math.Min(radius, Math.Min(size.Width, size.Height) / (2 * Edge));
        var shape = new StreamGeometry();
        using (var path = shape.Open())
        {
            path.BeginFigure(new Point(0, size.Height / 2), isFilled: true, isClosed: true);
            AddCorner(path, new Matrix(r, 0, 0, r, 0, 0));
            AddCorner(path, new Matrix(0, r, -r, 0, size.Width, 0));
            AddCorner(path, new Matrix(-r, 0, 0, -r, size.Width, size.Height));
            AddCorner(path, new Matrix(0, -r, r, 0, 0, size.Height));
        }
        shape.Freeze();
        LatestSizes[radius] = (new CornerGeometry(size, shape), found ? cached.Latest : null);
        return shape;
    }

    private static void AddCorner(StreamGeometryContext path, Matrix frame)
    {
        // Three cubic segments from the macOS continuous rounded rectangle, normalized by radius.
        Point At(double x, double y) => frame.Transform(new Point(x, y));
        path.LineTo(At(0, Edge), isStroked: true, isSmoothJoin: false);
        path.BezierTo(At(0, 1.08849), At(0, 0.868407), At(0.0749114, 0.631494), true, true);
        path.BezierTo(At(0.16906, 0.372824), At(0.372824, 0.16906), At(0.631494, 0.0749114), true, true);
        path.BezierTo(At(0.868407, 0), At(1.08849, 0), At(Edge, 0), true, true);
    }
}

internal sealed class PillRadiusConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        new CornerRadius(value is double height ? Math.Max(0, height / 2) : 0);

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
