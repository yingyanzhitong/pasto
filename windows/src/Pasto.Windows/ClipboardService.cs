using System.Collections.Specialized;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Pasto.Core;
using ComDataObject = System.Runtime.InteropServices.ComTypes.IDataObject;

namespace Pasto.Windows;

internal readonly record struct ClipboardSource(string Name, uint ProcessId, IntPtr Window, string? Executable);

internal sealed class ClipboardWriteSupersededException : OperationCanceledException { }

internal sealed class ClipboardService
{
    private const string Marker = "Pasto.Windows.OwnWrite";
    internal const string ImageFormat = ClipboardRepository.StoredImageFormat;
    internal const int MaximumBytes = 64 * 1024 * 1024;
    private readonly Thread _thread;
    private readonly Func<byte[], BitmapSource> _decodeImage;
    private readonly TaskCompletionSource<Dispatcher> _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private HwndSource? _window;
    private CancellationTokenSource? _captureCancellation;
    private volatile WindowsPreferences _preferences = new();
    private volatile bool _stopping;
    private uint? _lastReadSequence;
    private long _writeRequest;
    internal event Action<ClipboardSnapshot, ClipboardSource>? Captured;
    internal event Action<string>? StatusChanged;

    internal void UpdatePreferences(WindowsPreferences preferences) => _preferences = preferences;

    internal ClipboardService(Func<byte[], BitmapSource>? decodeImage = null)
    {
        _decodeImage = decodeImage ?? DecodeTransferImage;
        _thread = new Thread(Run) { IsBackground = true, Name = "Pasto Clipboard STA" };
        _thread.SetApartmentState(ApartmentState.STA);
    }

    internal async Task StartAsync()
    {
        _thread.Start();
        await _ready.Task;
    }

    private void Run()
    {
        var oleReady = false;
        try
        {
            Marshal.ThrowExceptionForHR(OleInitialize(IntPtr.Zero));
            oleReady = true;
            var dispatcher = Dispatcher.CurrentDispatcher;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
            _window = new HwndSource(new HwndSourceParameters("Pasto Clipboard Listener")
            {
                ParentWindow = new IntPtr(-3), Width = 0, Height = 0, WindowStyle = 0
            });
            _window.AddHook(HandleMessage);
            if (!NativeMethods.AddClipboardFormatListener(_window.Handle))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            _ready.SetResult(dispatcher);
            Dispatcher.Run();
        }
        catch (Exception exception) { _ready.TrySetException(exception); }
        finally
        {
            _window?.Dispose();
            if (oleReady) OleUninitialize();
        }
    }

