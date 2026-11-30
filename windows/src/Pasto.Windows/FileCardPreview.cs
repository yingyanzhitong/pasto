using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed class FileCardPreview : ContentControl
{
    private static readonly SemaphoreSlim PreviewSlots = new(2, 2);
    private static readonly SemaphoreSlim SavedPreviewSlots = new(2, 2);
    private static readonly SemaphoreSlim PdfThumbnailSlot = new(1, 1);
    private static readonly DrawingImage EmptyPaper = FileDocumentArtwork.EmptyCard;
    private static readonly DrawingImage StackedPaper = FileDocumentArtwork.StackedCard;
    private static readonly FileCardPreviewCache Cache = new(ReadCardPreviewAsync);
    private const int ThumbnailEdge = 256;
    private enum LocalPreviewKind { Unsupported, Text, Bitmap }
    private sealed record PdfCardBitmap(BitmapSource Source, DrawingImage Paper);
    private readonly Image _placeholder = new() { Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly };
    private FileCardPreviewCache.Key? _key;
    private CancellationTokenSource? _pending;
    private DispatcherOperation? _scheduled;

    public static readonly DependencyProperty EntryProperty = DependencyProperty.Register(
        nameof(Entry), typeof(ClipboardEntry), typeof(FileCardPreview),
        new PropertyMetadata(null, (sender, _) => ((FileCardPreview)sender).SchedulePreview()));
    public static readonly DependencyProperty PdfThumbnailSizeProperty = DependencyProperty.Register(
        nameof(PdfThumbnailSize), typeof(double), typeof(FileCardPreview), new PropertyMetadata(110d));
    public static readonly DependencyProperty DocumentIconSizeProperty = DependencyProperty.Register(
        nameof(DocumentIconSize), typeof(double), typeof(FileCardPreview), new PropertyMetadata(124d));

    public ClipboardEntry? Entry
    {
        get => (ClipboardEntry?)GetValue(EntryProperty);
        set => SetValue(EntryProperty, value);
    }

    public double PdfThumbnailSize
    {
        get => (double)GetValue(PdfThumbnailSizeProperty);
        set => SetValue(PdfThumbnailSizeProperty, value);
    }

    public double DocumentIconSize
    {
        get => (double)GetValue(DocumentIconSizeProperty);
        set => SetValue(DocumentIconSizeProperty, value);
    }

    public FileCardPreview()
    {
        Loaded += (_, _) => SchedulePreview();
        IsVisibleChanged += (_, _) => SchedulePreview();
        Unloaded += (_, _) => Cancel();
    }

    private void Cancel()
    {
        _key = null;
        _pending?.Cancel();
        _pending?.Dispose();
        _pending = null;
        _scheduled?.Abort();
        _scheduled = null;
    }

    private void SchedulePreview()
    {
        if (!IsLoaded || !IsVisible)
        {
            Cancel();
            return;
        }
        var path = Entry?.FilePath.Trim() ?? "";
        var multiple = Entry?.FileCount > 1 || path.Contains('\n');
        FileCardPreviewCache.Key? key = Entry is { } entry && !multiple && path.Length > 0
            ? new(path, entry.CopiedAt) : null;
        if (key is not null && _key == key) return;

        Cancel();
        _key = key;
        if (key is { } candidate && Cache.Find(candidate) is { } cached)
        {
            ShowPreview(cached);
            return;
        }
        var pdf = key is not null && IsPdf(path);
        ShowPlaceholder(multiple ? StackedPaper : EmptyPaper, pdf ? nameof(PdfThumbnailSize) : nameof(DocumentIconSize));
        if (key is not null && (pdf || GetLocalPreviewKind(path) != LocalPreviewKind.Unsupported))
            _scheduled = Dispatcher.InvokeAsync(UpdatePreview, DispatcherPriority.Background);
    }

    private static bool IsPdf(string path) =>
        string.Equals(Path.GetExtension(path), ".pdf", StringComparison.OrdinalIgnoreCase);

    private async void UpdatePreview()
    {
        _scheduled = null;
        if (!IsLoaded || !IsVisible || _key is not { } key) return;

        var pending = _pending = new CancellationTokenSource();
        var token = pending.Token;
        try
        {
            object? preview = null;
            if (Entry?.ThumbnailPath is { } savedPath)
                preview = await Cache.LoadAsync(key, token, savedPath);
            preview ??= await Cache.LoadAsync(key, token);
            if (preview is not null && !token.IsCancellationRequested) ShowPreview(preview);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
            NotSupportedException or ArgumentException or OperationCanceledException or FileFormatException) { }
        finally
        {
            if (ReferenceEquals(_pending, pending))
            {
                _pending = null;
                pending.Dispose();
            }
        }
    }

    private static async Task<object?> ReadCardPreviewAsync(string path, string? savedPath, CancellationToken token)
    {
        if (savedPath is not null)
        {
            await SavedPreviewSlots.WaitAsync(token).ConfigureAwait(false);
            try { return await Task.Run(() => ReadSavedPreview(path, savedPath), token).ConfigureAwait(false); }
            finally { SavedPreviewSlots.Release(); }
        }
        if (!IsPdf(path)) return await LoadLocalPreviewAsync(path, ThumbnailEdge, 768, token).ConfigureAwait(false);
        var page = await LoadPdfThumbnailAsync(path, token).ConfigureAwait(false);
        return page is null ? null : new PdfCardBitmap(page, FileDocumentArtwork.PdfCard(page));
    }

    internal static async Task PrepareSavedPreviewsAsync(IReadOnlyList<ClipboardEntry> entries, CancellationToken token)
    {
        try
        {
            foreach (var entry in entries)
            {
                if (entry.Kind != ClipboardKind.Files || entry.FileCount is > 1 || entry.ThumbnailPath is not { } savedPath)
                    continue;
                var path = entry.FilePath.Trim();
                if (SupportsSnapshot(path))
                    await Cache.LoadAsync(new(path, entry.CopiedAt), token, savedPath).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    private static object? ReadSavedPreview(string path, string savedPath)
    {
        try
        {
            using var stream = File.OpenRead(savedPath);
            if (stream.Length is 0 or > ClipboardRepository.MaximumFileCardSnapshotBytes) return null;
            if (GetLocalPreviewKind(path) == LocalPreviewKind.Text)
                return JsonSerializer.Deserialize<string>(stream);
            var bitmap = ReadBitmap(stream, ThumbnailEdge, out _, maximumPixels: 360 * 360);
            return IsPdf(path) && bitmap is not null ? new PdfCardBitmap(bitmap, FileDocumentArtwork.PdfCard(bitmap)) : bitmap;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or
            NotSupportedException or FileFormatException or JsonException) { return null; }
    }

    internal static bool SupportsSnapshot(string path) =>
        path.Length > 0 && !path.Contains('\n') && (IsPdf(path) || GetLocalPreviewKind(path) != LocalPreviewKind.Unsupported);

    internal static async Task<byte[]?> CreateSnapshotAsync(string path, DateTimeOffset copiedAt, CancellationToken token)
    {
        var preview = await Cache.LoadAsync(new(path.Trim(), copiedAt), token).ConfigureAwait(false);
        return await Task.Run(() => preview switch
        {
            PdfCardBitmap pdf => ClipboardService.EncodePng(pdf.Source),
            BitmapSource image => ClipboardService.EncodePng(image),
            string text => JsonSerializer.SerializeToUtf8Bytes(text),
            _ => null
        }, token).ConfigureAwait(false);
    }

    private void ShowPreview(object preview)
    {
        if (preview is PdfCardBitmap pdf)
            ShowPlaceholder(pdf.Paper, nameof(PdfThumbnailSize));
        else if (preview is BitmapSource image)
            Content = new Image { Source = image, MaxWidth = 176, MaxHeight = 128, Stretch = Stretch.Uniform };
        else if (preview is string text)
            Content = new Border
            {
                Width = 86, Height = 116, Padding = new Thickness(5), Background = Brushes.White,
                BorderBrush = Brushes.Gainsboro, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(3),
                ClipToBounds = true,
                Child = new TextBlock { Text = text, FontSize = 6, Foreground = Brushes.DimGray, TextWrapping = TextWrapping.Wrap }
            };
    }

    private void ShowPlaceholder(DrawingImage source, string sizeProperty)
    {
        if (BindingOperations.GetBinding(_placeholder, MaxHeightProperty)?.Path.Path != sizeProperty)
        {
            var size = new Binding(sizeProperty) { Source = this };
            _placeholder.SetBinding(MaxWidthProperty, size);
            _placeholder.SetBinding(MaxHeightProperty, size);
        }
        _placeholder.Source = source;
        Content = _placeholder;
    }

    private static async Task<BitmapSource?> LoadPdfThumbnailAsync(string path, CancellationToken token)
    {
        // PDF work has its own queue so file-text and bitmap cards can become ready independently.
        await PdfThumbnailSlot.WaitAsync(token).ConfigureAwait(false);
        try
        {
            var local = await Task.Run(() => TryReadLocalPath(path), token).ConfigureAwait(false);
            if (local is not { IsDirectory: false } source) return null;
            var document = await PdfPreviewDocument.OpenAsync(source.Path, token).ConfigureAwait(false);
            if (document is null) return null;
            var firstPage = await document.RenderPageAsync(0, ThumbnailEdge, token, maximumEdge: ThumbnailEdge)
                .ConfigureAwait(false);
            return firstPage?.Image;
        }
        finally { PdfThumbnailSlot.Release(); }
    }

    internal static async Task<object?> LoadLocalPreviewAsync(string path, int imageEdge, int textLimit, CancellationToken token)
    {
        await PreviewSlots.WaitAsync(token);
        try { return await Task.Run(() => ReadLocalPreview(path, imageEdge, textLimit), token); }
        finally { PreviewSlots.Release(); }
    }

    private static object? ReadLocalPreview(string path, int imageEdge, int textLimit)
    {
        var kind = GetLocalPreviewKind(path);
        if (kind == LocalPreviewKind.Unsupported) return null;
        if (ReadLocalPath(path) is not { IsDirectory: false } local) return null;

        using var stream = File.Open(local.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        if (kind == LocalPreviewKind.Text)
        {
            using var reader = new StreamReader(stream);
            var buffer = new char[textLimit];
            return new string(buffer, 0, reader.ReadBlock(buffer, 0, buffer.Length));
        }
        if (stream.Length > 32 * 1024 * 1024) return null;
        return ReadBitmap(stream, imageEdge, out _);
    }

    private static LocalPreviewKind GetLocalPreviewKind(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".txt" or ".md" or ".csv" or ".log" or ".json" or ".xml" => LocalPreviewKind.Text,
        ".png" or ".jpg" or ".jpeg" or ".gif" or ".bmp" => LocalPreviewKind.Bitmap,
        _ => LocalPreviewKind.Unsupported
    };

    internal static (string Path, bool IsDirectory)? TryReadLocalPath(string path)
    {
        try { return ReadLocalPath(path); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        { return null; }
    }

    internal static long ReadLocalFileSize((string Path, bool IsDirectory)? local)
    {
        if (local is not { IsDirectory: false } file) return 0;
        try { return new FileInfo(file.Path).Length; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return 0; }
    }

    internal static (string Path, bool IsDirectory)? ReadLocalPath(string path)
    {
        if (path.Length < 3 || path[1] != ':' || path[2] != '\\' || !Path.IsPathFullyQualified(path) ||
            new DriveInfo(path[..3]).DriveType is not (DriveType.Fixed or DriveType.Removable)) return null;

        // Directory redirects can point to a remote share, even within a drive-letter path.
        path = Path.GetFullPath(path);
        const FileAttributes unavailable = FileAttributes.Offline | FileAttributes.ReparsePoint;
        var checkedPath = path[..3];
        var attributes = File.GetAttributes(checkedPath);
        foreach (var segment in path[3..].Split('\\', StringSplitOptions.RemoveEmptyEntries))
        {
            checkedPath = Path.Combine(checkedPath, segment);
            attributes = File.GetAttributes(checkedPath);
            if ((attributes & unavailable) != 0) return null;
        }
        return (path, (attributes & FileAttributes.Directory) != 0);
    }

    internal static BitmapSource? ReadBitmap(Stream stream, int imageEdge, out Size originalSize, int maximumPixels = 24_000_000)
    {
        var source = BitmapFrame.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.OnDemand);
        originalSize = new Size(source.PixelWidth, source.PixelHeight);
        if ((long)source.PixelWidth * source.PixelHeight > maximumPixels) return null;
        if (source.PixelWidth <= imageEdge && source.PixelHeight <= imageEdge)
        {
            var copy = new CachedBitmap(source, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            copy.Freeze();
            return copy;
        }
        stream.Position = 0;
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        if (source.PixelWidth >= source.PixelHeight) bitmap.DecodePixelWidth = imageEdge;
        else bitmap.DecodePixelHeight = imageEdge;
        bitmap.StreamSource = stream;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }
}
