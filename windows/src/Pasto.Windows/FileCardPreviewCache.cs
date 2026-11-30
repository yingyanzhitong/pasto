namespace Pasto.Windows;

internal sealed class FileCardPreviewCache(Func<string, string?, CancellationToken, Task<object?>> readPreview, int maximumEntries = 64)
{
    internal readonly record struct Key(string Path, DateTimeOffset CopiedAt, string? Variant = null);
    private readonly object _gate = new();
    private readonly Dictionary<Key, (object Preview, LinkedListNode<Key> Order)> _cache = [];
    private readonly LinkedList<Key> _order = new();
    private readonly Dictionary<Key, Request> _pending = [];

    private sealed class Request
    {
        internal readonly CancellationTokenSource Cancellation = new();
        internal Task<object?> Result = null!;
        internal int Waiters;
    }

    internal object? Find(Key key)
    {
        lock (_gate) return FindCached(key);
    }

    private object? FindCached(Key key)
    {
        if (!_cache.TryGetValue(key, out var cached)) return null;
        _order.Remove(cached.Order);
        _order.AddLast(cached.Order);
        return cached.Preview;
    }

    internal async Task<object?> LoadAsync(Key key, CancellationToken token, string? savedPath = null)
    {
        token.ThrowIfCancellationRequested();
        Request request;
        lock (_gate)
        {
            if (FindCached(key) is { } cached) return cached;
            if (!_pending.TryGetValue(key, out request!))
            {
                request = new Request();
                _pending.Add(key, request);
                request.Result = ReadAsync(key, savedPath, request);
            }
            request.Waiters++;
        }
        try { return await request.Result.WaitAsync(token).ConfigureAwait(false); }
        finally
        {
            lock (_gate)
            {
                if (--request.Waiters == 0 && IsPending(key, request))
                {
                    _pending.Remove(key);
                    request.Cancellation.Cancel();
                }
            }
        }
    }

    private async Task<object?> ReadAsync(Key key, string? savedPath, Request request)
    {
        try
        {
            var value = await readPreview(key.Path, savedPath, request.Cancellation.Token).ConfigureAwait(false);
            lock (_gate)
            {
                if (value is null || !IsPending(key, request)) return value;
                _cache.Add(key, (value, _order.AddLast(key)));
                if (_order.Count > maximumEntries)
                {
                    _cache.Remove(_order.First!.Value);
                    _order.RemoveFirst();
                }
            }
            return value;
        }
        finally
        {
            lock (_gate)
            {
                if (IsPending(key, request)) _pending.Remove(key);
                request.Cancellation.Dispose();
            }
        }
    }

    private bool IsPending(Key key, Request request) =>
        _pending.TryGetValue(key, out var current) && ReferenceEquals(current, request);
}
