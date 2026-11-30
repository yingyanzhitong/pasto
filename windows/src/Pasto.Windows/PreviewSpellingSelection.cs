using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;

namespace Pasto.Windows;

internal sealed record PreviewSpellingFinding(string Word, string Language);

internal sealed class PreviewSpellingSelection : IDisposable
{
    private readonly string _text;
    private readonly List<Segment> _segments = [];
    private readonly CancellationTokenSource _lifetime = new();
    private readonly HashSet<string> _ignored = new(StringComparer.OrdinalIgnoreCase);
    private Task<string[]>? _installedLanguages;
    private Task<string[]>? _detectedLanguages;
    private string? _language;
    private Task<PreviewSpellingRange[]>? _ranges;
    private int _request;

    private sealed record Segment(int Offset, int Length, TextPointer Start, TextPointer End);

    internal PreviewSpellingSelection(TextBoxBase editor)
    {
        Editor = editor;
        _text = editor switch
        {
            TextBox plain => plain.Text,
            LongPlainTextPreview longText => longText.OriginalText,
            RichCardPreview rich => CaptureRichText(rich.Document),
            _ => ""
        };
    }

    internal TextBoxBase Editor { get; }
    internal string? RequestedLanguage { get; set; }

    internal async Task<string[]> InstalledLanguagesAsync()
    {
        var read = _installedLanguages ??= PreviewSpelling.InstalledLanguagesAsync(_lifetime.Token);
        try { return await read; }
        catch
        {
            if (ReferenceEquals(_installedLanguages, read)) _installedLanguages = null;
            throw;
        }
    }

    internal async Task<PreviewSpellingFinding?> CheckNextAsync(Action unavailable, bool includeCurrent = false,
        CancellationToken callerToken = default, bool focusEditor = true)
    {
        if (callerToken.IsCancellationRequested) return null;
        var request = ++_request;
        var selection = ReadSelection();
        var token = _lifetime.Token;
        var position = includeCurrent ? selection.Start : selection.End;
        var keyboard = InputLanguageManager.Current.CurrentInputLanguage.IetfLanguageTag;
        var requestedLanguage = RequestedLanguage;
        Task<PreviewSpellingRange[]>? read = null;
        try
        {
            var detection = requestedLanguage is null
                ? _detectedLanguages ??= PreviewSpellingLanguage.DetectAsync(_text, token) : null;
            var installed = await InstalledLanguagesAsync().WaitAsync(callerToken);
            var detected = detection is null ? [] : await detection.WaitAsync(callerToken);
            if (!IsCurrent()) return null;
            var language = requestedLanguage ?? PreviewSpellingLanguage.Choose(installed, detected, keyboard);
            if (language is null)
            {
                unavailable();
                return null;
            }
            if (_language != language)
            {
                _language = language;
                _ranges = null;
            }
            using var scan = _text.Length > 32_768 && callerToken.CanBeCanceled
                ? CancellationTokenSource.CreateLinkedTokenSource(token, callerToken) : null;
            read = _text.Length > 32_768
                ? PreviewSpelling.ReadAsync(_text, language, scan?.Token ?? token, position,
                    _ignored.Count == 0 ? null : new HashSet<string>(_ignored, StringComparer.OrdinalIgnoreCase))
                : _ranges ??= PreviewSpelling.ReadAsync(_text, language, token);
            var ranges = await read.WaitAsync(callerToken);
            if (!IsCurrent()) return null;
            IReadOnlyList<PreviewSpellingRange> remaining = _ignored.Count == 0 ? ranges :
                PreviewSpelling.WithoutIgnored(ranges, _text, _ignored).ToArray();
            if (PreviewSpellingRange.Next(remaining, position) is not { } next) return null;
            Select(next, focusEditor);
            return new(_text.Substring(next.Start, next.Length), language);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested || callerToken.IsCancellationRequested) { }
        catch (Exception error) when (error is COMException or NotSupportedException)
        {
            if (ReferenceEquals(_ranges, read)) _ranges = null;
            if (IsCurrent()) unavailable();
        }
        return null;

        bool IsCurrent() => !token.IsCancellationRequested && !callerToken.IsCancellationRequested &&
            request == _request && Editor.IsVisible && ReadSelection() == selection;
    }

