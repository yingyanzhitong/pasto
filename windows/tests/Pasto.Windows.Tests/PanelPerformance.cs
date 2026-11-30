using System.Diagnostics;
using System.Collections.Specialized;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Data.Sqlite;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private const int PerformanceRecordCount = 10_000;

    private static async Task RunStartupPerformanceAsync(Application application, bool withRetention = false)
    {
        var directory = Path.Combine(Path.GetTempPath(), "pasto-startup-" + Guid.NewGuid().ToString("N"));
        AppController? controller = null;
        try
        {
            await using (var repository = new ClipboardRepository(directory))
                await SeedPerformanceHistoryAsync(repository);
            const int expiredRecords = 256;
            if (withRetention)
            {
                var settings = new WindowsPreferences { HistoryDays = 7 };
                settings.Save(Path.Combine(directory, "settings.json"));
                using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
                    { DataSource = Path.Combine(directory, "history.db") }.ToString());
                connection.Open();
                using var expire = connection.CreateCommand();
                expire.CommandText = "UPDATE items SET copied_at = $cutoff + id WHERE id <= $count";
                expire.Parameters.AddWithValue("$cutoff", DateTimeOffset.UtcNow.AddDays(-8).ToUnixTimeMilliseconds());
                expire.Parameters.AddWithValue("$count", expiredRecords);
                if (expire.ExecuteNonQuery() != expiredRecords) throw new InvalidOperationException("Startup expiry fixture is incomplete.");
            }
            const int agedOrphans = 4096;
            var contentDirectory = Path.Combine(directory, "content");
            var cutoff = DateTime.UtcNow.AddDays(-3);
            for (var index = 0; index < agedOrphans; index++)
            {
                var path = Path.Combine(contentDirectory, $"{index + 1_000_000:D64}");
                File.WriteAllText(path, "Synthetic startup maintenance fixture");
                File.SetLastWriteTimeUtc(path, cutoff);
            }

            var started = Stopwatch.GetTimestamp();
            controller = new AppController(application, directory, allowLaunchAtLogin: false);
            var constructed = Stopwatch.GetTimestamp();
            await controller.StartAsync();
            var registered = Stopwatch.GetTimestamp();
            var orphanPresentAtRegistration = File.Exists(Path.Combine(contentDirectory, $"{1_000_000 + agedOrphans - 1:D64}"));
            var panel = application.Windows.OfType<PanelWindow>().Single();
            var cards = (ListBox)panel.FindName("_cards");
            var prepared = (FrameworkElement)panel.Content is { IsArrangeValid: true, ActualWidth: > 0 }
                && cards.Items.Count > 0;
            if (panel.IsVisible) throw new InvalidOperationException("Pasto opened before the startup hotkey.");
            var firstCardFrame = await MeasureFrameAsync(() => SendChord(0x10, 0x12, 0x56), () =>
                panel.IsPanelOpen && cards.IsKeyboardFocusWithin && FirstCardShows(cards, $"样本 {PerformanceRecordCount - 1:D5}")
                && cards.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem card
                && card.TranslatePoint(new Point(0, card.ActualHeight / 2), panel).Y < panel.ActualHeight);
            var firstCardReady = Stopwatch.GetTimestamp();
            if (withRetention)
            {
                SaveScreenshot(panel, "startup-retention-first-card");
                await using var verification = new ClipboardRepository(directory);
                if ((await verification.SearchAsync("样本 00000")).Items.Count != 0)
                    throw new InvalidOperationException("An expired record was still visible after startup.");
            }
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                records = PerformanceRecordCount,
                expiredRecords = withRetention ? expiredRecords : 0,
                agedOrphans,
                orphanPresentAtRegistration,
                renderTier = RenderCapability.Tier >> 16,
                remoteSession = SystemParameters.IsRemoteSession,
                logicalProcessors = Environment.ProcessorCount,
                hiddenLayoutPrepared = prepared,
                controllerConstructionMs = Stopwatch.GetElapsedTime(started, constructed).TotalMilliseconds,
                initializationAndRegistrationMs = Stopwatch.GetElapsedTime(constructed, registered).TotalMilliseconds,
                hotkeyToVisibleCardFrameMs = firstCardFrame,
                controllerStartToVisibleCardFrameMs = Stopwatch.GetElapsedTime(started, firstCardReady).TotalMilliseconds
            }, new JsonSerializerOptions { WriteIndented = true }));
        }
        finally
        {
            if (controller is not null) await controller.ExitAsync();
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    private static async Task<long> SeedPerformanceHistoryAsync(ClipboardRepository repository, string? mixedMediaDirectory = null)
    {
        var group = await repository.CreateGroupAsync("性能测试");
        byte[]? png = null;
        string? document = null;
        string? imageFile = null;
        if (mixedMediaDirectory is not null)
        {
            const int width = 360;
            const int height = 270;
            var pixels = new byte[width * height * 4];
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var start = (y * width + x) * 4;
                pixels[start] = (byte)(x * 255 / width);
                pixels[start + 1] = (byte)(y * 255 / height);
                pixels[start + 2] = (byte)((x ^ y) & 255);
                pixels[start + 3] = 255;
            }
            var sample = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(sample));
            using var stream = new MemoryStream();
            encoder.Save(stream);
            png = stream.ToArray();
            document = Path.Combine(mixedMediaDirectory, "合成性能文件.txt");
            imageFile = Path.Combine(mixedMediaDirectory, "合成性能图片.png");
            await File.WriteAllTextAsync(document, "Mixed media scroll fixture");
            await File.WriteAllBytesAsync(imageFile, png);
        }
        for (var index = 0; index < PerformanceRecordCount; index++)
        {
            var text = $"合成性能样本 {index:D5} clipboard sample";
            var formats = new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(text) };
            ClipboardCapture capture = new(ClipboardKind.Text, text, "测试", formats);
            // Keep the two expected label fixtures and the keyboard search range as text.
            if (png is not null && document is not null && imageFile is not null &&
                index is >= PerformanceRecordCount - 180 and < PerformanceRecordCount - 2)
            {
                capture = capture with { SourceIcon = png };
                if (index % 3 == 0)
                {
                    formats.Add(ClipboardService.ImageFormat, png);
                    capture = capture with { Kind = ClipboardKind.Image, Text = "图片 360 × 270", Thumbnail = png };
                }
                else if (index % 3 == 1)
                {
                    var file = index % 2 == 0 ? document : imageFile;
                    formats.Add(DataFormats.FileDrop, JsonSerializer.SerializeToUtf8Bytes(new[] { file }));
                    capture = capture with { Kind = ClipboardKind.Files, Text = file };
                }
            }
            var id = await repository.SaveAsync(capture);
            if (index == PerformanceRecordCount - 2) await repository.AssignGroupAsync(id, group.Id);
        }
        return group.Id;
    }

    private static async Task RunPanelPerformanceAsync(bool mixedMedia = false, bool nativeBackdrop = false, bool pageVisualCache = false)
    {
        const int records = PerformanceRecordCount;
        const int samples = 100;
        const int groupItemIndex = records - 2;
        var directory = Path.Combine(Path.GetTempPath(), "pasto-performance-" + Guid.NewGuid().ToString("N"));
        try
        {
            await using var repository = new ClipboardRepository(directory);
            var groupId = await SeedPerformanceHistoryAsync(repository, mixedMedia ? directory : null);

            var panel = new PanelWindow(repository);
            try
            {
                if (nativeBackdrop) panel.EnableNativeBackdrop();
                var cards = (ListBox)panel.FindName("_cards");
                if (pageVisualCache)
                {
                    cards.ClearValue(VirtualizingPanel.CacheLengthProperty);
                    cards.ClearValue(VirtualizingPanel.CacheLengthUnitProperty);
                }
                var search = (TextBox)panel.FindName("_search");
                var history = (Button)panel.FindName("HistoryTab");
                var slide = (TranslateTransform)((FrameworkElement)panel.Content).RenderTransform;
                new WindowInteropHelper(panel).EnsureHandle();
                using var window = new HwndSource(new HwndSourceParameters("Pasto Performance Shortcuts") { ParentWindow = new IntPtr(-3) });
                using var hotkeys = new GlobalShortcuts(window, () =>
                {
                    if (panel.IsPanelOpen) panel.Dismiss();
                    else panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                }, () => { });
                hotkeys.Apply(new());
                panel.PrepareFirstOpen();
                await WaitUntilAsync(() => cards.Items.Count == 60);

                bool IsReady() => panel.IsPanelOpen && slide.Y < panel.ActualHeight - 2 &&
                    cards.ItemContainerGenerator.ContainerFromIndex(0) is not null;
                var hiddenLayoutPrepared = (FrameworkElement)panel.Content is { IsArrangeValid: true, ActualWidth: > 0 };
                var firstOpen = await MeasureFrameAsync(() => SendChord(0x10, 0x12, 0x56), IsReady);
                var opens = new double[samples];
                var selectionFeedback = new double[samples];
                var switchItemsReady = new double[samples];
                var switches = new double[samples];
                var searches = new double[samples];
                for (var index = 0; index < samples; index++)
                {
                    panel.Hide();
                    opens[index] = await MeasureFrameAsync(() => SendChord(0x10, 0x12, 0x56), IsReady);
                }
                if (nativeBackdrop) await WaitUntilAsync(() => panel.NativeBackdropHandle != IntPtr.Zero);
                for (var index = 0; index < samples; index++)
                {
                    var inHistory = index % 2 != 0;
                    var expected = inHistory ? 60 : 1;
                    var expectedPreview = $"样本 {(inHistory ? records - 1 : groupItemIndex):D5}";
                    var feedback = -1.0;
                    var itemsReady = -1.0;
                    var start = Stopwatch.GetTimestamp();
                    var notifications = (INotifyCollectionChanged)cards.Items;
                    void ObserveItems(object? _, NotifyCollectionChangedEventArgs args)
                    {
                        if (cards.Items.Count == expected && itemsReady < 0)
                            itemsReady = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                    }
                    notifications.CollectionChanged += ObserveItems;
                    try
                    {
                        switches[index] = await MeasureFrameAsync(() => SendChord(0x11, 0x27), () =>
                        {
                            if (Selector.GetIsSelected(history) != inHistory) return false;
                            if (feedback < 0) feedback = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                            return cards.Items.Count == expected && FirstCardShows(cards, expectedPreview);
                        });
                    }
                    finally { notifications.CollectionChanged -= ObserveItems; }
                    if (itemsReady < 0) throw new InvalidOperationException("Did not observe the list replacement.");
                    switchItemsReady[index] = itemsReady;
                    selectionFeedback[index] = feedback;
                }
                ((Button)panel.FindName("SearchButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                for (var index = 0; index < samples; index++)
                {
                    var query = $"样本 {index:D5}";
                    search.SelectAll();
                    searches[index] = await MeasureFrameAsync(() => SendUnicodeText(query), () =>
                        cards.Items.Count == 1 && FirstCardShows(cards, query));
                }

                SendChord(0x1b);
                await WaitUntilAsync(() => cards.Items.Count == 60 && FirstCardShows(cards, $"样本 {records - 1:D5}"));
                var scroller = Descendants<ScrollViewer>(cards).Single();
                var itemsPanel = Descendants<VirtualizingStackPanel>(scroller).Single();
                var cacheLength = VirtualizingPanel.GetCacheLength(cards);
                var initialCardContainers = VisualTreeHelper.GetChildrenCount(itemsPanel);
                var peakCardContainers = initialCardContainers;
                var firstCard = (ListBoxItem)cards.ItemContainerGenerator.ContainerFromIndex(0);
                var firstCardVisuals = Descendants<FrameworkElement>(firstCard).Count();
                var scrollFrames = new List<double>();
                var scrollInputIntervals = new List<double>();
                var scrollRenderIntervals = new List<double>();
                var previous = Stopwatch.GetTimestamp();
                var previousInput = previous;
                var previousRender = previous;
                TimeSpan? previousRenderingTime = null;
                var scrollStart = scroller.HorizontalOffset;
                var lastOffset = scrollStart;
                var duration = Stopwatch.StartNew();
                // Give both versions the same scroll input rate and distance.
                // A render callback alone does not establish that a card moved.
                var movement = new DispatcherTimer(TimeSpan.FromSeconds(1.0 / 60), DispatcherPriority.Input,
                    (_, _) =>
                    {
                        var now = Stopwatch.GetTimestamp();
                        scrollInputIntervals.Add(Stopwatch.GetElapsedTime(previousInput, now).TotalMilliseconds);
                        previousInput = now;
                        scroller.ScrollToHorizontalOffset(scrollStart + duration.Elapsed.TotalSeconds * 880);
                    },
                    panel.Dispatcher);
                void ScrollOnFrame(object? _, EventArgs args)
                {
                    if (args is not RenderingEventArgs rendering || rendering.RenderingTime == previousRenderingTime) return;
                    previousRenderingTime = rendering.RenderingTime;
                    var now = Stopwatch.GetTimestamp();
                    scrollRenderIntervals.Add(Stopwatch.GetElapsedTime(previousRender, now).TotalMilliseconds);
                    previousRender = now;
                    peakCardContainers = Math.Max(peakCardContainers, VisualTreeHelper.GetChildrenCount(itemsPanel));
                    var offset = scroller.HorizontalOffset;
                    if (offset <= lastOffset) return;
                    lastOffset = offset;
                    scrollFrames.Add(Stopwatch.GetElapsedTime(previous, now).TotalMilliseconds);
                    previous = now;
                }
                CompositionTarget.Rendering += ScrollOnFrame;
                movement.Start();
                try { await Task.Delay(TimeSpan.FromSeconds(30)); }
                finally
                {
                    movement.Stop();
                    CompositionTarget.Rendering -= ScrollOnFrame;
                }
                if (lastOffset - scrollStart < 20_000 || scrollFrames.Count < 2 || scrollInputIntervals.Count < 2)
                    throw new InvalidOperationException("Scrolling did not cover the requested range.");
                scrollFrames.RemoveAt(0);
                scrollInputIntervals.RemoveAt(0);
                scrollRenderIntervals.RemoveAt(0);
                cards.Focus();
                var endToLastCard = await MeasureFrameAsync(() => SendChord(0x23), () =>
                {
                    if (cards.SelectedItem is not CardSlot last || !last.Entry.Preview.Contains("样本 00000", StringComparison.Ordinal) ||
                        cards.ItemContainerGenerator.ContainerFromItem(last) is not ListBoxItem card) return false;
                    var left = card.TranslatePoint(new Point(), scroller).X;
                    return left >= -1 && left + card.ActualWidth <= scroller.ViewportWidth + 1;
                });
                var endLoadedCards = cards.Items.Count;
                var nextPage = await MeasureForwardPageAsync(repository, cards, scroller, history);
                var firstPageReads = new double[samples];
                for (var index = 0; index < samples; index++)
                {
                    var since = Stopwatch.GetTimestamp();
                    await repository.SearchAsync("", groupId: index % 2 == 0 ? null : groupId);
                    firstPageReads[index] = Stopwatch.GetElapsedTime(since).TotalMilliseconds;
                }
                await WaitUntilAsync(() => panel.IsPanelOpen && !panel.IsPanelSlideActive);
                var motion = await MeasurePanelMotionAsync(panel, slide);
                Console.WriteLine(JsonSerializer.Serialize(new
                {
                    records,
                    mixedMedia,
                    nativeBackdrop,
                    cardVisualCacheUnit = VirtualizingPanel.GetCacheLengthUnit(cards).ToString(),
                    cacheLength.CacheBeforeViewport,
                    cacheLength.CacheAfterViewport,
                    initialCardContainers,
                    peakCardContainers,
                    warmSamples = samples,
                    renderTier = RenderCapability.Tier >> 16,
                    remoteSession = SystemParameters.IsRemoteSession,
                    logicalProcessors = Environment.ProcessorCount,
                    hiddenLayoutPrepared,
                    firstPreparedOpenMs = firstOpen,
                    hotkeyToReadyFrame = Summarize(opens),
                    motion,
                    groupShortcutToSelectionFrame = Summarize(selectionFeedback),
                    groupShortcutToItemsReady = Summarize(switchItemsReady),
                    groupShortcutToCardsFrame = Summarize(switches),
                    repositoryFirstPage = Summarize(firstPageReads),
                    searchKeyboardInputToCardsFrame = Summarize(searches),
                    firstTextCardVisualElements = firstCardVisuals,
                    scrollDistanceDip = Math.Round(lastOffset - scrollStart, 2),
                    scrollInputIntervals = Summarize(scrollInputIntervals),
                    scrollRenderIntervals = Summarize(scrollRenderIntervals),
                    scrollFrames = Summarize(scrollFrames),
                    scrollFramesOver33Ms = scrollFrames.Count(value => value > 33.33),
                    endToLastCardFrameMs = endToLastCard,
                    endLoadedCards,
                    nextPageArrowToSelection = Summarize(nextPage.Selection),
                    nextPageArrowToCardFrame = Summarize(nextPage.Frame),
                    nextPageLoadedCardsAtSelection = nextPage.LoadedCards
                }, new JsonSerializerOptions { WriteIndented = true }));
            }
            finally { panel.CloseForExit(); }
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    private static async Task<object> MeasurePanelMotionAsync(PanelWindow panel, TranslateTransform slide)
    {
        const int samples = 30;
        var reveals = new List<PanelMotionSample>(samples);
        var dismissals = new List<PanelMotionSample>(samples);
        for (var index = 0; index < samples; index++)
        {
            dismissals.Add(await SamplePanelMotionAsync(panel, slide, opening: false));
            reveals.Add(await SamplePanelMotionAsync(panel, slide, opening: true));
        }
        return new { warmSamplesPerDirection = samples, reveal = SummarizeMotion(reveals), dismiss = SummarizeMotion(dismissals) };
    }

    private sealed record PanelMotionSample(double? FirstMotionMs, double TerminalMs, IReadOnlyList<double> FrameIntervalsMs);

    private static async Task<PanelMotionSample> SamplePanelMotionAsync(PanelWindow panel, TranslateTransform slide, bool opening)
    {
        var completed = new TaskCompletionSource<double>(TaskCreationOptions.RunContinuationsAsynchronously);
        var intervals = new List<double>();
        var previousOffset = opening ? panel.ActualHeight : slide.Y;
        TimeSpan? lastRenderingTime = null;
        long? lastMovedAt = null;
        double? firstMotionMs = null;
        var started = Stopwatch.GetTimestamp();
        void ObserveFrame(object? _, EventArgs args)
        {
            if (!panel.IsVisible || args is not RenderingEventArgs frame || frame.RenderingTime == lastRenderingTime)
                return;
            lastRenderingTime = frame.RenderingTime;
            var now = Stopwatch.GetTimestamp();
            var offset = slide.Y;
            if (Math.Abs(offset - previousOffset) >= 0.5)
            {
                firstMotionMs ??= Stopwatch.GetElapsedTime(started, now).TotalMilliseconds;
                if (lastMovedAt is long previous) intervals.Add(Stopwatch.GetElapsedTime(previous, now).TotalMilliseconds);
                lastMovedAt = now;
                previousOffset = offset;
            }
            if (opening && panel.IsPanelOpen && !panel.IsPanelSlideActive && offset == 0)
                completed.TrySetResult(Stopwatch.GetElapsedTime(started, now).TotalMilliseconds);
        }
        void ObserveVisibility(object _, DependencyPropertyChangedEventArgs args)
        {
            if (!opening && args.NewValue is false)
                completed.TrySetResult(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }
        CompositionTarget.Rendering += ObserveFrame;
        panel.IsVisibleChanged += ObserveVisibility;
        try
        {
            SendChord(0x10, 0x12, 0x56);
            var terminalMs = await completed.Task.WaitAsync(TimeSpan.FromSeconds(5));
            return new(firstMotionMs, terminalMs, intervals);
        }
        finally
        {
            CompositionTarget.Rendering -= ObserveFrame;
            panel.IsVisibleChanged -= ObserveVisibility;
        }
    }

    private static object SummarizeMotion(List<PanelMotionSample> samples)
    {
        var firstFrames = samples.Select(sample => sample.FirstMotionMs).OfType<double>().ToArray();
        var intervals = samples.SelectMany(sample => sample.FrameIntervalsMs).ToArray();
        return new
        {
            hotkeyToFirstMotionFrame = firstFrames.Length == 0 ? null : Summarize(firstFrames),
            hotkeyToTerminal = Summarize(samples.Select(sample => sample.TerminalMs)),
            changedFrameIntervals = intervals.Length == 0 ? null : Summarize(intervals),
            changedFrameIntervalsOver33Ms = intervals.Count(interval => interval > 33.33),
            trialsWithoutMotionFrame = samples.Count - firstFrames.Length,
            trialsWithoutMultipleMotionFrames = samples.Count(sample => sample.FrameIntervalsMs.Count == 0)
        };
    }

    private static bool FirstCardShows(ListBox cards, string preview) =>
        cards.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem container &&
        Descendants<TextBlock>(container).Any(text => text.Name == "PreviewText" &&
            text.Text.Contains(preview, StringComparison.Ordinal));

    private static async Task<(double[] Selection, double[] Frame, int[] LoadedCards)> MeasureForwardPageAsync(
        ClipboardRepository repository, ListBox cards, ScrollViewer scroller, Button history)
    {
        const int samples = 25;
        const int pageSize = 60;
        var targetId = (await repository.SearchAsync("", offset: pageSize, limit: 2)).Items[1].Id;
        var selection = new double[samples];
        var frames = new double[samples];
        var loadedCards = new int[samples];
        for (var index = 0; index < samples; index++)
        {
            SendChord(0x11, 0x27);
            await WaitUntilAsync(() => !Selector.GetIsSelected(history) && cards.Items.Count == 1);
            SendChord(0x11, 0x25);
            await WaitUntilAsync(() => Selector.GetIsSelected(history) && cards.Items.Count == pageSize);
            cards.SelectedIndex = pageSize - 1;
            cards.Focus();

            long start = 0;
            void ObserveSelection(object sender, SelectionChangedEventArgs args)
            {
                if (start == 0 || !ReferenceEquals(args.OriginalSource, cards) || loadedCards[index] != 0 ||
                    cards.SelectedItem is not CardSlot selected || selected.Entry.Id != targetId) return;
                selection[index] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                loadedCards[index] = cards.Items.Count;
            }
            cards.SelectionChanged += ObserveSelection;
            try
            {
                frames[index] = await MeasureFrameAsync(() =>
                {
                    start = Stopwatch.GetTimestamp();
                    SendChord(0x27);
                    SendChord(0x27);
                }, () =>
                {
                    if (cards.SelectedItem is not CardSlot selected || selected.Entry.Id != targetId ||
                        cards.ItemContainerGenerator.ContainerFromItem(selected) is not ListBoxItem card) return false;
                    var left = card.TranslatePoint(new Point(), scroller).X;
                    return left + card.ActualWidth > 0 && left < scroller.ViewportWidth;
                });
            }
            finally { cards.SelectionChanged -= ObserveSelection; }
            if (loadedCards[index] == 0)
                throw new InvalidOperationException("Did not observe a selection across the page boundary.");
        }
        return (selection, frames, loadedCards);
    }

    private static async Task<double> MeasureFrameAsync(Action input, Func<bool> ready, TimeSpan? timeout = null)
    {
        var frame = new TaskCompletionSource<double>(TaskCreationOptions.RunContinuationsAsynchronously);
        var start = Stopwatch.GetTimestamp();
        void Observe(object? _, EventArgs args)
        {
            if (ready()) frame.TrySetResult(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        }
        CompositionTarget.Rendering += Observe;
        try
        {
            input();
            return await frame.Task.WaitAsync(timeout ?? TimeSpan.FromSeconds(5));
        }
        finally { CompositionTarget.Rendering -= Observe; }
    }

    private static object Summarize(IEnumerable<double> samples)
    {
        var sorted = samples.Order().ToArray();
        return new
        {
            count = sorted.Length,
            p95Ms = Math.Round(sorted[(int)Math.Ceiling(sorted.Length * .95) - 1], 2),
            maxMs = Math.Round(sorted[^1], 2)
        };
    }
}
