using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Pasto.Windows;

internal class ThumbnailView : Image
{
    private static readonly SemaphoreSlim DecodeGate = new(2, 2);
    private static readonly Dictionary<string, (BitmapSource Image, LinkedListNode<string> Order)> Cache = new(StringComparer.Ordinal);
    private static readonly LinkedList<string> CacheOrder = new();
    private static readonly Dictionary<string, DecodeRequest> Pending = new(StringComparer.Ordinal);

    private sealed class DecodeRequest
    {
        internal readonly CancellationTokenSource Cancellation = new();
        internal Task<BitmapSource?> Task = null!;
        internal int Waiters;
    }

    private int _generation;
    private CancellationTokenSource? _imageCancellation;

    public static readonly DependencyProperty PathProperty = DependencyProperty.Register(
        nameof(Path), typeof(string), typeof(ThumbnailView), new PropertyMetadata(null, PathChanged));

    public string? Path
    {
        get => (string?)GetValue(PathProperty);
        set => SetValue(PathProperty, value);
    }

    public ThumbnailView()
    {
        Stretch = Stretch.Uniform;
        Margin = new Thickness(0);
        Loaded += (_, _) => UpdateImage();
        Unloaded += (_, _) =>
        {
            _generation++;
            _imageCancellation?.Cancel();
            _imageCancellation?.Dispose();
            _imageCancellation = null;
            ApplyImage(null);
        };
    }

    protected virtual void ApplyImage(BitmapSource? image) => Source = image;

    private static void PathChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var view = (ThumbnailView)sender;
        if (view.IsLoaded) view.UpdateImage();
    }

    private async void UpdateImage()
    {
        var generation = ++_generation;
        _imageCancellation?.Cancel();
        _imageCancellation?.Dispose();
        _imageCancellation = null;
        var path = Path;
        Visibility = path is null ? Visibility.Collapsed : Visibility.Visible;
        if (path is null)
        {
            ApplyImage(null);
            return;
        }
        BitmapSource? cached;
        lock (Cache) cached = FindCachedImage(path);
        if (cached is not null)
        {
            ApplyImage(cached);
            return;
        }
        ApplyImage(null);
        var pending = _imageCancellation = new CancellationTokenSource();
        try
        {
            var image = await LoadAsync(path, pending.Token);
            if (generation == _generation && IsLoaded) ApplyImage(image);
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (ReferenceEquals(_imageCancellation, pending))
            {
                _imageCancellation = null;
                pending.Dispose();
            }
        }
    }

    internal static async Task<BitmapSource?> LoadAsync(string path, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        DecodeRequest request;
        lock (Cache)
        {
            if (FindCachedImage(path) is { } cached) return cached;
            if (!Pending.TryGetValue(path, out request!))
            {
                Pending[path] = request = new DecodeRequest();
                request.Task = DecodeAsync(path, request);
            }
            request.Waiters++;
        }
        try { return await request.Task.WaitAsync(cancellationToken).ConfigureAwait(false); }
        finally
        {
            lock (Cache)
            {
                // Recycling one container must not cancel a bitmap still needed by another.
                if (--request.Waiters == 0 && Pending.TryGetValue(path, out var current) && ReferenceEquals(request, current))
                {
                    Pending.Remove(path);
                    request.Cancellation.Cancel();
                }
            }
        }
    }

    private static BitmapSource? FindCachedImage(string path)
    {
        if (!Cache.TryGetValue(path, out var cached)) return null;
        CacheOrder.Remove(cached.Order);
        CacheOrder.AddLast(cached.Order);
        return cached.Image;
    }

    private static async Task<BitmapSource?> DecodeAsync(string path, DecodeRequest request)
    {
        var token = request.Cancellation.Token;
        try
        {
            await DecodeGate.WaitAsync(token).ConfigureAwait(false);
            BitmapSource? image;
            try
            {
                image = await Task.Run(() =>
                {
                    using var stream = File.OpenRead(path);
                    return FileCardPreview.ReadBitmap(stream, 360, out _);
                }, token).ConfigureAwait(false);
            }
            finally { DecodeGate.Release(); }
            lock (Cache)
            {
                if (image is not null && !token.IsCancellationRequested)
                {
                    Cache[path] = (image, CacheOrder.AddLast(path));
                    if (CacheOrder.Count > 64)
                    {
                        Cache.Remove(CacheOrder.First!.Value);
                        CacheOrder.RemoveFirst();
                    }
                }
            }
            return image;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or
            NotSupportedException or System.IO.FileFormatException or OperationCanceledException)
        {
            return null;
        }
        finally
        {
            lock (Cache)
            {
                if (Pending.TryGetValue(path, out var current) && ReferenceEquals(request, current)) Pending.Remove(path);
                request.Cancellation.Dispose();
            }
        }
    }
}

internal abstract class FixedSizeThumbnailView : ThumbnailView
{
    // Image.Source also invalidates measure, even when layout ignores the bitmap dimensions.
    internal static readonly DependencyProperty BitmapProperty = DependencyProperty.Register(
        nameof(Bitmap), typeof(BitmapSource), typeof(FixedSizeThumbnailView),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    internal BitmapSource? Bitmap => (BitmapSource?)GetValue(BitmapProperty);

    protected override void ApplyImage(BitmapSource? image) => SetValue(BitmapProperty, image);

    protected override Size MeasureOverride(Size constraint) => new();

    protected override Size ArrangeOverride(Size arrangeSize) => arrangeSize;
}

internal sealed class CardThumbnailView : FixedSizeThumbnailView
{
    protected override void OnRender(DrawingContext drawingContext)
    {
        if (Bitmap is not { Width: > 0, Height: > 0 } source || RenderSize.Width <= 0 || RenderSize.Height <= 0)
            return;

        var target = ImageBounds(RenderSize, new Size(source.Width, source.Height));
        drawingContext.DrawImage(source, target);
    }

    internal static Rect ImageBounds(Size viewport, Size image, double fillThreshold = 0.8)
    {
        var viewportAspect = viewport.Width / viewport.Height;
        var imageAspect = image.Width / image.Height;
        var similarity = Math.Min(imageAspect, viewportAspect) / Math.Max(imageAspect, viewportAspect);
        var horizontalScale = viewport.Width / image.Width;
        var verticalScale = viewport.Height / image.Height;
        var scale = similarity >= fillThreshold ? Math.Max(horizontalScale, verticalScale) : Math.Min(horizontalScale, verticalScale);
        var width = image.Width * scale;
        var height = image.Height * scale;
        return new Rect((viewport.Width - width) / 2, (viewport.Height - height) / 2, width, height);
    }
}
