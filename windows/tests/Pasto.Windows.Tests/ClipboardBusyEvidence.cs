using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyDirectPasteBusyClipboardAsync()
    {
        var directory = Directory.CreateTempSubdirectory("pasto-busy-clipboard-");
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            async Task<ClipboardEntry> SaveAsync(string text)
            {
                var id = await repository.SaveAsync(new(ClipboardKind.Text, text, "测试",
                    new Dictionary<string, byte[]>
                    {
                        [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(text),
                        [DataFormats.Rtf] = Encoding.ASCII.GetBytes($"{{\\rtf1\\ansi \\b {text}}}")
                    }));
                return (await repository.ReadEntryAsync(id))!;
            }

            var old = await SaveAsync("old guarded paste");
            var latest = await SaveAsync("current guarded paste");
            var owner = new Window { ShowInTaskbar = false };
            var handle = new WindowInteropHelper(owner).EnsureHandle();
            var service = new ClipboardService();
            service.UpdatePreferences(new WindowsPreferences { CapturePaused = true });
            try
            {
                await service.StartAsync();
                var sequence = await service.WriteAsync(new Dictionary<string, byte[]>
                    { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes("clipboard before lock") });
                await WaitUntilAsync(() => OpenClipboard(handle));
                var oldCommits = 0;
                var latestCommits = 0;
                Task<uint> replacement;
                try
                {
                    var pending = service.WriteEntriesAsync(repository, [old], plainText: false,
                        committed: () => Interlocked.Increment(ref oldCommits), expectedClipboardSequence: sequence);
                    await Task.Delay(70);
                    Require(!pending.IsCompleted, "剪贴板持有期间应等待系统释放");
                    replacement = service.WriteEntriesAsync(repository, [latest], plainText: false,
                        committed: () => Interlocked.Increment(ref latestCommits), expectedClipboardSequence: sequence);
                    try
                    {
                        await pending.WaitAsync(TimeSpan.FromMilliseconds(650));
                        throw new InvalidOperationException("旧的直接回贴在剪贴板解锁前错误提交。");
                    }
                    catch (ClipboardWriteSupersededException) { }
                    Require(oldCommits == 0 && !replacement.IsCompleted && NativeMethods.GetClipboardSequenceNumber() == sequence,
                        "仍被占用时旧请求退出，新请求等待，剪贴板序号不变");
                }
                finally { CloseClipboard(); }
                var written = await replacement.WaitAsync(TimeSpan.FromSeconds(3));
                Require(written != sequence && latestCommits == 1, "解锁后只提交最新的直接回贴");
                await WhilePanelStorageLockedAsync(directory.FullName, async () =>
                {
                    var start = System.Diagnostics.Stopwatch.GetTimestamp();
                    var readWhileSaving = await service.WriteEntriesAsync(repository, [latest], plainText: false,
                        expectedClipboardSequence: written).WaitAsync(TimeSpan.FromSeconds(3));
                    Require(readWhileSaving != written && Clipboard.GetText() == latest.Preview &&
                        Clipboard.GetDataObject()?.GetDataPresent(DataFormats.Rtf, false) == true,
                        "历史保存持锁时仍然写入当前卡片的文本及 RTF");
                    Console.WriteLine(FormattableString.Invariant(
                        $"Guarded paste clipboard prepared under history writer lock: {System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds:F2} ms."));
                });
            }
            finally
            {
                await service.StopAsync();
                owner.Close();
            }
            Require(Clipboard.GetText() == latest.Preview && Clipboard.GetDataObject()?.GetDataPresent(DataFormats.Rtf, false) == true,
                "纯文本和 RTF 应在剪贴板线程退出后仍可读取");
            Console.WriteLine("PASS Old request canceled during the clipboard lock. New text and RTF persisted after release.");
        }
        finally { directory.Delete(recursive: true); }
    }

}
