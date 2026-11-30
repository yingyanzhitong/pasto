using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Xml;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed partial class ImagePreviewCanvas
{
    private static readonly Brush SelectedText = Freeze(new SolidColorBrush(Color.FromArgb(96, 0, 122, 255)));
    private static readonly Brush DetectedWord = Freeze(new SolidColorBrush(Color.FromArgb(46, 91, 143, 228)));
    private static readonly Brush TextButton = Freeze(new SolidColorBrush(Color.FromArgb(214, 40, 40, 40)));
    private static readonly Pen TextGlyphPen = Freeze(new Pen(Brushes.White, 1.15));
    private static readonly Geometry TextGlyph = Freeze(Geometry.Parse(
        "M 4,8 V 4 H 8 M 14,4 H 18 V 8 M 18,14 V 18 H 14 M 8,18 H 4 V 14 M 8,8 H 14 M 8,11 H 14 M 8,14 H 12"));
    private static readonly Geometry ActionChevron = Freeze(Geometry.Parse("M 5,7 L 9,11 L 13,7"));
    private ImageTextLayout _layout = ImageTextLayout.Empty;
    private int _textAnchor = -1;
    private int _textStart = -1;
    private int _textEnd = -1;
    private bool _selectingText;
    private bool _showDetectedWords;
    private bool _recognitionFinished;
    private CancellationTokenSource? _textRead;
    private Action<string>? _copyText;
    private Action<string>? _openTextTarget;
    private ImageTextTarget? _hoverTarget;
    private ImageTextTarget? _pressedTarget;

    internal ImageTextLayout TextLayout => _layout;
    internal Rect? HoveredTextAction => _hoverTarget is { } target ? TextActionBounds(target) : null;
    internal string SelectedImageText => _layout.Selection(_textStart, _textEnd);
    private bool HasTextSelection => _textStart >= 0;

    internal void EnableImageText(byte[] png, Action<string> copy, Action<string> openTarget)
    {
        _copyText = copy;
        _openTextTarget = openTarget;
        Loaded += (_, _) => _ = ReadImageTextAsync(png);
        Unloaded += (_, _) =>
        {
            _textRead?.Cancel();
            if (ContextMenu is { } menu) menu.IsOpen = false;
        };
    }

    private async Task ReadImageTextAsync(byte[] png)
    {
        if (_recognitionFinished || _textRead is not null) return;
        using var cancellation = new CancellationTokenSource();
        _textRead = cancellation;
        try
        {
            var layout = await ImageTextRecognition.ReadAsync(png, cancellation.Token);
            if (cancellation.IsCancellationRequested) return;
            _recognitionFinished = true;
            _layout = layout;
            if (layout.Glyphs.Count == 0) return;
            Focusable = true;
            AutomationProperties.SetHelpText(this, "拖动选取图中文字，按 Ctrl+C 复制");
            InvalidateVisual();
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
            Win32Exception or ArgumentException or FileFormatException or NotSupportedException or XmlException)
        {
            _recognitionFinished = true;
        }
        finally
        {
            _textRead = null;
            if (cancellation.IsCancellationRequested && IsLoaded) _ = ReadImageTextAsync(png);
        }
    }

    private Rect TextButtonBounds => new(Math.Max(0, ActualWidth - 34), Math.Max(0, ActualHeight - 34), 26, 26);

    private void DrawImageText(DrawingContext drawing)
    {
        if (_layout.Glyphs.Count == 0) return;
        if (_showDetectedWords) PaintTextRange(drawing, 0, _layout.Glyphs.Count, DetectedWord, byWord: true);
        if (HasTextSelection) PaintTextRange(drawing, _textStart, _textEnd, SelectedText, byWord: false);
        if (HoveredTextAction is { } action)
        {
            drawing.DrawRoundedRectangle(TextButton, null, action, 5, 5);
            drawing.PushTransform(new TranslateTransform(action.X, action.Y));
            drawing.DrawGeometry(null, TextGlyphPen, ActionChevron);
            drawing.Pop();
        }
        var button = TextButtonBounds;
        drawing.DrawRoundedRectangle(_showDetectedWords ? Brushes.DodgerBlue : TextButton, null, button, 13, 13);
        drawing.PushTransform(new TranslateTransform(button.X + 2, button.Y + 2));
        drawing.DrawGeometry(null, TextGlyphPen, TextGlyph);
        drawing.Pop();
    }

    private void PaintTextRange(DrawingContext drawing, int start, int end, Brush brush, bool byWord)
    {
        var glyphs = _layout.Glyphs;
        var group = Rect.Empty;
        for (var current = start; current < end; current++)
        {
            group.Union(GetGlyphRect(current));
            if (current + 1 < end && glyphs[current].Line == glyphs[current + 1].Line &&
                (!byWord || glyphs[current].Word == glyphs[current + 1].Word)) continue;
            drawing.DrawRoundedRectangle(brush, null, group, 2, 2);
            group = Rect.Empty;
        }
    }

    private bool HandleTextMouseDown(MouseButtonEventArgs args)
    {
        if (_layout.Glyphs.Count == 0 || args.StylusDevice is not null) return false;
        var point = args.GetPosition(this);
        if (_hoverTarget is { } target && TextActionBounds(target).Contains(point))
        {
            if (CaptureMouse()) _pressedTarget = target;
            return args.Handled = true;
        }
        if (TextButtonBounds.Contains(point))
        {
            _showDetectedWords = !_showDetectedWords;
            Focus();
            InvalidateVisual();
            return args.Handled = true;
        }
        var index = HitGlyph(point, nearest: false);
        if (index < 0)
        {
            _textAnchor = -1;
            SelectText(-1, -1);
            return false;
        }
        Focus();
        _selectingText = CaptureMouse();
        var extend = (Keyboard.Modifiers & ModifierKeys.Shift) != 0 && _textAnchor >= 0;
        if (!extend) _textAnchor = index;
        ExtendTextSelection(index);
        return args.Handled = true;
    }

    private bool HandleTextMouseMove(MouseEventArgs args)
    {
        var point = args.GetPosition(this);
        if (!_selectingText)
        {
            if (_drag is null && _layout.Targets.Count > 0)
            {
                if (_hoverTarget is { } target)
                {
                    var action = TextActionBounds(target);
                    action.Inflate(3, 2);
                    if (action.Contains(point)) return false;
                }
                UpdateHoverTarget(TargetAt(HitGlyph(point, nearest: false)));
            }
            return false;
        }
        UpdateHoverTarget(null);
        ExtendTextSelection(HitGlyph(point, nearest: true));
        return args.Handled = true;
    }

    private bool ReleaseTextSelection(MouseButtonEventArgs args)
    {
        if (_pressedTarget is { } target)
        {
            var click = TextActionBounds(target).Contains(args.GetPosition(this));
            ReleaseMouseCapture();
            if (click) ShowTextTargetMenu(target);
            return args.Handled = true;
        }
        if (!_selectingText) return false;
        var point = args.GetPosition(this);
        ExtendTextSelection(HitGlyph(point, nearest: true));
        ReleaseMouseCapture();
        return args.Handled = true;
    }

    protected override void OnQueryCursor(QueryCursorEventArgs args)
    {
        base.OnQueryCursor(args);
        if (_drag is not null || _layout.Glyphs.Count == 0) return;
        var point = args.GetPosition(this);
        if (TextButtonBounds.Contains(point) || _hoverTarget is { } target && TextActionBounds(target).Contains(point))
            args.Cursor = Cursors.Hand;
        else if (_selectingText || HitGlyph(point, nearest: false) >= 0) args.Cursor = Cursors.IBeam;
        else return;
        args.Handled = true;
    }

    protected override void OnMouseLeave(MouseEventArgs args)
    {
        base.OnMouseLeave(args);
        UpdateHoverTarget(null);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs args)
    {
        base.OnPreviewKeyDown(args);
        if (_layout.Glyphs.Count == 0 || Keyboard.Modifiers != ModifierKeys.Control) return;
        if (args.Key == Key.A)
        {
            _textAnchor = 0;
            SelectText(0, _layout.Glyphs.Count);
        }
        else if (args.Key == Key.C && HasTextSelection) CopyImageText();
        else return;
        args.Handled = true;
    }

    protected override void OnMouseRightButtonUp(MouseButtonEventArgs args)
    {
        base.OnMouseRightButtonUp(args);
        if (_layout.Glyphs.Count == 0) return;
        var glyph = HitGlyph(args.GetPosition(this), nearest: false);
        if (glyph < 0 && !HasTextSelection) return;
        if (TargetAt(glyph) is { } target)
        {
            ShowTextTargetMenu(target);
            args.Handled = true;
            return;
        }
        if (glyph >= 0 && (glyph < _textStart || glyph >= _textEnd))
        {
            _textAnchor = glyph;
            ExtendTextSelection(glyph);
        }
        ShowTextMenu(null);
        args.Handled = true;
    }

    private void ShowTextTargetMenu(ImageTextTarget target)
    {
        _textAnchor = target.Start;
        SelectText(target.Start, target.End);
        ShowTextMenu(target);
    }

    private void ShowTextMenu(ImageTextTarget? target)
    {
        Focus();
        var menu = new ContextMenu { PlacementTarget = this, Placement = PlacementMode.MousePoint };
        if (TryFindResource("PanelMenu") is Style menuStyle) menu.Style = menuStyle;
        if (target is not null)
        {
            var open = new MenuItem { Header = target.IsEmail ? "撰写邮件" : "打开链接" };
            ApplyTextMenuStyle(open);
            open.Click += (_, _) => _openTextTarget?.Invoke(target.Destination.AbsoluteUri);
            menu.Items.Add(open);
        }
        var copy = new MenuItem { Header = "复制文本", InputGestureText = "Ctrl+C" };
        ApplyTextMenuStyle(copy);
        copy.Click += (_, _) => CopyImageText();
        menu.Items.Add(copy);
        ContextMenu = menu;
        menu.Closed += (_, _) => ContextMenu = null;
        menu.IsOpen = true;
    }

    private void ApplyTextMenuStyle(MenuItem item)
    {
        if (TryFindResource("PanelMenuItem") is Style style) item.Style = style;
    }

    private Rect TextActionBounds(ImageTextTarget target)
    {
        const double side = 18;
        var last = GetGlyphRect(target.End - 1);
        return new Rect(Math.Clamp(last.Right + 2, 0, Math.Max(0, ActualWidth - side)),
            Math.Clamp(last.Top + (last.Height - side) / 2, 0, Math.Max(0, ActualHeight - side)), side, side);
    }

    private ImageTextTarget? TargetAt(int glyph)
    {
        foreach (var target in _layout.Targets)
            if (glyph >= target.Start && glyph < target.End) return target;
        return null;
    }

    private void UpdateHoverTarget(ImageTextTarget? target)
    {
        if (ReferenceEquals(target, _hoverTarget)) return;
        _hoverTarget = target;
        InvalidateVisual();
    }

    private void CopyImageText()
    {
        var text = SelectedImageText;
        if (text.Length > 0) _copyText?.Invoke(text);
    }

    private void ExtendTextSelection(int glyph)
    {
        if (glyph < 0 || _textAnchor < 0) return;
        var word = _layout.WordRange(_textAnchor, glyph);
        SelectText(word.Start, word.End);
    }

    private void SelectText(int start, int end)
    {
        if ((_textStart, _textEnd) == (start, end)) return;
        (_textStart, _textEnd) = (start, end);
        InvalidateVisual();
    }

    private Rect GetGlyphRect(int index)
    {
        var glyph = _layout.Glyphs[index].InFrame(_viewport.Frame);
        return new Rect(glyph.X, glyph.Y, glyph.Width, glyph.Height);
    }

    private int HitGlyph(Point point, bool nearest)
    {
        var best = -1;
        var distance = double.PositiveInfinity;
        for (var index = 0; index < _layout.Glyphs.Count; index++)
        {
            var box = GetGlyphRect(index);
            if (box.Contains(point)) return index;
            var x = point.X - Math.Clamp(point.X, box.Left, box.Right);
            var y = point.Y - Math.Clamp(point.Y, box.Top, box.Bottom);
            var score = x * x + y * y;
            if (score >= distance || (!nearest && score > 4)) continue;
            distance = score;
            best = index;
        }
        return best;
    }

    private static T Freeze<T>(T value) where T : Freezable
    {
        value.Freeze();
        return value;
    }
}
