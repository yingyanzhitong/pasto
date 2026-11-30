using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Pasto.Windows;

internal sealed class PreviewSpellingPopup
{
    internal sealed record LanguageOption(string? Tag, string Label);
    private static readonly LanguageOption Automatic = new(null, "自动识别语言");

    private readonly PreviewSelectionPopup _popup;
    private readonly TextBlock _word = new() { FontSize = 19, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _status = new() { FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
    private readonly StackPanel _suggestions = new();
    private readonly ComboBox _language = new()
    {
        MinWidth = 142, MaxWidth = 270, Height = 25, MaxDropDownHeight = 194,
        HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 0),
        DisplayMemberPath = nameof(LanguageOption.Label), SelectedValuePath = nameof(LanguageOption.Tag),
        IsEnabled = false
    };
    private readonly Button _next;
    private readonly Button _ignore;
    private readonly Button _guess;
    private CancellationTokenSource? _request;
    private PreviewSpellingSelection? _document;
    private PreviewSpellingFinding? _finding;

    internal PreviewSpellingPopup(PanelWindow panel)
    {
        var title = new TextBlock { Text = "拼写检查", FontSize = 16, FontWeight = FontWeights.SemiBold };
        title.SetResourceReference(TextBlock.ForegroundProperty, "PanelTextForeground");
        _word.SetResourceReference(TextBlock.ForegroundProperty, "PanelTextForeground");
        _status.SetResourceReference(TextBlock.ForegroundProperty, "PanelDetailText");
        var close = new Button { Style = (Style)panel.FindResource("PreviewCloseButton"), Margin = new Thickness(0) };
        AutomationProperties.SetName(close, "关闭拼写面板");
        close.Click += (_, _) =>
        {
            var editor = _document?.Editor;
            if (Dismiss() && editor is { IsVisible: true }) editor.Focus();
        };
        var heading = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        DockPanel.SetDock(close, Dock.Right);
        heading.Children.Add(close);
        heading.Children.Add(title);
        var suggestions = new ScrollViewer
        {
            Content = _suggestions, MaxHeight = 130, MinHeight = 44, VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        AutomationProperties.SetName(suggestions, "拼写建议");
        var suggestionBox = new Border
        {
            Margin = new Thickness(0, 8, 0, 0), CornerRadius = new CornerRadius(7),
            Padding = new Thickness(9, 3, 9, 3), Child = suggestions
        };
        suggestionBox.SetResourceReference(Border.BackgroundProperty, "PreviewBodyBrush");
        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 9, 0, 0)
        };
        var style = (Style)panel.FindResource("PreviewEditButton");
        _guess = AddAction("重新建议");
        _ignore = AddAction("忽略");
        _next = AddAction("查找下一处");
        _next.Click += async (_, _) => await AdvanceAsync();
        _ignore.Click += async (_, _) =>
        {
            if (_finding is not { } finding || _document is null) return;
            _document.Ignore(finding.Word);
            await AdvanceAsync();
        };
        _guess.Click += async (_, _) =>
        {
            if (_finding is not { } finding) return;
            await ShowSuggestionsAsync(finding, BeginRequest());
        };
        AutomationProperties.SetName(_language, "拼写语言");
        _language.SetResourceReference(Control.ForegroundProperty, "PanelTextForeground");
        _language.SetResourceReference(Control.BackgroundProperty, "PreviewBodyBrush");
        _language.SetResourceReference(Control.BorderBrushProperty, "PreviewOutline");
        _language.SelectionChanged += async (_, _) =>
        {
            if (_document is not { } document || !_language.IsEnabled ||
                _language.SelectedItem is not LanguageOption option || option.Tag == document.RequestedLanguage) return;
            document.RequestedLanguage = option.Tag;
            await AdvanceAsync(includeCurrent: true);
        };
        var layout = new StackPanel();
        foreach (var row in new UIElement[] { heading, _word, suggestionBox, _status, _language, actions })
            layout.Children.Add(row);
        _popup = new PreviewSelectionPopup(panel, layout, "正文拼写面板", 330, staysOpen: true, closeDropdown: () =>
        {
            if (!_language.IsDropDownOpen) return false;
            _language.IsDropDownOpen = false;
            return true;
        });
        _popup.Closed += Clear;

        Button AddAction(string caption)
        {
            var button = new Button
            {
                Style = style, Content = caption, Width = double.NaN,
                Margin = new Thickness(5, 0, 0, 0), Padding = new Thickness(8, 1, 8, 1)
            };
            actions.Children.Add(button);
            return button;
        }
    }

