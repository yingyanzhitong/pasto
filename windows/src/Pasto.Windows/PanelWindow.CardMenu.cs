using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.ComponentModel;
using System.Xml;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed partial class PanelWindow
{
    private void BuildCardMenu()
    {
        _cardMenu = CreatePanelMenu("PanelCardMenu");
        var copyCard = AddAction("拷贝", () => UseSelectedCard(CardUse.Copy));
        copyCard.InputGestureText = "Ctrl+C";
        var copyPlain = AddAction("复制为纯文本", () => UseSelectedCard(CardUse.Copy, plainText: true));
        var pasteCard = AddAction("粘贴", () => UseSelectedCard(CardUse.Paste));
        pasteCard.InputGestureText = "Enter";
        var pastePlain = AddAction("以纯文本粘贴", () => UseSelectedCard(CardUse.Paste, plainText: true));
        AddDivider();
        CardSlot? menuCard = null;
        var preview = AddAction("预览", () => _ = ToggleCardPreviewAsync(menuCard), closeMenu: true);
        preview.InputGestureText = "Space";
        var edit = AddAction("编辑…", () =>
        {
            if (menuCard is { } slot) _ = OpenSelectedCardEditorsAsync(slot.Entry);
        }, closeMenu: true);
        var rename = AddAction("重命名…", () =>
        {
            if (menuCard is { } slot) _ = RenameCardFromMenuAsync(slot.Entry);
        }, closeMenu: true);
        rename.InputGestureText = "Ctrl+R";
        AddAction("副本", () =>
        {
            if (menuCard is { } slot) _ = DuplicateCardAsync(slot.Entry.Id);
        }, closeMenu: true);
        var imageText = AddAction("复制图中文字", () =>
        {
            if (menuCard is { } slot) _ = CopyCardImageTextAsync(slot.Entry.Id);
        }, closeMenu: true);
        var open = AddAction("打开", () =>
        {
            if (menuCard is { } slot) _ = InvokeCardFilesAsync(slot.Entry.Id, reveal: false);
        }, closeMenu: true);
        var reveal = AddAction("在文件资源管理器中显示", () =>
        {
            if (menuCard is { } slot) _ = InvokeCardFilesAsync(slot.Entry.Id, reveal: true);
        }, closeMenu: true);
        var assign = CreateMenuItem("添加到 Pasto", "PanelMoreMenuItem");
        assign.Items.Add(new MenuItem { Header = "创建 Pasto…", IsEnabled = false });
        var pendingAssignmentMenu = false;
        assign.SubmenuOpened += (_, _) =>
        {
            if (!pendingAssignmentMenu) return;
            pendingAssignmentMenu = false;
            BuildAssignMenu(assign, SelectedEntries());
        };
        _cardMenu.Items.Add(assign);
        AddAction("添加到 Pasto Stack", () =>
        {
            if (SelectionMatchesQuery) StackRequested?.Invoke(SelectedEntries());
        });
        AddAction("全选", BeginSelectAllCards, closeMenu: true);
        AddAction("取消全选", DeselectAllCards, closeMenu: true);
        AddDivider();
        var delete = AddAction("删除", () => _ = RequestCardDeletionAsync(), closeMenu: true);
        delete.InputGestureText = "Delete";
        _cards.PreviewMouseRightButtonUp += (_, args) =>
        {
            var container = ItemsControl.ContainerFromElement(_cards, args.OriginalSource as DependencyObject) as ListBoxItem;
            if (container?.DataContext is not CardSlot slot || !SelectionMatchesQuery) return;
            menuCard = slot;
            CancelCardReveal();
            ++_selectionGesture;
            if (!_selectedCards.Contains(slot)) SelectCard(slot, ModifierKeys.None, newGesture: false);
            copyPlain.IsEnabled = pastePlain.IsEnabled = _selectedCards.Any(card => card.Entry.HasPlainText);
            edit.Visibility = slot.Entry.CanEdit && slot.Entry.HasPlainText ? Visibility.Visible : Visibility.Collapsed;
            imageText.Visibility = slot.Entry.Kind == ClipboardKind.Image ? Visibility.Visible : Visibility.Collapsed;
            open.Visibility = reveal.Visibility = slot.Entry.Kind == ClipboardKind.Files ? Visibility.Visible : Visibility.Collapsed;
            pendingAssignmentMenu = true;
            _cardMenu.PlacementTarget = container;
            _cardMenu.Placement = PlacementMode.MousePoint;
            _cardMenu.IsOpen = true;
            args.Handled = true;
        };

        MenuItem AddAction(string title, Action action, bool closeMenu = false)
        {
            var item = CreateMenuItem(title, "PanelMoreMenuItem");
            item.Click += (_, _) =>
            {
                if (closeMenu) _cardMenu.IsOpen = false;
                action();
            };
            _cardMenu.Items.Add(item);
            return item;
        }

        void AddDivider() => _cardMenu.Items.Add(new Separator { Style = (Style)FindResource("PanelMenuDivider") });
    }

    internal event Action<string, long>? CardImageTextCopyRequested;

    private async Task CopyCardImageTextAsync(long id)
    {
        var sequence = NativeMethods.GetClipboardSequenceNumber();
        try
        {
            if (await _repository.ReadImageEditAsync(id) is not { } image || _allowClose) return;
            var layout = await ImageTextRecognition.ReadAsync(image.Png, CancellationToken.None);
            if (_allowClose || NativeMethods.GetClipboardSequenceNumber() != sequence) return;
            var text = layout.Selection(0, layout.Glyphs.Count);
            if (text.Length != 0) CardImageTextCopyRequested?.Invoke(text, id);
            else SetStatus("未识别到图中文字。");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or Win32Exception or
            ArgumentException or FileFormatException or NotSupportedException or XmlException)
        {
            if (!_allowClose) SetStatus("未能读取图中文字。" + error.Message);
        }
    }

    private async Task InvokeCardFilesAsync(long id, bool reveal)
    {
        try
        {
            var (paths, _) = await CardPreviewContent.ReadFilesAsync(_repository, id, CancellationToken.None);
            if (_allowClose) return;
            if (!reveal)
                paths = await Task.Run(() => paths.Select(path => FileCardPreview.TryReadLocalPath(path)?.Path).OfType<string>().ToArray());
            if (_allowClose) return;
            if (paths.Length == 0) { SetStatus("无可用文件。"); return; }
            Dismiss();
            if (reveal) RevealFilesRequested?.Invoke(paths);
            else OpenTargetsRequested?.Invoke(paths);
        }
        catch (Exception error) { if (!_allowClose) SetStatus("未能读取文件。" + error.Message); }
    }
}
