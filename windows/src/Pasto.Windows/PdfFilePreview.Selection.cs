using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Pasto.Windows;

internal sealed partial class PdfFilePreview
{
    private const double ScrollEdge = 24;
    private readonly HashSet<PdfPreviewPage> _textPages = [];
    private readonly DispatcherTimer _selectionScroll = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(16) };
    private TextCaret? _textAnchor;
    private TextCaret? _textActive;
    private long _copyVersion;

    private readonly record struct TextCaret(PdfTextPosition Position, PdfPageText Text);

    internal PdfTextRange? CurrentSelection => _textAnchor is { } anchor && _textActive is { } active
        ? PdfTextRange.Between(anchor.Position, active.Position) : null;

    private void ConfigureTextSelection()
    {
        _selectionScroll.Tick += (_, _) => AutoScrollSelection();
        AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, _) =>
        {
            if (IsMouseCaptured && ScrollViewport is { } scroll) UpdateDragSelection(scroll, Mouse.GetPosition(scroll));
        }));
        Unloaded += (_, _) => EndSelectionDrag();
    }

    internal void TrackTextPage(PdfPreviewPage page)
    {
        if (_textPages.Add(page)) page.ApplySelection(CurrentSelection);
    }
    internal void UntrackTextPage(PdfPreviewPage page) => _textPages.Remove(page);

    internal void TextPageReady(PdfPreviewPage page)
    {
        page.ApplySelection(CurrentSelection);
        if (IsMouseCaptured && ScrollViewport is { } scroll) UpdateDragSelection(scroll, Mouse.GetPosition(scroll));
    }

    internal void BeginTextSelection(PdfPreviewPage page, int start, int end, bool drag)
    {
        if (start < 0)
        {
            _textAnchor = null;
            _textActive = null;
        }
        else
        {
            _textAnchor = new(new(page.PageIndex, start), page.TextLayout);
            _textActive = new(new(page.PageIndex, end), page.TextLayout);
            if (drag) CaptureMouse();
        }
        RefreshTextPages();
    }

    protected override void OnMouseMove(MouseEventArgs args)
    {
        base.OnMouseMove(args);
        if (!IsMouseCaptured || ScrollViewport is not { } scroll) return;
        var pointer = args.GetPosition(scroll);
        UpdateDragSelection(scroll, pointer);
        if (ScrollDistance(scroll, pointer.Y) != 0) _selectionScroll.Start();
        else _selectionScroll.Stop();
        args.Handled = true;
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs args)
    {
        base.OnMouseLeftButtonUp(args);
        if (!IsMouseCaptured) return;
        if (ScrollViewport is { } scroll) UpdateDragSelection(scroll, args.GetPosition(scroll));
        EndSelectionDrag();
        args.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs args)
    {
        base.OnLostMouseCapture(args);
        if (!IsMouseCaptured) _selectionScroll.Stop();
    }

    private void EndSelectionDrag()
    {
        _selectionScroll.Stop();
        if (IsMouseCaptured) ReleaseMouseCapture();
    }

    private void AutoScrollSelection()
    {
        if (IsMouseCaptured && ScrollViewport is { } scroll)
        {
            var delta = ScrollDistance(scroll, Mouse.GetPosition(scroll).Y);
            if (delta != 0)
            {
                scroll.ScrollToVerticalOffset(scroll.VerticalOffset + delta);
                return;
            }
        }
        _selectionScroll.Stop();
    }

    private static double ScrollDistance(ScrollViewer scroll, double cursorY)
    {
        if (cursorY < ScrollEdge && scroll.VerticalOffset > 0)
            return -Math.Clamp((ScrollEdge - cursorY) * 0.65, 1, 44);
        if (cursorY > scroll.ViewportHeight - ScrollEdge && scroll.VerticalOffset < scroll.ScrollableHeight)
            return Math.Clamp((cursorY - scroll.ViewportHeight + ScrollEdge) * 0.65, 1, 44);
        return 0;
    }

    private void UpdateDragSelection(ScrollViewer scroll, Point pointer)
    {
        if (scroll.ViewportHeight <= 0) return;
        pointer.Y = Math.Clamp(pointer.Y, 0, scroll.ViewportHeight);
        PdfPreviewPage? nearest = null;
        var best = double.PositiveInfinity;
        foreach (var page in _textPages)
        {
            var top = page.TranslatePoint(default, scroll).Y;
            var bottom = top + page.ActualHeight;
            if (bottom <= 0 || top >= scroll.ViewportHeight) continue;
            var distance = Math.Max(0, Math.Max(top - pointer.Y, pointer.Y - bottom));
            if (distance >= best) continue;
            (nearest, best) = (page, distance);
        }
        if (nearest?.TextCaretAt(scroll.TranslatePoint(pointer, nearest)) is not int offset) return;
        var active = new TextCaret(new(nearest.PageIndex, offset), nearest.TextLayout);
        if (_textActive == active) return;
        _textActive = active;
        RefreshTextPages();
    }

    private void RefreshTextPages()
    {
        var range = CurrentSelection;
        foreach (var page in _textPages) page.ApplySelection(range);
    }

    private async Task CopySelectionAsync(PdfTextRange range, Action<string> copy)
    {
        if (_textAnchor is not { } anchor || _textActive is not { } active) return;
        var version = ++_copyVersion;
        var output = new StringBuilder();
        try
        {
            for (var index = range.Start.Page; index <= range.End.Page; index++)
            {
                if (Lifetime.IsCancellationRequested || version != _copyVersion) return;
                var text = index == anchor.Position.Page ? anchor.Text : index == active.Position.Page ? active.Text :
                    await GetPageTextAsync(index, Lifetime);
                var (start, end) = range.Slice(index, text.Glyphs.Count);
                if (start == end) continue;
                if (output.Length != 0) output.AppendLine();
                output.Append(text.Copy(start, end));
            }
            if (!Lifetime.IsCancellationRequested && version == _copyVersion && output.Length != 0) copy(output.ToString());
        }
        catch (OperationCanceledException) when (Lifetime.IsCancellationRequested) { }
    }
}
