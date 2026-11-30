using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed class LinkArtworkView : FrameworkElement
{
    private const double IconSize = 42;
    private readonly bool _standalone;
    private ContentPresenter? _cardBody;
    private SavedLinkPreview.Key? _loaded;
    private CancellationTokenSource? _pending;
    internal BitmapSource? Image { get; private set; }
    internal bool IsIcon { get; private set; }
    internal event Action? ArtworkChanged;

    public static readonly DependencyProperty EntryProperty = DependencyProperty.Register(
        nameof(Entry), typeof(ClipboardEntry), typeof(LinkArtworkView),
        new PropertyMetadata(null, (sender, _) => ((LinkArtworkView)sender).Refresh()));
    public static readonly DependencyProperty CompactProperty = DependencyProperty.Register(
        nameof(Compact), typeof(bool), typeof(LinkArtworkView), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty HasImageProperty = DependencyProperty.Register(nameof(HasImage), typeof(bool), typeof(LinkArtworkView));
    private static readonly DependencyPropertyKey HasCoverPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasCover), typeof(bool), typeof(LinkArtworkView), new PropertyMetadata(false));
    public static readonly DependencyProperty HasCoverProperty = HasCoverPropertyKey.DependencyProperty;
    private static readonly DependencyPropertyKey CardArtworkPropertyKey = DependencyProperty.RegisterAttachedReadOnly(
        "CardArtwork", typeof(LinkArtworkView), typeof(LinkArtworkView), new PropertyMetadata(null));
    public static readonly DependencyProperty CardArtworkProperty = CardArtworkPropertyKey.DependencyProperty;

    public ClipboardEntry? Entry { get => (ClipboardEntry?)GetValue(EntryProperty); set => SetValue(EntryProperty, value); }
    public bool Compact { get => (bool)GetValue(CompactProperty); set => SetValue(CompactProperty, value); }
    public bool HasImage => (bool)GetValue(HasImageProperty);
    public bool HasCover => (bool)GetValue(HasCoverProperty);

    public static LinkArtworkView? GetCardArtwork(DependencyObject target) => (LinkArtworkView?)target.GetValue(CardArtworkProperty);

    public LinkArtworkView() : this(standalone: false) { }

    internal LinkArtworkView(bool standalone)
    {
        _standalone = standalone;
        ClipToBounds = true;
        IsHitTestVisible = false;
        Loaded += (_, _) =>
        {
            if (!_standalone && TemplatedParent is ContentPresenter presenter)
            {
                _cardBody = presenter;
                presenter.SetValue(CardArtworkPropertyKey, this);
            }
            Refresh();
        };
        IsVisibleChanged += (_, _) => Refresh();
        Unloaded += (_, _) =>
        {
            if (_cardBody is { } presenter && ReferenceEquals(GetCardArtwork(presenter), this))
                presenter.ClearValue(CardArtworkPropertyKey);
            _cardBody = null;
            Reset();
        };
    }

    private void Reset()
    {
        CancelRead();
        _loaded = null;
        SetArtwork(null, false);
    }

    private void CancelRead()
    {
        _pending?.Cancel();
        _pending?.Dispose();
        _pending = null;
    }

    private async void Refresh()
    {
        var key = IsLoaded && IsVisible ? SavedLinkPreview.KeyFor(Entry) : null;
        if (_loaded == key) return;
        CancelRead();
        _loaded = key;
        if (key is not { } link)
        {
            SetArtwork(null, false);
            return;
        }
        if (SavedLinkPreview.FindArtwork(link) is { } cached)
        {
            SetArtwork(cached.Image, cached.IsIcon);
            return;
        }
        SetArtwork(null, false);
        var cancellation = _pending = new CancellationTokenSource();
        try
        {
            var result = await SavedLinkPreview.ReadArtworkAsync(link, cancellation.Token);
            if (ReferenceEquals(_pending, cancellation) && result.Image is { } image) SetArtwork(image, result.IsIcon);
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (ReferenceEquals(_pending, cancellation))
            {
                _pending = null;
                cancellation.Dispose();
            }
        }
    }

    private void SetArtwork(BitmapSource? image, bool icon)
    {
        if (ReferenceEquals(Image, image) && IsIcon == icon) return;
        Image = image;
        IsIcon = icon;
        SetValue(HasImageProperty, image is not null);
        if (_standalone) InvalidateMeasure();
        else SetValue(HasCoverPropertyKey, image is not null && !icon);
        InvalidateVisual();
        ArtworkChanged?.Invoke();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (!_standalone || Image is not { } image) return new Size();
        if (IsIcon) return new Size(IconSize, IconSize);
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : image.Width;
        return new Size(width, width * image.Height / image.Width);
    }

    protected override void OnRender(DrawingContext drawing)
    {
        if (Image is not { } image || RenderSize.Width <= 0 || RenderSize.Height <= 0) return;
        if (!IsIcon)
        {
            var threshold = _standalone ? 1.0 : Compact ? 0 : 0.7;
            drawing.DrawImage(image, CardThumbnailView.ImageBounds(RenderSize, new Size(image.Width, image.Height), threshold));
            return;
        }
        var top = (RenderSize.Height - IconSize) / 2 + (Compact && !_standalone ? 5 : 0);
        var size = new Size(IconSize, IconSize);
        drawing.PushTransform(new TranslateTransform((RenderSize.Width - IconSize) / 2, top));
        drawing.PushClip(ContinuousRoundedRectangle.For(size, 12));
        drawing.DrawImage(image, new Rect(size));
        drawing.Pop();
        drawing.Pop();
    }
}