    internal void Ignore(string word) => _ignored.Add(word);

    internal void InvalidatePendingChecks() => _request++;

    private (int Start, int End) ReadSelection() => Editor switch
    {
        TextBox plain => (plain.SelectionStart, plain.SelectionStart + plain.SelectionLength),
        LongPlainTextPreview longText => longText.OriginalSelectionRange(),
        RichCardPreview rich => (OffsetOf(rich.Selection.Start), OffsetOf(rich.Selection.End)),
        _ => (0, 0)
    };

    private void Select(PreviewSpellingRange range, bool focusEditor)
    {
        if (focusEditor) Editor.Focus();
        if (Editor is TextBox plain)
        {
            plain.Select(range.Start, range.Length);
            var line = plain.GetLineIndexFromCharacterIndex(range.Start);
            if (line >= 0 && (line < plain.GetFirstVisibleLineIndex() || line > plain.GetLastVisibleLineIndex()))
                plain.ScrollToLine(line);
        }
        else if (Editor is LongPlainTextPreview longText)
        {
            longText.SelectOriginalRange(range.Start, range.Length);
            RevealRichSelection(longText);
        }
        else if (Editor is RichCardPreview rich &&
            PointerAt(range.Start, LogicalDirection.Forward) is { } start &&
            PointerAt(range.Start + range.Length, LogicalDirection.Backward) is { } end)
        {
            rich.Selection.Select(start, end);
            RevealRichSelection(rich);
        }
    }

    private static void RevealRichSelection(RichTextBox editor)
    {
        var start = editor.Selection.Start;
        if (!start.HasValidLayout) return;
        var bounds = start.GetCharacterRect(LogicalDirection.Forward);
        if (bounds.IsEmpty) return;
        var move = bounds.Top < 0 ? bounds.Top : Math.Max(0, bounds.Bottom - editor.ViewportHeight);
        if (move != 0) editor.ScrollToVerticalOffset(editor.VerticalOffset + move);
    }

    private string CaptureRichText(FlowDocument document)
    {
        var text = new StringBuilder();
        for (var cursor = document.ContentStart; cursor.CompareTo(document.ContentEnd) < 0;)
        {
            var context = cursor.GetPointerContext(LogicalDirection.Forward);
            if (context == TextPointerContext.Text)
            {
                var run = cursor.GetTextInRun(LogicalDirection.Forward);
                var end = cursor.GetPositionAtOffset(run.Length, LogicalDirection.Backward)!;
                _segments.Add(new(text.Length, run.Length, cursor, end));
                text.Append(run);
                cursor = end;
            }
            else
            {
                if (context == TextPointerContext.ElementEnd &&
                    cursor.GetAdjacentElement(LogicalDirection.Forward) is Paragraph or LineBreak or TableCell)
                    text.Append('\n');
                cursor = cursor.GetNextContextPosition(LogicalDirection.Forward) ?? document.ContentEnd;
            }
        }
        return text.ToString();
    }

    private int OffsetOf(TextPointer pointer)
    {
        foreach (var segment in _segments)
        {
            if (pointer.CompareTo(segment.Start) <= 0) return segment.Offset;
            if (pointer.CompareTo(segment.End) <= 0)
                return segment.Offset + segment.Start.GetOffsetToPosition(pointer);
        }
        return _text.Length;
    }

    private TextPointer? PointerAt(int offset, LogicalDirection direction)
    {
        foreach (var segment in _segments)
        {
            if (offset < segment.Offset) return null;
            var end = segment.Offset + segment.Length;
            if (offset < end || offset == end && direction == LogicalDirection.Backward)
                return segment.Start.GetPositionAtOffset(offset - segment.Offset, direction);
        }
        return null;
    }

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
    }
}
