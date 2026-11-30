using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyFileCardCacheAsync()
    {
        var key = new FileCardPreviewCache.Key("sample.pdf", DateTimeOffset.UnixEpoch);
        var result = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var reads = 0;
        var shared = new FileCardPreviewCache((_, savedPath, _) =>
        {
            Require(savedPath == "stored-preview", "预读与显示共用已保存的快照读取");
            reads++;
            return result.Task;
        });
        using var first = new CancellationTokenSource();
        var canceled = shared.LoadAsync(key, first.Token, "stored-preview");
        var kept = shared.LoadAsync(key, default, "stored-preview");
        first.Cancel();
        await BoundedCancel(canceled);
        var value = new object();
        result.SetResult(value);
        Require(ReferenceEquals(await kept, value) && ReferenceEquals(shared.Find(key), value) && reads == 1,
            "同一记录并发读取一次，取消一个等待者后其他卡片仍可使用原实例");

        var stale = new TaskCompletionSource<object?>();
        var cancellationObserved = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var requestCount = 0;
        Task<object?> ReadStale(string path, string? savedPath, CancellationToken token)
        {
            if (++requestCount != 1) return Task.FromResult<object?>(value);
            token.Register(() => cancellationObserved.TrySetResult());
            return stale.Task;
        }
        var retried = new FileCardPreviewCache(ReadStale);
        using var last = new CancellationTokenSource();
        var removed = retried.LoadAsync(key, last.Token);
        last.Cancel();
        await BoundedCancel(removed);
        await cancellationObserved.Task.WaitAsync(TimeSpan.FromSeconds(2));
        Require(ReferenceEquals(await retried.LoadAsync(key, default), value), "全部取消后重开同一记录能发起新读取");
        await Task.Run(() => stale.SetResult(new object()));
        Require(ReferenceEquals(retried.Find(key), value), "晚到的旧结果不得覆盖新预览");

        var bounded = new FileCardPreviewCache((file, _, _) => Task.FromResult<object?>(file));
        for (var index = 0; index < 64; index++)
            await bounded.LoadAsync(new($"file{index}", key.CopiedAt), default);
        bounded.Find(new("file0", key.CopiedAt));
        await bounded.LoadAsync(new("file64", key.CopiedAt), default);
        Require((string?)bounded.Find(new("file0", key.CopiedAt)) == "file0" &&
            bounded.Find(new("file1", key.CopiedAt)) is null &&
            bounded.Find(new("file0", key.CopiedAt.AddMilliseconds(1))) is null,
            "64 项上限按最近使用淘汰，重新复制的同路径没有旧版命中");

        var available = false;
        var missing = new FileCardPreviewCache((_, _, _) => Task.FromResult(available ? value : null));
        Require(await missing.LoadAsync(key, default) is null, "文件暂不可用时无可缓存结果");
        available = true;
        Require(ReferenceEquals(await missing.LoadAsync(key, default), value), "文件重新可读后获取预览");

        static async Task BoundedCancel(Task<object?> task)
        {
            try { await task.WaitAsync(TimeSpan.FromSeconds(2)); }
            catch (OperationCanceledException) { return; }
            throw new InvalidOperationException("未观察到预览请求取消。");
        }
    }
}
