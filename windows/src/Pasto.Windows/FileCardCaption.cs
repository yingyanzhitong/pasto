using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed class FileCardCaption : Control
{
    private const double LineHeight = 15;
    private const double MaximumHeight = LineHeight * 2;
    private string _caption = "";
    private bool _multiple;
    private int[]? _characterStarts;
    private FormattedText? _layout;
    private (double Width, double Dpi, FontFamily Family, FontStyle Style, FontWeight Weight, FontStretch Stretch, double Size)? _layoutKey;

    public static readonly DependencyProperty EntryProperty = DependencyProperty.Register(
        nameof(Entry), typeof(ClipboardEntry), typeof(FileCardCaption),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, (sender, _) =>
            ((FileCardCaption)sender).UpdateEntry()));

    public ClipboardEntry? Entry
    {
        get => (ClipboardEntry?)GetValue(EntryProperty);
        set => SetValue(EntryProperty, value);
    }

    internal string DisplayedText { get; private set; } = "";

    static FileCardCaption() => ForegroundProperty.OverrideMetadata(typeof(FileCardCaption),
        new FrameworkPropertyMetadata(Brushes.Black, FrameworkPropertyMetadataOptions.AffectsRender));

    private void UpdateEntry()
    {
        var multiple = Entry is { } item && (item.FileCount > 1 || item.Preview.Contains('\n'));
        var caption = multiple ? "多个文件" : Entry?.FilePath ?? "";
        if (_caption == caption && _multiple == multiple) return;
        _caption = caption;
        _multiple = multiple;
        _characterStarts = null;
        _layoutKey = null;
        ToolTip = null;
        AutomationProperties.SetName(this, caption);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = Math.Min(availableSize.Width, PanelWindow.MaximumPanelHeight);
        EnsureLayout(width);
        return new Size(_layout?.WidthIncludingTrailingWhitespace ?? 0, _layout?.Height ?? 0);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        EnsureLayout(finalSize.Width);
        return finalSize;
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (_layout is not { } layout) return;
        drawingContext.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        layout.SetForegroundBrush(Foreground ?? Brushes.Transparent);
        drawingContext.DrawText(layout, default);
    }

    private void EnsureLayout(double width)
    {
        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var key = (width, pixelsPerDip, FontFamily, FontStyle, FontWeight, FontStretch, FontSize);
        if (_layoutKey is { } previous && previous.Equals(key)) return;
        _layoutKey = key;
        _layout = null;
        DisplayedText = "";
        ToolTip = null;
        if (width <= 0 || _caption.Length == 0) return;

        var font = new Typeface(FontFamily, FontStyle, FontWeight, FontStretch);
        FormattedText Format(string text) => new(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            font, FontSize, Foreground ?? Brushes.Transparent, pixelsPerDip)
        {
            MaxTextWidth = width,
            MaxLineCount = 3,
            LineHeight = LineHeight,
            Trimming = TextTrimming.None,
            TextAlignment = _multiple ? TextAlignment.Center : TextAlignment.Left
        };
        bool Fits(FormattedText layout) => layout.Height <= MaximumHeight + 0.001 &&
            layout.WidthIncludingTrailingWhitespace <= width + 0.001;

        var full = Format(_caption);
        if (Fits(full))
        {
            DisplayedText = _caption;
            _layout = full;
            return;
        }

        ToolTip = _caption;
        var ellipsis = Format("…");
        if (!Fits(ellipsis)) return;
        _layout = ellipsis;
        DisplayedText = "…";
        var starts = _characterStarts ??= StringInfo.ParseCombiningCharacters(_caption);
        var low = 0;
        var high = starts.Length - 1;
        while (low < high)
        {
            var count = low + (high - low + 1) / 2;
            var candidate = "…" + _caption[starts[^count]..];
            var layout = Format(candidate);
            if (Fits(layout))
            {
                low = count;
                DisplayedText = candidate;
                _layout = layout;
            }
            else high = count - 1;
        }
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new CaptionPeer(this);

    private sealed class CaptionPeer(FileCardCaption owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;
    }
}
