using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;

namespace Pasto.Windows;

internal sealed class PreviewSelectionPopup
{
    private readonly PanelWindow _panel;
    private readonly Popup _popup;
    private readonly Border _frame;

    internal PreviewSelectionPopup(PanelWindow panel, FrameworkElement content, string name, double width,
        bool staysOpen = false, Func<bool>? closeDropdown = null)
    {
        _panel = panel;
        _frame = new Border
        {
            Width = width, CornerRadius = new CornerRadius(12), Padding = new Thickness(15, 10, 15, 11),
            BorderThickness = new Thickness(1), Child = content
        };
        AutomationProperties.SetName(_frame, name);
        _frame.SetResourceReference(Border.BackgroundProperty, "PreviewChrome");
        _frame.SetResourceReference(Border.BorderBrushProperty, "PreviewOutline");
        _frame.Resources.MergedDictionaries.Add(panel.Resources);
        _popup = new Popup
        {
            Child = _frame, Placement = PlacementMode.Custom, AllowsTransparency = true, StaysOpen = staysOpen,
            CustomPopupPlacementCallback = (size, _, offset) =>
            [
                new CustomPopupPlacement(new Point(offset.X, offset.Y + 6), PopupPrimaryAxis.Horizontal),
                new CustomPopupPlacement(new Point(offset.X, offset.Y - size.Height - 25), PopupPrimaryAxis.Horizontal)
            ]
        };
        _frame.PreviewKeyDown += (_, args) =>
        {
            if (args.Key != Key.Escape) return;
            if (closeDropdown?.Invoke() == true)
            {
                args.Handled = true;
                return;
            }
            var editor = _popup.PlacementTarget;
            args.Handled = Dismiss();
            if (args.Handled && editor is { IsVisible: true }) editor.Focus();
        };
        _popup.Opened += (_, _) =>
        {
            if (!_panel.ShowPreviewsDuringCapture &&
                (PresentationSource.FromVisual(_frame) is not HwndSource source ||
                 !NativeMethods.SetWindowDisplayAffinity(source.Handle, 0x11)))
                Dismiss();
            else
                _frame.Opacity = 1;
        };
        _popup.Closed += (_, _) =>
        {
            if (_popup.IsOpen) return;
            _popup.PlacementTarget = null;
            Closed?.Invoke();
        };
    }

    internal bool IsOpen => _popup.IsOpen;
    internal bool OwnsForeground => IsOpen && PresentationSource.FromVisual(_frame) is HwndSource source &&
        NativeMethods.GetForegroundWindow() == source.Handle;
    internal event Action? Closed;

    internal bool Dismiss()
    {
        if (!IsOpen) return false;
        _popup.IsOpen = false;
        return true;
    }

    internal void OpenAt(TextBoxBase editor)
    {
        var selection = editor switch
        {
            TextBox plain => plain.GetRectFromCharacterIndex(plain.SelectionStart),
            RichTextBox rich => rich.Selection.Start.GetCharacterRect(LogicalDirection.Forward),
            _ => Rect.Empty
        };
        _popup.PlacementTarget = editor;
        _popup.HorizontalOffset = selection.IsEmpty ? 12 : Math.Clamp(selection.Left, 0, editor.ActualWidth);
        _popup.VerticalOffset = selection.IsEmpty ? 24 : Math.Clamp(selection.Bottom, 0, editor.ActualHeight);
        _frame.Opacity = _panel.ShowPreviewsDuringCapture ? 1 : 0;
        _popup.IsOpen = true;
    }
}
