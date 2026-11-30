using System.Collections.Concurrent;
using UglyToad.PdfPig;

namespace Pasto.Windows;

internal readonly record struct PdfTextFileVersion(long Length, DateTime LastWriteUtc)
{
    internal static PdfTextFileVersion Read(string path)
    {
        var info = new FileInfo(path);
        return new(info.Length, info.LastWriteTimeUtc);
    }
}

internal sealed class PdfTextReader(string path, PdfTextFileVersion version) : IAsyncDisposable
{
    private const int CachedPages = 4;
    private static readonly SemaphoreSlim TextSlot = new(1);
    private readonly SemaphoreSlim _readerSlot = new(1);
    private readonly ConcurrentDictionary<int, PdfPageText> _pages = new();
    private readonly Queue<int> _pageOrder = new();
    private FileStream? _stream;
    private PdfDocument? _document;
    private bool _unavailable;
    private int _closed;

    internal async Task<PdfPageText> ReadAsync(int index, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (Volatile.Read(ref _closed) != 0) return PdfPageText.Empty;
        if (_pages.TryGetValue(index, out var cached)) return cached;

        await _readerSlot.WaitAsync(token).ConfigureAwait(false);
        try
        {
            if (Volatile.Read(ref _closed) != 0 || _unavailable) return PdfPageText.Empty;
            if (_pages.TryGetValue(index, out cached)) return cached;

            await TextSlot.WaitAsync(token).ConfigureAwait(false);
            try { return await Task.Run(() => ReadPage(index, token), token).ConfigureAwait(false); }
            finally { TextSlot.Release(); }
        }
        finally { _readerSlot.Release(); }
    }

    private PdfPageText ReadPage(int index, CancellationToken token)
    {
        if (Volatile.Read(ref _closed) != 0) return PdfPageText.Empty;
        try
        {
            if (PdfTextFileVersion.Read(path) != version) return Invalidate();
            if (_document is null)
            {
                _stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                _document = PdfDocument.Open(_stream);
            }
            var page = PdfPageText.Read(_document, index, token);
            token.ThrowIfCancellationRequested();
            if (PdfTextFileVersion.Read(path) != version) return Invalidate();

            _pages[index] = page;
            _pageOrder.Enqueue(index);
            if (_pageOrder.Count > CachedPages) _pages.TryRemove(_pageOrder.Dequeue(), out _);
            return page;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return Invalidate();
        }
        catch (Exception error) when (error is not OperationCanceledException and not OutOfMemoryException)
        {
            // An unreadable page must not interrupt the native raster preview.
            return _document is null ? Invalidate() : PdfPageText.Empty;
        }
    }

    private PdfPageText Invalidate()
    {
        _unavailable = true;
        CloseDocument();
        return PdfPageText.Empty;
    }

    private void CloseDocument()
    {
        _pages.Clear();
        _pageOrder.Clear();
        try { _document?.Dispose(); }
        finally { _stream?.Dispose(); }
        (_document, _stream) = (null, null);
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _closed, 1) != 0) return;
        await _readerSlot.WaitAsync().ConfigureAwait(false);
        try { CloseDocument(); }
        finally { _readerSlot.Release(); }
    }
}
