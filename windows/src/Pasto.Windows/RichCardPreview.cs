using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace Pasto.Windows;

internal sealed class RichCardPreview : RichTextBox
{
    private static readonly DependencyProperty ThemeBackgroundProperty = DependencyProperty.Register(
        "ThemeBackground", typeof(Brush), typeof(RichCardPreview), new PropertyMetadata(null));

    private readonly List<(TextElement Element, DependencyProperty Property, SolidColorBrush Original)> _authoredBrushes = [];
    private readonly Dictionary<Color, SolidColorBrush> _darkBrushes = [];
    private readonly Color? _background;
    private readonly Color? _foreground;
    private bool _dark;
    private bool _copying;

    internal RichCardPreview(FlowDocument document) : base(document)
    {
        IsReadOnly = true;
        IsUndoEnabled = false;
        BorderThickness = new Thickness(0);
        Padding = new Thickness(10);
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        (_background, _foreground) = ReadColors(document);
        UpdateAppearance();
        SetResourceReference(ThemeBackgroundProperty, "PreviewRichBodyBrush");
        CommandManager.AddPreviewExecutedHandler(this, CopyWithSourceColors);
        DataObject.AddCopyingHandler(this, ExportSourceColors);
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs args)
    {
        base.OnPropertyChanged(args);
        if (args.Property != ThemeBackgroundProperty) return;
        var dark = args.NewValue is SolidColorBrush { Color.R: < 128 };
        if (dark == _dark) return;
        _dark = dark;
        UpdateAppearance();
        ApplyAuthoredColors(_dark);
    }

    private void UpdateAppearance()
    {
        var lightText = _foreground is Color foreground ? RichPreviewColors.IsLight(foreground) : _dark;
        var sourceBackground = _background ?? (lightText ? Color.FromRgb(30, 30, 30) : Colors.White);
        Background = _dark ? DarkBrush(sourceBackground) : FrozenBrush(sourceBackground);
        Foreground = _dark ? Brushes.White : Brushes.Black;
    }

    private void ApplyAuthoredColors(bool dark)
    {
        BeginChange();
        try
        {
            foreach (var (element, property, original) in _authoredBrushes)
                element.SetValue(property, dark ? DarkBrush(original.Color) : original);
        }
        finally { EndChange(); }
    }

    private void CopyWithSourceColors(object sender, ExecutedRoutedEventArgs args)
    {
        if (args.Command != ApplicationCommands.Copy || !_dark || _copying || Selection.IsEmpty) return;
        args.Handled = true;
        WithSourceColors(() => ApplicationCommands.Copy.Execute(args.Parameter, this));
    }

    private void ExportSourceColors(object sender, DataObjectCopyingEventArgs args)
    {
        if (!_dark || _copying || Selection.IsEmpty) return;
        WithSourceColors(() =>
        {
            foreach (var format in new[] { DataFormats.Rtf, DataFormats.Xaml })
            {
                if (!args.DataObject.GetDataPresent(format, autoConvert: false)) continue;
                args.DataObject.SetData(format, SerializeSelection(format), format == DataFormats.Rtf);
            }

            if (args.DataObject.GetDataPresent(DataFormats.XamlPackage, autoConvert: false))
            {
                var package = new MemoryStream();
                Selection.Save(package, DataFormats.XamlPackage);
                package.Position = 0;
                args.DataObject.SetData(DataFormats.XamlPackage, package, autoConvert: false);
            }
        });
    }

    internal PreviewTextShare CaptureShareSelection()
    {
        var text = ReadSelectedPlainText();
        string? rtf = null;
        try
        {
            if (_dark) WithSourceColors(() => rtf = SerializeSelection(DataFormats.Rtf));
            else rtf = SerializeSelection(DataFormats.Rtf);
        }
        catch (Exception error) when (error is IOException or ArgumentException or InvalidOperationException or NotSupportedException)
        {
            // Keep the selected text available if its formatted representation cannot be exported.
        }
        return new PreviewTextShare(text, rtf);
    }

    internal string ReadSpeechText() => Selection.IsEmpty ? ClipboardSelectionFormats.DocumentText(Document) : ReadSelectedPlainText();

    internal string ReadSelectedPlainText()
    {
        var text = Selection.Text;
        return Selection.End.CompareTo(Document.ContentEnd) == 0 && text.EndsWith("\r\n", StringComparison.Ordinal)
            ? text[..^2] : text;
    }

    private string SerializeSelection(string format)
    {
        using var stream = new MemoryStream();
        Selection.Save(stream, format);
        stream.Position = 0;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private void WithSourceColors(Action export)
    {
        _copying = true;
        try
        {
            Foreground = Brushes.Black;
            ApplyAuthoredColors(false);
            export();
        }
        finally
        {
            Foreground = Brushes.White;
            ApplyAuthoredColors(true);
            _copying = false;
        }
    }

    private (Color? Background, Color? Foreground) ReadColors(FlowDocument document)
    {
        var foregrounds = new Dictionary<Color, int>();
        var backgrounds = new Dictionary<Color, int>();
        var uncoveredForeground = 0;
        var uncoveredBackground = 0;
        for (TextPointer? cursor = document.ContentStart; cursor is not null;
            cursor = cursor.GetNextContextPosition(LogicalDirection.Forward))
        {
            var context = cursor.GetPointerContext(LogicalDirection.Forward);
            if (context == TextPointerContext.ElementStart &&
                cursor.GetAdjacentElement(LogicalDirection.Forward) is TextElement element)
            {
                RememberBrush(element, TextElement.ForegroundProperty);
                RememberBrush(element, TextElement.BackgroundProperty);
            }
            if (context != TextPointerContext.Text) continue;
            var length = cursor.GetTextRunLength(LogicalDirection.Forward);
            uncoveredForeground += CountColor(foregrounds, cursor, TextElement.ForegroundProperty, length);
            uncoveredBackground += CountColor(backgrounds, cursor, TextElement.BackgroundProperty, length);
        }
        return (DominantColor(backgrounds, uncoveredBackground), DominantColor(foregrounds, uncoveredForeground));
    }

    private void RememberBrush(TextElement element, DependencyProperty property)
    {
        if (element.ReadLocalValue(property) is SolidColorBrush brush)
            _authoredBrushes.Add((element, property, brush));
    }

    private static int CountColor(Dictionary<Color, int> colors, TextPointer cursor, DependencyProperty property, int length)
    {
        for (var element = cursor.Parent as TextElement; element is not null; element = element.Parent as TextElement)
        {
            if (element.ReadLocalValue(property) is not SolidColorBrush brush) continue;
            colors[brush.Color] = colors.GetValueOrDefault(brush.Color) + length;
            return 0;
        }
        return length;
    }

    private static Color? DominantColor(Dictionary<Color, int> colors, int uncovered)
    {
        Color? result = null;
        foreach (var (color, coverage) in colors)
        {
            if (coverage <= uncovered) continue;
            result = color;
            uncovered = coverage;
        }
        return result;
    }

    private SolidColorBrush DarkBrush(Color color)
    {
        if (!_darkBrushes.TryGetValue(color, out var brush))
        {
            brush = FrozenBrush(RichPreviewColors.ForDarkAppearance(color));
            _darkBrushes.Add(color, brush);
        }
        return brush;
    }

    private static SolidColorBrush FrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
