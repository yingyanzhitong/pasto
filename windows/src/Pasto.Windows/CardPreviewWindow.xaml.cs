using System.Windows;
using System.Windows.Input;
using Microsoft.Data.Sqlite;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed partial class CardPreviewWindow : Window
{
    private readonly PanelWindow _panel;
    private readonly ClipboardRepository _repository;
    private readonly Style _buttonStyle;
    private readonly Func<bool> _showDuringCapture;
    private readonly Action<string> _openTarget;
    private readonly PreviewTitleEditor _titleEditor;
    private readonly PreviewShareSession _shareSession;
    private CardPreviewContent _content;
    private CardEditorView? _editor;
    private bool _hasTransferredContent;
    private ClipboardEntry _entry;
    private ResourceDictionary? _previewColors;

    internal CardPreviewWindow(PanelWindow panel, ClipboardRepository repository, ClipboardEntry entry, Style buttonStyle,
        Size size, Func<bool> showDuringCapture, Action<string> copyImageText, Action<string> openTarget)
    {
        InitializeComponent();
        _panel = panel;
        _repository = repository;
        _buttonStyle = buttonStyle;
        _showDuringCapture = showDuringCapture;
        _openTarget = openTarget;
        _entry = entry;
        Width = size.Width;
        Height = size.Height;
        _titleEditor = new PreviewTitleEditor(PreviewTitle, () => ClosePreview.Focus());
        _titleEditor.CommitRequested += (current, title) => RenameRequested?.Invoke(current, title);
        SetEntry(entry);
        ClosePreview.PreviewMouseLeftButtonDown += (_, _) => _titleEditor.Cancel();
        PreviewGroup.Click += (_, _) => GroupRequested?.Invoke(PreviewGroup, _entry);
        _shareSession = new PreviewShareSession(this, repository, message => PreviewFooter.Text = message);
        PreviewShare.Click += (_, _) => _shareSession.Show(_entry);
        _content = new CardPreviewContent(repository, PreviewBody, PreviewFooter, PreviewAction, panel,
            () => IsVisible, ResizePreview, copyImageText, openTarget, _shareSession.ShowSelection);
        PreviewAction.Click += async (_, _) => await _content.InvokeFooterActionAsync(
            Close, paths => RevealFilesRequested?.Invoke(paths));
        Loaded += (_, _) =>
        {
            if (!_hasTransferredContent)
            {
                _ = _content.LoadAsync(entry);
                _ = RefreshOpeningEntryAsync(entry);
            }
        };
        Closing += (_, args) =>
        {
            args.Cancel = _editor?.IsSaving == true;
            if (!args.Cancel) _titleEditor.Cancel();
            if (!args.Cancel && PreviewGroup.ContextMenu is { } menu) menu.IsOpen = false;
        };
        Closed += (_, _) =>
        {
            _editor?.Stop();
            _content.Reset();
        };
        PreviewKeyDown += (_, args) =>
        {
            if (IsEditing) return;
            if (args.Key == Key.Escape)
            {
                args.Handled = true;
                if (!_content.DismissSelectionPopup()) Close();
            }
            else if (args.Key == Key.R && Keyboard.Modifiers == ModifierKeys.Control && _titleEditor.Begin())
                args.Handled = true;
            else if (args.Key == Key.E && Keyboard.Modifiers == ModifierKeys.Control && _entry.CanEdit)
            {
                args.Handled = true;
                if (!args.IsRepeat) EditRequested?.Invoke();
            }
        };
    }

    internal void ApplyPreviewAppearance(ResourceDictionary? colors)
    {
        if (ReferenceEquals(colors, _previewColors)) return;
        var merged = ReadOnlySurface.Resources.MergedDictionaries;
        if (_previewColors is not null) merged.Remove(_previewColors);
        if (colors is not null) merged.Add(colors);
        _previewColors = colors;
    }

    internal event Action? EditRequested;
    internal event Action? Saved;
    internal event Action<IReadOnlyList<string>>? RevealFilesRequested;
    internal event Action<ClipboardEntry, string>? RenameRequested;
    internal event Action<PreviewGroupButton, ClipboardEntry>? GroupRequested;
    internal FrameworkElement Surface => PreviewSurface;
    internal bool IsEditing => _editor is not null;
    internal IntPtr ColorPickerHandle => _editor?.ColorPickerHandle ?? IntPtr.Zero;

    internal void TakeContent(CardPreviewContent content)
    {
        content.MoveTo(PreviewBody, PreviewFooter, PreviewAction, () => IsVisible, ResizePreview, _shareSession.ShowSelection);
        _content = content;
        _hasTransferredContent = true;
    }

    private void ResizePreview(Size size)
    {
        Width = size.Width;
        Height = size.Height;
    }

    internal void BeginEditing()
    {
        if (IsEditing || !_entry.CanEdit || !EditPreview.IsEnabled) return;
        var editor = new CardEditorView(this, _repository, _entry, _buttonStyle, _showDuringCapture, openLink: _openTarget);
        editor.ShowInitialImage(PreviewBody.Content);
        _editor = editor;
        editor.Finished += saved => _ = FinishEditingAsync(editor, saved);
        ReadOnlySurface.Visibility = Visibility.Hidden;
        EditSurface.Visibility = Visibility.Visible;
        EditSurface.Content = editor;
        editor.Focus();
    }

    internal void CloseForExit()
    {
        _editor?.Stop();
        _editor = null;
        Close();
    }

    private async Task FinishEditingAsync(CardEditorView editor, bool saved)
    {
        if (!ReferenceEquals(_editor, editor)) return;
        editor.Stop();
        _editor = null;
        EditSurface.Content = null;
        EditSurface.Visibility = Visibility.Collapsed;
        ReadOnlySurface.Visibility = Visibility.Visible;
        if (!saved)
        {
            if (IsActive) EditPreview.Focus();
            return;
        }
        EditPreview.IsEnabled = false;
        Saved?.Invoke();
        try
        {
            var entry = await _repository.ReadEntryAsync(_entry.Id);
            if (!IsVisible) return;
            if (entry is null)
            {
                Close();
                return;
            }
            SetEntry(entry);
            await _content.LoadAsync(entry);
        }
        catch (SqliteException)
        {
            PreviewFooter.Text = "无法刷新独立预览。";
        }
        finally
        {
            EditPreview.IsEnabled = true;
        }
    }

    private void SetEntry(ClipboardEntry entry)
    {
        _entry = entry;
        Title = entry.DisplayTitle;
        _titleEditor.SetEntry(entry);
        PreviewGroup.ShowGroup(_panel.GroupColor(entry.GroupColorIndex));
        PreviewShare.SetEntry(_repository, entry);
    }

    internal void UpdateTitle(string? expectedTitle, string? title)
    {
        if (_entry.Title == expectedTitle) SetEntry(_entry with { Title = title });
    }

    internal void UpdateGroup(long? group, int? color) => SetEntry(_entry with { GroupId = group, GroupColorIndex = color });

    internal void UpdateGroupColor(long groupId, int color)
    {
        if (_entry.GroupId != groupId || _entry.GroupColorIndex == color) return;
        _entry = _entry with { GroupColorIndex = color };
        PreviewGroup.ShowGroup(_panel.GroupColor(color));
    }

    private async Task RefreshOpeningEntryAsync(ClipboardEntry initial)
    {
        try
        {
            var current = await _repository.ReadEntryAsync(initial.Id);
            if (current is not null && IsVisible && ReferenceEquals(initial, _entry))
                SetEntry(current);
        }
        catch (SqliteException) { }
    }

    internal void DragFromAnchor()
    {
        if (Mouse.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private void DragPreview(object sender, MouseButtonEventArgs args) => DragFromAnchor();
    private void ClosePreviewClicked(object sender, RoutedEventArgs args) => Close();
    private void EditPreviewClicked(object sender, RoutedEventArgs args) => EditRequested?.Invoke();
}
