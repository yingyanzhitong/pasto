using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

namespace Pasto.Windows;

internal sealed class PreviewTranslationPopup
{
    private readonly PanelWindow _panel;
    private readonly PreviewSelectionPopup _popup;
    private readonly TextBlock _original = new() { TextWrapping = TextWrapping.Wrap, FontSize = 13 };
    private readonly TextBlock _result = new() { TextWrapping = TextWrapping.Wrap, FontSize = 14 };
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, FontSize = 12 };
    private readonly Button _direction;
    private readonly Button _copy;
    private readonly Button _retry;
    private readonly ScrollViewer _originalScroll;
    private readonly ScrollViewer _resultScroll;
    private bool _fromChinese;
    private CancellationTokenSource? _request;

    internal PreviewTranslationPopup(PanelWindow panel)
    {
        _panel = panel;
        var title = new TextBlock { Text = "翻译", FontSize = 17, FontWeight = FontWeights.SemiBold };
        title.SetResourceReference(TextBlock.ForegroundProperty, "PanelTextForeground");
        _original.SetResourceReference(TextBlock.ForegroundProperty, "PanelDetailText");
        _result.SetResourceReference(TextBlock.ForegroundProperty, "PanelTextForeground");
        _status.SetResourceReference(TextBlock.ForegroundProperty, "PanelDetailText");
        _direction = ActionButton("");
        AutomationProperties.SetName(_direction, "切换翻译方向");
        _direction.Click += async (_, _) =>
        {
            _fromChinese = !_fromChinese;
            await TranslateAsync();
        };
        _copy = ActionButton("复制译文");
        _copy.Click += async (_, _) => await CopyAsync();
        _retry = ActionButton("重试");
        _retry.Click += async (_, _) => await TranslateAsync();
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        actions.Children.Add(_retry);
        actions.Children.Add(_copy);
        var layout = new StackPanel();
        layout.Children.Add(title);
        layout.Children.Add(_direction);
        _originalScroll = Scroll(_original, 86);
        layout.Children.Add(_originalScroll);
        var line = new Border { Height = 1, Margin = new Thickness(0, 8, 0, 8) };
        line.SetResourceReference(Border.BackgroundProperty, "PreviewOutline");
        layout.Children.Add(line);
        _resultScroll = Scroll(_result, 160);
        layout.Children.Add(_resultScroll);
        layout.Children.Add(_status);
        layout.Children.Add(actions);
        _popup = new PreviewSelectionPopup(panel, layout, "正文翻译", 344);
        _popup.Closed += Clear;
    }

    internal bool IsOpen => _popup.IsOpen;

    internal bool Dismiss()
    {
        if (!_popup.Dismiss()) return false;
        Clear();
        return true;
    }

    internal async Task ShowAsync(TextBoxBase editor, string text)
    {
        Dismiss();
        _original.Text = text;
        _originalScroll.ScrollToTop();
        _fromChinese = text.EnumerateRunes().Any(rune =>
            rune.Value is >= 0x3400 and <= 0x9FFF or >= 0xF900 and <= 0xFAFF or >= 0x20000 and <= 0x323AF);
        _popup.OpenAt(editor);
        _ = editor.Dispatcher.InvokeAsync(() => { if (IsOpen) _direction.Focus(); }, DispatcherPriority.Loaded);
        await TranslateAsync();
    }

    private async Task TranslateAsync()
    {
        if (!IsOpen) return;
        CancelRequest();
        _request = new CancellationTokenSource();
        var token = _request.Token;
        _direction.Content = _fromChinese ? "简体中文  ⇄  英语" : "英语  ⇄  简体中文";
        _result.Text = "";
        _resultScroll.ScrollToTop();
        _status.Text = "正在翻译…";
        _copy.IsEnabled = false;
        _retry.Visibility = Visibility.Collapsed;
        try
        {
            var result = await _panel.PreviewTranslation.TranslateAsync(
                _fromChinese ? "zh" : "en", _fromChinese ? "en" : "zh", _original.Text, token);
            if (!IsOpen || token.IsCancellationRequested) return;
            _result.Text = result;
            _status.Text = result.Length == 0 ? "没有可显示的译文。" : "";
            _copy.IsEnabled = result.Length > 0;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (IOException)
        {
            if (!IsOpen || token.IsCancellationRequested) return;
            _status.Text = "无法运行离线翻译。请检查 Pasto 安装及 Microsoft Visual C++ x64 运行时。";
            _retry.Visibility = Visibility.Visible;
        }
    }

    private async Task CopyAsync()
    {
        if (!IsOpen || _result.Text.Length == 0 || _request is null) return;
        var token = _request.Token;
        var text = _result.Text;
        try
        {
            if (_panel.WritePreviewTextAsync is { } copy) await copy(text);
            else Clipboard.SetText(text, TextDataFormat.UnicodeText);
            if (IsOpen && !token.IsCancellationRequested) _status.Text = "已复制译文";
        }
        catch (ClipboardWriteSupersededException) { }
        catch (ExternalException)
        {
            if (IsOpen && !token.IsCancellationRequested) _status.Text = "无法复制译文，请重试。";
        }
    }

    private Button ActionButton(string caption)
    {
        return new Button
        {
            Style = (Style)_panel.FindResource("PreviewEditButton"), Content = caption,
            Width = double.NaN, MinHeight = 24, Margin = new Thickness(0, 7, 6, 4),
            HorizontalAlignment = HorizontalAlignment.Left
        };
    }

    private static ScrollViewer Scroll(TextBlock text, double height) => new()
    {
        Content = text, MaxHeight = height, VerticalScrollBarVisibility = ScrollBarVisibility.Auto
    };

    private void Clear()
    {
        CancelRequest();
        _original.Text = "";
        _result.Text = "";
        _status.Text = "";
    }

    private void CancelRequest()
    {
        _request?.Cancel();
        _request?.Dispose();
        _request = null;
    }
}
