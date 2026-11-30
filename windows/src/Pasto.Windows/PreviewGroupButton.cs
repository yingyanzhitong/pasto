using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Pasto.Windows;

internal sealed class PreviewGroupButton : Button
{
    private static readonly DoubleCollection Dashes = new([2, 1.7]);
    private readonly Ellipse _dot = new() { Width = 13, Height = 13, StrokeThickness = 1.1 };

    public PreviewGroupButton()
    {
        Width = 43;
        var icon = new StackPanel { Orientation = Orientation.Horizontal };
        icon.Children.Add(_dot);
        var arrow = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M 1.5,3 L 4,5.5 L 6.5,3"), Width = 8, Height = 8,
            StrokeThickness = 1.1, StrokeLineJoin = PenLineJoin.Round,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
            Margin = new Thickness(4, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center
        };
        arrow.SetBinding(Shape.StrokeProperty, new Binding(nameof(Foreground)) { Source = this });
        icon.Children.Add(arrow);
        Content = icon;
        ShowGroup(null);
    }

    internal void ShowGroup(Brush? color)
    {
        _dot.Fill = color;
        if (color is null)
            _dot.SetBinding(Shape.StrokeProperty, new Binding(nameof(Foreground)) { Source = this });
        else
            _dot.Stroke = null;
        _dot.StrokeDashArray = color is null ? Dashes : null;
    }

    internal void OpenMenu(ContextMenu menu)
    {
        ContextMenu = menu;
        menu.PlacementTarget = this;
        menu.Placement = PlacementMode.Bottom;
        menu.HorizontalOffset = -10;
        menu.IsOpen = true;
    }
}
