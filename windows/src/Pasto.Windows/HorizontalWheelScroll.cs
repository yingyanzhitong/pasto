using System.Windows.Controls;
using System.Windows.Threading;

namespace Pasto.Windows;

internal sealed class HorizontalWheelScroll
{
    private DispatcherOperation? _submission;
    private ScrollViewer? _viewport;
    private double? _target;
    private bool _submitted;

    internal void Queue(ScrollViewer viewport, double distance)
    {
        if (!ReferenceEquals(_viewport, viewport))
        {
            Cancel();
            _viewport = viewport;
        }
        _target = Math.Clamp((_target ?? viewport.HorizontalOffset) + distance, 0, viewport.ScrollableWidth);
        _submission ??= viewport.Dispatcher.InvokeAsync(Submit, DispatcherPriority.Input);
    }

    private void Submit()
    {
        _submission = null;
        if (_viewport is not { } viewport || _target is not double pending) return;
        var target = Math.Clamp(pending, 0, viewport.ScrollableWidth);
        if (target != viewport.HorizontalOffset || _submitted)
        {
            // An opposite input can return to the visible offset before the previous command runs.
            // Still submit the new target so ScrollViewer can replace the earlier command.
            _submitted = true;
            viewport.ScrollToHorizontalOffset(target);
        }
        else _target = null;
    }

    internal void Confirm(ScrollViewer viewport, double offset)
    {
        if (ReferenceEquals(_viewport, viewport) && _submission is null && _target is double pending &&
            Math.Abs(offset - Math.Clamp(pending, 0, viewport.ScrollableWidth)) < 0.01)
        {
            _target = null;
            _submitted = false;
        }
    }

    internal double ShiftAfterPrepend(double offset, double distance)
    {
        if (_target is double pending)
        {
            _target = pending + distance;
            if (_submission is null) offset = pending;
        }
        return offset + distance;
    }

    internal void Cancel(bool keepVisibleOffset = false)
    {
        _submission?.Abort();
        var queuedViewport = keepVisibleOffset && _submitted ? _viewport : null;
        _submission = null;
        _viewport = null;
        _target = null;
        _submitted = false;
        // Replacing an already-queued WPF command requires another scroll command.
        if (queuedViewport is not null) queuedViewport.ScrollToHorizontalOffset(queuedViewport.HorizontalOffset);
    }
}
