using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed class SourceIconView : FixedSizeThumbnailView
{
    internal const double EdgeCrop = 14;
    internal static readonly SolidColorBrush UnknownSource = CardAppearanceConverter.SwatchBrush(0x8E8E93);
    private static readonly Dictionary<string, SolidColorBrush> ApplicationColors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["chrome"] = CardAppearanceConverter.SwatchBrush(0x4285F4),
        ["code"] = CardAppearanceConverter.SwatchBrush(0x0D76BD),
        ["excel"] = CardAppearanceConverter.SwatchBrush(0x107C41),
        ["figma"] = CardAppearanceConverter.SwatchBrush(0x18A0FB),
        ["notion"] = CardAppearanceConverter.SwatchBrush(0x000000),
        ["onenote"] = CardAppearanceConverter.SwatchBrush(0x963CBA),
        ["outlook"] = CardAppearanceConverter.SwatchBrush(0x0078D4),
        ["powerpnt"] = CardAppearanceConverter.SwatchBrush(0xCF4D2B),
        ["slack"] = CardAppearanceConverter.SwatchBrush(0x611F69),
        ["telegram"] = CardAppearanceConverter.SwatchBrush(0x50A5DF),
        ["winword"] = CardAppearanceConverter.SwatchBrush(0x185ABD),
    };
    private static readonly ConditionalWeakTable<BitmapSource, Lazy<Task<SolidColorBrush>>> IconColors = new();

    public static readonly DependencyProperty EntryProperty = DependencyProperty.Register(
        nameof(Entry), typeof(ClipboardEntry), typeof(SourceIconView), new PropertyMetadata(null,
            (sender, args) => ((SourceIconView)sender).ApplyEntry((ClipboardEntry?)args.OldValue)));

    private static readonly DependencyPropertyKey AccentPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(Accent), typeof(SolidColorBrush), typeof(SourceIconView), new PropertyMetadata(UnknownSource));

    public static readonly DependencyProperty AccentProperty = AccentPropertyKey.DependencyProperty;

    public ClipboardEntry? Entry
    {
        get => (ClipboardEntry?)GetValue(EntryProperty);
        set => SetValue(EntryProperty, value);
    }

    public SolidColorBrush Accent => (SolidColorBrush)GetValue(AccentProperty);

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (Bitmap is { } image && RenderSize.Width > 0 && RenderSize.Height > 0)
            drawingContext.DrawImage(image, IconBounds(RenderSize));
    }

    internal static Rect IconBounds(Size viewport)
    {
        // Regular cards reveal a clipped slice of a larger square. The compact viewport is square.
        var crop = Math.Max(0, viewport.Width - viewport.Height);
        var side = viewport.Width + crop;
        return new Rect(0, -crop, side, side);
    }

    private void ApplyEntry(ClipboardEntry? previous)
    {
        var entry = Entry;
        var iconPath = entry is { HasGroup: false } ? entry.SourceIconPath : null;
        if (!string.Equals(Path, iconPath, StringComparison.Ordinal))
            Path = iconPath;
        else if (previous?.Source != entry?.Source)
            UpdateAccent();
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs args)
    {
        base.OnPropertyChanged(args);
        if (args.Property == BitmapProperty) UpdateAccent();
    }

    private async void UpdateAccent()
    {
        if (Bitmap is not { } icon)
        {
            SetValue(AccentPropertyKey, UnknownSource);
            return;
        }
        var application = Entry?.Source;
        if (application is not null && ApplicationColors.TryGetValue(application, out var known))
        {
            SetValue(AccentPropertyKey, known);
            return;
        }

        var color = IconColors.GetValue(icon, bitmap => new(() => Task.Run(() => SampleAccent(bitmap)))).Value;
        if (!color.IsCompletedSuccessfully) SetValue(AccentPropertyKey, UnknownSource);
        var accent = await color;
        if (ReferenceEquals(Bitmap, icon) && Entry?.Source == application) SetValue(AccentPropertyKey, accent);
    }

    private static SolidColorBrush SampleAccent(BitmapSource icon)
    {
        try
        {
            var edge = Math.Max(icon.PixelWidth, icon.PixelHeight);
            const int sampleSize = 128;
            if (edge > sampleSize)
            {
                var scale = (double)sampleSize / edge;
                icon = new TransformedBitmap(icon, new ScaleTransform(scale, scale));
            }
            if (icon.Format != PixelFormats.Bgra32)
                icon = new FormatConvertedBitmap(icon, PixelFormats.Bgra32, null, 0);
            var stride = icon.PixelWidth * 4;
            var pixels = new byte[stride * icon.PixelHeight];
            icon.CopyPixels(pixels, stride, 0);
            return CardAppearanceConverter.SwatchBrush(SourceIconColor.FromBgra32(pixels));
        }
        catch (InvalidOperationException) { return UnknownSource; }
        catch (NotSupportedException) { return UnknownSource; }
    }
}