    internal bool OwnsForeground => _popup.OwnsForeground;
    internal bool IsOpen => _popup.IsOpen;

    internal bool Dismiss()
    {
        if (!_popup.Dismiss()) return false;
        Clear();
        return true;
    }

    internal async Task ShowAsync(PreviewSpellingSelection document)
    {
        if (_popup.IsOpen && _document == document)
        {
            _next.Focus();
            return;
        }
        Dismiss();
        _document = document;
        SetLanguages(document, []);
        _popup.OpenAt(document.Editor);
        _ = document.Editor.Dispatcher.InvokeAsync(() => { if (_document == document && _popup.IsOpen) _next.Focus(); },
            DispatcherPriority.Loaded);
        await Task.WhenAll(AdvanceAsync(includeCurrent: true), LoadLanguagesAsync(document));
    }

    private async Task LoadLanguagesAsync(PreviewSpellingSelection document)
    {
        try
        {
            var installed = await document.InstalledLanguagesAsync();
            if (_document == document && _popup.IsOpen) SetLanguages(document, installed);
        }
        catch (OperationCanceledException) { }
        catch (Exception error) when (error is COMException or NotSupportedException) { }
    }

    private void SetLanguages(PreviewSpellingSelection document, string[] installed)
    {
        _language.IsEnabled = false;
        var options = installed.Select(tag => new LanguageOption(tag, LanguageLabel(tag)))
            .OrderBy(option => option.Label, StringComparer.CurrentCulture).Prepend(Automatic).ToList();
        var selected = options.Find(option => option.Tag == document.RequestedLanguage);
        if (selected is null && document.RequestedLanguage is { } previous)
        {
            selected = new LanguageOption(previous, LanguageLabel(previous));
            options.Add(selected);
        }
        _language.ItemsSource = options;
        _language.SelectedItem = selected ?? Automatic;
        _language.IsEnabled = installed.Length != 0;
    }

    private static string LanguageLabel(string tag)
    {
        try { return CultureInfo.GetCultureInfo(tag).NativeName; }
        catch (CultureNotFoundException) { return tag; }
    }

    internal async Task AdvanceAsync(bool includeCurrent = false)
    {
        if (_document is not { } document || !_popup.IsOpen) return;
        var token = BeginRequest();
        _finding = null;
        _word.Text = "";
        _guess.IsEnabled = _ignore.IsEnabled = false;
        _suggestions.Children.Clear();
        _status.Text = "正在检查…";
        var unavailable = false;
        var result = await document.CheckNextAsync(() => unavailable = true, includeCurrent, token, focusEditor: false);
        if (token.IsCancellationRequested) return;
        if (result is not { } finding)
        {
            _status.Text = unavailable ? "无法使用 Windows 拼写检查。" : "未找到其他拼写错误。";
            return;
        }
        _finding = finding;
        _word.Text = finding.Word;
        _guess.IsEnabled = _ignore.IsEnabled = true;
        await ShowSuggestionsAsync(finding, token);
    }

    private async Task ShowSuggestionsAsync(PreviewSpellingFinding finding, CancellationToken token)
    {
        _suggestions.Children.Clear();
        _status.Text = "正在获取建议…";
        try
        {
            var suggestions = await PreviewSpelling.SuggestionsAsync(finding.Word, finding.Language, token);
            if (token.IsCancellationRequested) return;
            foreach (var suggestion in suggestions)
            {
                var line = new TextBlock { Text = suggestion, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 3) };
                line.SetResourceReference(TextBlock.ForegroundProperty, "PanelTextForeground");
                _suggestions.Children.Add(line);
            }
            _status.Text = suggestions.Length == 0 ? "没有拼写建议。" : "";
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception error) when (error is COMException or NotSupportedException)
        {
            if (!token.IsCancellationRequested) _status.Text = "无法获取拼写建议。";
        }
    }

    private CancellationToken BeginRequest()
    {
        CancelRequest();
        _request = new CancellationTokenSource();
        return _request.Token;
    }

    private void CancelRequest()
    {
        _request?.Cancel();
        _request?.Dispose();
        _request = null;
    }

    private void Clear()
    {
        CancelRequest();
        _document = null;
        _language.IsDropDownOpen = false;
        _finding = null;
        _word.Text = "";
        _status.Text = "";
        _suggestions.Children.Clear();
    }
}
