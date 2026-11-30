using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed class StackRow(ClipboardEntry entry) : INotifyPropertyChanged
{
    private bool _isFirst;
    public ClipboardEntry Entry { get; private set; } = entry;
    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsFirst
    {
        get => _isFirst;
        internal set
        {
            if (_isFirst == value) return;
            _isFirst = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsFirst)));
        }
    }

    internal void UpdateTitle(string? title)
    {
        if (Entry.Title == title) return;
        Entry = Entry with { Title = title };
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Entry)));
    }
}

internal sealed partial class StackWindow : Window
{
    private const double RowHeight = 44;
    private static readonly Brush LightMaterial = CreateSurface(235, 232);
    private static readonly Brush DarkMaterial = CreateSurface(235, 42);
    private static readonly Brush LightSolid = CreateSurface(255, 232);
    private static readonly Brush DarkSolid = CreateSurface(255, 42);
    private ResourceDictionary? _darkColors;
    private ObservableCollection<StackRow> _items = [];
    private readonly HashSet<StackRow> _enteringRows = [];
    private Dictionary<StackRow, double>? _previousRowPositions;
    private DispatcherOperation? _wheelUpdate;
    private double? _requestedWheelOffset;
    private bool _reversed;

    internal StackWindow(bool reversed = false)
    {
        InitializeComponent();
        _reversed = reversed;
        StackItems.ItemsSource = _items;
        Closed += (_, _) =>
        {
            CancelRowMotion();
            CancelWheelScroll();
            StopDrag();
        };
    }

    internal event Action<StackRow, CardUse>? UseRequested;
    internal event Action<ClipboardEntry>? PreviewRequested;
    internal event Action? ReverseRequested;
    internal event Action? QueueChanged;

    internal void ApplyAppearance(bool dark, bool transparency)
    {
        if (dark)
        {
            _darkColors ??= new ResourceDictionary { Source = new Uri("/Pasto;component/PanelDarkColors.xaml", UriKind.Relative) };
            if (!Resources.MergedDictionaries.Contains(_darkColors)) Resources.MergedDictionaries.Add(_darkColors);
        }
        else if (_darkColors is not null) Resources.MergedDictionaries.Remove(_darkColors);
        StackSurface.Background = (dark, transparency) switch
        {
            (true, true) => DarkMaterial,
            (true, false) => DarkSolid,
            (false, true) => LightMaterial,
            _ => LightSolid
        };
    }

    private static Brush CreateSurface(byte alpha, byte gray)
    {
        var brush = new SolidColorBrush(Color.FromArgb(alpha, gray, gray, gray));
        brush.Freeze();
        return brush;
    }

    internal void Add(ClipboardEntry item) => AddSelection([item]);

    internal void UpdateTitle(long id, string? title)
    {
        foreach (var row in _items)
            if (row.Entry.Id == id && row.Entry is { Kind: ClipboardKind.Files, FileCount: > 1 })
                row.UpdateTitle(title);
    }

    internal void AddSelection(IReadOnlyList<ClipboardEntry> selection)
    {
        if (selection.Count == 0) return;
        var previousFirst = NextRow;
        var animate = PrepareRowMotion();
        foreach (var item in selection)
        {
            var row = new StackRow(item);
            if (animate) _enteringRows.Add(row);
            _items.Insert(_reversed ? _items.Count : 0, row);
        }
        UpdateFirstRow(previousFirst);
        UpdateHeight();
        if (_items.Count > 10) ScrollToEdge(_reversed);
    }

    internal void Remove(StackRow row)
    {
        var index = _items.IndexOf(row);
        if (index < 0) return;
        var previousFirst = NextRow;
        PrepareRowMotion();
        _enteringRows.Remove(row);
        _items.RemoveAt(index);
        UpdateFirstRow(previousFirst);
        UpdateHeight();
    }

    internal bool IsEmpty => _items.Count == 0;
    internal StackRow? NextRow => _items.FirstOrDefault();
    internal StackRow? NextUnreservedRow(ISet<StackRow> reserved) => _items.FirstOrDefault(row => !reserved.Contains(row));
    internal bool Contains(StackRow row) => _items.Contains(row);

    internal void Reverse()
    {
        var scroll = GetStackScroller();
        var offset = _requestedWheelOffset ?? scroll?.VerticalOffset ?? 0;
        CancelRowMotion();
        CancelWheelScroll();
        var previousFirst = NextRow;
        _items = new ObservableCollection<StackRow>(_items.Reverse());
        UpdateFirstRow(previousFirst);
        StackItems.ItemsSource = _items;
        _reversed = !_reversed;
        scroll?.ScrollToVerticalOffset(offset);
    }

    private void UpdateFirstRow(StackRow? previous)
    {
        var first = NextRow;
        if (ReferenceEquals(previous, first)) return;
        if (previous is not null) previous.IsFirst = false;
        if (first is not null) first.IsFirst = true;
    }

    internal void ScrollToEdge(bool end = false)
    {
        CancelWheelScroll();
        if (GetStackScroller() is not { } scroll) return;
        if (end) scroll.ScrollToBottom();
        else scroll.ScrollToTop();
    }

    private ScrollViewer? GetStackScroller() => StackItems.IsLoaded
        ? StackItems.Template.FindName("StackScroll", StackItems) as ScrollViewer
        : null;

