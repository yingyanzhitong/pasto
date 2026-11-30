using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed partial class PanelWindow
{
    private static readonly (ClipboardKind Kind, string Name)[] SuggestionTypes =
    [
        (ClipboardKind.Image, "Image"), (ClipboardKind.Color, "Color"), (ClipboardKind.Files, "File"),
        (ClipboardKind.Link, "Link"), (ClipboardKind.Text, "Text")
    ];

    private DispatcherOperation? _suggestionUpdate;
    private CancellationTokenSource? _suggestionCancellation;
    private Task? _suggestionAppsRead;
    private int _suggestionSourceVersion;
    private int _loadedSuggestionSourceVersion = -1;
    private bool _suggestionDismissed;
    private string? _suggestionText;
    private IReadOnlyList<FilterChoice> _suggestionRows = [];
    private long? _lastSuggestionNavigation;

    private bool CanHoverSuggestion => _lastSuggestionNavigation is not { } timestamp ||
        Stopwatch.GetElapsedTime(timestamp) >= TimeSpan.FromMilliseconds(100);

    private bool CanSuggestSearch => IsPanelOpen && _search.IsKeyboardFocusWithin && !_composing && !_suggestionDismissed &&
        !SearchFilterPopup.IsOpen && !HasDeletionConfirmation && !string.IsNullOrWhiteSpace(_search.Text);

    private void BuildSearchSuggestions()
    {
        SearchSuggestionsPopup.CustomPopupPlacementCallback = (_, anchor, _) =>
            [new(new Point(-32, anchor.Height + 4), PopupPrimaryAxis.Horizontal)];
        SearchSuggestionsPopup.Opened += (_, _) =>
        {
            if (!ShowPreviewsDuringCapture && (PresentationSource.FromVisual(SearchSuggestionsSurface) is not HwndSource source ||
                !NativeMethods.SetWindowDisplayAffinity(source.Handle, 0x11)))
            {
                DismissSearchSuggestions();
                return;
            }
            ShowSuggestionRows();
        };
        SearchSuggestionList.PreviewMouseLeftButtonDown += (_, args) =>
        {
            if (args.OriginalSource is DependencyObject source &&
                ItemsControl.ContainerFromElement(SearchSuggestionList, source) is ListBoxItem { Tag: FilterChoice choice })
            {
                AcceptSearchSuggestion(choice);
                args.Handled = true;
            }
        };
        SearchSuggestionList.PreviewMouseMove += (_, args) =>
        {
            if (CanHoverSuggestion && args.OriginalSource is DependencyObject source &&
                ItemsControl.ContainerFromElement(SearchSuggestionList, source) is ListBoxItem item)
                SearchSuggestionList.SelectedItem = item;
        };
        SearchSuggestionList.MouseLeave += (_, _) =>
        {
            if (CanHoverSuggestion) SearchSuggestionList.SelectedIndex = -1;
        };
        PreviewMouseDown += (_, _) =>
        {
            if ((SearchSuggestionsPopup.IsOpen || _suggestionUpdate is not null || _suggestionCancellation is not null) &&
                !_search.IsMouseOver && !SearchSuggestionsSurface.IsMouseOver)
                SuppressSearchSuggestions();
        };
    }

    private void QueueSearchSuggestions()
    {
        if (!CanSuggestSearch)
        {
            DismissSearchSuggestions();
            return;
        }
        _suggestionCancellation?.Cancel();
        _suggestionUpdate ??= Dispatcher.InvokeAsync(() =>
        {
            _suggestionUpdate = null;
            if (CanSuggestSearch) _ = RefreshSearchSuggestionsAsync();
        }, DispatcherPriority.Background);
    }

    private async Task RefreshSearchSuggestionsAsync()
    {
        var text = _search.Text;
        var query = new ClipboardSuggestionQuery(text);
        if (query.IsEmpty) { DismissSearchSuggestions(); return; }
        var request = _suggestionCancellation = new();
        var apps = _filterApps;
        var groups = _groups;
        var dates = DateFilterChoices();
        var applied = _selectedFilters.Select(filter => filter.Value).ToHashSet();
        var appliedApps = applied.OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        try
        {
            var rows = await Task.Run(() =>
            {
                var matches = new List<FilterChoice>();
                matches.AddRange(apps.Where(app =>
                {
                    request.Token.ThrowIfCancellationRequested();
                    return !appliedApps.Contains(app.Name) && query.MatchesName(app.Name);
                }).Take(30).Select(app => new FilterChoice(app.Name, app.Name, app.IconPath)));
                foreach (var (kind, name) in SuggestionTypes)
                {
                    var local = ClipboardEntry.LabelFor(kind);
                    if (applied.Contains(kind)) continue;
                    if (query.MatchesType(name)) matches.Add(new(name, kind));
                    else if (query.MatchesType(local)) matches.Add(new(local, kind));
                }
                matches.AddRange(groups.Where(group =>
                {
                    request.Token.ThrowIfCancellationRequested();
                    return !applied.Contains(group.Id) && query.MatchesName(group.Name);
                }).OrderBy(group => group.Name, StringComparer.CurrentCultureIgnoreCase)
                    .Take(30).Select(group => new FilterChoice(group.Name, group.Id)));
                matches.AddRange(dates.Where(date => !applied.Contains(date.Value) && query.MatchesName(date.Label)));
                return matches;
            }, request.Token);
            if (request.IsCancellationRequested || !CanSuggestSearch || _search.Text != text) return;
            if (_loadedSuggestionSourceVersion != _suggestionSourceVersion &&
                _suggestionAppsRead is not { IsCompleted: false })
                _suggestionAppsRead = ReadSuggestionAppsAsync(_suggestionSourceVersion);

            if (rows.Count == 0)
            {
                CloseSuggestionPopup();
                return;
            }
            if (_suggestionText == text && _suggestionRows.SequenceEqual(rows)) return;
            _suggestionText = text;
            _suggestionRows = rows;
            SearchSuggestionList.MaxHeight = Math.Clamp(ActualHeight - 60, 48, 240);
            if (SearchSuggestionsPopup.IsOpen) ShowSuggestionRows();
            else SearchSuggestionsPopup.IsOpen = true;
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (ReferenceEquals(_suggestionCancellation, request)) _suggestionCancellation = null;
            request.Dispose();
        }
    }

    private async Task ReadSuggestionAppsAsync(int version)
    {
        _loadedSuggestionSourceVersion = version;
        try
        {
            var apps = await _repository.ReadSearchAppsAsync();
            if (_allowClose || version != _suggestionSourceVersion || _filterApps.SequenceEqual(apps)) return;
            _filterApps = apps;
            if (CanSuggestSearch) QueueSearchSuggestions();
        }
        catch (Exception) { /* Suggestions from other sources remain available. */ }
    }

    private void ShowSuggestionRows()
    {
        if (_suggestionText is null) return;
        var query = new ClipboardSuggestionQuery(_suggestionText);
        SearchSuggestionList.Items.Clear();
        foreach (var choice in _suggestionRows)
        {
            var content = FilterContent(choice, maxWidth: 252);
            if (content.Children[^1] is TextBlock label) HighlightSuggestion(label, query);
            var item = new ListBoxItem { Content = content, Tag = choice };
            AutomationProperties.SetName(item, choice.Label);
            SearchSuggestionList.Items.Add(item);
        }
    }

    private void HighlightSuggestion(TextBlock label, ClipboardSuggestionQuery query)
    {
        var title = label.Text;
        var ranges = query.HighlightRanges(title);
        if (ranges.Count == 0) return;
        var secondary = (Style)FindResource("SearchSuggestionSecondaryText");
        label.Inlines.Clear();
        var cursor = 0;
        foreach (var range in ranges)
        {
            var start = range.Start.Value;
            if (cursor < start) label.Inlines.Add(new Run(title[cursor..start]) { Style = secondary });
            label.Inlines.Add(new Run(title[range]));
            cursor = range.End.Value;
        }
        if (cursor < title.Length) label.Inlines.Add(new Run(title[cursor..]) { Style = secondary });
    }

    private void CloseSuggestionPopup()
    {
        SearchSuggestionsPopup.IsOpen = false;
        SearchSuggestionList.Items.Clear();
        _suggestionRows = [];
        _suggestionText = null;
    }

    internal void DismissSearchSuggestions()
    {
        _suggestionUpdate?.Abort();
        _suggestionUpdate = null;
        _suggestionCancellation?.Cancel();
        CloseSuggestionPopup();
    }

    private void SuppressSearchSuggestions()
    {
        _suggestionDismissed = true;
        DismissSearchSuggestions();
    }

    private void AcceptSearchSuggestion(FilterChoice choice)
    {
        if (!CanSuggestSearch || _suggestionText != _search.Text || IsFilterSelected(choice.Value)) return;
        DismissSearchSuggestions();
        if (choice.Value is long id && !_groups.Any(group => group.Id == id)) return;
        ToggleFilterChoice(choice, consumeSearchText: true);
        _search.Focus();
    }

    private bool HandleSearchSuggestionKey(KeyEventArgs args)
    {
        if (!SearchSuggestionsPopup.IsOpen || !CanSuggestSearch || _suggestionText != _search.Text) return false;
        var modifiers = Keyboard.Modifiers;
        if (modifiers != ModifierKeys.None) return false;
        var key = args.Key;
        var selected = SearchSuggestionList.SelectedIndex;
        var count = SearchSuggestionList.Items.Count;
        if (key == Key.Escape) SuppressSearchSuggestions();
        else if (key is Key.Enter or Key.Tab or Key.Right)
        {
            if (SearchSuggestionList.SelectedItem is not ListBoxItem { Tag: FilterChoice choice }) return false;
            AcceptSearchSuggestion(choice);
        }
        else if (count > 0 && key is Key.Down or Key.Up or Key.Home or Key.End or Key.PageUp or Key.PageDown)
        {
            var offset = key switch
            {
                Key.Home => -count,
                Key.End => count,
                Key.PageUp => -5,
                Key.PageDown => 5,
                Key.Up => -1,
                _ => 1
            };
            _lastSuggestionNavigation = Stopwatch.GetTimestamp();
            SearchSuggestionList.SelectedIndex = selected < 0
                ? (offset > 0 ? 0 : count - 1)
                : Math.Clamp(selected + offset, 0, count - 1);
            SearchSuggestionList.ScrollIntoView(SearchSuggestionList.SelectedItem);
        }
        else return false;
        args.Handled = true;
        return true;
    }
}
