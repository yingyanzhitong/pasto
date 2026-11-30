using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using global::Windows.Data.Text;

namespace Pasto.Windows;

internal static class PreviewTextContextMenu
{
    private static readonly Dictionary<string, WordsSegmenter> Segmenters = new(StringComparer.OrdinalIgnoreCase);

    internal static void Attach(TextBoxBase control, PanelWindow panel, Func<TextBoxBase, string, Task> lookupSelection,
        Func<TextBoxBase, string, Task> translateSelection, Action<TextBoxBase> shareSelection, Action<TextBoxBase> speak,
        Func<TextBoxBase, bool, Task> checkSpelling)
    {
        ContextMenu? menu = null;
        control.ContextMenu = null;
        control.IsInactiveSelectionHighlightEnabled = true;
        control.PreviewMouseRightButtonDown += (_, args) => args.Handled = true;
        control.PreviewMouseRightButtonUp += (_, args) =>
        {
            args.Handled = true;
            control.Focus();
            if (!SelectWordAt(control, args.GetPosition(control))) ClearSelection(control);
            OpenMenu(PlacementMode.MousePoint);
        };
        control.ContextMenuOpening += (_, args) =>
        {
            args.Handled = true;
            if (args.CursorLeft < 0) OpenMenu(PlacementMode.Bottom);
        };
        control.IsVisibleChanged += (_, _) =>
        {
            if (!control.IsVisible && menu is not null) menu.IsOpen = false;
        };

        void OpenMenu(PlacementMode placement)
        {
            if (menu is null)
            {
                menu = CreateMenu(control, panel, lookupSelection, translateSelection, shareSelection, speak, checkSpelling);
                control.ContextMenu = menu;
            }
            menu.Placement = placement;
            menu.IsOpen = true;
        }
    }

