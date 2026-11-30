using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Pasto.Windows;

internal static class ClipboardBusyRetry
{
    private const int CannotOpenClipboard = unchecked((int)0x800401D0);

    internal static async Task RunAsync(Func<int> operation, CancellationToken token)
    {
        var started = Stopwatch.GetTimestamp();
        for (var delay = 20; ; delay = Math.Min(delay + 20, 100))
        {
            token.ThrowIfCancellationRequested();
            var result = operation();
            if (result >= 0) return;
            if (result != CannotOpenClipboard || Stopwatch.GetElapsedTime(started).TotalMilliseconds >= 1000)
                throw new COMException("无法写入系统剪贴板。", result);
            await Task.Delay(delay, token);
        }
    }
}
