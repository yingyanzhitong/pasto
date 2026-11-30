using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed partial class PanelWindow
{
    public static readonly DependencyProperty IsEditingCardTitleProperty = DependencyProperty.Register(
        nameof(IsEditingCardTitle), typeof(bool), typeof(PanelWindow), new PropertyMetadata(false));
    public bool IsEditingCardTitle => (bool)GetValue(IsEditingCardTitleProperty);

    private TextBox? _cardTitleEditor;
    private CardRenameWindow? _cardRenameDialog;
    private (CardSlot Slot, Action Cancel)? _titleEditFromFirstClick;

    private static TextBlock? FindCardTitle(ListBoxItem container)
    {
        container.ApplyTemplate();
        if (container.Template?.FindName("CardPresenter", container) is not ContentPresenter presenter) return null;
        presenter.ApplyTemplate();
        return presenter.ContentTemplate?.FindName("CardTitle", presenter) as TextBlock;
    }

    private void BeginSelectedCardRename()
    {
        if (PrimarySelectedCard is not { } slot ||
            _cards.ItemContainerGenerator.ContainerFromItem(slot) is not ListBoxItem { IsVisible: true } container ||
            GetCardScroller() is not { } scroller) return;
        var left = container.TranslatePoint(new Point(), scroller).X;
        if (left + container.ActualWidth <= 0 || left >= scroller.ViewportWidth) return;
        if (FindCardTitle(container) is { } label)
        {
            SelectCard(slot, ModifierKeys.None);
            BeginCardTitleEdit(slot.Entry, label);
        }
    }

    private void BeginCardTitleEdit(ClipboardEntry entry, TextBlock label, CardSlot? clickedSlot = null)
    {
        if (_cardTitleEditor is not null || _cardRenameDialog is not null || label.Parent is not Grid host ||
            !SelectionMatchesQuery) return;
        CloseCardPreview();
        CancelCardReveal();
        var editor = new TextBox
        {
            Name = "CardTitleEditor", Text = entry.DisplayTitle, MinWidth = 24, Padding = new Thickness(0),
            BorderThickness = new Thickness(0), VerticalContentAlignment = VerticalAlignment.Center,
            Background = System.Windows.Media.Brushes.Transparent
        };
        editor.SetBinding(Control.FontSizeProperty, new Binding(nameof(TextBlock.FontSize)) { Source = label });
        editor.SetBinding(Control.FontWeightProperty, new Binding(nameof(TextBlock.FontWeight)) { Source = label });
        editor.SetBinding(Control.ForegroundProperty, new Binding(nameof(TextBlock.Foreground)) { Source = label });
        editor.SetBinding(TextBox.CaretBrushProperty, new Binding(nameof(TextBlock.Foreground)) { Source = label });
        editor.SetBinding(MaxWidthProperty, new Binding(nameof(TextBlock.MaxWidth)) { Source = label });
        AutomationProperties.SetName(editor, "重命名项目");
        _cardTitleEditor = editor;
        SetValue(IsEditingCardTitleProperty, true);
        label.Visibility = Visibility.Hidden;
        host.Children.Add(editor);

        void End(bool save, bool returnFocus)
        {
            if (_cardTitleEditor != editor) return;
            var text = editor.Text;
            _cardTitleEditor = null;
            _titleEditFromFirstClick = null;
            SetValue(IsEditingCardTitleProperty, false);
            label.Visibility = Visibility.Visible;
            host.Children.Remove(editor);
            if (returnFocus && IsPanelOpen && IsActive) _cards.Focus();
            if (save) _ = SaveCardTitleAsync(entry, text);
        }

        editor.LostKeyboardFocus += (_, _) => End(save: true, returnFocus: false);
        editor.Unloaded += (_, _) => End(save: true, returnFocus: false);
        editor.PreviewKeyDown += (_, args) =>
        {
            _titleEditFromFirstClick = null;
            if (args.Key is not (Key.Enter or Key.Escape)) return;
            args.Handled = true;
            End(save: args.Key == Key.Enter, returnFocus: true);
        };
        editor.TextChanged += (_, _) => _titleEditFromFirstClick = null;
        editor.Focus();
        editor.SelectAll();
        if (clickedSlot is not null && editor.IsKeyboardFocused)
            _titleEditFromFirstClick = (clickedSlot, () => End(save: false, returnFocus: false));
    }

    private async Task RenameCardFromMenuAsync(ClipboardEntry entry)
    {
        if (_cardRenameDialog is not null || !IsPanelOpen) return;
        CloseCardPreview();
        var dialog = new CardRenameWindow(entry.Title ?? "", (Style)FindResource("ConfirmationButton")) { Owner = this };
        _cardRenameDialog = dialog;
        bool? confirmed;
        try
        {
            if (!ShowPreviewsDuringCapture &&
                !NativeMethods.SetWindowDisplayAffinity(new WindowInteropHelper(dialog).EnsureHandle(), 0x11u))
            {
                dialog.Close();
                SetStatus("无法隐藏屏幕共享中的重命名窗口。");
                return;
            }
            confirmed = dialog.ShowDialog();
        }
        finally
        {
            _cardRenameDialog = null;
            if (IsPanelOpen) _cards.Focus();
        }
        if (confirmed == true) await SaveCardTitleAsync(entry, dialog.Input);
    }

    private async Task SaveCardTitleAsync(ClipboardEntry entry, string text)
    {
        if (text == entry.DisplayTitle) return;
        var title = string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        if (title == entry.Title) return;
        var slot = _items.FirstOrDefault(card => card.Entry.Id == entry.Id);
        var before = slot?.Entry;
        ClipboardEntry? proposed = null;
        if (slot is not null && before is not null && before.Title == entry.Title)
        {
            proposed = before with { Title = title };
            slot.Entry = proposed;
        }
        UpdatePreviewTitles(entry.Id, entry.Title, title);
        var saved = false;
        try
        {
            saved = await _repository.RenameCardAsync(entry.Id, entry.Title, title);
            if (!saved)
                SetStatus("卡片已更改或删除，请重新打开后再重命名。");
        }
        catch (Exception error) { SetStatus("重命名失败。" + error.Message); }
        finally
        {
            if (!saved)
            {
                var currentTitle = entry.Title;
                try
                {
                    if (await _repository.ReadEntryAsync(entry.Id) is { } current) currentTitle = current.Title;
                }
                catch (Microsoft.Data.Sqlite.SqliteException) { }
                if (slot is not null && before is not null && ReferenceEquals(slot.Entry, proposed))
                    slot.Entry = before with { Title = currentTitle };
                UpdatePreviewTitles(entry.Id, title, currentTitle);
            }
            if (IsPanelOpen && (!saved || IsSearchActive || proposed is null)) await ReloadAsync();
        }
    }

    private void UpdatePreviewTitles(long id, string? expectedTitle, string? title)
    {
        _previewTitleEditor.UpdateTitle(id, expectedTitle, title);
        if (_previewWindows.TryGetValue(id, out var window)) window.UpdateTitle(expectedTitle, title);
    }

    private async Task DuplicateCardAsync(long id)
    {
        try
        {
            if (await _repository.DuplicateCardAsync(id) is null)
                SetStatus("卡片已删除。");
            if (IsPanelOpen) await ReloadAsync();
        }
        catch (Exception error) { SetStatus("创建副本失败。" + error.Message); }
    }
}
