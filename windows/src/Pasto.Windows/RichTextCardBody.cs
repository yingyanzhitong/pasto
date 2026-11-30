using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed class RichTextCardBody : TextBlock
{
    private const int MaximumBytes = 128 * 1024;
    private const int MaximumCharacters = 500;
    private static readonly SemaphoreSlim ParserSlots = new(2, 2);
    private static readonly FileCardPreviewCache Cache = new(ReadAsync);
    private static readonly FormattedBody Empty = new([], null, 0);
    private string? _path;
    private CancellationTokenSource? _pending;
    private FormattedBody? _body;

    public static readonly DependencyProperty EntryProperty = DependencyProperty.Register(
        nameof(Entry), typeof(ClipboardEntry), typeof(RichTextCardBody),
        new PropertyMetadata(null, (sender, _) => ((RichTextCardBody)sender).ShowBody()));

    public static readonly DependencyProperty SurfaceBrushProperty = DependencyProperty.Register(
        nameof(SurfaceBrush), typeof(Brush), typeof(RichTextCardBody));
    public static readonly DependencyProperty HasAuthoredSurfaceProperty = DependencyProperty.Register(
        nameof(HasAuthoredSurface), typeof(bool), typeof(RichTextCardBody));

    public static readonly DependencyProperty FadeBrushProperty = DependencyProperty.Register(
        nameof(FadeBrush), typeof(Brush), typeof(RichTextCardBody));

    public static readonly DependencyProperty DetailBrushProperty = DependencyProperty.Register(
        nameof(DetailBrush), typeof(Brush), typeof(RichTextCardBody));
    public static readonly DependencyProperty FooterTextProperty = DependencyProperty.Register(
        nameof(FooterText), typeof(string), typeof(RichTextCardBody));

    public ClipboardEntry? Entry
    {
        get => (ClipboardEntry?)GetValue(EntryProperty);
        set => SetValue(EntryProperty, value);
    }

    public Brush? SurfaceBrush => (Brush?)GetValue(SurfaceBrushProperty);
    public bool HasAuthoredSurface => (bool)GetValue(HasAuthoredSurfaceProperty);
    public Brush? FadeBrush => (Brush?)GetValue(FadeBrushProperty);
    public Brush? DetailBrush => (Brush?)GetValue(DetailBrushProperty);
    public string? FooterText => (string?)GetValue(FooterTextProperty);

    public RichTextCardBody()
    {
        Loaded += (_, _) => ShowBody();
        IsVisibleChanged += (_, _) => ShowBody();
        Unloaded += (_, _) => Reset();
    }

    private void Reset()
    {
        CancelRead();
        _path = null;
        DisplayFallback();
    }

    private void CancelRead()
    {
        _pending?.Cancel();
        _pending?.Dispose();
        _pending = null;
    }

    private void DisplayFallback()
    {
        if (_body is not null) Inlines.Clear();
        _body = null;
        ClearAuthoredSurface();
        ShowFallback();
    }

    private void ClearAuthoredSurface()
    {
        if (!HasAuthoredSurface) return;
        ClearValue(SurfaceBrushProperty);
        ClearValue(FadeBrushProperty);
        ClearValue(DetailBrushProperty);
        ClearValue(HasAuthoredSurfaceProperty);
    }

    private void ShowFallback()
    {
        var preview = Entry?.Preview ?? "";
        if (Entry is not { Kind: ClipboardKind.Text } entry)
        {
            Text = preview;
            SetValue(FooterTextProperty, Entry?.Source ?? "");
            return;
        }

        var sampleLength = Math.Min(preview.Length, MaximumCharacters);
        if (sampleLength != 0 && char.IsHighSurrogate(preview[sampleLength - 1])) sampleLength--;
        Text = preview[..sampleLength];
        var detail = entry.TextLength is int length ? FormatLength(length)
            : preview.Length >= ClipboardRepository.SummaryLength &&
              preview.EnumerateRunes().Count() >= ClipboardRepository.SummaryLength ? "长文本" : FormatLength(preview.Length);
        SetValue(FooterTextProperty, detail);
    }

    private static string FormatLength(int length) => $"{length:N0} 个字符";

    private async void ShowBody()
    {
        var path = IsLoaded && IsVisible ? Entry?.RichTextPath : null;
        if (path == _path)
        {
            if (_body is null) ShowFallback();
            return;
        }

        CancelRead();
        _path = path;
        if (path is null)
        {
            DisplayFallback();
            return;
        }
        var key = new FileCardPreviewCache.Key(path, default);
        if (Cache.Find(key) is FormattedBody cached)
        {
            if (cached.Spans.Length != 0) ApplyBody(cached);
            else DisplayFallback();
            return;
        }
        DisplayFallback();
        var pending = _pending = new CancellationTokenSource();
        var token = pending.Token;
        try
        {
            if (await Cache.LoadAsync(key, token) is FormattedBody { Spans.Length: > 0 } body)
            {
                await Dispatcher.InvokeAsync(() =>
                {
                    if (ReferenceEquals(_pending, pending)) ApplyBody(body);
                }, DispatcherPriority.Background, token);
            }
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (ReferenceEquals(_pending, pending))
            {
                _pending = null;
                pending.Dispose();
            }
        }
    }

    private void ApplyBody(FormattedBody body)
    {
        _body = body;
        SetValue(FooterTextProperty, FormatLength(body.Length));
        Inlines.Clear();
        Brush? defaultInk = null;
        if (body.Surface is Color surface)
        {
            var light = RichPreviewColors.IsLight(surface);
            defaultInk = light ? Brushes.Black : Brushes.White;
            SetValue(SurfaceBrushProperty, FrozenBrush(surface));
            SetValue(DetailBrushProperty, light ? Brushes.DimGray : Brushes.LightGray);
            var transparent = Color.FromArgb(0, surface.R, surface.G, surface.B);
            var gradient = new LinearGradientBrush(transparent, surface, 90);
            gradient.Freeze();
            SetValue(FadeBrushProperty, gradient);
            SetValue(HasAuthoredSurfaceProperty, true);
        }
        else ClearAuthoredSurface();
        foreach (var span in body.Spans)
        {
            var run = new Run(span.Text) { FontWeight = span.Weight, FontStyle = span.Style };
            if (span.Foreground is Color foreground) run.Foreground = FrozenBrush(foreground);
            else if (defaultInk is not null) run.Foreground = defaultInk;
            if (span.Background is Color background) run.Background = FrozenBrush(background);
            if (span.Font is not null) run.FontFamily = new FontFamily(span.Font);
            // WPF converts RTF points to 96-DPI units. Use the source point size in the card layout.
            if (span.Size is double size) run.FontSize = size * 72 / 96;
            if (span.Underline || span.Strike)
            {
                var decorations = new TextDecorationCollection();
                if (span.Underline) decorations.Add(System.Windows.TextDecorations.Underline);
                if (span.Strike) decorations.Add(System.Windows.TextDecorations.Strikethrough);
                decorations.Freeze();
                run.TextDecorations = decorations;
            }
            Inlines.Add(run);
        }
    }

    private static SolidColorBrush FrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static async Task<object?> ReadAsync(string path, string? _, CancellationToken token)
    {
        await ParserSlots.WaitAsync(token).ConfigureAwait(false);
        try
        {
            return await Task.Run(() =>
            {
                using var stream = File.OpenRead(path);
                if (stream.Length is 0 or > MaximumBytes) return Empty;
                var bytes = new byte[stream.Length];
                stream.ReadExactly(bytes);
                token.ThrowIfCancellationRequested();
                return ClipboardSelectionFormats.ReadRichText(bytes) is { } document ? Describe(document) : Empty;
            }, token).ConfigureAwait(false);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return Empty; }
        finally { ParserSlots.Release(); }
    }

    private sealed record FormattedBody(CardSpan[] Spans, Color? Surface, int Length);
    private sealed record CardSpan(string Text, FontWeight Weight, FontStyle Style, string? Font = null, double? Size = null,
        Color? Foreground = null, Color? Background = null, bool Underline = false, bool Strike = false);

    private static FormattedBody Describe(FlowDocument document)
    {
        var spans = new List<CardSpan>();
        var buffer = new char[MaximumCharacters];
        var remaining = MaximumCharacters;
        for (TextPointer? cursor = document.ContentStart; cursor is not null && remaining > 0;
             cursor = cursor.GetNextContextPosition(LogicalDirection.Forward))
        {
            var context = cursor.GetPointerContext(LogicalDirection.Forward);
            if (context == TextPointerContext.ElementStart &&
                (cursor.GetAdjacentElement(LogicalDirection.Forward) is LineBreak ||
                 spans.Count != 0 && cursor.GetAdjacentElement(LogicalDirection.Forward) is Paragraph))
            {
                spans.Add(new("\n", FontWeights.Normal, FontStyles.Normal));
                remaining--;
            }
            if (context != TextPointerContext.Text) continue;

            var length = cursor.GetTextInRun(LogicalDirection.Forward, buffer, 0, remaining);
            if (length == 0) continue;
            remaining -= length;
            if (char.IsHighSurrogate(buffer[length - 1])) length--;
            if (length == 0) continue;
            var parent = cursor.Parent;
            var underlined = false;
            var struck = false;
            for (var node = parent; node is Inline inline; node = inline.Parent)
            {
                if (inline.TextDecorations is not { Count: > 0 } decorations) continue;
                foreach (var decoration in decorations)
                {
                    underlined |= decoration.Location == TextDecorationLocation.Underline;
                    struck |= decoration.Location == TextDecorationLocation.Strikethrough;
                }
            }
            spans.Add(new(new string(buffer, 0, length),
                parent?.GetValue(TextElement.FontWeightProperty) is FontWeight weight ? weight : FontWeights.Normal,
                parent?.GetValue(TextElement.FontStyleProperty) is FontStyle style ? style : FontStyles.Normal,
                (AuthoredValue(parent, TextElement.FontFamilyProperty) as FontFamily)?.Source,
                AuthoredValue(parent, TextElement.FontSizeProperty) as double?,
                (AuthoredValue(parent, TextElement.ForegroundProperty) as SolidColorBrush)?.Color,
                (AuthoredValue(parent, TextElement.BackgroundProperty) as SolidColorBrush)?.Color,
                underlined, struck));
        }
        var highlighted = DominantColor(spans, span => span.Background);
        var ink = DominantColor(spans, span => span.Foreground);
        var surface = highlighted is { A: 255 } opaque ? opaque
            : ink is Color foreground ? (RichPreviewColors.IsLight(foreground) ? Color.FromRgb(30, 30, 30) : Colors.White)
            : (Color?)null;
        var textLength = ClipboardSelectionFormats.DocumentText(document).Replace("\r\n", "\n", StringComparison.Ordinal).Length;
        return new(spans.ToArray(), surface, textLength);
    }

    private static object? AuthoredValue(DependencyObject? element, DependencyProperty property)
    {
        for (var node = element as FrameworkContentElement; node is not null; node = node.Parent as FrameworkContentElement)
        {
            var value = node.ReadLocalValue(property);
            if (value != DependencyProperty.UnsetValue) return value;
        }
        return null;
    }

    private static Color? DominantColor(List<CardSpan> spans, Func<CardSpan, Color?> colorForSpan) =>
        spans.GroupBy(colorForSpan).OrderByDescending(group => group.Sum(span => span.Text.Length)).FirstOrDefault()?.Key;
}
