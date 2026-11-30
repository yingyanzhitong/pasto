using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed partial class PanelWindow
{
    private const string TabDragFormat = "Pasto.Windows.Tab";
    private const string CardDragFormat = "Pasto.Windows.Card";
    private const double CardDropSideMargin = 24;
    private (FrameworkElement Source, Point Origin, long? TabId, CardSlot? Card)? _dragStart;
    private long? _draggedTab;
    private long? _draggedGroup;
    private IReadOnlyList<ClipboardEntry>? _draggedCards;
    private bool _droppedInternally;
    private bool _savingCardOrder;
    private ClipboardDragData? _externalDrag;
    private Button? _dropTab;
    private DragPreviewWindow? _dragPreview;

    public static readonly DependencyProperty IsTabDropTargetProperty = DependencyProperty.RegisterAttached(
        "IsTabDropTarget", typeof(bool), typeof(PanelWindow), new PropertyMetadata(false));

    public static bool GetIsTabDropTarget(DependencyObject target) => (bool)target.GetValue(IsTabDropTargetProperty);
    public static void SetIsTabDropTarget(DependencyObject target, bool value) => target.SetValue(IsTabDropTargetProperty, value);

    private void ConfigureDragTab(Button tab, long id)
    {
        tab.AllowDrop = true;
        tab.PreviewMouseLeftButtonDown += (_, args) => _dragStart = (tab, args.GetPosition(this), id, null);
        tab.PreviewMouseMove += StartInternalDrag;
        tab.PreviewDragOver += (_, args) =>
        {
            args.Effects = TabDropEffect(args.Data, id);
            SetDropTab(args.Effects == DragDropEffects.None ? null : tab);
            args.Handled = true;
        };
        tab.PreviewDragLeave += (_, _) =>
        {
            if (ReferenceEquals(_dropTab, tab)) SetDropTab(null);
        };
        tab.PreviewDrop += async (_, args) =>
        {
            args.Effects = TabDropEffect(args.Data, id);
            args.Handled = true;
            SetDropTab(null);
            _droppedInternally = args.Effects != DragDropEffects.None;
            if (args.Effects == DragDropEffects.Move && _draggedTab is long source)
                await MoveDisplayedTabAsync(source, id);
            else if (args.Effects == DragDropEffects.Copy && _draggedCards is { } cards)
                await DropCardsOnTabAsync(cards, id);
        };
    }

    private DragDropEffects TabDropEffect(IDataObject data, long target)
    {
        if (_groupMutation || _groupEditor is not null || !IsPanelOpen) return DragDropEffects.None;
        if (_draggedTab is long tab && tab != target && data.GetDataPresent(TabDragFormat, autoConvert: false))
            return DragDropEffects.Move;
        if (_draggedCards is not null && data.GetDataPresent(CardDragFormat, autoConvert: false))
            return DragDropEffects.Copy;
        return DragDropEffects.None;
    }

    private void ConfigureCardReordering()
    {
        CardDropArea.AllowDrop = true;
        CardDropArea.PreviewDragOver += (_, args) =>
        {
            var point = args.GetPosition(_cards);
            if (!IsCardDropArea(point)) return;
            args.Effects = CanReorderCards(args.Data) && GetCardDropTarget(args, point) is not null
                ? DragDropEffects.Move : DragDropEffects.None;
            args.Handled = true;
        };
        CardDropArea.PreviewDrop += async (_, args) =>
        {
            var point = args.GetPosition(_cards);
            if (!IsCardDropArea(point)) return;
            args.Effects = DragDropEffects.None;
            args.Handled = true;
            if (!CanReorderCards(args.Data) || _draggedGroup is not long group || _draggedCards is not { } cards ||
                GetCardDropTarget(args, point) is not { } target) return;
            args.Effects = DragDropEffects.Move;
            _droppedInternally = true;
            await ReorderDisplayedCardsAsync(group, cards, target.Id, target.After);
        };
    }

    private bool CanReorderCards(IDataObject data) => _draggedGroup is long group && group == VisibleGroupId &&
        SelectionMatchesQuery && !_groupMutation && _groupEditor is null && IsPanelOpen &&
        data.GetDataPresent(CardDragFormat, autoConvert: false);

    private bool IsCardDropArea(Point point) =>
        _cards.IsVisible && point.Y >= 0 && point.Y < _cards.ActualHeight &&
        point.X >= -CardDropSideMargin && point.X < _cards.ActualWidth + CardDropSideMargin;

    private (long Id, bool After)? GetCardDropTarget(DragEventArgs args, Point point)
    {
        var container = ItemsControl.ContainerFromElement(_cards, args.OriginalSource as DependencyObject) as ListBoxItem;
        // Both neighbors of an interior gap resolve to the same insertion boundary.
        container ??= ItemsControl.ContainerFromElement(_cards,
            _cards.InputHitTest(new Point(point.X - CardDropSideMargin, point.Y)) as DependencyObject) as ListBoxItem;
        container ??= ItemsControl.ContainerFromElement(_cards,
            _cards.InputHitTest(new Point(point.X + CardDropSideMargin, point.Y)) as DependencyObject) as ListBoxItem;
        return container?.DataContext is CardSlot card ? (card.Entry.Id, args.GetPosition(container).X >= container.ActualWidth / 2) : null;
    }

    private async Task ReorderDisplayedCardsAsync(long group, IReadOnlyList<ClipboardEntry> cards, long target, bool after)
    {
        _groupMutation = true;
        _savingCardOrder = true;
        var query = _queryVersion;
        var start = _pageStart;
        var membership = _itemIds;
        var moved = cards.Select(card => card.Id).ToArray();
        List<long>? previous = null;
        bool SameGroup() => !_allowClose && VisibleGroupId == group && SelectionMatchesQuery;
        bool SamePage() => SameGroup() && !_loading && query == _queryVersion && start == _pageStart &&
            ReferenceEquals(membership, _itemIds);
        void RestoreBeforeDrop()
        {
            if (previous is null || !SameGroup()) return;
            if (SamePage()) ApplyGroupCardOrder(previous, _retainedPositions);
            else QueueCaptureRefresh();
        }

        try
        {
            // A move within the loaded slice can use the same order calculation as the transaction.
            if (SamePage() && moved.All(membership.Contains))
            {
                var existing = _items.Select(slot => slot.Entry.Id).ToList();
                if (ClipboardRepository.ProjectGroupItemOrder(existing, moved, target, after) is { } projected)
                {
                    previous = existing;
                    ApplyGroupCardOrder(projected, _retainedPositions);
                }
            }
            var ids = await _repository.ReorderGroupItemsAsync(group, moved, target, after);
            if (!SameGroup()) return;
            if (ids is null)
            {
                RestoreBeforeDrop();
                if (previous is not null) QueueCaptureRefresh();
                return;
            }
            var visibleOrder = ids.Skip(_pageStart).Take(_items.Count).ToArray();
            if (!SamePage() || visibleOrder.Length != _items.Count || !visibleOrder.All(_itemIds.Contains))
            {
                await ReloadAsync();
                return;
            }
            var offscreen = _detachedSelection.Count == 0 ? null : ids.Select((id, index) => (id, index))
                .Where(value => _detachedSelection.ContainsKey(value.id)).ToDictionary(value => value.id, value => value.index);
            ApplyGroupCardOrder(visibleOrder, offscreen);
        }
        catch (Exception error)
        {
            RestoreBeforeDrop();
            if (!_allowClose) SetStatus("调整卡片顺序失败。" + error.Message);
        }
        finally
        {
            _savingCardOrder = false;
            _groupMutation = false;
            ScheduleCaptureRefresh();
        }
    }

    private void ApplyGroupCardOrder(IReadOnlyList<long> order, IReadOnlyDictionary<long, int>? offscreen)
    {
        if (_items.Select(slot => slot.Entry.Id).SequenceEqual(order))
        {
            _retainedPositions = offscreen;
            return;
        }
        var entries = _items.ToDictionary(slot => slot.Entry.Id, slot => slot.Entry);
        var selected = SelectedEntries();
        var anchor = _selectionAnchor?.Entry.Id;
        _appliedFirstPage = null;
        for (var index = 0; index < order.Count; index++)
        {
            var slot = _items[index];
            if (slot.Entry.Id != order[index]) slot.Entry = entries[order[index]];
        }
        RestoreCardSelection(selected, anchor, resetToFirst: false, offscreen);
        if (_cards.IsKeyboardFocusWithin && PrimarySelectedCard is { } primary &&
            _cards.ItemContainerGenerator.ContainerFromItem(primary) is ListBoxItem container) container.Focus();
    }

    private void SetDropTab(Button? tab)
    {
        if (ReferenceEquals(_dropTab, tab)) return;
        if (_dropTab is not null) SetIsTabDropTarget(_dropTab, false);
        _dropTab = tab;
        if (tab is not null) SetIsTabDropTarget(tab, true);
    }

    internal void CloseDragPreview()
    {
        var preview = _dragPreview;
        _dragPreview = null;
        preview?.Close();
    }

    private void FollowDrag(double seconds)
    {
        if (!IsPanelOpen || !NativeMethods.GetCursorPos(out var cursor)) return;
        _dragPreview?.MoveTo(cursor);
        if (_externalDrag is not null && !new Rect(RenderSize).Contains(PointFromScreen(new Point(cursor.X, cursor.Y))))
            _externalDrag.BeginPreparation();
        if (_draggedGroup is long group && group == VisibleGroupId && GetCardScroller() is { } cards)
        {
            var cardPoint = cards.PointFromScreen(new Point(cursor.X, cursor.Y));
            if (cardPoint.X >= 0 && cardPoint.X <= cards.ActualWidth && cardPoint.Y >= 0 && cardPoint.Y <= cards.ActualHeight)
            {
                ScrollDragEdge(cards, cardPoint.X, seconds);
                return;
            }
        }
        if (!GroupViewport.IsVisible || GroupViewport.ScrollableWidth <= 0) return;
        var point = GroupViewport.PointFromScreen(new Point(cursor.X, cursor.Y));
        var width = GroupViewport.ActualWidth;
        if (point.X < 0 || point.X > width || point.Y < 0 || point.Y > GroupViewport.ActualHeight) return;

        if (!ScrollDragEdge(GroupViewport, point.X, seconds)) return;

        // Re-evaluate the object beneath a stationary pointer as the strip moves.
        var hit = GroupViewport.InputHitTest(point) as DependencyObject;
        while (hit is Visual visual && !ReferenceEquals(hit, GroupViewport))
        {
            if (hit is Button tab && ReferenceEquals(tab.Parent, GroupTabs))
            {
                var sameSource = _draggedTab == (tab.Tag is long id ? id : 0);
                SetDropTab(sameSource || _groupMutation ? null : tab);
                return;
            }
            hit = VisualTreeHelper.GetParent(visual);
        }
        SetDropTab(null);
    }

    private static bool ScrollDragEdge(ScrollViewer viewport, double x, double seconds)
    {
        var width = viewport.ActualWidth;
        var edge = Math.Min(30, width / 2);
        if (edge <= 0) return false;
        var strength = x < edge ? (x - edge) / edge : x > width - edge ? (x - (width - edge)) / edge : 0;
        if (strength == 0) return false;
        var offset = viewport.HorizontalOffset;
        var next = Math.Clamp(offset + strength * 900 * seconds, 0, viewport.ScrollableWidth);
        if (Math.Abs(next - offset) > 0.25) viewport.ScrollToHorizontalOffset(next);
        return true;
    }

    private IReadOnlyList<FrameworkElement> AdditionalDragCards(ListBoxItem source)
    {
        if (VisualTreeHelper.GetParent(source) is not Panel realized || GetCardScroller() is not { } viewport) return [];
        var cards = new List<FrameworkElement>(3);
        foreach (var child in realized.Children)
        {
            if (child is not ListBoxItem { IsSelected: true, IsVisible: true } item || ReferenceEquals(item, source)) continue;
            var left = item.TranslatePoint(new Point(), viewport).X;
            if (left + item.ActualWidth <= 0 || left >= viewport.ViewportWidth || CardDragSurface(item) is not { } surface) continue;
            cards.Add(surface);
            if (cards.Count == 3) break;
        }
        return cards;
    }

    private static FrameworkElement? CardDragSurface(ListBoxItem item) =>
        item.Template?.FindName("CardPresenter", item) as FrameworkElement;

    private DragPreviewWindow? ShowCardDragPreview(ListBoxItem source, Point grabPoint)
    {
        var multiple = _draggedCards is { Count: > 1 };
        var additional = multiple || !source.IsSelected ? AdditionalDragCards(source) : null;
        var lead = source.IsSelected ? CardDragSurface(source) : additional?.FirstOrDefault();
        if (lead is null) return null;
        var anchor = source.IsSelected
            ? lead.PointFromScreen(grabPoint)
            : new Point(lead.RenderSize.Width / 2, lead.RenderSize.Height / 2);
        if (!source.IsSelected) additional = multiple ? additional!.Skip(1).ToArray() : null;
        return DragPreviewWindow.ShowFor(this, lead, anchor, ShowPreviewsDuringCapture, additional,
            (Keyboard.Modifiers & ModifierKeys.Control) != 0);
    }

    private void StartInternalDrag(object sender, MouseEventArgs args)
    {
        if (_dragStart is not { } start || args.LeftButton != MouseButtonState.Pressed ||
            _groupEditor is not null || _groupMutation || _deletingGroup is not null || !IsPanelOpen) return;
        var delta = args.GetPosition(this) - start.Origin;
        if (start.Card is { } card)
        {
            var distanceSquared = delta.LengthSquared;
            if (_pendingCardPress is not null && distanceSquared > 0) CancelSelectedCardPress();
            if (distanceSquared <= 9) return;
            if (!SelectionMatchesQuery || !ReferenceEquals(start.Source.DataContext, card) || _selectedCards.Count == 0) return;
        }
        else if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance &&
                 Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        _dragStart = null;
        var grabPoint = PointToScreen(start.Origin);
        CloseCardPreview();
        Mouse.Capture(null);
        _draggedTab = start.TabId;
        _draggedCards = start.Card is null ? null : SelectedEntries();
        _draggedGroup = _draggedCards is null ? null : VisibleGroupId;
        _droppedInternally = false;
        var tabMove = _draggedTab is not null;
        var format = tabMove ? TabDragFormat : CardDragFormat;
        var lastTick = Stopwatch.GetTimestamp();
        var feedback = new DispatcherTimer(DispatcherPriority.Input, Dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(1000.0 / 60)
        };
        feedback.Tick += (_, _) =>
        {
            var now = Stopwatch.GetTimestamp();
            FollowDrag(Math.Min(0.08, Stopwatch.GetElapsedTime(lastTick, now).TotalSeconds));
            lastTick = now;
        };
        using var preparation = new CancellationTokenSource();
        var cancellationToken = preparation.Token;
        var dropEffect = DragDropEffects.None;
        try
        {
            _dragPreview = start.Source is ListBoxItem cardItem
                ? ShowCardDragPreview(cardItem, grabPoint)
                : DragPreviewWindow.ShowFor(this, start.Source, start.Source.PointFromScreen(grabPoint), ShowPreviewsDuringCapture);
            feedback.Start();
            var plainText = Shortcuts.UsesPlainText(Keyboard.Modifiers);
            _externalDrag = _draggedCards is { } cards
                ? new ClipboardDragData(format, cards, plainText,
                    () => ClipboardService.PrepareDragEntriesAsync(_repository, cards, plainText, cancellationToken)) : null;
            IDataObject payload = _externalDrag is null ? new DataObject(format, "1", autoConvert: false) : _externalDrag;
            dropEffect = DragDrop.DoDragDrop(start.Source, payload,
                tabMove ? DragDropEffects.Move : _draggedGroup is not null ? DragDropEffects.Copy | DragDropEffects.Move : DragDropEffects.Copy);
            if (_externalDrag?.RequestedDataError is { } error) SetStatus("读取拖放内容失败。" + error);
        }
        catch (COMException error) { SetStatus("拖放失败。" + error.Message); }
        finally
        {
            if (_droppedInternally || dropEffect == DragDropEffects.None) preparation.Cancel();
            feedback.Stop();
            CloseDragPreview();
            SetDropTab(null);
            _draggedTab = null;
            _draggedGroup = null;
            _draggedCards = null;
            _externalDrag = null;
            ScheduleCaptureRefresh();
        }
        if (!_droppedInternally && (dropEffect != DragDropEffects.None || !IsActive)) Dismiss();
        args.Handled = true;
    }
}
