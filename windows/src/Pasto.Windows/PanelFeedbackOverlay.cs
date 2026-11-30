using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Pasto.Windows;

internal sealed class PanelFeedbackOverlay : Window
{
    private const int Size = 200;
    private const int BottomInset = 140;
    private const int ExtendedStyle = -20;
    private const long NoActivate = 0x08000000;
    private const long MousePassthrough = 0x20;
    private const uint KeepOrderAndFocus = 0x0004 | 0x0010;
    private static readonly Geometry PauseIcon = Geometry.Parse("M 4,4 V 66 M 31,4 V 66");
    private static readonly Geometry ResumeIcon = Geometry.Parse("M 72,53 A 34,34 0 1 1 54,23 M 36,5 L 54,23 36,41");
    private static readonly Geometry CopiedIcon = Geometry.Parse("M 6,38 L 29,67 69,6");
    private readonly Border _surface = new() { CornerRadius = new CornerRadius(20) };
    private readonly System.Windows.Shapes.Path _symbol = new()
    {
        Stretch = Stretch.Fill, StrokeThickness = 7,
        StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
        StrokeLineJoin = PenLineJoin.Round, HorizontalAlignment = HorizontalAlignment.Center,
        Margin = new Thickness(0, 0, 0, 20)
    };
    private readonly TextBlock _title = new() { FontSize = 22, TextAlignment = TextAlignment.Center };
    private readonly TextBlock _subtitle = new() { FontSize = 13, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
    private readonly StackPanel _content = new();
    private readonly DispatcherTimer _hold = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly IntPtr _handle;
    private Action? _action;

    internal PanelFeedbackOverlay()
    {
        Width = Height = Size;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        IsHitTestVisible = false;
        Background = Brushes.Transparent;
        _content.Children.Add(_symbol);
        _content.Children.Add(_title);
        _content.Children.Add(_subtitle);
        _surface.Child = _content;
        Content = _surface;

        _handle = new WindowInteropHelper(this).EnsureHandle();
        SetAction(null);
        _surface.PreviewMouseLeftButtonDown += (_, args) =>
        {
            if (_action is not null) args.Handled = _surface.CaptureMouse();
        };
        _surface.PreviewMouseLeftButtonUp += (_, args) =>
        {
            if (!_surface.IsMouseCaptured) return;
            _surface.ReleaseMouseCapture();
            args.Handled = true;
            if (_action is not { } action || !new Rect(_surface.RenderSize).Contains(args.GetPosition(_surface))) return;
            SetAction(null);
            action();
        };
        _hold.Tick += (_, _) => Fade();
        Closed += (_, _) => _hold.Stop();
    }

    internal void ShowPauseState(bool paused, DateTimeOffset? until, IntPtr foreground,
        bool dark, bool transparency, bool showDuringCapture)
    {
        var subtitle = until is { } deadline ? $"直到 {deadline.ToLocalTime():HH:mm}" : paused ? "已暂停" : null;
        ShowFeedback(paused ? "Pasto 暂停" : "Pasto 恢复", subtitle, paused ? PauseIcon : ResumeIcon,
            paused ? 35 : 75, paused ? 70 : 90, 34, foreground, dark, transparency, showDuringCapture);
    }

    internal void ShowCopied(IntPtr foreground, bool dark, bool transparency, bool showDuringCapture, Action? action) =>
        ShowFeedback("已复制", action is null ? null : "启用直接粘贴 ›", CopiedIcon, 73, 72,
            action is null ? 43 : 31, foreground, dark, transparency, showDuringCapture, action);

    private void ShowFeedback(string title, string? subtitle, Geometry icon, double width, double height, double top,
        IntPtr foreground, bool dark, bool transparency, bool showDuringCapture, Action? action = null)
    {
        var affinitySet = NativeMethods.SetWindowDisplayAffinity(_handle, showDuringCapture ? 0u : 0x11u);
        if ((!showDuringCapture && !affinitySet) || !SetAction(action))
        {
            HideFeedback();
            return;
        }

        _hold.Stop();
        BeginAnimation(OpacityProperty, null);
        Opacity = 1;
        var brightness = dark ? (byte)93 : (byte)185;
        _surface.Background = new SolidColorBrush(Color.FromArgb(transparency ? (byte)233 : (byte)255,
            brightness, brightness, brightness));
        var tone = dark ? (byte)217 : (byte)58;
        var foregroundBrush = new SolidColorBrush(Color.FromRgb(tone, tone, tone));
        _symbol.Stroke = _title.Foreground = _subtitle.Foreground = foregroundBrush;
        _content.Margin = new Thickness(0, top, 0, 0);
        _symbol.Data = icon;
        _symbol.Width = width;
        _symbol.Height = height;
        Title = _title.Text = title;
        _subtitle.Text = subtitle ?? "";
        _subtitle.Visibility = subtitle is null ? Visibility.Collapsed : Visibility.Visible;

        MoveToMonitor(foreground);
        if (!IsVisible) Show();
        _hold.Start();
    }

    internal void HideFeedback()
    {
        _hold.Stop();
        BeginAnimation(OpacityProperty, null);
        SetAction(null);
        if (IsVisible) Hide();
    }

    private bool SetAction(Action? action)
    {
        if (_surface.IsMouseCaptured) _surface.ReleaseMouseCapture();
        _action = action;
        IsHitTestVisible = action is not null;
        _surface.Cursor = action is not null ? Cursors.Hand : null;
        AutomationProperties.SetHelpText(this, action is not null ? "点击启用直接粘贴" : "");
        var current = NativeMethods.GetWindowLongPtr(_handle, ExtendedStyle).ToInt64();
        var next = (current & ~MousePassthrough) | NoActivate | (action is null ? MousePassthrough : 0);
        if (next != current) NativeMethods.SetWindowLongPtr(_handle, ExtendedStyle, new IntPtr(next));
        return (NativeMethods.GetWindowLongPtr(_handle, ExtendedStyle).ToInt64() & (NoActivate | MousePassthrough)) ==
            (next & (NoActivate | MousePassthrough));
    }

    private void Fade()
    {
        _hold.Stop();
        if (!SystemParameters.ClientAreaAnimation) { HideFeedback(); return; }
        var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(500))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        fade.Completed += (_, _) => HideFeedback();
        BeginAnimation(OpacityProperty, fade);
    }

    private void MoveToMonitor(IntPtr foreground)
    {
        var monitor = NativeMethods.MonitorFromWindow(foreground, foreground == IntPtr.Zero ? 1u : 2u);
        var info = new NativeMethods.MonitorInfo { Size = Marshal.SizeOf<NativeMethods.MonitorInfo>() };
        if (!NativeMethods.GetMonitorInfo(monitor, ref info)) return;
        var bounds = info.Monitor;
        var center = bounds.Left + (bounds.Right - bounds.Left) / 2;
        if (NativeMethods.MonitorFromWindow(_handle, 2) != monitor)
            NativeMethods.SetWindowPos(_handle, IntPtr.Zero, center, bounds.Top + (bounds.Bottom - bounds.Top) / 2,
                0, 0, KeepOrderAndFocus | 0x0001);
        var scale = NativeMethods.GetDpiForWindow(_handle) / 96.0;
        var pixels = (int)Math.Round(Size * scale);
        var top = Math.Max(bounds.Top, bounds.Bottom - (int)Math.Round((Size + BottomInset) * scale));
        NativeMethods.SetWindowPos(_handle, IntPtr.Zero, center - pixels / 2, top, pixels, pixels, KeepOrderAndFocus);
    }
}
