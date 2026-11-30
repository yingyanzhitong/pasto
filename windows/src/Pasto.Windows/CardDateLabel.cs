using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed class CardDateLabel : TextBlock
{
    private static readonly DispatcherTimer Clock = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(30) };
    private static event Action<DateTimeOffset>? Tick;

    static CardDateLabel() => Clock.Tick += (_, _) => Tick?.Invoke(DateTimeOffset.Now);

    public static readonly DependencyProperty EntryProperty = DependencyProperty.Register(
        nameof(Entry), typeof(ClipboardEntry), typeof(CardDateLabel), new PropertyMetadata(null,
            (sender, _) => ((CardDateLabel)sender).UpdateEntry()));
    public static readonly DependencyProperty IsCompactProperty = DependencyProperty.Register(
        nameof(IsCompact), typeof(bool), typeof(CardDateLabel), new PropertyMetadata(false,
            (sender, _) => ((CardDateLabel)sender).Refresh(DateTimeOffset.Now)));

    private long? _entryId;
    private DateTimeOffset? _historyDate;
    private DateTimeOffset? _displayDate;
    private bool _subscribed;

    public ClipboardEntry? Entry
    {
        get => (ClipboardEntry?)GetValue(EntryProperty);
        set => SetValue(EntryProperty, value);
    }

    public bool IsCompact
    {
        get => (bool)GetValue(IsCompactProperty);
        set => SetValue(IsCompactProperty, value);
    }

    public CardDateLabel()
    {
        Loaded += (_, _) => UpdateSubscription(IsVisible);
        Unloaded += (_, _) => UpdateSubscription(false);
        IsVisibleChanged += (_, _) => UpdateSubscription(IsLoaded && IsVisible);
    }

    private void UpdateSubscription(bool visible)
    {
        if (_subscribed == visible) return;
        _subscribed = visible;
        if (visible)
        {
            Refresh(DateTimeOffset.Now);
            if (Tick is null) Clock.Start();
            Tick += Refresh;
        }
        else
        {
            Tick -= Refresh;
            if (Tick is null) Clock.Stop();
        }
    }

    private void UpdateEntry()
    {
        var historyDate = Entry is { IsInHistory: true } entry ? (DateTimeOffset?)entry.CopiedAt : null;
        if (_entryId == Entry?.Id && _historyDate == historyDate) return;
        _entryId = Entry?.Id;
        _historyDate = historyDate;
        _displayDate = null;
        ToolTip = null;
        Refresh(DateTimeOffset.Now);
    }

    internal void Refresh(DateTimeOffset reference)
    {
        if (_entryId is null) { Text = ""; return; }
        if (_displayDate is null)
        {
            _displayDate = _historyDate ?? (_subscribed ? reference : null);
            // Keep the hidden layout warm without starting a group-only card's age.
            if (_displayDate is null) { Text = "现在"; return; }
            ToolTip = ClipboardCardTime.Absolute(_displayDate.Value);
        }
        Text = ClipboardCardTime.Relative(_displayDate.Value, reference, IsCompact);
    }
}