    private static ContextMenu CreateMenu(TextBoxBase control, PanelWindow panel, Func<TextBoxBase, string, Task> lookupSelection,
        Func<TextBoxBase, string, Task> translateSelection, Action<TextBoxBase> shareSelection, Action<TextBoxBase> speak,
        Func<TextBoxBase, bool, Task> checkSpelling)
    {
        var menu = new ContextMenu
        {
            Style = (Style)panel.FindResource("PanelMenu"),
            MinWidth = 167,
            PlacementTarget = control
        };
        menu.Resources.MergedDictionaries.Add(panel.Resources);
        var itemStyle = (Style)panel.FindResource("PanelMenuItem");
        var lookup = new MenuItem { Style = itemStyle };
        var translate = new MenuItem { Style = itemStyle, Header = "翻译选区…" };
        var lookupDivider = new Separator { Style = (Style)panel.FindResource("PanelMenuDivider") };
        string? term = null;
        lookup.Click += async (_, _) =>
        {
            if (term is not { } selected) return;
            await Dispatcher.Yield(DispatcherPriority.Input);
            await lookupSelection(control, selected);
        };
        translate.Click += async (_, _) =>
        {
            var selected = SelectedText(control, PreviewTranslationSession.MaxTextLength);
            if (string.IsNullOrWhiteSpace(selected) || selected.Length > PreviewTranslationSession.MaxTextLength) return;
            await Dispatcher.Yield(DispatcherPriority.Input);
            await translateSelection(control, selected);
        };
        menu.Items.Add(lookup);
        menu.Items.Add(translate);
        menu.Items.Add(lookupDivider);
        menu.Items.Add(new MenuItem { Style = itemStyle, Header = "剪切", InputGestureText = "Ctrl+X", IsEnabled = false });
        menu.Items.Add(new MenuItem
        {
            Style = itemStyle,
            Header = "拷贝",
            InputGestureText = "Ctrl+C",
            Command = ApplicationCommands.Copy,
            CommandTarget = control
        });
        menu.Items.Add(new MenuItem { Style = itemStyle, Header = "粘贴", InputGestureText = "Ctrl+V", IsEnabled = false });
        menu.Items.Add(new MenuItem { Style = itemStyle, Header = "粘贴并匹配样式", IsEnabled = false });
        menu.Items.Add(new Separator { Style = (Style)panel.FindResource("PanelMenuDivider") });
        var share = new MenuItem { Style = itemStyle, Header = "分享…" };
        share.Click += (_, _) => shareSelection(control);
        menu.Items.Add(share);
        menu.Items.Add(new Separator { Style = (Style)panel.FindResource("PanelMenuDivider") });
        var spelling = new MenuItem { Style = itemStyle, Header = "拼写与语法" };
        var showSpellingPanel = new MenuItem { Style = itemStyle, Header = "显示拼写面板…" };
        showSpellingPanel.Click += async (_, _) =>
        {
            await Dispatcher.Yield(DispatcherPriority.Input);
            await checkSpelling(control, true);
        };
        var checkDocument = new MenuItem { Style = itemStyle, Header = "立即检查文稿" };
        checkDocument.Click += async (_, _) =>
        {
            await Dispatcher.Yield(DispatcherPriority.Input);
            await checkSpelling(control, false);
        };
        spelling.Items.Add(showSpellingPanel);
        spelling.Items.Add(checkDocument);
        menu.Items.Add(spelling);
        var speech = new MenuItem { Style = itemStyle, Header = "语音" };
        var start = new MenuItem { Style = itemStyle, Header = "开始朗读" };
        var stop = new MenuItem { Style = itemStyle, Header = "停止朗读", IsEnabled = false };
        start.Click += (_, _) => speak(control);
        stop.Click += (_, _) => panel.PreviewSpeech.Stop();
        speech.Items.Add(start);
        speech.Items.Add(stop);
        speech.SubmenuOpened += (_, _) => stop.IsEnabled = panel.PreviewSpeech.IsSpeaking;
        menu.Items.Add(speech);
        menu.Opened += (_, _) =>
        {
            term = SelectedLookupTerm(control);
            lookup.Visibility = term is null ? Visibility.Collapsed : Visibility.Visible;
            lookup.Header = term is null ? "" : $"查找“{term}”";
            var hasTranslationSelection = term is not null || CanReadSelection(control, PreviewTranslationSession.MaxTextLength);
            translate.Visibility = hasTranslationSelection ? Visibility.Visible : Visibility.Collapsed;
            translate.Header = term is { Length: <= 36 } ? $"翻译“{term}”" : "翻译选区…";
            lookupDivider.Visibility = hasTranslationSelection ? Visibility.Visible : Visibility.Collapsed;
            share.IsEnabled = HasSelection(control);
            spelling.IsEnabled = start.IsEnabled = control is not TextBox plain || plain.Text.Length > 0;
            stop.IsEnabled = panel.PreviewSpeech.IsSpeaking;
            if (!panel.ShowPreviewsDuringCapture &&
                (PresentationSource.FromVisual(menu) is not HwndSource source ||
                 !NativeMethods.SetWindowDisplayAffinity(source.Handle, 0x11)))
                menu.IsOpen = false;
        };
        return menu;
    }

    private static bool HasSelection(TextBoxBase control) =>
        control is TextBox text ? text.SelectionLength != 0 : control is RichTextBox rich && !rich.Selection.IsEmpty;

    private static string? SelectedLookupTerm(TextBoxBase control)
    {
        const int limit = PreviewLookupDictionary.MaxTermLength;
        var term = SelectedText(control, limit).Trim();
        return term.Length is > 0 and <= limit && !term.Contains('\r') && !term.Contains('\n') &&
            term.EnumerateRunes().Any(Rune.IsLetterOrDigit) ? term : null;
    }

    private static bool CanReadSelection(TextBoxBase control, int limit) => control switch
    {
        TextBox plain => plain.SelectionLength > 0 && plain.SelectionLength <= limit,
        RichTextBox rich => !rich.Selection.IsEmpty && rich.Selection.Start.GetOffsetToPosition(rich.Selection.End) <= limit * 2,
        _ => false
    };

    private static string SelectedText(TextBoxBase control, int limit)
    {
        if (!CanReadSelection(control, limit)) return "";
        return control switch
        {
            TextBox plain => plain.SelectedText,
            LongPlainTextPreview longText => longText.ReadSelectedOriginalText(),
            RichCardPreview formatted => formatted.ReadSelectedPlainText(),
            _ => ""
        };
    }

    private static void ClearSelection(TextBoxBase control)
    {
        if (control is TextBox text) text.Select(text.CaretIndex, 0);
        else if (control is RichTextBox rich) rich.Selection.Select(rich.CaretPosition, rich.CaretPosition);
    }

