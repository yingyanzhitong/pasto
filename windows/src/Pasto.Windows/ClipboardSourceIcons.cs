using System.Threading.Channels;
using Microsoft.Data.Sqlite;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed class ClipboardSourceIcons(ClipboardRepository repository, Action onChanged,
    Func<ClipboardSource, byte[]?>? readIcon = null)
{
    private readonly Channel<(string Key, ClipboardSource Source)> _requests =
        Channel.CreateBounded<(string, ClipboardSource)>(new BoundedChannelOptions(64)
        {
            SingleReader = true, SingleWriter = true, FullMode = BoundedChannelFullMode.Wait
        });
    private readonly HashSet<string> _queuedOrResolved = new(StringComparer.OrdinalIgnoreCase);
    private readonly Queue<string> _resolved = new();

    internal void Queue(ClipboardSource source)
    {
        if (source.ProcessId == 0 || source.Name == "未知应用") return;
        var key = source.Executable ?? $"{source.ProcessId}:{source.Window}:{source.Name}";
        lock (_queuedOrResolved)
        {
            if (!_queuedOrResolved.Add(key)) return;
            if (!_requests.Writer.TryWrite((key, source))) _queuedOrResolved.Remove(key);
        }
    }

    internal async Task RunAsync(CancellationToken token)
    {
        var resolve = readIcon ?? ClipboardService.ReadSourceIcon;
        try
        {
            await foreach (var (key, source) in _requests.Reader.ReadAllAsync(token).ConfigureAwait(false))
            {
                var recorded = false;
                try
                {
                    // Ignore an in-progress shell call on shutdown. The call only reads an icon.
                    var icon = await Task.Run(() => resolve(source), token).WaitAsync(token).ConfigureAwait(false);
                    if (icon is null) continue;
                    var (present, changed) = await repository.SaveSourceIconAsync(source.Name, icon, token).ConfigureAwait(false);
                    recorded = present;
                    if (changed) onChanged();
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException or SqliteException) { }
                finally
                {
                    lock (_queuedOrResolved)
                    {
                        if (!recorded) _queuedOrResolved.Remove(key);
                        else
                        {
                            _resolved.Enqueue(key);
                            if (_resolved.Count > 64) _queuedOrResolved.Remove(_resolved.Dequeue());
                        }
                    }
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }
}
