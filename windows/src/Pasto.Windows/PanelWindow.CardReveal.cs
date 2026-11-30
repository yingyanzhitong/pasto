using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Pasto.Windows;

internal sealed partial class PanelWindow
{
    private readonly KeySpline _cardRevealCurve = new(0.25, 0.1, 0.25, 1);
    private (long Id, ScrollViewer Scroller, double From, double To, long Start, double Duration)? _cardReveal;
    private (long Id, DispatcherOperation Operation)? _cardRevealLayout;
    private long _lastAnimatedCardReveal;
    private const double CardRevealInset = 60;

    private bool IsRevealingCard(long id) => _cardReveal?.Id == id || _cardRevealLayout?.Id == id;

    private void RevealCard(int index, bool animated)
    {
        var replacingReveal = _cardReveal is not null || _cardRevealLayout is not null;
        CancelCardReveal();
        CancelWheelScroll();
        var id = _items[index].Entry.Id;
        if (GetCardScroller() is not { ViewportWidth: > 0 } scroller)
        {
            _cards.ScrollIntoView(_items[index]);
            FinishRevealAfterLayout(id);
            return;
        }
        if (!animated)
        {
            if (index == 0) scroller.ScrollToLeftEnd();
            else scroller.ScrollToRightEnd();
            FinishRevealAfterLayout(id);
            return;
        }

        var step = CardColumnStep();
        var left = index * step + 4;
        var right = left + CardSide;
        var from = scroller.HorizontalOffset;
        var to = left < from ? left - CardRevealInset
            : right > from + scroller.ViewportWidth ? right + CardRevealInset - scroller.ViewportWidth
            : from;
        // The next page can already be bound while the viewer still reports the old extent.
        to = Math.Clamp(to, 0, Math.Max(0, _items.Count * step - scroller.ViewportWidth));
        if (Math.Abs(to - from) < 0.5)
        {
            if (replacingReveal)
            {
                // The viewer can still have a scroll command queued from the previous key.
                scroller.ScrollToHorizontalOffset(from);
                FinishRevealAfterLayout(id);
            }
            else QueueCardPreviewUpdate();
            return;
        }

        var now = Stopwatch.GetTimestamp();
        var duration = Math.Min(0.25, Stopwatch.GetElapsedTime(_lastAnimatedCardReveal, now).TotalSeconds);
        _lastAnimatedCardReveal = now;
        if (duration <= 0.1 || !SystemParameters.ClientAreaAnimation)
        {
            scroller.ScrollToHorizontalOffset(to);
            FinishRevealAfterLayout(id);
            return;
        }
        _cardReveal = (id, scroller, from, to, now, duration);
        CompositionTarget.Rendering += RenderCardReveal;
        QueueCardPreviewUpdate();
    }

    private double CardColumnStep()
    {
        // The slot contains the card, two 4-point outlines and the 16-point item margin.
        const double cardSpacing = 24;
        var scale = VisualTreeHelper.GetDpi(_cards).DpiScaleX;
        return Math.Round((CardSide + cardSpacing) * scale) / scale;
    }

    private async Task LocateSelectedCardAsync()
    {
        if (!await CompletePendingSelectionAsync() || _selectedCards.Count != 1 || PrimarySelectedCard is not { } slot)
            return;
        var scope = CurrentCardScope;
        var currentTab = _groupId;
        var id = slot.Entry.Id;
        var gesture = ++_selectionGesture;
        var colorVersion = _groupColorVersion;
        bool StillCurrent() => IsPanelOpen && _cards.IsKeyboardFocusWithin && SelectionMatchesQuery &&
            gesture == _selectionGesture && scope == CurrentCardScope && currentTab == _groupId &&
            _selectedCards.Count == 1 && PrimarySelectedCard?.Entry.Id == id;
        try
        {
            var location = await _repository.LocateCardAsync(id, scope);
            if (location is null || !StillCurrent()) return;
            if (location.GroupId is long group && !_groups.Any(entry => entry.Id == group))
            {
                await EnsureGroupsAsync();
                if (!StillCurrent() || !_groups.Any(entry => entry.Id == group)) return;
            }
            double? offset = null;
            if (GetCardScroller() is { ViewportWidth: > 0 } scroller &&
                _cards.ItemContainerGenerator.ContainerFromItem(PrimarySelectedCard) is ListBoxItem { IsVisible: true } card)
            {
                var left = card.TranslatePoint(new Point(4, 0), scroller).X;
                if (left + CardSide > 0 && left < scroller.ViewportWidth) offset = left;
            }
            CancelWheelScroll();
            ClearSearchQuery();
            if (colorVersion != _groupColorVersion)
                location = location with { Page = location.Page with { Items = ResolveGroupColors(location.Page.Items, colorVersion) } };
            SelectGroup(location.GroupId, location, offset);
        }
        catch (Exception error) { if (StillCurrent()) SetStatus("定位卡片失败。" + error.Message); }
    }

    private void RevealLocatedCard(int index, double? offset)
    {
        if (GetCardScroller() is not { ViewportWidth: > 0 } scroller)
            _cards.ScrollIntoView(_items[index]);
        else
        {
            var step = CardColumnStep();
            var left = index * step + 4;
            scroller.ScrollToHorizontalOffset(Math.Clamp(left - (offset ?? CardRevealInset), 0,
                Math.Max(0, _items.Count * step - scroller.ViewportWidth)));
        }
        FinishRevealAfterLayout(_items[index].Entry.Id);
    }

    private void ShiftCardScrollAfterPrepend(ScrollViewer scroller, double offset, double distance)
    {
        if (_cardReveal is { } reveal && ReferenceEquals(reveal.Scroller, scroller))
            _cardReveal = (reveal.Id, scroller, reveal.From + distance, reveal.To + distance, reveal.Start, reveal.Duration);
        scroller.ScrollToHorizontalOffset(_cardWheel.ShiftAfterPrepend(offset, distance));
    }

    private void RenderCardReveal(object? sender, EventArgs args)
    {
        if (_cardReveal is not { } reveal) return;
        var progress = Math.Min(1, Stopwatch.GetElapsedTime(reveal.Start).TotalSeconds / reveal.Duration);
        var offset = progress == 1 ? reveal.To : reveal.From + (reveal.To - reveal.From) * _cardRevealCurve.GetSplineProgress(progress);
        if (Math.Abs(offset - reveal.Scroller.HorizontalOffset) > 0.1 || progress == 1)
            reveal.Scroller.ScrollToHorizontalOffset(offset);
        if (progress == 1)
        {
            CancelCardReveal();
            FinishRevealAfterLayout(reveal.Id);
        }
    }

    private void FinishRevealAfterLayout(long id)
    {
        _cardRevealLayout = (id, Dispatcher.InvokeAsync(() =>
        {
            _cardRevealLayout = null;
            QueueCardPreviewUpdate();
        }, DispatcherPriority.Loaded));
    }

    private void CancelCardReveal()
    {
        _cardRevealLayout?.Operation.Abort();
        _cardRevealLayout = null;
        if (_cardReveal is null) return;
        CompositionTarget.Rendering -= RenderCardReveal;
        _cardReveal = null;
    }
}
