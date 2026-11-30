using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace Pasto.Windows;

internal sealed class LongPlainTextPreview : RichTextBox
{
    private readonly string _text;
    private readonly Run _run;

    internal LongPlainTextPreview(string text)
    {
        _text = text;
        _run = new Run(text);
        Document = new FlowDocument(new Paragraph(_run) { Margin = new Thickness(0) })
        {
            PagePadding = new Thickness(0)
        };
        IsReadOnly = true;
        IsUndoEnabled = false;
        IsInactiveSelectionHighlightEnabled = true;
        BorderThickness = new Thickness(0);
        Padding = new Thickness(10);
        Background = Brushes.Transparent;
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        SetResourceReference(ForegroundProperty, "PanelTextForeground");
        CommandManager.AddPreviewExecutedHandler(this, CopyOriginalSelection);
    }

    internal void SelectOriginalRange(int start, int length)
    {
        var first = _run.ContentStart.GetPositionAtOffset(start, LogicalDirection.Forward) ?? _run.ContentEnd;
        var last = _run.ContentStart.GetPositionAtOffset(start + length, LogicalDirection.Backward) ?? _run.ContentEnd;
        Selection.Select(first, last);
    }

    internal bool SelectWordAt(TextPointer position)
    {
        var index = _run.ContentStart.GetOffsetToPosition(position);
        if (position.LogicalDirection == LogicalDirection.Backward && index > 0) index--;
        if (PreviewTextContextMenu.WordRange(_text, index) is not { } range) return false;
        SelectOriginalRange(range.Start, range.Length);
        return true;
    }

    private void CopyOriginalSelection(object sender, ExecutedRoutedEventArgs args)
    {
        if (args.Command != ApplicationCommands.Copy || Selection.IsEmpty) return;
        args.Handled = true;
        var selected = ReadSelectedOriginalText();
        if (selected.Length == 0) return;
        try { Clipboard.SetText(selected, TextDataFormat.UnicodeText); }
        catch (ExternalException) { }
    }

    internal string ReadSelectedOriginalText()
    {
        var (start, end) = OriginalSelectionRange();
        return _text[start..end];
    }

    internal string OriginalText => _text;

    internal (int Start, int End) OriginalSelectionRange()
    {
        // Use stored line endings, including selections that reach the paragraph boundary.
        var start = Math.Clamp(_run.ContentStart.GetOffsetToPosition(Selection.Start), 0, _text.Length);
        var end = Math.Clamp(_run.ContentStart.GetOffsetToPosition(Selection.End), start, _text.Length);
        return (start, end);
    }

    internal string ReadSpeechText() => Selection.IsEmpty ? _text : ReadSelectedOriginalText();
}
