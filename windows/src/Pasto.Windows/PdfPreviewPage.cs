using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Pasto.Windows;

internal sealed class PdfPreviewPage : Border
{
    private static readonly PropertyChangedCallback PreviewChanged = (sender, _) => ((PdfPreviewPage)sender).UpdatePreview();
    public static readonly DependencyProperty PageIndexProperty = DependencyProperty.Register(
        nameof(PageIndex), typeof(int), typeof(PdfPreviewPage), new PropertyMetadata(-1, PreviewChanged));
    public int PageIndex
    {
        get => (int)GetValue(PageIndexProperty);
        set => SetValue(PageIndexProperty, value);
    }

    public static readonly DependencyProperty ReaderProperty = DependencyProperty.Register(
        nameof(Reader), typeof(PdfFilePreview), typeof(PdfPreviewPage), new PropertyMetadata(null, PreviewChanged));
    public PdfFilePreview? Reader
    {
        get => (PdfFilePreview?)GetValue(ReaderProperty);
        set => SetValue(ReaderProperty, value);
    }

    private readonly Image _paper = new() { Stretch = Stretch.Uniform };
    private readonly PdfPageSelection _selection = new() { IsHitTestVisible = false };
    private readonly TextBlock _unavailable = new()
    {
        Text = "此页无法预览", Foreground = Brushes.DimGray, Visibility = Visibility.Collapsed,
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
    };
    private CancellationTokenSource? _request;
    private CancellationTokenSource? _textRequest;
    private bool _textReady;
    private PdfFilePreview? _requestedReader;
    private int _requestedIndex = -1;
    private int _requestedWidth;
    private Size _pageSize;

    public PdfPreviewPage()
    {
        // Give virtualization a nonzero extent before the viewport delivers its fitted width.
        Height = 240;
        Background = Brushes.White;
        Child = new Grid { Children = { _paper, _selection, _unavailable } };
        Loaded += (_, _) => UpdatePreview();
        SizeChanged += (_, args) => { if (args.WidthChanged) UpdatePreview(); };
        Unloaded += (_, _) => StopLoading();
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible) UpdatePreview();
            else StopLoading();
        };
    }

    private async void UpdatePreview()
    {
        if (!IsLoaded || !IsVisible || Reader is not { } reader || reader.Lifetime.IsCancellationRequested ||
            PageIndex < 0 || PageIndex >= reader.PageCount || !double.IsFinite(Width) || Width <= 1) return;

        var changedPage = !ReferenceEquals(reader, _requestedReader) || PageIndex != _requestedIndex;
        if (changedPage)
        {
            _requestedReader?.UntrackTextPage(this);
            StopTextRequest();
            _selection.SetText(PdfPageText.Empty);
            _textReady = false;
            AutomationProperties.SetHelpText(this, "");
            _paper.Source = null;
            _unavailable.Visibility = Visibility.Collapsed;
            _pageSize = reader.FirstPageSize;
            AutomationProperties.SetName(this, $"第 {PageIndex + 1} 页");
        }
        reader.TrackTextPage(this);
        Height = Width * (_pageSize.Height / _pageSize.Width);
        var pixels = (int)Math.Clamp(Math.Ceiling(Width * VisualTreeHelper.GetDpi(this).DpiScaleX / 64) * 64, 64, 1600);
        if (!changedPage && pixels == _requestedWidth) return;

        CancelRequest();
        _requestedReader = reader;
        _requestedIndex = PageIndex;
        _requestedWidth = pixels;
        _request = CancellationTokenSource.CreateLinkedTokenSource(reader.Lifetime);
        var token = _request.Token;
        try
        {
            var page = await reader.GetPageAsync(PageIndex, pixels, !changedPage && _paper.Source is not null, token);
            if (token.IsCancellationRequested || !IsLoaded || !IsVisible) return;
            if (page is { } raster)
            {
                _paper.Source = raster.Image;
                _pageSize = raster.PageSize;
                Height = Width * (_pageSize.Height / _pageSize.Width);
                _unavailable.Visibility = Visibility.Collapsed;
                if (!_textReady && _textRequest is null) _ = ReadTextAsync(reader, PageIndex);
            }
            else if (_paper.Source is null) _unavailable.Visibility = Visibility.Visible;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    internal string SelectedText => _selection.SelectedText;
    internal PdfPageText TextLayout => _selection.Text;

    internal void ApplySelection(PdfTextRange? range)
    {
        var (start, end) = range?.Slice(PageIndex, TextLayout.Glyphs.Count) ?? (0, 0);
        _selection.SetRange(start, end);
    }

    internal int? TextCaretAt(Point point)
    {
        if (!_textReady) return null;
        var relative = TranslatePoint(point, _selection);
        if (relative.Y <= 0) return 0;
        if (relative.Y >= _selection.ActualHeight) return TextLayout.Glyphs.Count;
        var glyph = _selection.Hit(relative, nearest: true);
        return glyph < 0 ? 0 : _selection.Caret(relative, glyph);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs args)
    {
        base.OnMouseLeftButtonDown(args);
        if (Reader is not { } reader) return;
        var point = args.GetPosition(_selection);
        var index = _selection.Hit(point, nearest: false);
        if (index < 0)
        {
            reader.BeginTextSelection(this, -1, -1, drag: false);
            return;
        }
        if (args.ClickCount == 2)
        {
            var (start, end) = _selection.WordRange(index);
            reader.BeginTextSelection(this, start, end, drag: false);
        }
        else
        {
            var caret = _selection.Caret(point, index);
            reader.BeginTextSelection(this, caret, caret, drag: true);
        }
        args.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs args)
    {
        base.OnMouseMove(args);
        Cursor = _selection.Hit(args.GetPosition(_selection), nearest: false) >= 0 ? Cursors.IBeam : null;
    }

    private async Task ReadTextAsync(PdfFilePreview reader, int index)
    {
        using var request = CancellationTokenSource.CreateLinkedTokenSource(reader.Lifetime);
        _textRequest = request;
        try
        {
            var text = await reader.GetPageTextAsync(index, request.Token);
            if (request.IsCancellationRequested || !IsLoaded || !IsVisible) return;
            _selection.SetText(text);
            _textReady = true;
            reader.TextPageReady(this);
            if (text.Glyphs.Count > 0) AutomationProperties.SetHelpText(this, "拖动选择 PDF 文字，按 Ctrl+C 复制");
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        finally { if (ReferenceEquals(_textRequest, request)) _textRequest = null; }
    }

    private void StopLoading()
    {
        _requestedReader?.UntrackTextPage(this);
        CancelRequest();
        StopTextRequest();
    }

    private void StopTextRequest()
    {
        _textRequest?.Cancel();
        _textRequest = null;
    }

    private void CancelRequest()
    {
        _request?.Cancel();
        _request?.Dispose();
        _request = null;
        _requestedWidth = 0;
    }
}
