using System.Windows.Threading;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed partial class PanelWindow
{
    private bool CanApplyCaptureRefresh => !_allowClose && (IsPanelOpen || _preparedFirstOpen) &&
        !_composing && _draggedCards is null && !_savingCardOrder && SelectionMatchesQuery;
    private bool CanRefreshCapturedCards => !_loading && CanApplyCaptureRefresh;

    internal void QueueCaptureRefresh(bool isNew = false)
    {
        if (_allowClose) return;
        if (!IsPanelOpen && !_preparedFirstOpen)
        {
            if (!isNew) return;
            _closedSearchTimer.Stop();
            if (_groupId is not null) SelectGroup(null);
            else _resetCollectionSelection = true;
            return;
        }
        _suggestionSourceVersion++;
        _capturesChanged = true;
        ScheduleCaptureRefresh();
    }

    private void ScheduleCaptureRefresh()
    {
        if (!_capturesChanged || _captureRefresh is not null || !CanRefreshCapturedCards) return;
        _captureRefresh = Dispatcher.InvokeAsync(() =>
        {
            _captureRefresh = null;
            if (!_capturesChanged || !CanRefreshCapturedCards) return;
            _capturesChanged = false;
            _reloadTask = ReloadFirstPageAsync(null, null, captureRefresh: true);
        }, DispatcherPriority.Background);
    }

    private void FinishCardLoad(int version)
    {
        if (version != _queryVersion) return;
        _loading = false;
        ScheduleCaptureRefresh();
    }

    private void ApplyCardPage(IReadOnlyList<ClipboardEntry> cards, int start, bool replace = false, bool switchingGroup = false)
    {
        _applyingSelection = true;
        try
        {
            if (switchingGroup && replace && start == 0 && _pageStart == 0 &&
                _items.Count is > 0 and <= 60 && cards.Count is > 0 and <= 60)
            {
                CardPageReconciler.RebindGroupPage(_items, cards);
                return;
            }
            replace |= start != _pageStart || _items.Count == 0 || Math.Abs(_items.Count - cards.Count) > 60;
            var reconciled = CardPageReconciler.Apply(_items, cards, replace);
            if (!ReferenceEquals(reconciled, _items))
            {
                _items = reconciled;
                _cards.ItemsSource = _items;
            }
        }
        finally { _applyingSelection = false; }
    }
}
