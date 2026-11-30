using System.Diagnostics;
using System.Windows.Input;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed partial class PanelWindow
{
    private sealed record SearchEdit(string Text, int SelectionStart, int SelectionLength, FilterChoice[] Filters);

    private readonly ClipboardSearchEditHistory<SearchEdit> _searchHistory = new();
    private SearchEdit _observedSearchEdit = new("", 0, 0, []);
    private bool _applyingSearchEdit;

    private void BuildSearchEditHistory()
    {
        _search.IsUndoEnabled = false;
        _search.SelectionChanged += (_, _) =>
        {
            if (!_applyingSearchEdit && !_composing && _observedSearchEdit.Text == _search.Text)
                _observedSearchEdit = _observedSearchEdit with
                {
                    SelectionStart = _search.SelectionStart,
                    SelectionLength = _search.SelectionLength
                };
        };
        _search.CommandBindings.Add(new CommandBinding(ApplicationCommands.Undo,
            (_, args) => { MoveSearchHistory(redo: false); args.Handled = true; },
            (_, args) => { args.CanExecute = _searchHistory.CanUndo && !_composing; args.Handled = true; }));
        _search.CommandBindings.Add(new CommandBinding(ApplicationCommands.Redo,
            (_, args) => { MoveSearchHistory(redo: true); args.Handled = true; },
            (_, args) => { args.CanExecute = _searchHistory.CanRedo && !_composing; args.Handled = true; }));
    }

    private SearchEdit CaptureSearchEdit() => new(_search.Text, _search.SelectionStart,
        _search.SelectionLength, _observedSearchEdit.Filters);

    private void ObserveSearchTextEdit()
    {
        if (_applyingSearchEdit || _composing || _observedSearchEdit.Text == _search.Text) return;
        _searchHistory.Record(_observedSearchEdit, Stopwatch.GetElapsedTime(0), atomic: false);
        _observedSearchEdit = CaptureSearchEdit();
    }

    private bool ApplySearchEdit(SearchEdit next, bool record, bool atomic = true)
    {
        if (record) ObserveSearchTextEdit();
        var current = CaptureSearchEdit();
        var filtersChanged = !current.Filters.SequenceEqual(next.Filters);
        var contentChanged = current.Text != next.Text || filtersChanged;
        if (!contentChanged && next.SelectionStart == current.SelectionStart &&
            next.SelectionLength == current.SelectionLength) return false;
        if (record && contentChanged) _searchHistory.Record(current, Stopwatch.GetElapsedTime(0), atomic);
        SuppressSearchSuggestions();
        _applyingSearchEdit = true;
        try
        {
            if (filtersChanged)
            {
                _selectedFilters.Clear();
                _selectedFilters.AddRange(next.Filters);
                UpdateSearchFilterModel();
            }
            if (current.Text != next.Text) _search.Text = next.Text;
            var start = Math.Clamp(next.SelectionStart, 0, next.Text.Length);
            _search.Select(start, Math.Clamp(next.SelectionLength, 0, next.Text.Length - start));
        }
        finally { _applyingSearchEdit = false; }
        _observedSearchEdit = CaptureSearchEdit() with { Filters = next.Filters };
        UpdateSearchControls();
        CommandManager.InvalidateRequerySuggested();
        return contentChanged;
    }

    private void MoveSearchHistory(bool redo)
    {
        if (_applyingSearchEdit || _composing) return;
        ObserveSearchTextEdit();
        var current = CaptureSearchEdit();
        var next = redo ? _searchHistory.Redo(current) : _searchHistory.Undo(current);
        if (next is null) return;
        if (ApplySearchEdit(next, record: false)) _ = ReloadAsync();
    }
}
