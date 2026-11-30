using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyCaptureSourceIconAsync(Application application)
    {
        var directory = Directory.CreateTempSubdirectory("pasto-source-icon-");
        using var releaseIcon = new ManualResetEventSlim();
        var iconRequested = new TaskCompletionSource<ClipboardSource>(TaskCreationOptions.RunContinuationsAsynchronously);
        var iconCalls = 0;
        var smallIconQueries = 0;
        var smallIcon = System.Drawing.SystemIcons.Information;
        using var smallIconWindow = new HwndSource(new HwndSourceParameters("Pasto small clipboard source icon")
        {
            Width = 1, Height = 1, WindowStyle = unchecked((int)0x80000000) // WS_POPUP without WS_VISIBLE
        });
        var smallIconWindowHandle = smallIconWindow.Handle;
        smallIconWindow.AddHook((IntPtr window, int message, IntPtr iconKind, IntPtr lParam, ref bool handled) =>
        {
            if (message != 0x007F) return IntPtr.Zero;
            handled = true;
            if (iconKind != IntPtr.Zero) return IntPtr.Zero;
            Interlocked.Increment(ref smallIconQueries);
            return smallIcon.Handle;
        });
        var expectedIcon = ClipboardService.EncodePng(
            Imaging.CreateBitmapSourceFromHIcon(smallIcon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()));
        var controller = new AppController(application, directory.FullName, allowLaunchAtLogin: false, readSourceIcon: source =>
        {
            Interlocked.Increment(ref iconCalls);
            iconRequested.TrySetResult(source);
            return releaseIcon.Wait(TimeSpan.FromSeconds(15))
                ? ClipboardService.ReadSourceIcon(source with
                {
                    Window = smallIconWindowHandle, ProcessId = (uint)Environment.ProcessId, Executable = null
                })
                : null;
        });
        try
        {
            var path = Path.Combine(directory.FullName, "settings.json");
            new WindowsPreferences().Save(path);
            await using (var repository = new ClipboardRepository(directory.FullName))
            {
                const string seed = "来源图标对照 · 旧卡片";
                await repository.SaveAsync(new(ClipboardKind.Text, seed, "合成样本",
                    new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(seed) }));
            }
            await controller.StartAsync();
            var panel = application.Windows.OfType<PanelWindow>().Single();
            var list = (ListBox)panel.FindName("_cards");
            SendChord(0x10, 0x12, 0x56);
            await WaitUntilAsync(() => list.IsKeyboardFocusWithin && list.Items.Count == 1);
            var selected = (CardSlot)list.SelectedItem;
            const string first = "来源图标对照 · 第一条";
            const string second = "来源图标对照 · 第二条";
            var firstFrame = await MeasureFrameAsync(() => Clipboard.SetText(first), () => FirstCardShows(list, first));
            var source = await iconRequested.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Require(source.Name != "未知应用" && !releaseIcon.IsSet &&
                ((CardSlot)list.Items[0]).Entry is { SourceIconPath: null } pending && pending.Source == source.Name,
                "来源图标仍在等待时已显示第一条及实际来源名称");
            SaveScreenshot(panel, "capture-source-icon-pending");

            var secondFrame = await MeasureFrameAsync(() => Clipboard.SetText(second), () => FirstCardShows(list, second));
            Require(list.Items.OfType<CardSlot>().Take(2).Select(card => card.Entry.Preview).SequenceEqual([second, first]) &&
                ((CardSlot)list.SelectedItem).Entry.Id == selected.Entry.Id && !releaseIcon.IsSet,
                "图标读取仍在等待时继续接收剪贴板、保持顺序及选区");
            SaveScreenshot(panel, "capture-source-continued");

            releaseIcon.Set();
            await WaitUntilAsync(() => list.Items.OfType<CardSlot>().Take(2).All(card => card.Entry.SourceIconPath is not null));
            var firstIconPath = ((CardSlot)list.Items[0]).Entry.SourceIconPath!;
            Require(File.ReadAllBytes(firstIconPath).SequenceEqual(expectedIcon) &&
                Volatile.Read(ref smallIconQueries) == 1 && Volatile.Read(ref iconCalls) == 1 &&
                ReferenceEquals(selected, list.SelectedItem),
                "使用窗口提供的小图标，同一来源复用一次读取，补齐后保留选区");
            SaveScreenshot(panel, "capture-source-icon-restored");
            Console.WriteLine(FormattableString.Invariant($"Clipboard input to frame while icon is gated: {firstFrame:F2} / {secondFrame:F2} ms."));
        }
        finally
        {
            releaseIcon.Set();
            await controller.ExitAsync();
            directory.Delete(recursive: true);
        }
    }
}
