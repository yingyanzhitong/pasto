using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed partial class CardEditorView
{
    private readonly Func<bool> _showDuringCapture;
    private readonly bool _colorMode;
    private CardColorPickerWindow? _colorPicker;
    private int _originalRgb;
    private int? _colorDraft;

    internal IntPtr ColorPickerHandle => _colorPicker is { } picker
        ? new WindowInteropHelper(picker).Handle : IntPtr.Zero;

    private void DisplayColor(int rgb)
    {
        EditColorSwatch.Background = CardAppearanceConverter.SwatchBrush(rgb);
        EditColorCode.Text = CardAppearanceConverter.SwatchCode(rgb);
        EditColorCode.Foreground = CardAppearanceConverter.IsLightSwatch(rgb) ? Brushes.Black : Brushes.White;
        EditStatus.Text = CardPreviewContent.ColorDetails(rgb);
    }

    private void LoadColor(ClipboardTextEdit original)
    {
        if (original.Text is not { } text || ClipboardEntry.ParseColor(text) is not int rgb)
        {
            EditStatus.Text = "无法读取颜色。";
            return;
        }
        _original = original;
        _originalRgb = rgb;
        ShowColorPicker(rgb);
    }

    private void ShowColorPicker(int rgb)
    {
        _colorDraft = rgb;
        DisplayColor(rgb);
        var picker = new CardColorPickerWindow(rgb) { Owner = _host, ShowActivated = _host.IsActive };
        if (!_showDuringCapture() &&
            !NativeMethods.SetWindowDisplayAffinity(new WindowInteropHelper(picker).EnsureHandle(), 0x11u))
        {
            picker.Close();
            EditStatus.Text = "无法隐藏屏幕共享中的调色窗口。";
            return;
        }
        _colorPicker = picker;
        picker.ColorChanged += draft =>
        {
            if (_colorDraft == draft) return;
            _colorDraft = draft;
            if (draft is int value) DisplayColor(value);
            else EditStatus.Text = "请输入六位十六进制颜色。";
            SaveEdit.IsEnabled = CanSave("");
        };
        picker.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Escape)
            {
                args.Handled = true;
                Cancel();
            }
            else if (args.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control)
            {
                args.Handled = true;
                _ = SaveAsync();
            }
        };
        picker.Closed += (_, _) => _colorPicker = null;
        PositionColorPicker();
        picker.Show();
    }

    private void OnHostLocationChanged(object? sender, EventArgs args) => PositionColorPicker();

    private void PositionColorPicker()
    {
        if (_colorPicker is not { } picker) return;
        var handle = new WindowInteropHelper(_host).Handle;
        var monitor = NativeMethods.MonitorFromWindow(handle, 2);
        var info = new NativeMethods.MonitorInfo { Size = Marshal.SizeOf<NativeMethods.MonitorInfo>() };
        if (PresentationSource.FromVisual(_host)?.CompositionTarget is not { } target || !NativeMethods.GetMonitorInfo(monitor, ref info))
            return;
        var fromDevice = target.TransformFromDevice;
        var work = new Rect(fromDevice.Transform(new Point(info.Work.Left, info.Work.Top)),
            fromDevice.Transform(new Point(info.Work.Right, info.Work.Bottom)));
        const double gap = 20;
        var right = _host.Left + _host.ActualWidth + gap;
        var choice = right + picker.Width + gap <= work.Right ? right : _host.Left - gap - picker.Width;
        picker.Left = Math.Clamp(choice, work.Left, Math.Max(work.Left, work.Right - picker.Width));
        picker.Top = Math.Clamp(_host.Top + (_host.ActualHeight - picker.Height) / 2, work.Top, Math.Max(work.Top, work.Bottom - picker.Height));
    }
}
