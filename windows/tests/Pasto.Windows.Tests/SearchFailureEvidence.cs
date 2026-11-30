using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifySearchReadFailureAsync()
    {
        const string query = "临时故障";
        const string title = "临时故障可恢复记录";
        var folder = Directory.CreateTempSubdirectory("pasto-search-read-failure-");
        try
        {
            await using var repository = new ClipboardRepository(folder.FullName);
            await repository.SaveAsync(new(ClipboardKind.Text, title, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(title) }));
            await repository.SaveAsync(new(ClipboardKind.Text, "历史里的其他卡片", "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes("历史里的其他卡片") }));
            var retries = new List<ClipboardSearchScope>();
            var lateFailure = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var startedLate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            TaskCompletionSource? recovery = null;
            var fail = false;
            async Task<ClipboardPage> ReadPage(ClipboardSearchScope scope, int offset, int limit, CancellationToken token)
            {
                if (scope.Query == "迟到的失败")
                {
                    startedLate.TrySetResult();
                    await lateFailure.Task;
                    throw new IOException("迟到的读取失败");
                }
                if (scope.Query == query)
                {
                    retries.Add(scope);
                    if (fail) throw new IOException("测试读取失败");
                    if (recovery is not null) await recovery.Task.WaitAsync(token);
                }
                return await repository.SearchAsync(scope, offset, limit, token);
            }

            var panel = new PanelWindow(repository, readFirstPage: ReadPage);
            try
            {
                var cards = (ListBox)panel.FindName("_cards");
                var search = (TextBox)panel.FindName("_search");
                var failure = (StackPanel)panel.FindName("SearchFailure");
                var retry = (Button)panel.FindName("RetrySearchButton");
                var empty = (TextBlock)panel.FindName("_empty");
                var uses = 0;
                panel.UseRequested += (_, _, _, _) => uses++;
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                await WaitUntilAsync(() => cards.IsKeyboardFocusWithin && cards.Items.Count == 2);
                SendChord(0x11, 0x46);
                await WaitUntilAsync(() => search.IsKeyboardFocusWithin);
                SendUnicodeText(query);
                await WaitUntilAsync(() => retries.Count == 1 && cards.IsVisible && cards.Items.Count == 1);
                SaveScreenshot(panel, "search-read-before-failure");

                fail = true;
                var failureFrame = await MeasureFrameAsync(panel.RefreshHistory,
                    () => failure.IsVisible && retry.IsEnabled && !cards.IsVisible && !empty.IsVisible);
                Require(search.Text == query && retries.Count == 2 && search.IsKeyboardFocusWithin &&
                    Descendants<TextBlock>(failure).Any(label => label.Text == "本地搜索暂不可用"),
                    "同一查询失败时保留输入，隐藏旧卡和普通无结果提示");
                SendChord(0x11, 0x31);
                SendChord(0x0d);
                await Task.Delay(35);
                Require(uses == 0, "失败期间数字快贴和 Enter 不使用旧结果");
                SaveScreenshot(panel, "search-read-failed");

                fail = false;
                recovery = new(TaskCreationOptions.RunContinuationsAsynchronously);
                Require(retry.Focus(), "重试按钮可使用键盘焦点");
                SendChord(0x20);
                await WaitUntilAsync(() => retries.Count == 3 && !retry.IsEnabled);
                Require(search.IsKeyboardFocusWithin && retries.Distinct().Count() == 1,
                    "重试同一范围，期间禁用按钮并交还搜索焦点");
                SaveScreenshot(panel, "search-read-retrying");
                var recoveredFrame = await MeasureFrameAsync(() => recovery.SetResult(),
                    () => !failure.IsVisible && cards.IsVisible && cards.Items.Count == 1 && !empty.IsVisible);
                SaveScreenshot(panel, "search-read-recovered");

                SendChord(0x11, 0x41);
                SendUnicodeText("迟到的失败");
                await startedLate.Task.WaitAsync(TimeSpan.FromSeconds(5));
                SendChord(0x11, 0x41);
                SendUnicodeText("真正没有记录的查询");
                await WaitUntilAsync(() => empty.IsVisible && cards.Items.Count == 0);
                lateFailure.SetResult();
                await Task.Delay(120);
                Require(empty.IsVisible && !failure.IsVisible && search.Text == "真正没有记录的查询",
                    "旧请求迟到的错误不替代新查询的正常无结果状态");
                SaveScreenshot(panel, "search-read-real-empty");
                Console.WriteLine(FormattableString.Invariant($"Search first frame: failure {failureFrame:F2} ms, retry result {recoveredFrame:F2} ms."));
            }
            finally
            {
                recovery?.TrySetResult();
                lateFailure.TrySetResult();
                panel.CloseForExit();
            }
        }
        finally { folder.Delete(recursive: true); }
    }
}