    private void ScrollStackByWheel(object sender, MouseWheelEventArgs args)
    {
        var scroll = (ScrollViewer)sender;
        var lines = SystemParameters.WheelScrollLines;
        if (args.Delta == 0 || scroll.ScrollableHeight <= 0) return;
        args.Handled = true;
        if (lines == 0) return;
        var distance = lines < 0 ? scroll.ViewportHeight : lines * RowHeight;
        _requestedWheelOffset = Math.Clamp((_requestedWheelOffset ?? scroll.VerticalOffset) - args.Delta * distance / 120.0,
            0, scroll.ScrollableHeight);
        _wheelUpdate ??= Dispatcher.InvokeAsync(() =>
        {
            _wheelUpdate = null;
            if (_requestedWheelOffset is not double pending) return;
            var target = Math.Clamp(pending, 0, scroll.ScrollableHeight);
            if (target != scroll.VerticalOffset) scroll.ScrollToVerticalOffset(target);
            else _requestedWheelOffset = null;
        }, DispatcherPriority.Input);
    }

    private void OnStackScrolled(object sender, ScrollChangedEventArgs args)
    {
        if (_wheelUpdate is null && _requestedWheelOffset is double pending && sender is ScrollViewer scroll &&
            Math.Abs(args.VerticalOffset - Math.Clamp(pending, 0, scroll.ScrollableHeight)) < 0.01)
            _requestedWheelOffset = null;
    }

    private void BeginScrollBarInput(object sender, MouseButtonEventArgs args) => CancelWheelScroll();

    private void CancelWheelScroll()
    {
        _wheelUpdate?.Abort();
        _wheelUpdate = null;
        _requestedWheelOffset = null;
    }

    private bool PrepareRowMotion()
    {
        if (!IsVisible || !StackItems.IsLoaded || !SystemParameters.ClientAreaAnimation) return false;
        if (_previousRowPositions is null)
        {
            _previousRowPositions = RealizedRows().ToDictionary(row => row.Row,
                row => row.Element.TranslatePoint(new Point(), StackItems).Y);
            CompositionTarget.Rendering += AnimateQueueRows;
        }
        return true;
    }

    private IEnumerable<(StackRow Row, FrameworkElement Element)> RealizedRows()
    {
        if (StackItems.Template.FindName("StackRows", StackItems) is not ItemsPresenter presenter ||
            VisualTreeHelper.GetChildrenCount(presenter) != 1) yield break;
        var itemsPanel = VisualTreeHelper.GetChild(presenter, 0);
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(itemsPanel); index++)
        {
            if (VisualTreeHelper.GetChild(itemsPanel, index) is ContentPresenter { Content: StackRow row } container &&
                VisualTreeHelper.GetChildrenCount(container) == 1 &&
                VisualTreeHelper.GetChild(container, 0) is FrameworkElement element)
                yield return (row, element);
        }
    }

    private void AnimateQueueRows(object? sender, EventArgs args)
    {
        if (_previousRowPositions is not { } previous) return;
        CompositionTarget.Rendering -= AnimateQueueRows;
        _previousRowPositions = null;
        foreach (var (entry, row) in RealizedRows())
        {
            var offset = row.RenderTransform is TranslateTransform translation ? translation.Y : 0;
            var top = row.TranslatePoint(new Point(), StackItems).Y - offset;
            var from = previous.TryGetValue(entry, out var oldTop) ? oldTop - top
                : _enteringRows.Contains(entry) ? (_reversed ? RowHeight : -RowHeight) : 0;
            if (Math.Abs(from) < 0.5) continue;
            var movement = new TranslateTransform(0, from);
            row.RenderTransform = movement;
            var animation = new DoubleAnimation(from, 0, TimeSpan.FromMilliseconds(150))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            animation.Completed += (_, _) =>
            {
                if (ReferenceEquals(row.RenderTransform, movement)) row.RenderTransform = Transform.Identity;
            };
            movement.BeginAnimation(TranslateTransform.YProperty, animation);
        }
        _enteringRows.Clear();
    }

    private void CancelRowMotion()
    {
        CompositionTarget.Rendering -= AnimateQueueRows;
        _previousRowPositions = null;
        _enteringRows.Clear();
    }

    private void ResetRowMotion(object sender, DependencyPropertyChangedEventArgs args) =>
        ((FrameworkElement)sender).RenderTransform = Transform.Identity;

    private void UpdateHeight()
    {
        Height = 32 + Math.Clamp(_items.Count, 1, 10) * RowHeight;
        EmptyState.Visibility = IsEmpty ? Visibility.Visible : Visibility.Collapsed;
        QueueChanged?.Invoke();
    }

    private void CloseStack(object sender, RoutedEventArgs args) => Close();

    private void ReverseStack(object sender, RoutedEventArgs args) => ReverseRequested?.Invoke();

    private void CopyEntry(object sender, RoutedEventArgs args) => UseMenuEntry(sender, CardUse.Copy);

    private void PasteEntry(object sender, RoutedEventArgs args) => UseMenuEntry(sender, CardUse.Paste);

    private void PreviewEntry(object sender, RoutedEventArgs args)
    {
        if (sender is MenuItem { DataContext: StackRow row } && Contains(row))
            PreviewRequested?.Invoke(row.Entry);
    }

    private void UseMenuEntry(object sender, CardUse use)
    {
        if (sender is MenuItem { DataContext: StackRow row } && Contains(row))
            UseRequested?.Invoke(row, use);
    }

    private void RemoveEntry(object sender, RoutedEventArgs args)
    {
        if (sender is MenuItem { DataContext: StackRow row }) Remove(row);
    }

    private void CaptureMenuRow(object sender, RoutedEventArgs args)
    {
        if (sender is not ContextMenu menu) return;
        if (!menu.Resources.MergedDictionaries.Contains(Resources))
            menu.Resources.MergedDictionaries.Add(Resources);
        menu.DataContext = (menu.PlacementTarget as FrameworkElement)?.DataContext;
    }
}
