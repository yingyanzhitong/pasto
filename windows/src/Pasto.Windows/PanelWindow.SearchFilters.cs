using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed partial class PanelWindow
{
    private sealed record FilterChoice(string Label, object Value, string? IconPath = null);

    private readonly List<FilterChoice> _selectedFilters = [];
    private readonly List<List<Button>> _filterButtonGroups = [];
    private readonly HashSet<string> _expandedFilterSections = [];
    private IReadOnlyList<ClipboardSearchApp> _filterApps = [];
    private IReadOnlyList<FilterChoice> _filterDates = [];
    private ClipboardSearchFilters? _searchFilters;
    private CancellationTokenSource? _filterAppsLoad;
    private bool _hideAppliedFilters;

    private void BuildSearchControls()
    {
        ClearSearchButton.Click += (_, _) => ResetSearch(keepOpen: true);
        SearchFilterButton.Click += (_, _) => ToggleSearchFilters();
        SearchFilterPopup.CustomPopupPlacementCallback = (popup, anchor, _) =>
        [
            new(new Point((anchor.Width - popup.Width) / 2, -popup.Height - 4), PopupPrimaryAxis.Horizontal),
            new(new Point((anchor.Width - popup.Width) / 2, anchor.Height + 4), PopupPrimaryAxis.Horizontal)
        ];
        SearchFilterChrome.SizeChanged += (_, _) => Dispatcher.InvokeAsync(UpdateFilterArrow, DispatcherPriority.Loaded);
        SearchFilterSurface.PreviewKeyDown += (_, args) => HandleSearchFilterKey(args);
        SearchFilterPopup.Opened += (_, _) =>
        {
            if (!ShowPreviewsDuringCapture && (PresentationSource.FromVisual(SearchFilterSurface) is not HwndSource source ||
                !NativeMethods.SetWindowDisplayAffinity(source.Handle, 0x11)))
            {
                SearchFilterPopup.IsOpen = false;
                SetStatus("无法在屏幕共享中隐藏筛选面板。");
                return;
            }
            RenderSearchFilters();
            SearchFilterScroll.ScrollToTop();
            SearchFilterSurface.Focus();
            Dispatcher.InvokeAsync(UpdateFilterArrow, DispatcherPriority.Loaded);
            _ = LoadFilterAppsAsync();
        };
        SearchFilterPopup.Closed += (_, _) =>
        {
            _filterAppsLoad?.Cancel();
            _filterAppsLoad?.Dispose();
            _filterAppsLoad = null;
            // Release option visuals so the next open can apply the capture policy first.
            SearchFilterSections.Children.Clear();
            _filterButtonGroups.Clear();
            if (IsPanelOpen && IsActive && _searchToolbarExpanded) _search.Focus();
        };
        SearchFilterChipViewport.PreviewMouseWheel += (_, args) =>
        {
            SearchFilterChipViewport.ScrollToHorizontalOffset(SearchFilterChipViewport.HorizontalOffset - args.Delta / 2.0);
            args.Handled = true;
        };
    }

    private void ToggleSearchFilters()
    {
        if (SearchFilterPopup.IsOpen) { SearchFilterPopup.IsOpen = false; return; }
        if (!IsPanelOpen || !SearchFilterButton.IsVisible) return;
        SuppressSearchSuggestions();
        CloseCardPreview();
        _hideAppliedFilters = (Keyboard.Modifiers & ModifierKeys.Alt) != 0;
        _expandedFilterSections.Clear();
        _filterDates = DateFilterChoices();
        SearchFilterSurface.Width = Math.Clamp(ActualWidth - 16, 220, 440);
        SearchFilterPopup.PopupAnimation = SystemParameters.ClientAreaAnimation ? PopupAnimation.Fade : PopupAnimation.None;
        SearchFilterPopup.IsOpen = true;
    }

    private void UpdateFilterArrow()
    {
        if (!SearchFilterPopup.IsOpen || PresentationSource.FromVisual(SearchFilterChrome) is null) return;
        var anchor = SearchFilterButton.PointToScreen(new Point(SearchFilterButton.ActualWidth / 2, SearchFilterButton.ActualHeight / 2));
        var point = SearchFilterChrome.PointFromScreen(anchor);
        var above = point.Y >= 0;
        SearchFilterArrow.Margin = new Thickness(Math.Clamp(point.X - 8, 8, Math.Max(8, SearchFilterChrome.ActualWidth - 24)), 0, 0, 0);
        SearchFilterArrow.VerticalAlignment = above ? VerticalAlignment.Bottom : VerticalAlignment.Top;
        ((ScaleTransform)SearchFilterArrow.RenderTransform).ScaleY = above ? 1 : -1;
    }

    private async Task LoadFilterAppsAsync()
    {
        _filterAppsLoad = new CancellationTokenSource();
        var token = _filterAppsLoad.Token;
        try
        {
            var apps = await _repository.ReadSearchAppsAsync(token);
            if (token.IsCancellationRequested || _filterApps.SequenceEqual(apps)) return;
            _filterApps = apps;
            RenderSearchFilters();
        }
        catch (OperationCanceledException) { }
        catch (Exception error) { if (!token.IsCancellationRequested) SetStatus("读取来源应用失败。" + error.Message); }
    }

    private void RenderSearchFilters()
    {
        var previous = (Keyboard.FocusedElement as Button)?.Tag;
        SearchFilterSections.Children.Clear();
        _filterButtonGroups.Clear();
        AddFilterSection("类型", new[] { ClipboardKind.Image, ClipboardKind.Color, ClipboardKind.Files, ClipboardKind.Link, ClipboardKind.Text }
            .Select(kind => new FilterChoice(ClipboardEntry.LabelFor(kind), kind)));
        AddFilterSection("应用", _filterApps.Select(app => new FilterChoice(app.Name, app.Name, app.IconPath)));
        AddFilterSection("Pasto", _groups.Select(group => new FilterChoice(group.Name, group.Id)));
        AddFilterSection("日期", _filterDates);
        if (previous is not null && SearchFilterPopup.IsOpen)
        {
            var button = _filterButtonGroups.SelectMany(group => group).FirstOrDefault(option => Equals(option.Tag, previous));
            (button as FrameworkElement ?? SearchFilterSurface).Focus();
        }
    }

    private void AddFilterSection(string title, IEnumerable<FilterChoice> options)
    {
        var choices = options.Where(choice => !_hideAppliedFilters || !IsFilterSelected(choice.Value)).ToArray();
        if (choices.Length == 0) return;
        var expanded = _expandedFilterSections.Contains(title);
        SearchFilterSections.Children.Add(new TextBlock
        {
            Text = title, Foreground = Brushes.DimGray, FontWeight = FontWeights.SemiBold, Margin = new Thickness(6, 8, 0, 6)
        });
        var grid = new UniformGrid { Columns = 3 };
        SearchFilterSections.Children.Add(grid);
        var buttons = new List<Button>();
        _filterButtonGroups.Add(buttons);
        foreach (var choice in choices.Take(choices.Length >= 11 && !expanded ? 8 : choices.Length))
        {
            var button = new Button { Content = FilterContent(choice), Tag = choice.Value, ToolTip = choice.Label,
                Style = (Style)FindResource("FilterChoiceButton") };
            AutomationProperties.SetName(button, choice.Label);
            Selector.SetIsSelected(button, IsFilterSelected(choice.Value));
            button.Click += (_, _) =>
            {
                ToggleFilterChoice(choice);
                if ((Keyboard.Modifiers & ModifierKeys.Control) == 0) SearchFilterPopup.IsOpen = false;
                else if (_hideAppliedFilters) RenderSearchFilters();
                else Selector.SetIsSelected(button, IsFilterSelected(choice.Value));
            };
            grid.Children.Add(button);
            buttons.Add(button);
        }
        if (choices.Length >= 11)
        {
            var more = new Button { Content = expanded ? "收起" : "更多", Tag = (title, "more"), Style = (Style)FindResource("FilterChoiceButton") };
            more.Click += (_, _) =>
            {
                if (!_expandedFilterSections.Add(title)) _expandedFilterSections.Remove(title);
                RenderSearchFilters();
            };
            grid.Children.Add(more);
            buttons.Add(more);
        }
    }

    private StackPanel FilterContent(FilterChoice choice, double? maxWidth = null)
    {
        var content = new StackPanel { Orientation = Orientation.Horizontal };
        FrameworkElement? icon = choice.Value switch
        {
            long id when _groups.FirstOrDefault(group => group.Id == id) is { } group =>
                new Ellipse { Width = 12, Height = 12, Fill = GroupColor(group.ColorIndex), Tag = id },
            string when choice.IconPath is not null => new ThumbnailView { Path = choice.IconPath, Width = 16, Height = 16 },
            ClipboardKind.Image => FilterGlyph("\uEB9F"),
            ClipboardKind.Color => FilterGlyph("\uE790"),
            ClipboardKind.Files => FilterGlyph("\uE8A5"),
            ClipboardKind.Link => FilterGlyph("\uE71B"),
            ClipboardKind.Text => FilterGlyph("\uE8D2"),
            ClipboardSearchDateRange => FilterGlyph("\uE787"),
            _ => null
        };
        if (icon is not null)
        {
            icon.VerticalAlignment = VerticalAlignment.Center;
            icon.Margin = new Thickness(0, 0, 4, 0);
            content.Children.Add(icon);
        }
        content.Children.Add(new TextBlock { Text = choice.Label, TextTrimming = TextTrimming.CharacterEllipsis,
            MaxWidth = maxWidth ?? Math.Max(28, (SearchFilterSurface.Width - 80) / 3), VerticalAlignment = VerticalAlignment.Center });
        return content;
    }

    private static TextBlock FilterGlyph(string glyph) => new() { Text = glyph, FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 13 };

    private bool HandleSearchFilterKey(KeyEventArgs args)
    {
        var key = args.Key == Key.System ? args.SystemKey : args.Key;
        if (key == Key.Escape || (key == Key.F && Keyboard.Modifiers == ModifierKeys.Control))
            SearchFilterPopup.IsOpen = false;
        else if (key == Key.Enter)
        {
            if (Keyboard.FocusedElement is Button button && _filterButtonGroups.Any(section => section.Contains(button)))
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        else if (key is Key.Tab or Key.Left or Key.Right or Key.Up or Key.Down)
            MoveSearchFilterFocus(key == Key.Tab ? ((Keyboard.Modifiers & (ModifierKeys.Shift | ModifierKeys.Alt)) != 0 ? Key.Left : Key.Right) : key);
        else return false;
        args.Handled = true;
        return true;
    }

    private void MoveSearchFilterFocus(Key key)
    {
        var buttons = _filterButtonGroups.SelectMany(group => group).ToArray();
        if (buttons.Length == 0) return;
        var current = Array.IndexOf(buttons, Keyboard.FocusedElement as Button);
        var next = 0;
        if (current >= 0 && key is Key.Left or Key.Right)
            next = (current + (key == Key.Left ? -1 : 1) + buttons.Length) % buttons.Length;
        else if (current >= 0)
        {
            var offset = 0;
            for (var section = 0; section < _filterButtonGroups.Count; section++)
            {
                var count = _filterButtonGroups[section].Count;
                var local = current - offset;
                if (local >= count) { offset += count; continue; }
                var column = local % 3;
                if (key == Key.Up)
                {
                    if (local >= 3) next = current - 3;
                    else if (section == 0) next = buttons.Length - 1;
                    else
                    {
                        var previous = _filterButtonGroups[section - 1].Count;
                        next = offset - previous + ((previous - 1) / 3) * 3 + Math.Min(column, (previous - 1) % 3);
                    }
                }
                else if (local / 3 < (count - 1) / 3) next = Math.Min(current + 3, offset + count - 1);
                else if (section + 1 < _filterButtonGroups.Count)
                    next = offset + count + Math.Min(column, _filterButtonGroups[section + 1].Count - 1);
                break;
            }
        }
        buttons[next].Focus();
        buttons[next].BringIntoView();
    }

    private bool IsFilterSelected(object value) => _selectedFilters.Any(choice => Equals(choice.Value, value));

    private void ToggleFilterChoice(FilterChoice choice, bool consumeSearchText = false)
    {
        var filters = _selectedFilters.Where(existing => !Equals(existing.Value, choice.Value)).ToList();
        if (filters.Count == _selectedFilters.Count) filters.Add(choice);
        var current = CaptureSearchEdit();
        var next = consumeSearchText
            ? new SearchEdit("", 0, 0, filters.ToArray())
            : current with { Filters = filters.ToArray() };
        ApplySearchEdit(next, record: true);
        _ = ReloadAsync();
    }

    private void UpdateSearchFilterModel()
    {
        _searchFilters = _selectedFilters.Count == 0 ? null : new ClipboardSearchFilters
        {
            Kinds = _selectedFilters.Select(item => item.Value).OfType<ClipboardKind>().ToArray(),
            Apps = _selectedFilters.Select(item => item.Value).OfType<string>().ToArray(),
            Groups = _selectedFilters.Select(item => item.Value).OfType<long>().ToArray(),
            Dates = _selectedFilters.Select(item => item.Value).OfType<ClipboardSearchDateRange>().ToArray()
        };
        RenderFilterChips();
    }

    private void RenderFilterChips()
    {
        SearchFilterChips.Children.Clear();
        foreach (var choice in _selectedFilters)
        {
            var button = new Button { Content = FilterContent(choice), ToolTip = "移除筛选 · " + choice.Label,
                Style = (Style)FindResource("AppliedFilterButton") };
            AutomationProperties.SetName(button, "移除筛选 · " + choice.Label);
            button.Click += (_, _) => { ToggleFilterChoice(choice); _search.Focus(); };
            SearchFilterChips.Children.Add(button);
        }
        SearchFilterChipViewport.Visibility = _selectedFilters.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        SearchFilterChipViewport.ScrollToRightEnd();
    }

    private void UpdateGroupFilterColor(long id, int index)
    {
        var buttons = _filterButtonGroups.SelectMany(group => group).Concat(SearchFilterChips.Children.OfType<Button>());
        foreach (var button in buttons)
        {
            if (button.Content is StackPanel content && content.Children.OfType<Ellipse>().FirstOrDefault() is
                { Tag: long groupId } dot && groupId == id)
                dot.Fill = GroupColor(index);
        }
    }

    private static IReadOnlyList<FilterChoice> DateFilterChoices()
    {
        var today = DateTime.Today;
        var startDay = CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
        var week = today.AddDays(-((7 + (int)today.DayOfWeek - (int)startDay) % 7));
        return
        [
            Choice("今天", today, today.AddDays(1)),
            Choice("昨天", today.AddDays(-1), today),
            Choice("本周", week, week.AddDays(7)),
            Choice("上周", week.AddDays(-7), week),
            Choice("过去 30 天", today.AddDays(-30), today.AddDays(1))
        ];

        static FilterChoice Choice(string label, DateTime start, DateTime end) =>
            new(label, new ClipboardSearchDateRange(new DateTimeOffset(start), new DateTimeOffset(end)));
    }
}
