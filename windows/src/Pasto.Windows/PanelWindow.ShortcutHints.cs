using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;

namespace Pasto.Windows;

internal sealed partial class PanelWindow
{
    private ShortcutPreferences _shortcuts = new();

    internal ShortcutPreferences Shortcuts
    {
        get => _shortcuts;
        set
        {
            _shortcuts = value;
            RefreshShortcutHints();
        }
    }

    public static readonly DependencyProperty ShowQuickPasteHintsProperty = DependencyProperty.Register(
        nameof(ShowQuickPasteHints), typeof(bool), typeof(PanelWindow));
    public static readonly DependencyProperty ShowPlainTextHintsProperty = DependencyProperty.Register(
        nameof(ShowPlainTextHints), typeof(bool), typeof(PanelWindow));
    public static readonly DependencyProperty CardPageStartProperty = DependencyProperty.Register(
        nameof(CardPageStart), typeof(int), typeof(PanelWindow));

    public bool ShowQuickPasteHints => (bool)GetValue(ShowQuickPasteHintsProperty);
    public bool ShowPlainTextHints => (bool)GetValue(ShowPlainTextHintsProperty);
    public int CardPageStart => (int)GetValue(CardPageStartProperty);

    private void SetCardPageStart(int start)
    {
        _pageStart = start;
        SetValue(CardPageStartProperty, start);
    }

    private void ConfigureShortcutHints()
    {
        var onKeyChanged = new KeyEventHandler((_, args) =>
        {
            var key = args.Key == Key.System ? args.SystemKey : args.Key;
            if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LeftAlt or Key.RightAlt)
                RefreshShortcutHints();
        });
        AddHandler(PreviewKeyDownEvent, onKeyChanged, handledEventsToo: true);
        AddHandler(PreviewKeyUpEvent, onKeyChanged, handledEventsToo: true);
        _cards.IsKeyboardFocusWithinChanged += (_, _) => RefreshShortcutHints();
        Activated += (_, _) => RefreshShortcutHints();
        Deactivated += (_, _) => RefreshShortcutHints();
    }

    private void RefreshShortcutHints()
    {
        var modifiers = IsPanelOpen && IsActive && _cards.IsKeyboardFocusWithin && SelectionMatchesQuery
            ? Keyboard.Modifiers : ModifierKeys.None;
        var quick = Shortcuts.QuickPaste;
        SetValue(ShowQuickPasteHintsProperty, quick != ModifierKeys.None && (modifiers & quick) == quick);
        SetValue(ShowPlainTextHintsProperty, Shortcuts.UsesPlainText(modifiers));
    }
}

internal sealed class CardShortcutNumberConverter : IMultiValueConverter
{
    private static readonly string[] Numbers = ["1", "2", "3", "4", "5", "6", "7", "8", "9"];

    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) =>
        values is [true, int pageStart, int index] && pageStart >= 0 && index >= 0 && index < Numbers.Length - pageStart
            ? Numbers[pageStart + index] : "";

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
