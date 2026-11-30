using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Pasto.Windows;

internal sealed class HistoryRetentionSlider : Slider
{
    private bool _settingPosition;
    private bool _tracking;
    private double _gripOffset;
    private Track? _track;

    internal event Action<int>? DaysCommitted;

    public HistoryRetentionSlider()
    {
        Minimum = 1;
        Maximum = 5;
        SmallChange = 0.01;
        LargeChange = 0.01;
        IsSnapToTickEnabled = true;
        Ticks = new DoubleCollection(HistoryRetention.Choices.Select(HistoryRetention.Position));
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _track = GetTemplateChild("PART_Track") as Track;
    }

    internal void ShowDays(int days)
    {
        _settingPosition = true;
        try
        {
            SetCurrentValue(ValueProperty, HistoryRetention.Position(days));
            AutomationProperties.SetHelpText(this, days == 0 ? "永久" : $"保留 {days} 天");
        }
        finally { _settingPosition = false; }
    }

    protected override void OnValueChanged(double oldValue, double newValue)
    {
        base.OnValueChanged(oldValue, newValue);
        if (_settingPosition) return;
        var days = HistoryRetention.DaysAt(newValue);
        ShowDays(days);
        if (!_tracking) DaysCommitted?.Invoke(days);
    }

    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs args)
    {
        if (_track is not { Thumb: { } thumb } track || track.ActualWidth <= thumb.ActualWidth || !CaptureMouse())
        {
            base.OnPreviewMouseLeftButtonDown(args);
            return;
        }
        Focus();
        _tracking = true;
        args.Handled = true;
        var grip = args.GetPosition(thumb);
        if (new Rect(thumb.RenderSize).Contains(grip))
        {
            var center = thumb.ActualWidth / 2 + (Value - Minimum) / (Maximum - Minimum) *
                (track.ActualWidth - thumb.ActualWidth);
            _gripOffset = args.GetPosition(track).X - center;
        }
        else
        {
            _gripOffset = 0;
            MoveToPointer(args, track);
        }
    }

    protected override void OnPreviewMouseMove(MouseEventArgs args)
    {
        if (!_tracking || _track is not { } track) return;
        MoveToPointer(args, track);
        args.Handled = true;
    }

    protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs args)
    {
        if (!_tracking) return;
        if (_track is { } track) MoveToPointer(args, track);
        ReleaseMouseCapture();
        args.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs args)
    {
        base.OnLostMouseCapture(args);
        if (!_tracking || IsMouseCaptured) return;
        _tracking = false;
        DaysCommitted?.Invoke(HistoryRetention.DaysAt(Value));
    }

    private void MoveToPointer(MouseEventArgs args, Track track)
    {
        var thumbWidth = track.Thumb.ActualWidth;
        var space = track.ActualWidth - thumbWidth;
        if (space <= 0) return;
        var fraction = (args.GetPosition(track).X - _gripOffset - thumbWidth / 2) / space;
        var days = HistoryRetention.DaysAt(1 + Math.Clamp(fraction, 0, 1) * 4);
        ShowDays(days);
    }
}