    private IntPtr HandleMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == NativeMethods.ClipboardUpdate && !_stopping && !IsCapturePaused())
        {
            _captureCancellation?.Cancel();
            _captureCancellation?.Dispose();
            _captureCancellation = new CancellationTokenSource();
            _ = ReadChangedAsync(NativeMethods.GetClipboardSequenceNumber(), _captureCancellation.Token);
        }
        return IntPtr.Zero;
    }

    private bool IsCapturePaused()
    {
        var preferences = _preferences;
        return preferences.CapturePaused && preferences.IsCapturePaused(DateTimeOffset.UtcNow);
    }

    private async Task ReadChangedAsync(uint sequence, CancellationToken cancellationToken)
    {
        var owner = NativeMethods.GetClipboardOwner();
        var foreground = NativeMethods.GetForegroundWindow();
        if (owner == IntPtr.Zero) owner = foreground;
        NativeMethods.GetWindowThreadProcessId(owner, out var sourceProcess);
        NativeMethods.GetWindowThreadProcessId(foreground, out var foregroundProcess);
        var iconWindow = foregroundProcess == sourceProcess ? foreground : owner;
        try
        {
            var path = sourceProcess != 0 ? ReadExecutablePath(sourceProcess) : null;
            for (var attempt = 0; attempt < 5; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (_stopping || IsCapturePaused() || sequence != NativeMethods.GetClipboardSequenceNumber()) return;
                if (_lastReadSequence == sequence) return;
                try
                {
                    var preferences = _preferences;
                    if (IsExcludedApplication(preferences, path)) return;
                    var snapshot = ReadClipboard(preferences);
                    if (!_stopping && sequence == NativeMethods.GetClipboardSequenceNumber())
                    {
                        _lastReadSequence = sequence;
                        if (snapshot is not null)
                        {
                            var source = new ClipboardSource(ReadSourceName(sourceProcess, path), sourceProcess, iconWindow, path);
                            if (!IsCapturePaused() && !IsExcludedApplication(_preferences, path))
                                Captured?.Invoke(snapshot, source);
                        }
                    }
                    return;
                }
                catch (COMException) when (attempt < 4) { await Task.Delay(20 * (attempt + 1), cancellationToken); }
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception exception) { StatusChanged?.Invoke("采集失败，后续复制会重试。" + exception.Message); }
    }

    private static bool IsExcludedApplication(WindowsPreferences preferences, string? path) =>
        path is not null && preferences.ExcludedApplications.Contains(path, StringComparer.OrdinalIgnoreCase);

    private static ClipboardSnapshot? ReadClipboard(WindowsPreferences preferences)
    {
        var data = Clipboard.GetDataObject();
        if (data is null || data.GetDataPresent(Marker, autoConvert: false)) return null;
        if (preferences.IgnorePrivateClipboard &&
            (data.GetDataPresent("ExcludeClipboardContentFromMonitorProcessing", autoConvert: false) ||
             data.GetDataPresent("org.nspasteboard.ConcealedType", autoConvert: false))) return null;
        if (preferences.IgnoreTransientClipboard &&
            (data.GetDataPresent("org.nspasteboard.TransientType", autoConvert: false) ||
             data.GetDataPresent("org.nspasteboard.AutoGeneratedType", autoConvert: false) ||
             data.GetDataPresent("de.petermaurer.TransientPasteboardType", autoConvert: false))) return null;
        var formats = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        var text = "";
        foreach (var format in new[] { DataFormats.UnicodeText, DataFormats.Html, DataFormats.Rtf })
        {
            if (!data.GetDataPresent(format)) continue;
            if (data.GetData(format) is not string value || value.Length > MaximumBytes / 2) continue;
            formats.Add(format, Encoding.UTF8.GetBytes(value));
            if (format == DataFormats.UnicodeText) text = value;
        }
        var kind = ClipboardEntry.ClassifyText(text);
        if (data.GetDataPresent(DataFormats.FileDrop) && data.GetData(DataFormats.FileDrop) is string[] paths)
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(paths);
            if (bytes.Length > MaximumBytes) throw new InvalidDataException("文件路径列表过大。");
            formats[DataFormats.FileDrop] = bytes;
            text = string.Join(Environment.NewLine, paths);
            kind = ClipboardKind.Files;
        }
        var queuedBytes = formats.Values.Sum(bytes => (long)bytes.Length);
        if (queuedBytes > MaximumBytes) throw new InvalidDataException("剪贴板内容超过 64 MiB。");
        BitmapSource? bitmap = null;
        if (data.GetDataPresent(DataFormats.Bitmap) && data.GetData(DataFormats.Bitmap) is BitmapSource image)
        {
            if ((long)image.PixelWidth * image.PixelHeight > 32_000_000)
                throw new InvalidDataException("图片超过 3200 万像素，已跳过。");
            var stride = ((long)image.PixelWidth * image.Format.BitsPerPixel + 31) / 32 * 4;
            queuedBytes += stride * image.PixelHeight;
            if (queuedBytes > ClipboardSnapshot.MaximumQueuedBytes)
                throw new InvalidDataException("图片像素数据过大，已跳过。");
            // Cache the full bitmap while the clipboard still owns this sequence, then detach it for the encoder.
            bitmap = new CachedBitmap(image, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            bitmap.Freeze();
            if (kind != ClipboardKind.Files)
            {
                kind = ClipboardKind.Image;
                if (text.Length == 0) text = $"图片 {image.PixelWidth} × {image.PixelHeight}";
            }
        }
        if (formats.Count == 0 && bitmap is null) return null;
        if (text.Length == 0) text = kind == ClipboardKind.Text ? ClipboardRepository.UnprojectedRichText : kind.ToString();
        return new ClipboardSnapshot(kind, text, formats, bitmap, queuedBytes);
    }

    internal static byte[] EncodeThumbnail(BitmapSource image)
    {
        var ratio = Math.Min(1, 360.0 / Math.Max(image.PixelWidth, image.PixelHeight));
        return EncodePng(new TransformedBitmap(image, new ScaleTransform(ratio, ratio)));
    }

    internal static byte[] EncodePng(BitmapSource image)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    internal async Task<uint> WriteAsync(IReadOnlyDictionary<string, byte[]> formats, Action? committed = null,
        uint? expectedClipboardSequence = null)
    {
        var request = Interlocked.Increment(ref _writeRequest);
        var create = await PrepareTransferAsync(formats, _decodeImage, CancellationToken.None).ConfigureAwait(false);
        return await WritePreparedAsync(request, create, committed: committed,
            expectedClipboardSequence: expectedClipboardSequence).ConfigureAwait(false);
    }

    internal async Task<uint> WriteEntriesAsync(ClipboardRepository repository, IReadOnlyList<ClipboardEntry> entries,
        bool plainText, StackPasteObservation? observation = null, Action? committed = null,
        CancellationToken cancellationToken = default, uint? expectedClipboardSequence = null)
    {
        var token = observation?.Token ?? cancellationToken;
        token.ThrowIfCancellationRequested();
        var request = Interlocked.Increment(ref _writeRequest);
        var formats = await ReadTransferAsync(repository, entries, plainText, token).ConfigureAwait(false);
        var create = await PrepareTransferAsync(formats, _decodeImage, token).ConfigureAwait(false);
        return await WritePreparedAsync(request, create, observation, committed, token, expectedClipboardSequence).ConfigureAwait(false);
    }

    private async Task<uint> WritePreparedAsync(long request, Func<DataObject> create,
        StackPasteObservation? observation = null, Action? committed = null, CancellationToken token = default,
        uint? expectedClipboardSequence = null)
    {
        var dispatcher = await _ready.Task.WaitAsync(token).ConfigureAwait(false);
        return await dispatcher.InvokeAsync(() => WriteDataAsync(request, create(), observation, committed, token,
            expectedClipboardSequence), DispatcherPriority.Normal, token)
            .Task.Unwrap().ConfigureAwait(false);
    }

    internal async Task PersistStackPasteAsync(StackPasteObservation observation)
    {
        observation.Disarm();
        if (observation.Transfer is not { } transfer) return;
        var dispatcher = await _ready.Task.ConfigureAwait(false);
        await dispatcher.InvokeAsync(async () =>
        {
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    if (Clipboard.IsCurrent(transfer)) Clipboard.Flush();
                    return;
                }
                catch (COMException) when (attempt < 4) { await Task.Delay(20 * (attempt + 1)); }
            }
        }).Task.Unwrap().ConfigureAwait(false);
    }

    internal static async Task<DataObject> PrepareDragEntriesAsync(ClipboardRepository repository, IReadOnlyList<ClipboardEntry> entries,
        bool plainText, CancellationToken cancellationToken)
    {
        var formats = await ReadTransferAsync(repository, entries, plainText, cancellationToken).ConfigureAwait(false);
        var create = await PrepareTransferAsync(formats, DecodeTransferImage, cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        var result = new TaskCompletionSource<DataObject>(TaskCreationOptions.RunContinuationsAsynchronously);
        // An OLE clipboard owner can block the capture STA. The drag must not wait on that STA.
        var worker = new Thread(() =>
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                result.SetResult(create());
            }
            catch (OperationCanceledException) { result.SetCanceled(cancellationToken); }
            catch (Exception error) { result.SetException(error); }
        }) { IsBackground = true, Name = "Pasto drag formats" };
        worker.SetApartmentState(ApartmentState.STA);
        worker.Start();
        return await result.Task.ConfigureAwait(false);
    }

    private static async Task<IReadOnlyDictionary<string, byte[]>> ReadTransferAsync(ClipboardRepository repository,
        IReadOnlyList<ClipboardEntry> entries, bool plainText, CancellationToken cancellationToken)
    {
        if (entries.Count == 1)
        {
            var entry = entries[0];
            var projectText = plainText && entry.Kind is (ClipboardKind.Text or ClipboardKind.Link or ClipboardKind.Color);
            var formats = await repository.ReadTransferFormatsAsync(entry.Id, projectText ? DataFormats.UnicodeText : null,
                cancellationToken).ConfigureAwait(false);
            if (formats.Count == 0)
                throw new InvalidDataException(projectText ? "此记录没有可用的纯文本。" : "记录内容不存在。");
            return formats;
        }
        var textSelection = entries.Any(entry => entry.Kind is ClipboardKind.Text or ClipboardKind.Link or ClipboardKind.Color);
        var allowed = textSelection ? new HashSet<string>(StringComparer.Ordinal) { DataFormats.UnicodeText }
            : new HashSet<string>(StringComparer.Ordinal) { DataFormats.FileDrop, ImageFormat };
        if (textSelection && !plainText) allowed.Add(DataFormats.Rtf);
        var batch = await repository.ReadSelectionFormatsAsync(entries.Select(entry => entry.Id).ToArray(),
            allowed, MaximumBytes, cancellationToken).ConfigureAwait(false);
        return await Task.Run(() => ClipboardSelectionFormats.Combine(batch, textSelection, plainText), cancellationToken)
            .ConfigureAwait(false);
    }

    private static Task<Func<DataObject>> PrepareTransferAsync(IReadOnlyDictionary<string, byte[]> formats,
        Func<byte[], BitmapSource> decodeImage, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (formats.ContainsKey(ImageFormat) || formats.Values.Any(bytes => bytes.Length > 128 * 1024))
            return Task.Run(() => PrepareTransfer(formats, decodeImage), token);
        return Task.FromResult(PrepareTransfer(formats, decodeImage));
    }

    private static Func<DataObject> PrepareTransfer(IReadOnlyDictionary<string, byte[]> formats, Func<byte[], BitmapSource> decodeImage)
    {
        var prepared = new List<Action<DataObject>>(formats.Count);
        foreach (var pair in formats)
        {
            if (pair.Key == ImageFormat)
            {
                var image = decodeImage(pair.Value);
                prepared.Add(data => data.SetImage(image));
            }
            else if (pair.Key == DataFormats.FileDrop)
            {
                var collection = new StringCollection();
                collection.AddRange(JsonSerializer.Deserialize<string[]>(pair.Value) ?? []);
                prepared.Add(data => data.SetFileDropList(collection));
            }
            else if (pair.Key == DataFormats.UnicodeText || pair.Key == DataFormats.Html || pair.Key == DataFormats.Rtf)
            {
                var text = Encoding.UTF8.GetString(pair.Value);
                prepared.Add(data => data.SetData(pair.Key, text));
            }
        }
        return () =>
        {
            var data = new DataObject();
            foreach (var set in prepared) set(data);
            return data;
        };
    }

    internal static BitmapSource DecodeTransferImage(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes, writable: false);
        var image = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        image.Freeze();
        return image;
    }

    private async Task<uint> WriteDataAsync(long request, DataObject data, StackPasteObservation? observation, Action? committed,
        CancellationToken token, uint? expectedClipboardSequence)
    {
        data.SetData(Marker, "1");
        var transfer = observation?.Observe(data) ?? data;
        if (expectedClipboardSequence is uint expected)
        {
            // WPF's default retry sleeps on this STA and can keep a canceled paste alive.
            await ClipboardBusyRetry.RunAsync(() =>
            {
                if (_stopping || request != Volatile.Read(ref _writeRequest) ||
                    NativeMethods.GetClipboardSequenceNumber() != expected) throw new ClipboardWriteSupersededException();
                return OleSetClipboard(transfer);
            }, token);
            await ClipboardBusyRetry.RunAsync(() =>
            {
                if (_stopping || request != Volatile.Read(ref _writeRequest)) throw new ClipboardWriteSupersededException();
                var current = OleIsCurrentClipboard(transfer);
                if (current == 1) throw new ClipboardWriteSupersededException();
                return current < 0 ? current : OleFlushClipboard();
            }, token);
            var sequence = NativeMethods.GetClipboardSequenceNumber();
            committed?.Invoke();
            return sequence;
        }
        for (var attempt = 0; ; attempt++)
        {
            token.ThrowIfCancellationRequested();
            if (_stopping || request != Volatile.Read(ref _writeRequest)) throw new ClipboardWriteSupersededException();
            try
            {
                Clipboard.SetDataObject(transfer, copy: observation is null);
            }
            catch (COMException) when (attempt < 4)
            {
                await Task.Delay(20 * (attempt + 1), token);
                continue;
            }
            var sequence = NativeMethods.GetClipboardSequenceNumber();
            committed?.Invoke();
            return sequence;
        }
    }

    [DllImport("ole32.dll")]
    private static extern int OleInitialize(IntPtr reserved);
    [DllImport("ole32.dll")]
    private static extern void OleUninitialize();
    [DllImport("ole32.dll")]
    private static extern int OleSetClipboard([MarshalAs(UnmanagedType.Interface)] ComDataObject data);
    [DllImport("ole32.dll")]
    private static extern int OleIsCurrentClipboard([MarshalAs(UnmanagedType.Interface)] ComDataObject data);
    [DllImport("ole32.dll")]
    private static extern int OleFlushClipboard();

    internal async Task StopAsync()
    {
        _stopping = true;
        if (!_ready.Task.IsCompletedSuccessfully) return;
        var dispatcher = await _ready.Task;
        var stopped = dispatcher.InvokeAsync(() =>
        {
            _captureCancellation?.Cancel();
            _captureCancellation?.Dispose();
            if (_window is not null)
            {
                NativeMethods.RemoveClipboardFormatListener(_window.Handle);
            }
        }).Task;
        // A delayed-rendering clipboard provider can block OLE. Keep application exit bounded.
        if (await Task.WhenAny(stopped, Task.Delay(3000)) != stopped) return;
        await stopped;
        await Task.Run(() =>
        {
            dispatcher.BeginInvokeShutdown(DispatcherPriority.Background);
            _thread.Join(TimeSpan.FromSeconds(3));
        });
    }

    private static string ReadSourceName(uint processId, string? path)
    {
        if (processId == 0) return "未知应用";
        try
        {
            var name = path is null ? null : Path.GetFileNameWithoutExtension(path);
            if (string.IsNullOrEmpty(name))
            {
                using var process = Process.GetProcessById((int)processId);
                name = process.ProcessName;
            }
            // A remote desktop clipboard bridge can identify its own process, but not the app on the other computer.
            return name.Equals("rdpclip", StringComparison.OrdinalIgnoreCase) ? "未知应用" : name;
        }
        catch (ArgumentException) { return "未知应用"; }
        catch (InvalidOperationException) { return "未知应用"; }
        catch (System.ComponentModel.Win32Exception) { return "未知应用"; }
    }

    internal static byte[]? ReadSourceIcon(ClipboardSource source)
    {
        try
        {
            var windowIcon = GetWindowIcon(source.Window, source.ProcessId);
            using var executableIcon = windowIcon == IntPtr.Zero && source.Executable is not null
                ? System.Drawing.Icon.ExtractAssociatedIcon(source.Executable) : null;
            var icon = windowIcon != IntPtr.Zero ? windowIcon : executableIcon?.Handle ?? IntPtr.Zero;
            if (icon == IntPtr.Zero) return null;
            return EncodePng(Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()));
        }
        catch (System.ComponentModel.Win32Exception) { return null; }
        catch (InvalidOperationException) { return null; }
        catch (ArgumentException) { return null; }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (NotSupportedException) { return null; }
        catch (COMException) { return null; }
    }

    private static string? ReadExecutablePath(uint processId)
    {
        const uint queryLimitedInformation = 0x1000;
        using var process = NativeMethods.OpenProcess(queryLimitedInformation, false, processId);
        if (process.IsInvalid) return null;
        var path = new StringBuilder(512);
        var length = (uint)path.Capacity;
        if (NativeMethods.QueryFullProcessImageName(process, 0, path, ref length)) return path.ToString();
        const int insufficientBuffer = 122;
        if (Marshal.GetLastPInvokeError() != insufficientBuffer) return null;
        path = new StringBuilder(32768);
        length = (uint)path.Capacity;
        return NativeMethods.QueryFullProcessImageName(process, 0, path, ref length)
            ? path.ToString() : null;
    }

    private static IntPtr GetWindowIcon(IntPtr window, uint processId)
    {
        if (window == IntPtr.Zero || processId == 0) return IntPtr.Zero;
        NativeMethods.GetWindowThreadProcessId(window, out var actualProcess);
        if (actualProcess != processId) return IntPtr.Zero;
        const uint getIcon = 0x007F;
        const uint blockAndAbortIfHung = 0x0003;
        const int iconWaitMilliseconds = 35;
        const int windowClassLargeIcon = -14;
        const int windowClassSmallIcon = -34;
        var started = Stopwatch.GetTimestamp();
        var sent = NativeMethods.SendMessageTimeout(window, getIcon, new IntPtr(1), IntPtr.Zero,
            blockAndAbortIfHung, iconWaitMilliseconds, out var icon);
        if (sent != IntPtr.Zero)
        {
            if (icon != IntPtr.Zero) return icon;
            var remaining = iconWaitMilliseconds - (int)Math.Ceiling(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            if (remaining > 0 && NativeMethods.SendMessageTimeout(window, getIcon, IntPtr.Zero, IntPtr.Zero,
                blockAndAbortIfHung, (uint)remaining, out icon) != IntPtr.Zero && icon != IntPtr.Zero)
                return icon;
        }
        var classIcon = NativeMethods.GetClassLongPtr(window, windowClassLargeIcon);
        return classIcon != IntPtr.Zero ? classIcon : NativeMethods.GetClassLongPtr(window, windowClassSmallIcon);
    }
}
