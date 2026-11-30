using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed class LinkCompassGlyph : Grid
{
    private static readonly Geometry Needle = Geometry.Parse("M 24,9 L 19,19 L 10,25 L 15,15 Z M 17,17 L 14,21 L 19,18 Z");

    public LinkCompassGlyph() : this("PanelLinkCompass") { }

    internal LinkCompassGlyph(string brushKey)
    {
        Name = "LinkCompass";
        Width = Height = 34;
        var rim = new Ellipse { StrokeThickness = 2.4 };
        rim.SetResourceReference(Shape.StrokeProperty, brushKey);
        var needle = new System.Windows.Shapes.Path { Data = Needle };
        needle.SetResourceReference(Shape.FillProperty, brushKey);
        Children.Add(rim);
        Children.Add(needle);
    }
}

internal sealed class LinkPreviewView : Border
{
    private static readonly DependencyProperty ShowSavedPreviewProperty = DependencyProperty.Register(
        "ShowSavedPreview", typeof(bool), typeof(LinkPreviewView), new PropertyMetadata(true));

    private readonly TextBox _caption;
    private readonly Viewbox _compass;
    private readonly LinkArtworkView _artwork;
    private readonly SavedLinkNameLabel _name;
    private string _address;

    internal LinkPreviewView(ClipboardEntry entry, PanelWindow panel)
    {
        _address = entry.LinkAddress;
        BorderThickness = new Thickness(0.5);
        CornerRadius = new CornerRadius(5);
        SetResourceReference(BorderBrushProperty, "PreviewLinkOutline");
        _compass = new Viewbox
        {
            Width = 42, Height = 42,
            Child = new LinkCompassGlyph("PreviewLinkCompass") { Margin = new Thickness(3) }
        };
        _caption = new TextBox
        {
            IsReadOnly = true, IsUndoEnabled = false,
            BorderThickness = new Thickness(0), Padding = new Thickness(0), Background = Brushes.Transparent,
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(12, 10, 12, 10), FontSize = 13
        };
        _caption.SetResourceReference(Control.ForegroundProperty, "PreviewLinkForeground");
        _name = new SavedLinkNameLabel
        {
            Entry = entry, FontSize = 13, FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(12, 10, 12, 0), TextWrapping = TextWrapping.Wrap
        };
        _name.SetResourceReference(TextBlock.ForegroundProperty, "PreviewLinkForeground");
        _name.IsVisibleChanged += (_, _) => UpdateCaption();
        _artwork = new LinkArtworkView(standalone: true) { Entry = entry };
        RenderOptions.SetBitmapScalingMode(_artwork, BitmapScalingMode.HighQuality);
        _artwork.ArtworkChanged += UpdateCompass;
        var metadata = new StackPanel { Margin = new Thickness(8) };
        metadata.Children.Add(_compass);
        metadata.Children.Add(_artwork);
        metadata.Children.Add(_name);
        metadata.Children.Add(_caption);
        Child = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = metadata
        };
        BindingOperations.SetBinding(this, ShowSavedPreviewProperty, new Binding(nameof(PanelWindow.ShowLinkPreviews)) { Source = panel });
        UpdateCaption();
    }

    internal void SetAddress(string address)
    {
        if (_address == address) return;
        _address = address;
        UpdateCaption();
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs args)
    {
        base.OnPropertyChanged(args);
        if (args.Property == ShowSavedPreviewProperty) UpdateCaption();
    }

    private void UpdateCaption()
    {
        var showPreview = (bool)GetValue(ShowSavedPreviewProperty);
        _artwork.Visibility = showPreview ? Visibility.Visible : Visibility.Collapsed;
        UpdateCompass();
        var hasName = _name.Text.Length != 0;
        _name.MaxHeight = showPreview ? 16 : 48;
        _caption.MaxLines = showPreview ? (hasName ? 1 : 2) : int.MaxValue;
        _caption.Margin = new Thickness(12, hasName ? 3 : 10, 12, 10);
        _caption.Text = showPreview ? LinkClipboardMetadata.DisplayAddress(_address) : _address;
        _caption.ToolTip = _address;
    }

    private void UpdateCompass() => _compass.Visibility = (bool)GetValue(ShowSavedPreviewProperty) && !_artwork.HasImage
        ? Visibility.Visible : Visibility.Collapsed;
}
