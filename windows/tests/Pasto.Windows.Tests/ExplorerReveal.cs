using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.CSharp.RuntimeBinder;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyExplorerRevealAsync()
    {
        var directory = Directory.CreateTempSubdirectory("Pasto-Explorer-");
        var first = Path.Combine(directory.FullName, "单个文件.txt");
        var second = Path.Combine(directory.FullName, "第二个文件,有空格 1.txt");
        dynamic? opened = null;
        try
        {
            File.WriteAllText(first, "第一项");
            File.WriteAllText(second, "第二项");
            var shellType = Type.GetTypeFromProgID("Shell.Application") ??
                throw new InvalidOperationException("无法取得 Explorer 的 COM 接口。");
            dynamic shell = Activator.CreateInstance(shellType)!;
            var started = Stopwatch.GetTimestamp();
            if (!await Task.Run(() => FilePreviewExplorer.Reveal([first, second])))
                throw new InvalidOperationException("Shell 拒绝打开测试文件夹。");
            await WaitUntilAsync(() =>
            {
                foreach (dynamic candidate in shell.Windows())
                {
                    try
                    {
                        if (!string.Equals((string)candidate.Document.Folder.Self.Path, directory.FullName, StringComparison.OrdinalIgnoreCase)) continue;
                        opened = candidate;
                        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        foreach (dynamic item in candidate.Document.SelectedItems()) paths.Add((string)item.Path);
                        if (paths.SetEquals([first, second])) return true;
                    }
                    catch (Exception error) when (error is COMException or RuntimeBinderException) { }
                }
                return false;
            });
            Console.WriteLine(FormattableString.Invariant($"Explorer two-item selection observed after {Stopwatch.GetElapsedTime(started).TotalMilliseconds:F2} ms"));
            SaveNativePasteScreenshot(new IntPtr((long)opened!.HWND), "file-preview-explorer-selection");
        }
        finally
        {
            if (opened is not null) opened.Quit();
            directory.Delete(recursive: true);
        }
    }
}