    private static bool SelectWordAt(TextBoxBase control, Point point)
    {
        if (control is TextBox plain)
        {
            var index = plain.GetCharacterIndexFromPoint(point, snapToText: true);
            if (index < 0) return false;
            if (index >= plain.SelectionStart && index < plain.SelectionStart + plain.SelectionLength) return true;
            if (WordRange(plain.Text, index) is not { } range) return false;
            plain.Select(range.Start, range.Length);
            return true;
        }
        if (control is not RichTextBox rich || rich.GetPositionFromPoint(point, snapToText: true) is not { } position)
            return false;
        if (!rich.Selection.IsEmpty)
        {
            var from = position.CompareTo(rich.Selection.Start);
            var to = position.CompareTo(rich.Selection.End);
            if ((from > 0 || from == 0 && position.LogicalDirection == LogicalDirection.Forward) &&
                (to < 0 || to == 0 && position.LogicalDirection == LogicalDirection.Backward)) return true;
        }
        if (rich is LongPlainTextPreview longText) return longText.SelectWordAt(position);

        var before = new StringBuilder();
        var after = new StringBuilder();
        WalkInlineText(position, -129, before);
        WalkInlineText(position, 129, after);
        var hit = before.Length - (position.LogicalDirection == LogicalDirection.Backward && before.Length > 0 ? 1 : 0);
        if (WordRange(before.ToString() + after, hit) is not { } word) return false;
        rich.Selection.Select(WalkInlineText(position, word.Start - before.Length),
            WalkInlineText(position, word.Start + word.Length - before.Length));
        return true;
    }

    private static TextPointer WalkInlineText(TextPointer position, int offset, StringBuilder? sample = null)
    {
        var direction = offset < 0 ? LogicalDirection.Backward : LogicalDirection.Forward;
        var sign = offset < 0 ? -1 : 1;
        var remaining = Math.Abs(offset);
        while (remaining > 0)
        {
            if (position.GetPointerContext(direction) == TextPointerContext.Text)
            {
                var count = Math.Min(remaining, position.GetTextRunLength(direction));
                var next = position.GetPositionAtOffset(sign * count, direction)!;
                if (sample is not null)
                {
                    var buffer = new char[count];
                    var from = sign < 0 ? next : position;
                    var read = from.GetTextInRun(LogicalDirection.Forward, buffer, 0, count);
                    if (sign < 0) sample.Insert(0, buffer, 0, read);
                    else sample.Append(buffer, 0, read);
                }
                position = next;
                remaining -= count;
            }
            else if (position.GetAdjacentElement(direction) is Run or Span &&
                position.GetNextContextPosition(direction) is { } next)
            {
                // Formatting boundaries inside a word have no character offset.
                position = next;
            }
            else break;
        }
        return position;
    }

    internal static (int Start, int Length)? WordRange(string text, int index)
    {
        if ((uint)index >= (uint)text.Length || char.IsWhiteSpace(text[index])) return null;
        if (index > 0 && char.IsLowSurrogate(text[index]) && char.IsHighSurrogate(text[index - 1])) index--;
        var start = Math.Max(0, index - 128);
        var end = Math.Min(text.Length, index + 129);
        if (start > 0 && char.IsLowSurrogate(text[start])) start--;
        if (end < text.Length && char.IsLowSurrogate(text[end])) end++;
        var sample = text[start..end];
        var relativeIndex = index - start;
        var language = CultureInfo.CurrentUICulture.Name;
        if (text[index] is >= '\u3400' and <= '\u9FFF' && !language.StartsWith("ja", StringComparison.OrdinalIgnoreCase))
            language = "zh-Hans";
        if (language.Length == 0) language = "und";
        try
        {
            if (!Segmenters.TryGetValue(language, out var segmenter))
                Segmenters.Add(language, segmenter = new WordsSegmenter(language));
            if (segmenter.GetTokenAt(sample, (uint)relativeIndex) is { SourceTextSegment: var token } &&
                token.StartPosition <= relativeIndex && relativeIndex < token.StartPosition + token.Length)
                return (start + (int)token.StartPosition, (int)token.Length);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or
            System.Runtime.InteropServices.COMException)
        {
            // Some systems have no segmenter for the requested language.
        }
        var graphemes = StringInfo.GetTextElementEnumerator(sample);
        while (graphemes.MoveNext())
        {
            var grapheme = graphemes.GetTextElement();
            if (graphemes.ElementIndex + grapheme.Length > relativeIndex)
                return (start + graphemes.ElementIndex, grapheme.Length);
        }
        return null;
    }
}
