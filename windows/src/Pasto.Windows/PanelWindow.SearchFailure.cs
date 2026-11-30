using System.Windows;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed partial class PanelWindow
{
    private readonly Func<ClipboardSearchScope, int, int, CancellationToken, Task<ClipboardPage>> _readFirstPage;
    private ClipboardSearchScope? _failedSearchScope;

    private void BeginSearchRead(ClipboardSearchScope scope)
    {
        if (_failedSearchScope is null) return;
        RetrySearchButton.IsEnabled = false;
        SearchFailure.Visibility = _failedSearchScope == scope ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ShowSearchResults()
    {
        if (_failedSearchScope is not null)
        {
            _failedSearchScope = null;
            SearchFailure.Visibility = Visibility.Collapsed;
            _cards.Visibility = Visibility.Visible;
            if (IsPanelOpen && IsActive && !_searchToolbarExpanded && !IsKeyboardFocusWithin) _cards.Focus();
            RefreshShortcutHints();
        }
        _empty.Visibility = _items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ShowSearchReadFailure(ClipboardSearchScope scope)
    {
        _failedSearchScope = scope;
        if (_cards.IsKeyboardFocusWithin && _searchToolbarExpanded) _search.Focus();
        CloseCardPreview();
        ApplyCardSelection([], null);
        _resetCollectionSelection = false;
        _cards.Visibility = Visibility.Hidden;
        _empty.Visibility = Visibility.Collapsed;
        RetrySearchButton.IsEnabled = true;
        SearchFailure.Visibility = Visibility.Visible;
        RefreshShortcutHints();
    }

    private async Task RetryCurrentSearchAsync()
    {
        if (!IsPanelOpen || _loading || _failedSearchScope != CurrentCardScope) return;
        if (RetrySearchButton.IsKeyboardFocusWithin && _searchToolbarExpanded) _search.Focus();
        await ReloadAsync();
    }
}
