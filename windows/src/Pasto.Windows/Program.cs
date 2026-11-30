using System.Security.Cryptography;
using System.Text;
using System.Windows;

namespace Pasto.Windows;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19045) || !Environment.Is64BitProcess)
        {
            MessageBox.Show("Pasto Windows 开发版要求 Windows 10 22H2 或 Windows 11，使用 x64 安装包。", "Pasto");
            return;
        }
        // Keep a handle for the whole process so setup never replaces loaded files.
        using var running = new Mutex(false, @"Local\Pasto.Windows.Running");
        if (Mutex.TryOpenExisting(@"Local\Pasto.Windows.Installing", out var installing))
        {
            installing.Dispose();
            MessageBox.Show("Pasto 正在安装或卸载，请完成后再启动。", "Pasto");
            return;
        }
        string directory;
        try
        {
            if (args.Length != 0 && (args.Length != 2 || args[0] != "--data-dir"))
                throw new ArgumentException("可选参数为 --data-dir <隔离数据目录>。");
            directory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(args.Length == 2 ? args[1] : Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Pasto", "Windows")));
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "Pasto 启动失败");
            return;
        }
        var instanceId = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(directory.ToUpperInvariant())));
        using var mutex = new Mutex(true, @"Local\Pasto.Windows." + instanceId, out var created);
        if (!created)
        {
            MessageBox.Show("此数据目录的 Pasto 已运行，请从系统托盘打开。", "Pasto");
            return;
        }
        var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        AppController? controller = null;
        application.Startup += async (_, _) =>
        {
            try
            {
                controller = new AppController(application, directory, args.Length == 0);
                await controller.StartAsync();
            }
            catch (Exception exception)
            {
                MessageBox.Show(exception.Message, "Pasto 启动失败");
                if (controller is not null) await controller.ExitAsync();
                else application.Shutdown(1);
            }
        };
        try { application.Run(); }
        finally { mutex.ReleaseMutex(); }
    }
}
