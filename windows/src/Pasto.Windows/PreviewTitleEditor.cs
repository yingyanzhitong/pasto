using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed class PreviewTitleEditor
{
    private readonly TextBlock _label;
    private readonly Grid _header;
    private readonly Action _restoreFocus;
    private TextBox? _input;
    private ClipboardEntry? _entry;
    private ClipboardEntry? _editingEntry;

    internal PreviewTitleEditor(TextBlock label, Action restoreFocus)
    {
        _label = label;
        _header = (Grid)label.Parent;
        _restoreFocus = restoreFocus;
        label.MouseLeftButtonDown += (_, args) =>
        {
            if (Begin()) args.Handled = true;
        };
    }

    internal event Action<ClipboardEntry, string>? CommitRequested;
    internal bool IsEditing => _editingEntry is not null;

    internal void SetEntry(ClipboardEntry? entry)
    {
        if (entry?.Id != _entry?.Id) Cancel();
        _entry = entry;
        _label.Text = entry?.DisplayTitle ?? "";
    }

    internal void UpdateTitle(long id, string? expectedTitle, string? title)
    {
        if (_entry is { } entry && entry.Id == id && entry.Title == expectedTitle)
            SetEntry(entry with { Title = title });
    }

    internal bool Begin()
    {
        if (IsEditing) return true;
        if (_entry is not { } entry || !_label.IsVisible) return false;
        var input = _input ??= CreateInput();
        _editingEntry = entry;
        input.Text = entry.DisplayTitle;
        _label.Visibility = Visibility.Hidden;
        input.Visibility = Visibility.Visible;
        if (!input.Focus())
        {
            Cancel();
            return false;
        }
        input.SelectAll();
        return true;
    }

    internal void Cancel() => Finish(save: false);

    private TextBox CreateInput()
    {
        var input = new TextBox
        {
            Name = "PreviewTitleInput", Margin = _label.Margin, VerticalAlignment = VerticalAlignment.Center,
            FontFamily = _label.FontFamily, FontSize = _label.FontSize, FontWeight = _label.FontWeight,
            Background = Brushes.Transparent,
            Padding = new Thickness(0), BorderThickness = new Thickness(0), Visibility = Visibility.Collapsed
        };
        input.SetBinding(Control.ForegroundProperty, new Binding(nameof(TextBlock.Foreground)) { Source = _label });
        input.SetBinding(TextBox.CaretBrushProperty, new Binding(nameof(TextBlock.Foreground)) { Source = _label });
        AutomationProperties.SetName(input, "预览标题");
        input.LostKeyboardFocus += (_, _) => Finish(save: true);
        input.PreviewKeyDown += (_, args) =>
        {
            if (args.Key != Key.Enter || Keyboard.Modifiers != ModifierKeys.None) return;
            args.Handled = true;
            Finish(save: true);
            _restoreFocus();
        };
        _header.Children.Add(input);
        return input;
    }

    private void Finish(bool save)
    {
        if (_editingEntry is not { } entry || _input is not { } input) return;
        _editingEntry = null;
        var text = input.Text;
        _label.Visibility = Visibility.Visible;
        input.Visibility = Visibility.Collapsed;
        if (save) CommitRequested?.Invoke(entry, text);
    }
}
