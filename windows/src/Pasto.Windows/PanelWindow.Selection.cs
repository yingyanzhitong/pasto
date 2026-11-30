using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed class ClipboardCardList : ListBox
{
    internal void ApplySelection(IEnumerable<CardSlot> selection) => SetSelectedItems(selection);
}

internal sealed partial class PanelWindow
{
    private List<CardSlot> _selectedCards = [];
    private readonly Dictionary<long, int> _detachedSelection = [];
    private IReadOnlyDictionary<long, int>? _retainedPositions;
    private CardSlot? _selectionAnchor;
    private readonly DispatcherTimer _cardPressTimer = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(450) };
    private (CardSlot Slot, int Gesture, int Query)? _pendingCardPress;
    private bool _applyingSelection;
    private bool _resetCollectionSelection = true;
    private int _selectionGesture;
    private int _pendingSelectionGesture;
    private Task<bool>? _pendingSelection;
    private int _completeResultsVersion;
    private Task<bool>? _completeResultsTask;
    private Task _loadingMoreTask = Task.CompletedTask;

    private CardSlot? PrimarySelectedCard => _selectedCards.LastOrDefault();

    private void DeferSelectedCardPress(CardSlot slot)
    {
        _pendingCardPress = (slot, ++_selectionGesture, _queryVersion);
        _cardPressTimer.Start();
    }

    private void CancelSelectedCardPress()
    {
        _cardPressTimer.Stop();
        _pendingCardPress = null;
    }

    private void CompleteSelectedCardPress()
    {
        var press = _pendingCardPress;
        CancelSelectedCardPress();
        if (press is { } pending && IsPanelOpen && SelectionMatchesQuery &&
            pending.Gesture == _selectionGesture && pending.Query == _queryVersion &&
            _itemIds.Contains(pending.Slot.Entry.Id) && _selectedCards.Contains(pending.Slot))
            SelectCard(pending.Slot, ModifierKeys.None, newGesture: false);
    }

    private void SyncCardSelection(object sender, SelectionChangedEventArgs args)
    {
        if (_applyingSelection || !ReferenceEquals(args.OriginalSource, _cards)) return;
        foreach (var removed in args.RemovedItems.OfType<CardSlot>()) _selectedCards.Remove(removed);
        _selectedCards.AddRange(args.AddedItems.OfType<CardSlot>());
        _selectionAnchor = PrimarySelectedCard;
        if (_detachedSelection.Count != 0) IndexDetachedSelection();
        UpdateCardPreviewSelection();
    }

    private void ApplyCardSelection(IEnumerable<CardSlot> selected, CardSlot? anchor)
    {
        _selectedCards = selected.ToList();
        _selectionAnchor = anchor;
        IndexDetachedSelection();
        ApplyVisibleCardSelection();
        UpdateCardPreviewSelection();
    }

    private void IndexDetachedSelection()
    {
        _detachedSelection.Clear();
        for (var index = 0; index < _selectedCards.Count; index++)
        {
            var id = _selectedCards[index].Entry.Id;
            if (!_itemIds.Contains(id)) _detachedSelection.Add(id, index);
        }
        if (_detachedSelection.Count == 0) _retainedPositions = null;
    }

    private void ApplyVisibleCardSelection()
    {
        _applyingSelection = true;
        try
        {
            if (_selectedCards.Count == 0) _cards.UnselectAll();
            else if (_selectedCards.Count == _items.Count && _detachedSelection.Count == 0) _cards.SelectAll();
            else _cards.ApplySelection(_selectedCards.Where(slot => _itemIds.Contains(slot.Entry.Id)));
        }
        finally { _applyingSelection = false; }
    }

    private void SelectCard(CardSlot slot, ModifierKeys modifiers, bool newGesture = true)
    {
        if (newGesture) _selectionGesture++;
        if ((modifiers & ModifierKeys.Shift) != 0)
        {
            var anchor = _selectionAnchor;
            var from = anchor is null ? -1 : _items.IndexOf(anchor);
            var to = _items.IndexOf(slot);
            if (anchor is not null && from < 0 && to >= 0)
            {
                _ = SelectRangeAfterLoadingAsync(anchor, slot, modifiers);
                return;
            }
            if (from < 0 || to < 0) return;
            var first = Math.Min(from, to);
            var last = Math.Max(from, to);
            var indexByCard = _items.Select((card, index) => (card, index)).ToDictionary(pair => pair.card, pair => pair.index);
            var kept = new List<CardSlot>();
            var run = new List<CardSlot>();
            var previous = -2;
            var intersects = false;
            foreach (var card in _selectedCards)
            {
                if (!indexByCard.TryGetValue(card, out var index) &&
                    _retainedPositions?.TryGetValue(card.Entry.Id, out index) != true)
                {
                    if (!intersects) kept.AddRange(run);
                    run.Clear();
                    kept.Add(card);
                    intersects = false;
                    previous = -2;
                    continue;
                }
                if (Math.Abs(index - previous) != 1)
                {
                    if (!intersects) kept.AddRange(run);
                    run.Clear();
                    intersects = false;
                }
                run.Add(card);
                intersects |= index >= first && index <= last;
                previous = index;
            }
            if (!intersects) kept.AddRange(run);
            for (var position = from; ; position += from <= to ? 1 : -1)
            {
                kept.Add(_items[position]);
                if (position == to) break;
            }
            ApplyCardSelection(kept, anchor);
        }
        else if ((modifiers & ModifierKeys.Control) != 0)
        {
            var selected = new List<CardSlot>(_selectedCards);
            if (selected.Contains(slot))
            {
                if (selected.Count == 1) return;
                selected.Remove(slot);
            }
            else selected.Add(slot);
            ApplyCardSelection(selected, selected.LastOrDefault());
        }
        else ApplyCardSelection([slot], slot);
    }

    private void RestoreCardSelection(IReadOnlyList<ClipboardEntry> previous, long? anchorId, bool resetToFirst,
        IReadOnlyDictionary<long, int>? retainedPositions = null)
    {
        if (resetToFirst || previous.Count == 0)
        {
            var first = resetToFirst ? _items.FirstOrDefault() : null;
            ApplyCardSelection(first is null ? [] : [first], first);
            return;
        }
        _retainedPositions = retainedPositions;
        var cards = _items.ToDictionary(slot => slot.Entry.Id);
        var retained = new List<CardSlot>();
        foreach (var entry in previous)
        {
            if (cards.TryGetValue(entry.Id, out var realized)) retained.Add(realized);
            else if (retainedPositions?.ContainsKey(entry.Id) == true) retained.Add(new CardSlot(entry));
        }
        var anchor = retained.FirstOrDefault(slot => slot.Entry.Id == anchorId) ?? retained.LastOrDefault();
        ApplyCardSelection(retained, anchor);
    }

    private bool AttachSelectedCard(CardSlot slot)
    {
        if (!_detachedSelection.Remove(slot.Entry.Id, out var index)) return false;
        if (ReferenceEquals(_selectionAnchor, _selectedCards[index])) _selectionAnchor = slot;
        _selectedCards[index] = slot;
        if (_detachedSelection.Count == 0) _retainedPositions = null;
        return true;
    }

    private async Task<bool> EnsureCardLoadedAsync(long id)
    {
        var gesture = _selectionGesture;
        var version = _queryVersion;
        if (!_itemIds.Contains(id) && _pageStart > 0)
            return await EnsureCompleteResultsAsync() && gesture == _selectionGesture && version == _queryVersion && _itemIds.Contains(id);
        while (!_itemIds.Contains(id) && _hasMore && IsPanelOpen && SelectionMatchesQuery)
        {
            var offset = _offset;
            await LoadMoreAsync();
            if (gesture != _selectionGesture || version != _queryVersion || offset == _offset) return false;
        }
        return IsPanelOpen && SelectionMatchesQuery && _itemIds.Contains(id);
    }

    private async Task SelectRangeAfterLoadingAsync(CardSlot anchor, CardSlot target, ModifierKeys modifiers)
    {
        if (await EnsureCardLoadedAsync(anchor.Entry.Id) && _items.Contains(target)) SelectCard(target, modifiers);
    }

    private Task<bool>? PendingCardSelection =>
        _pendingSelectionGesture == _selectionGesture ? _pendingSelection : null;

    private void SelectRelativeCard(int direction, ModifierKeys modifiers)
    {
        // Preserve input order while a page is loading. In-page moves still finish synchronously.
        var previous = PendingCardSelection is { IsCompleted: false } pending ? pending : null;
        if (previous is null) _selectionGesture++;
        _pendingSelection = SelectRelativeCardAsync(direction, modifiers, previous, _selectionGesture, _queryVersion);
        _pendingSelectionGesture = _selectionGesture;
    }

    private async Task<bool> SelectRelativeCardAsync(int direction, ModifierKeys modifiers, Task<bool>? previous,
        int gesture, int version)
    {
        bool StillCurrent() => gesture == _selectionGesture && version == _queryVersion && IsPanelOpen && SelectionMatchesQuery;
        if ((previous is not null && !await previous) || !StillCurrent()) return false;
        var selectedId = PrimarySelectedCard?.Entry.Id;
        if (selectedId is long id && !await EnsureCardLoadedAsync(id)) return false;
        while (StillCurrent())
        {
            if (selectedId != PrimarySelectedCard?.Entry.Id) return false;
            var current = selectedId is null ? -1 : _items.IndexOf(PrimarySelectedCard!);
            var next = current + direction;
            if (next >= 0 && next < _items.Count)
            {
                FocusCard(next, modifiers, animated: true);
                return true;
            }
            var earlier = next < 0 && current >= 0 && _pageStart > 0;
            if (!earlier && (next != _items.Count || !_hasMore)) return true;
            var start = _pageStart;
            var offset = _offset;
            var count = _items.Count;
            var loadingPage = LoadPageAsync(earlier);
            if (_cardPageProgress is { } progress && progress.Version == version && progress.Earlier == earlier && !loadingPage.IsCompleted)
                await progress.WaitForBatch();
            else await loadingPage;
            if (start == _pageStart && offset == _offset && count == _items.Count) return false;
        }
        return false;
    }

    private Task<bool> EnsureCompleteResultsAsync()
    {
        if (!SelectionMatchesQuery || !IsPanelOpen) return Task.FromResult(false);
        if (_pageStart == 0 && !_hasMore) return Task.FromResult(true);
        if (_completeResultsVersion == _queryVersion && _completeResultsTask is { IsCompleted: false } pending) return pending;
        _completeResultsVersion = _queryVersion;
        return _completeResultsTask = LoadCompleteResultsAsync(_queryVersion);
    }

    private async Task<bool> LoadCompleteResultsAsync(int version)
    {
        if (_loading) await (_reloadTask.IsCompleted ? _loadingMoreTask : _reloadTask);
        if (version != _queryVersion || !SelectionMatchesQuery || !IsPanelOpen || _loading) return false;
        if (_pageStart == 0 && !_hasMore) return true;
        _loading = true;
        var colorVersion = _groupColorVersion;
        try
        {
            var result = await _repository.ReadCompletePageAsync(_appliedScope,
                _queryCancellation?.Token ?? default);
            if (version != _queryVersion || !SelectionMatchesQuery || !IsPanelOpen) return false;
            var selected = SelectedEntries();
            var anchor = _selectionAnchor?.Entry.Id;
            var preserveFocus = _cards.IsKeyboardFocusWithin;
            var scrollOffset = (GetCardScroller()?.HorizontalOffset ?? 0) + _pageStart * CardColumnStep();
            var existing = _items.ToDictionary(slot => slot.Entry.Id);
            var slots = new List<CardSlot>(result.Items.Count);
            foreach (var item in result.Items)
            {
                var entry = ResolveGroupColor(item, colorVersion);
                if (existing.TryGetValue(entry.Id, out var slot)) slot.Entry = entry;
                else slot = new CardSlot(entry);
                slots.Add(slot);
            }
            _items = new(slots);
            _itemIds = result.Items.Select(item => item.Id).ToHashSet();
            _cards.ItemsSource = _items;
            SetCardPageStart(0);
            _offset = result.Items.Count;
            _hasMore = false;
            RestoreCardSelection(selected, anchor, resetToFirst: false);
            if (scrollOffset > 0) GetCardScroller()?.ScrollToHorizontalOffset(scrollOffset);
            if (preserveFocus && !_cards.IsKeyboardFocusWithin) _cards.Focus();
            return true;
        }
        catch (OperationCanceledException) { return false; }
        catch (Exception error)
        {
            if (version == _queryVersion) SetStatus("加载失败。" + error.Message);
            return false;
        }
        finally { FinishCardLoad(version); }
    }

    private void BeginSelectAllCards()
    {
        _pendingSelection = SelectAllCardsAsync();
        _pendingSelectionGesture = _selectionGesture;
    }

    private void DeselectAllCards()
    {
        _selectionGesture++;
        ApplyCardSelection([], null);
    }

    private async Task<bool> SelectAllCardsAsync()
    {
        var gesture = ++_selectionGesture;
        var version = _queryVersion;
        if (!SelectionMatchesQuery || !IsPanelOpen) return false;
        ApplyCardSelection(_items, _items.LastOrDefault());
        if (!await EnsureCompleteResultsAsync() || gesture != _selectionGesture || version != _queryVersion ||
            !IsPanelOpen || !SelectionMatchesQuery) return false;
        if (_selectedCards.Count != _items.Count) ApplyCardSelection(_items, _items.LastOrDefault());
        return true;
    }

    private async Task<bool> SelectBoundaryCardAsync(bool last, ModifierKeys modifiers)
    {
        var gesture = ++_selectionGesture;
        var version = _queryVersion;
        if (!SelectionMatchesQuery || !IsPanelOpen) return false;
        var extending = modifiers == ModifierKeys.Shift;
        if (extending && _selectionAnchor is null) return false;
        if (!last && !extending && _pageStart > 0)
        {
            _resetCollectionSelection = true;
            await ReloadAsync();
            return IsPanelOpen && SelectionMatchesQuery && _pageStart == 0;
        }
        if (last && !extending && _hasMore)
        {
            var tail = SelectTailAsync(gesture, version);
            _loadingMoreTask = tail;
            return await tail;
        }
        var needsAllPages = extending && (last || _pageStart > 0 || !_itemIds.Contains(_selectionAnchor!.Entry.Id));
        if (needsAllPages && (!await EnsureCompleteResultsAsync() || gesture != _selectionGesture ||
            version != _queryVersion || !IsPanelOpen || !SelectionMatchesQuery)) return false;
        if (_items.Count == 0) return false;
        FocusCard(last ? _items.Count - 1 : 0, modifiers, animated: false);
        return true;
    }

    private async Task<bool> SelectTailAsync(int gesture, int version)
    {
        if (_loading) await (_reloadTask.IsCompleted ? _loadingMoreTask : _reloadTask);
        bool StillCurrent() => gesture == _selectionGesture && version == _queryVersion && IsPanelOpen && SelectionMatchesQuery;
        if (!StillCurrent() || _loading) return false;
        if (!_hasMore)
        {
            if (_items.Count == 0) return false;
            FocusCard(_items.Count - 1, ModifierKeys.None, animated: false);
            return true;
        }

        _loading = true;
        var colorVersion = _groupColorVersion;
        try
        {
            var position = await _repository.ReadEndPageAsync(_appliedScope, _queryCancellation?.Token ?? default);
            if (!StillCurrent() || position is not { Page.Items.Count: > 0 } end) return false;

            CloseCardPreview();
            ApplyCardPage(ResolveGroupColors(end.Page.Items, colorVersion), end.StartOffset);
            _appliedFirstPage = end.Page;
            _itemIds = end.Page.Items.Select(card => card.Id).ToHashSet();
            SetCardPageStart(end.StartOffset);
            _offset = end.StartOffset + end.Page.Items.Count;
            _hasMore = end.Page.HasMore;
            FocusCard(_items.Count - 1, ModifierKeys.None, animated: false);
            return true;
        }
        catch (OperationCanceledException) { return false; }
        catch (Exception error)
        {
            if (StillCurrent()) SetStatus("读取末页失败。" + error.Message);
            return false;
        }
        finally { FinishCardLoad(version); }
    }

    private IReadOnlyList<ClipboardEntry> SelectedEntries() => _selectedCards.Select(card => card.Entry).ToArray();
}
