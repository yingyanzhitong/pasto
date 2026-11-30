namespace Pasto.Windows;

// Accessed on the UI dispatcher. A failed delivery cancels the rest of that burst.
internal sealed class StackPasteQueue<T>(Func<T, Task<bool>> deliver, Action? interrupted = null, Action<T>? retire = null)
{
    private readonly Queue<T> _pending = new();
    private bool _draining;

    internal Task Completion { get; private set; } = Task.CompletedTask;

    internal void Enqueue(T request)
    {
        _pending.Enqueue(request);
        if (_draining) return;
        _draining = true;
        Completion = DrainAsync();
    }

    internal void Clear()
    {
        while (_pending.TryDequeue(out var request)) retire?.Invoke(request);
    }

    internal void RemovePending(Predicate<T> stale)
    {
        for (var remaining = _pending.Count; remaining > 0; remaining--)
        {
            var request = _pending.Dequeue();
            if (stale(request)) retire?.Invoke(request);
            else _pending.Enqueue(request);
        }
    }

    private async Task DrainAsync()
    {
        try
        {
            while (_pending.TryDequeue(out var request))
            {
                try
                {
                    if (await deliver(request)) continue;
                }
                finally { retire?.Invoke(request); }
                if (_pending.Count != 0) interrupted?.Invoke();
                break;
            }
        }
        finally
        {
            Clear();
            _draining = false;
        }
    }
}
