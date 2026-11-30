using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media.Imaging;
using global::Windows.Data.Pdf;
using global::Windows.Storage;
using global::Windows.Storage.Streams;

namespace Pasto.Windows;

internal sealed class PdfPreviewDocument
{
    private const int MaximumEdge = 1600;
    private static readonly SemaphoreSlim RenderSlots = new(2);
    private readonly SemaphoreSlim _documentSlot = new(1);
    private readonly PdfDocument _document;
    private readonly string _path;
    private readonly PdfTextFileVersion _fileVersion;
    internal int PageCount { get; }
    internal Size FirstPageSize { get; }

    private PdfPreviewDocument(PdfDocument document, Size firstPageSize, string path, PdfTextFileVersion fileVersion)
    {
        _document = document;
        _path = path;
        _fileVersion = fileVersion;
        PageCount = checked((int)document.PageCount);
        FirstPageSize = firstPageSize;
    }

    internal static async Task<PdfPreviewDocument?> OpenAsync(string path, CancellationToken token)
    {
        try
        {
            return await Task.Run(async () =>
            {
                var version = PdfTextFileVersion.Read(path);
                var file = await StorageFile.GetFileFromPathAsync(path).AsTask(token).ConfigureAwait(false);
                var document = await PdfDocument.LoadFromFileAsync(file).AsTask(token).ConfigureAwait(false);
                if (document.PageCount == 0 || document.PageCount > int.MaxValue) return null;
                using var first = document.GetPage(0);
                var size = ReadPageSize(first);
                return new PdfPreviewDocument(document, size, path, version);
            }, token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { return null; }
        catch (Exception error) when (IsReadError(error)) { return null; }
    }

    internal PdfTextReader CreateTextReader() => new(_path, _fileVersion);

    internal async Task<(BitmapSource Image, Size PageSize)?> RenderPageAsync(
        int index, int targetWidth, CancellationToken token, int maximumEdge = MaximumEdge)
    {
        await _documentSlot.WaitAsync(token).ConfigureAwait(false);
        try
        {
            await RenderSlots.WaitAsync(token).ConfigureAwait(false);
            try
            {
                return await Task.Run<(BitmapSource Image, Size PageSize)?>(async () =>
                {
                    using var page = _document.GetPage((uint)index);
                    var size = ReadPageSize(page);
                    var scale = Math.Min(targetWidth / size.Width, maximumEdge / Math.Max(size.Width, size.Height));
                    using var output = new InMemoryRandomAccessStream();
                    var options = new PdfPageRenderOptions
                    {
                        DestinationWidth = (uint)Math.Max(1, Math.Round(size.Width * scale)),
                        DestinationHeight = (uint)Math.Max(1, Math.Round(size.Height * scale)),
                        BackgroundColor = global::Windows.UI.Color.FromArgb(255, 255, 255, 255)
                    };
                    await page.RenderToStreamAsync(output, options).AsTask(token).ConfigureAwait(false);
                    token.ThrowIfCancellationRequested();
                    using var input = output.AsStream();
                    input.Position = 0;
                    var image = BitmapFrame.Create(input, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                    image.Freeze();
                    return (image, size);
                }, token).ConfigureAwait(false);
            }
            finally { RenderSlots.Release(); }
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { return null; }
        catch (Exception error) when (IsReadError(error)) { return null; }
        finally { _documentSlot.Release(); }
    }

    private static Size ReadPageSize(PdfPage page)
    {
        var size = page.Size;
        if (size.Width <= 0 || size.Height <= 0 || !double.IsFinite(size.Width) || !double.IsFinite(size.Height))
            throw new FileFormatException("无效的 PDF 页面大小。");
        return new Size(size.Width, size.Height);
    }

    private static bool IsReadError(Exception error) =>
        error is COMException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or
            FormatException or InvalidOperationException;
}
