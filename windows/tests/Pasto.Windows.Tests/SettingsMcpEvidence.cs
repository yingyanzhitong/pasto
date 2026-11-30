using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifySettingsMcpAsync()
    {
        var directory = Path.Combine(Path.GetTempPath(), "Pasto MCP 对照");
        var clipboard = new ClipboardService();
        clipboard.UpdatePreferences(new WindowsPreferences { CapturePaused = true });
        Task WriteConfiguration(string text, uint sequence) => clipboard.WriteAsync(new Dictionary<string, byte[]>
            { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(text) }, expectedClipboardSequence: sequence);
        Task WriteCurrent(string text) => WriteConfiguration(text, NativeMethods.GetClipboardSequenceNumber());
        Func<string, Task> writer = WriteCurrent;
        Task? transfer = null;
        var window = new SettingsWindow(new WindowsPreferences(), false, _ => { }, () => Task.CompletedTask, directory,
            text => transfer = writer(text));
        try
        {
            await clipboard.StartAsync();
            T Get<T>(string name) where T : FrameworkElement => (T)window.FindName(name);
            void Click(string name)
            {
                var element = Get<Button>(name);
                ClickScreen(element.PointToScreen(new Point(element.ActualWidth / 2, element.ActualHeight / 2)));
            }

            window.Show();
            window.Activate();
            await WaitUntilAsync(() => window.IsActive);
            window.ApplySettingsAppearance(dark: false);
            Get<ListBox>("Tabs").SelectedIndex = 3;
            var open = Get<Button>("ConnectMcpButton");
            var done = Get<Button>("CloseMcpButton");
            var sheet = Get<Grid>("McpConfiguration");
            var surface = Get<Border>("McpConfigurationSurface");
            var scroll = Get<ScrollViewer>("McpConfigurationScroll");
            var code = Get<Border>("McpCodeRegion");
            var config = Get<TextBox>("McpConfigText");
            Require(open.IsEnabled && Get<Border>("McpStatusCard").Margin.Bottom == 20,
                "提供本机 MCP 服务时显示状态卡及与下一按钮的间距");
            await WaitUntilAsync(() => open.IsVisible && open.IsArrangeValid && open.ActualWidth > 0);
            SaveScreenshot(Get<Grid>("SettingsContent"), "settings-mcp-page-aligned");

            double openingFrame;
            double? visibleFrame = null;
            var clock = new Stopwatch();
            var dpi = VisualTreeHelper.GetDpi(surface);
            var onePixelX = 1 / dpi.DpiScaleX;
            var onePixelY = 1 / dpi.DpiScaleY;
            bool CodeHeightMatches() => Math.Abs(code.ActualHeight - 180) <= onePixelY;
            try
            {
                openingFrame = await MeasureFrameAsync(() =>
                {
                    clock.Start();
                    Click("ConnectMcpButton");
                }, () =>
                {
                    if (!sheet.IsVisible || !surface.IsArrangeValid || surface.ActualWidth <= 0) return false;
                    visibleFrame ??= clock.Elapsed.TotalMilliseconds;
                    return done.IsKeyboardFocused && Math.Abs(surface.ActualWidth - 420) <= onePixelX && CodeHeightMatches();
                });
            }
            catch (TimeoutException)
            {
                Console.WriteLine(FormattableString.Invariant(
                    $"MCP sheet: visible={sheet.IsVisible}, focused={done.IsKeyboardFocused}, active={window.IsActive}, visibleFrame={visibleFrame}, width={surface.ActualWidth}, viewport={scroll.ViewportWidth}, codeHeight={code.ActualHeight}, dpi={dpi.PixelsPerInchX}."));
                SaveScreenshot(sheet.IsVisible ? sheet : Get<Grid>("SettingsContent"), "settings-mcp-sheet-open-timeout");
                throw;
            }
            Require(config.IsReadOnly && code.CornerRadius.TopLeft == 8 && surface.Padding.Left == 24,
                "弹层使用 420 点宽、24 点内边距、180 点圆角只读代码区");
            Require(surface.Background is SolidColorBrush lightSurface && lightSurface.Color == Color.FromRgb(236, 236, 236) &&
                code.Background is SolidColorBrush lightCode && lightCode.Color == Colors.White,
                "浅色弹层和代码区与 macOS 原图取样一致");
            SaveScreenshot(surface, "settings-mcp-sheet-light");

            SendChord(0x09);
            await WaitUntilAsync(() => config.IsKeyboardFocusWithin);
            SendChord(0x09);
            await WaitUntilAsync(() => Get<Button>("CopyMcpButton").IsKeyboardFocused);
            SendChord(0x09);
            await WaitUntilAsync(() => done.IsKeyboardFocused);

            config.Focus();
            SendChord(0x11, 0x41);
            await WaitUntilAsync(() => config.SelectedText == config.Text);
            Click("CopyMcpButton");
            await WaitUntilAsync(() => Clipboard.ContainsText() && Clipboard.GetText() == config.Text);
            using (var json = JsonDocument.Parse(Clipboard.GetText()))
            {
                var server = json.RootElement.GetProperty("mcpServers").GetProperty("pasto");
                Require(server.GetProperty("command").GetString() == Path.Combine(AppContext.BaseDirectory, "pasto-mcp.exe") &&
                    server.GetProperty("args").EnumerateArray().Select(value => value.GetString()).SequenceEqual(["--data-dir", directory]),
                    "复制配置保留本机服务路径和含空格的数据目录");
            }
            Require(sheet.IsVisible && !Get<TextBlock>("McpCopyStatus").IsVisible, "复制后保留弹层和按钮布局");
            SaveScreenshot(sheet, "settings-mcp-sheet-copied");

            SendChord(0x0d);
            await WaitUntilAsync(() => !sheet.IsVisible && open.IsKeyboardFocused);
            const ushort enter = 0x0d;
            foreach (var shouldOpen in new[] { true, false })
            {
                SendKeyState((enter, false));
                try
                {
                    await WaitUntilAsync(() => shouldOpen
                        ? sheet.IsVisible && done.IsKeyboardFocused : !sheet.IsVisible && open.IsKeyboardFocused);
                    SendKeyState((enter, false));
                    await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ContextIdle);
                    Require(sheet.IsVisible == shouldOpen, "长按 Enter 不重复切换配置弹层");
                }
                finally { SendKeyState((enter, true)); }
            }
            Click("ConnectMcpButton");
            await WaitUntilAsync(() => sheet.IsVisible && done.IsKeyboardFocused);
            var handle = new WindowInteropHelper(window).Handle;
            Task? lockedCopy = null;
            await WaitUntilAsync(() => OpenClipboard(handle));
            try
            {
                transfer = null;
                Click("CopyMcpButton");
                await WaitUntilAsync(() => (lockedCopy = transfer) is not null);
                await Task.Delay(80);
                Require(!lockedCopy!.IsCompleted, "系统剪贴板占用期间等待写入");
                SendChord(0x1b);
                await WaitUntilAsync(() => !sheet.IsVisible && open.IsKeyboardFocused);
                Click("ConnectMcpButton");
                await WaitUntilAsync(() => sheet.IsVisible && done.IsKeyboardFocused);
                SaveScreenshot(sheet, "settings-mcp-sheet-reopened-during-copy");
            }
            finally { CloseClipboard(); }
            await lockedCopy!;

            var allowOldWrite = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            writer = async text =>
            {
                var sequence = NativeMethods.GetClipboardSequenceNumber();
                await allowOldWrite.Task;
                await WriteConfiguration(text, sequence);
            };
            transfer = null;
            Click("CopyMcpButton");
            await WaitUntilAsync(() => transfer is not null);
            Clipboard.SetText("复制配置之后的剪贴板内容");
            allowOldWrite.SetResult();
            try
            {
                await transfer!;
                throw new InvalidOperationException("过期 MCP 配置取代了新复制。");
            }
            catch (ClipboardWriteSupersededException) { }
            Require(Clipboard.GetText() == "复制配置之后的剪贴板内容", "旧 MCP 复制保留更新后的系统剪贴板");

            var lateFailure = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            writer = _ => lateFailure.Task;
            transfer = null;
            Click("CopyMcpButton");
            await WaitUntilAsync(() => transfer is not null);
            SendChord(0x1b);
            await WaitUntilAsync(() => !sheet.IsVisible && open.IsKeyboardFocused);
            Click("ConnectMcpButton");
            await WaitUntilAsync(() => sheet.IsVisible && done.IsKeyboardFocused);
            lateFailure.SetException(new IOException("旧弹层错误"));
            await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ContextIdle);
            var error = Get<TextBlock>("McpCopyStatus");
            Require(!error.IsVisible && done.IsKeyboardFocused, "旧弹层的迟到错误不改变新弹层");
            writer = _ => Task.FromException(new IOException("测试剪贴板拒绝写入。"));
            Click("CopyMcpButton");
            await WaitUntilAsync(() => error.IsVisible);
            SaveScreenshot(sheet, "settings-mcp-sheet-copy-error");
            writer = WriteCurrent;
            Click("CopyMcpButton");
            await WaitUntilAsync(() => !error.IsVisible && Clipboard.GetText() == config.Text);
            Get<Button>("CloseMcpButton").Focus();

            var lightCodeBackground = code.Background;
            var darkFrame = await MeasureFrameAsync(() => window.ApplySettingsAppearance(dark: true),
                () => sheet.IsVisible && done.IsKeyboardFocused && !ReferenceEquals(code.Background, lightCodeBackground));
            Require(config.SelectionLength == 0, "重开时清除上次的配置选区");
            Require(surface.Background is SolidColorBrush darkSurface && darkSurface.Color == Color.FromRgb(50, 50, 50) &&
                code.Background is SolidColorBrush darkCode && darkCode.Color == Color.FromRgb(30, 30, 30),
                "深色弹层和代码区与 macOS 原图取样一致");
            SaveScreenshot(surface, "settings-mcp-sheet-dark");

            window.Width = window.MinWidth;
            window.Height = window.MinHeight;
            await WaitUntilAsync(() => window.ActualWidth <= window.MinWidth + onePixelX && CodeHeightMatches() &&
                scroll.ViewportWidth > 0 && surface.ActualWidth <= scroll.ViewportWidth + onePixelX);
            SaveScreenshot(sheet, "settings-mcp-sheet-narrow");
            SendChord(0x1b);
            await WaitUntilAsync(() => !sheet.IsVisible && open.IsKeyboardFocused);
            SaveScreenshot(Get<Grid>("SettingsContent"), "settings-mcp-sheet-dismissed");
            Console.WriteLine(JsonSerializer.Serialize(new { visibleFrame, openingFrame, darkFrame }));
        }
        finally
        {
            window.Close();
            await clipboard.StopAsync();
        }
    }
}
