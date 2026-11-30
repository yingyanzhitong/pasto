using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Microsoft.Data.Sqlite;

namespace Pasto.Windows;

internal sealed class PreviewLookupPopup
{
    private readonly PreviewSelectionPopup _popup;
    private readonly TextBlock _heading = new() { FontSize = 17, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _source = new() { FontSize = 11, Margin = new Thickness(0, 8, 0, 0) };
    private readonly StackPanel _definitions = new();
    private readonly ScrollViewer _scroll;
    private CancellationTokenSource? _request;

    internal PreviewLookupPopup(PanelWindow panel)
    {
        _heading.SetResourceReference(TextBlock.ForegroundProperty, "PanelTextForeground");
        _source.SetResourceReference(TextBlock.ForegroundProperty, "PanelDetailText");
        _scroll = new ScrollViewer
        {
            Content = _definitions, MaxHeight = 218, VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        var layout = new StackPanel();
        layout.Children.Add(_heading);
        layout.Children.Add(_scroll);
        layout.Children.Add(_source);
        _popup = new PreviewSelectionPopup(panel, layout, "词典释义", 322);
        _popup.Closed += Cancel;
    }

    internal bool IsOpen => _popup.IsOpen;

    internal bool Dismiss()
    {
        if (!_popup.Dismiss()) return false;
        Cancel();
        return true;
    }

    internal async Task ShowAsync(TextBoxBase editor, string term)
    {
        Dismiss();
        _heading.Text = term;
        _source.Text = "";
        _definitions.Children.Clear();
        AddText("正在查找…", "PanelDetailText");
        _scroll.ScrollToTop();
        _request = new CancellationTokenSource();
        var token = _request.Token;
        _popup.OpenAt(editor);
        try
        {
            var result = await PreviewLookupDictionary.ReadAsync(term, token);
            if (token.IsCancellationRequested || !IsOpen) return;
            _definitions.Children.Clear();
            _source.Text = result.Source;
            if (result.Definitions.Count == 0)
                AddText("未找到释义", "PanelDetailText");
            foreach (var definition in result.Definitions)
            {
                AddText(definition.Label, "PanelDetailText");
                AddText(definition.Text, "PanelTextForeground");
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception error) when (error is SqliteException or IOException or UnauthorizedAccessException or ArgumentException)
        {
            if (token.IsCancellationRequested || !IsOpen) return;
            _definitions.Children.Clear();
            AddText("无法读取离线词典", "PanelDetailText");
        }
    }

    private void AddText(string text, string brush)
    {
        var block = new TextBlock { Text = text, FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        block.SetResourceReference(TextBlock.ForegroundProperty, brush);
        _definitions.Children.Add(block);
    }

    private void Cancel()
    {
        _request?.Cancel();
        _request?.Dispose();
        _request = null;
    }
}
