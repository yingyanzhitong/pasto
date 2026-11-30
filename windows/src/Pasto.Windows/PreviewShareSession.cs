using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Pasto.Core;
using global::Windows.ApplicationModel.DataTransfer;

namespace Pasto.Windows;

internal sealed class PreviewShareSession
{
    [ComImport]
    [Guid("3A3DCD6C-3EAB-43DC-BCDE-45671CE800C8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDataTransferManagerInterop
    {
        IntPtr GetForWindow(IntPtr window, [In] ref Guid interfaceId);
        void ShowShareUIForWindow(IntPtr window);
    }

    private readonly Window _owner;
    private readonly ClipboardRepository _repository;
    private readonly Action<string> _report;
    private IDataTransferManagerInterop? _interop;
    private DataTransferManager? _manager;
    private Func<DataPackage, Task<bool>>? _pending;
    private int _generation;

    internal PreviewShareSession(Window owner, ClipboardRepository repository, Action<string> report)
    {
        _owner = owner;
        _repository = repository;
        _report = report;
        owner.Activated += (_, _) => IsShowing = false;
        owner.Closed += (_, _) =>
        {
            Reset();
            if (_manager is not null) _manager.DataRequested -= DataRequested;
            _manager = null;
            _interop = null;
        };
    }

    internal bool IsShowing { get; private set; }

    internal void Show(ClipboardEntry entry)
    {
        if (PreviewShareContent.HasShareFormat(entry))
            Show(data => PreviewShareContent.FillAsync(_repository, entry, data));
    }

    internal void ShowSelection(PreviewTextShare selection)
    {
        if (selection.Text.Length > 0)
            Show(data => Task.FromResult(PreviewShareContent.FillSelection(selection, data)));
    }

    private void Show(Func<DataPackage, Task<bool>> fill)
    {
        if (IsShowing) return;
        var window = new WindowInteropHelper(_owner).Handle;
        if (window == IntPtr.Zero) return;
        try
        {
            _interop ??= DataTransferManager.As<IDataTransferManagerInterop>();
            if (_manager is null)
            {
                var id = new Guid("A5CAEE9B-8708-49D1-8D36-67D25A8DA00C");
                var pointer = _interop.GetForWindow(window, ref id);
                try { _manager = global::WinRT.MarshalInterface<DataTransferManager>.FromAbi(pointer); }
                finally { if (pointer != IntPtr.Zero) Marshal.Release(pointer); }
                _manager.DataRequested += DataRequested;
            }
            _generation++;
            _pending = fill;
            IsShowing = true;
            _interop.ShowShareUIForWindow(window);
        }
        catch (Exception error) when (error is COMException or NotSupportedException or InvalidOperationException or InvalidCastException)
        {
            Reset();
            _report("当前系统无法打开分享面板。");
        }
    }

    internal void Reset()
    {
        _generation++;
        _pending = null;
        IsShowing = false;
    }

    private async void DataRequested(DataTransferManager sender, DataRequestedEventArgs args)
    {
        var generation = Volatile.Read(ref _generation);
        var request = args.Request;
        var deferral = request.GetDeferral();
        try { await _owner.Dispatcher.InvokeAsync(() => SupplyAsync(request, generation)).Task.Unwrap(); }
        catch (Exception error) when (error is COMException or OperationCanceledException) { End(generation); }
        finally
        {
            try { deferral.Complete(); }
            catch (COMException) { End(generation); }
        }
    }

    private async Task SupplyAsync(DataRequest request, int generation)
    {
        try
        {
            if (generation != _generation || _pending is not { } fill)
            {
                request.FailWithDisplayText("没有可分享的内容。");
                return;
            }
            _pending = null;
            var data = request.Data;
            data.ShareCanceled += (_, _) => End(generation);
            data.ShareCompleted += (_, _) => End(generation);
            if (await fill(data) && generation == _generation) return;
            request.FailWithDisplayText("分享内容已不可用。");
        }
        catch (Exception error) when (error is COMException or IOException or UnauthorizedAccessException or
            ArgumentException or InvalidOperationException or NotSupportedException or Microsoft.Data.Sqlite.SqliteException)
        {
            request.FailWithDisplayText("无法读取分享内容。");
        }
        End(generation);
    }

    private void End(int generation) => _owner.Dispatcher.BeginInvoke((Action)(() =>
    {
        if (_generation == generation) IsShowing = false;
    }));
}
