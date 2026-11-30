using System.Windows;
using System.Windows.Input;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed partial class PanelWindow
{
    public static readonly DependencyProperty IsConfirmingCardDeletionProperty = DependencyProperty.Register(
        nameof(IsConfirmingCardDeletion), typeof(bool), typeof(PanelWindow), new PropertyMetadata(false));
    public bool IsConfirmingCardDeletion => (bool)GetValue(IsConfirmingCardDeletionProperty);

    private (ClipboardSearchScope Scope, long[] Ids)? _deletingCards;
    private bool _removingCards;
    private bool _confirmingHistoryDeletion;
    private bool _removingHistory;
    internal event Func<Task>? HistoryClearRequested;
    private bool HasDeletionConfirmation => _deletingGroup is not null || _deletingCards is not null || _confirmingHistoryDeletion;
    private void ShowDeletionConfirmation(string title, string message, string button)
    {
        CloseCardPreview();
        DeleteConfirmationTitle.Text = title;
        DeleteConfirmationMessage.Text = message;
        ConfirmDeletionButton.Content = button;
        SetValue(IsConfirmingCardDeletionProperty, _deletingCards is not null);
        DeleteConfirmation.Tag = _confirmingHistoryDeletion ? "History" : null;
        DeleteConfirmation.Visibility = Visibility.Visible;
        CancelDeletionButton.Focus();
    }

    private void DismissDeletion()
    {
        _deletingCards = null;
        _deletingGroup = null;
        _confirmingHistoryDeletion = false;
        SetValue(IsConfirmingCardDeletionProperty, false);
        DeleteConfirmation.Visibility = Visibility.Collapsed;
        if (IsPanelOpen && IsActive) _cards.Focus();
    }

    private Task ConfirmDeletionAsync() => _confirmingHistoryDeletion ? ConfirmHistoryDeletionAsync()
        : _deletingCards is { } cards ? RemoveSelectedCardsAsync(cards.Scope, cards.Ids) : ConfirmGroupDeletionAsync();

    private void RequestHistoryDeletion()
    {
        if (!IsPanelOpen || HasDeletionConfirmation || _removingHistory) return;
        _confirmingHistoryDeletion = true;
        ShowDeletionConfirmation("您确定要删除剪贴板历史记录吗？",
            "已固定的项目和 Pasto 不会被删除。此操作无法撤销。", "删除历史");
    }

    private async Task ConfirmHistoryDeletionAsync()
    {
        _removingHistory = true;
        DismissDeletion();
        try
        {
            if (HistoryClearRequested is { } clear) await clear();
        }
        catch (Exception error) { SetStatus("未能删除历史。" + error.Message); }
        finally { _removingHistory = false; }
    }

    private async Task RequestCardDeletionAsync()
    {
        if (_removingCards || HasDeletionConfirmation || !await CompletePendingSelectionAsync() ||
            _removingCards || HasDeletionConfirmation || _selectedCards.Count == 0) return;
        var ids = _selectedCards.Select(slot => slot.Entry.Id).ToArray();
        var scope = CurrentCardScope;
        if (ids.Length == 1)
        {
            await RemoveSelectedCardsAsync(scope, ids);
            return;
        }
        _deletingCards = (scope, ids);
        var message = IsSearchActive ? $"将从剪贴板历史和所有分组中删除这 {ids.Length} 个项目。"
            : scope.GroupId is not null ? "仅移出当前分组，保留历史和其他分组中的内容。"
            : "从剪贴板历史中删除，保留分组中的内容。";
        ShowDeletionConfirmation("删除选中的项目？", message, "删除");
    }

    private async Task RemoveSelectedCardsAsync(ClipboardSearchScope scope, long[] ids)
    {
        if (_removingCards) return;
        if (_deletingCards is not null) DismissDeletion();
        if (!IsPanelOpen || !SelectionMatchesQuery || scope != CurrentCardScope) return;
        _removingCards = true;
        CloseCardPreview();
        var gesture = ++_selectionGesture;
        try
        {
            var (removed, neighbor) = await _repository.RemoveCardsAsync(scope, ids);
            if (!IsPanelOpen) return;
            var restoreSelection = removed != 0 && gesture == _selectionGesture && scope == CurrentCardScope;
            if (restoreSelection) ApplyCardSelection([], null);
            var version = _queryVersion + 1;
            await ReloadAsync();
            if (!restoreSelection || neighbor is not long id || gesture != _selectionGesture ||
                version != _queryVersion || !IsPanelOpen || !SelectionMatchesQuery || scope != CurrentCardScope) return;
            if (!_itemIds.Contains(id) && !await EnsureCompleteResultsAsync()) return;
            if (gesture != _selectionGesture || version != _queryVersion || !IsPanelOpen || scope != CurrentCardScope) return;
            var index = 0;
            while (index < _items.Count && _items[index].Entry.Id != id) index++;
            if (index < _items.Count) FocusCard(index, ModifierKeys.None, animated: true);
        }
        catch (Exception error) { SetStatus("删除失败。" + error.Message); }
        finally { _removingCards = false; }
    }
}
