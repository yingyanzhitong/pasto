using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace Pasto.Windows;

internal sealed partial class PdfFilePreview : UserControl
{
    private const int CachedPages = 4;
    private const double ZoomStep = 1.1892;
    private readonly PdfPreviewDocument _document;
    private readonly PdfTextReader _textReader;
    private readonly Dictionary<(int Index, int Width), (BitmapSource Image, Size PageSize)> _cache = [];
    private readonly Queue<(int Index, int Width)> _cacheOrder = new();
    private double _zoom = 1;
    private ScrollViewer? ScrollViewport => Pages.Template.FindName("PageScroll", Pages) as ScrollViewer;

    public static readonly DependencyProperty PageWidthProperty = DependencyProperty.Register(
        nameof(PageWidth), typeof(double), typeof(PdfFilePreview), new PropertyMetadata(1d));
    public double PageWidth
    {
        get => (double)GetValue(PageWidthProperty);
        private set => SetValue(PageWidthProperty, value);
    }

    internal PdfFilePreview(PdfPreviewDocument document, CancellationToken lifetime, Action<string> copyText)
    {
        _document = document;
        _textReader = document.CreateTextReader();
        lifetime.Register(static state =>
        {
            var reader = (PdfTextReader)state!;
            _ = Task.Run(async () => await reader.DisposeAsync());
        }, _textReader);
        Lifetime = lifetime;
        InitializeComponent();
        Pages.ItemsSource = new PageIndices(document.PageCount);
        ConfigureTextSelection();
        SizeChanged += (_, _) => UpdatePageWidth();
        PreviewMouseLeftButtonDown += (_, _) => Focus();
        PreviewKeyDown += async (_, args) =>
        {
            if (ScrollViewport is not { } scroll) return;
            var modifiers = Keyboard.Modifiers;
            if (modifiers == ModifierKeys.Control && args.Key == Key.C && CurrentSelection is { } selection && selection.Start != selection.End)
            {
                args.Handled = true;
                await CopySelectionAsync(selection, copyText);
                return;
            }
            if (modifiers is ModifierKeys.Control or (ModifierKeys.Control | ModifierKeys.Shift))
            {
                var zoom = args.Key switch
                {
                    Key.OemPlus or Key.Add => _zoom * ZoomStep,
                    Key.OemMinus or Key.Subtract => _zoom / ZoomStep,
                    _ => _zoom
                };
                if (zoom == _zoom) return;
                Zoom(scroll, zoom, new Point(scroll.ViewportWidth / 2, scroll.ViewportHeight / 2));
                args.Handled = true;
                return;
            }
            if (modifiers != ModifierKeys.None) return;
            switch (args.Key)
            {
                case Key.PageDown: scroll.PageDown(); break;
                case Key.PageUp: scroll.PageUp(); break;
                case Key.Home: scroll.ScrollToHome(); break;
                case Key.End: scroll.ScrollToEnd(); break;
                case Key.Down: scroll.LineDown(); break;
                case Key.Up: scroll.LineUp(); break;
                default: return;
            }
            args.Handled = true;
        };
        PreviewMouseWheel += (_, args) =>
        {
            if (Keyboard.Modifiers != ModifierKeys.Control || ScrollViewport is not { } scroll) return;
            Zoom(scroll, _zoom * Math.Pow(ZoomStep, args.Delta / 120.0), args.GetPosition(scroll));
            args.Handled = true;
        };
    }

    private void Zoom(ScrollViewer scroll, double zoom, Point anchor)
    {
        zoom = Math.Clamp(zoom, 1, 4);
        if (Math.Abs(zoom - _zoom) < 0.001 || PageWidth <= 1) return;
        var ratio = zoom / _zoom;
        var centeredMargin = Math.Max(0, (scroll.ViewportWidth - PageWidth) / 2);
        // Page margins retain their size as the paper is scaled.
        const double pageGap = 8;
        var oldY = scroll.VerticalOffset + anchor.Y;
        var firstPageHeight = PageWidth * FirstPageSize.Height / FirstPageSize.Width;
        var hit = scroll.InputHitTest(new Point(scroll.ViewportWidth / 2, anchor.Y)) as DependencyObject;
        var item = hit is null ? null : ItemsControl.ContainerFromElement(Pages, hit);
        var index = item is null ? -1 : Pages.ItemContainerGenerator.IndexFromContainer(item);
        var marginBefore = (index >= 0 ? index : Math.Floor(oldY / (firstPageHeight + pageGap))) * pageGap + pageGap / 2;
        var newY = (oldY - marginBefore) * ratio + marginBefore - anchor.Y;
        var newX = (scroll.HorizontalOffset + anchor.X - centeredMargin) * ratio - anchor.X;
        _zoom = zoom;
        UpdatePageWidth();
        scroll.ScrollToVerticalOffset(Math.Max(0, newY));
        scroll.ScrollToHorizontalOffset(Math.Max(0, newX));
    }

    private void UpdatePageWidth()
    {
        var verticalFit = (ActualHeight - 16) * FirstPageSize.Width / FirstPageSize.Height;
        PageWidth = Math.Max(1, Math.Min(ActualWidth - 30, verticalFit)) * _zoom;
    }

    internal CancellationToken Lifetime { get; }
    internal Size FirstPageSize => _document.FirstPageSize;
    internal int PageCount => _document.PageCount;

    internal Task<PdfPageText> GetPageTextAsync(int index, CancellationToken token) => _textReader.ReadAsync(index, token);

    internal async Task<(BitmapSource Image, Size PageSize)?> GetPageAsync(int index, int width, bool refining,
        CancellationToken token)
    {
        var key = (index, width);
        if (_cache.TryGetValue(key, out var existing)) return existing;
        // The existing bitmap scales with layout while successive size changes settle.
        if (refining) await Task.Delay(75, token);
        var result = await _document.RenderPageAsync(index, width, token);
        token.ThrowIfCancellationRequested();
        if (result is { } page && _cache.TryAdd(key, page))
        {
            _cacheOrder.Enqueue(key);
            if (_cacheOrder.Count > CachedPages) _cache.Remove(_cacheOrder.Dequeue());
        }
        return result;
    }

    // The control can scroll to any page without materializing a page object for every index.
    private sealed class PageIndices(int count) : IList
    {
        public int Count { get; } = count;
        public bool IsReadOnly => true;
        public bool IsFixedSize => true;
        public bool IsSynchronized => false;
        public object SyncRoot => this;
        public object? this[int index]
        {
            get => (uint)index < (uint)Count ? index : throw new ArgumentOutOfRangeException(nameof(index));
            set => throw new NotSupportedException();
        }
        public IEnumerator GetEnumerator() => Enumerable.Range(0, Count).GetEnumerator();
        public int IndexOf(object? value) => value is int index && (uint)index < (uint)Count ? index : -1;
        public bool Contains(object? value) => IndexOf(value) >= 0;
        public void CopyTo(Array array, int index)
        {
            for (var page = 0; page < Count; page++) array.SetValue(page, index + page);
        }
        public int Add(object? value) => throw new NotSupportedException();
        public void Clear() => throw new NotSupportedException();
        public void Insert(int index, object? value) => throw new NotSupportedException();
        public void Remove(object? value) => throw new NotSupportedException();
        public void RemoveAt(int index) => throw new NotSupportedException();
    }
}
