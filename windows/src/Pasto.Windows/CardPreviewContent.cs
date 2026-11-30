using System.Globalization;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed class CardPreviewContent(ClipboardRepository repository, ContentControl body, TextBlock footer, Button footerAction,
    PanelWindow panel, Func<bool> isOpen, Action<Size> resizePreview, Action<string> copyImageText, Action<string> openTarget,
    Action<PreviewTextShare> shareSelection)
{
    private const int PlainTextBoxLimit = 32_768;
    private const int LocalFileTextLimit = 32_768;
    private const int PreviewRtfLimit = 128 * 1024;
    private CancellationTokenSource? _previewCancellation;
    private PreviewLookupPopup? _lookup;
    private PreviewTranslationPopup? _translation;
    private PreviewSpellingSelection? _spelling;
    private PreviewSpellingPopup? _spellingPopup;
    private sealed record PreviewBitmap(BitmapSource Source, Size Size, byte[] Data);
    private string _backgroundKey = "PreviewBodyBrush";

    private Uri? _linkTarget;
    private string _linkCaption = LinkPreviewBrowser.DefaultCaption;
    private long? _fileEntryId;
    private string[]? _filePaths;
    private const string RevealFilesCaption = "在文件资源管理器中显示";

    internal Size? PreferredLongTextSize { get; private set; }
    internal bool IsSelectionPopupOpen => _translation?.IsOpen == true || _lookup?.IsOpen == true ||
        _spellingPopup?.OwnsForeground == true;
    internal bool DismissSelectionPopup() => _translation?.Dismiss() == true || _lookup?.Dismiss() == true ||
        _spellingPopup?.Dismiss() == true;

    internal void MoveTo(ContentControl destination, TextBlock destinationFooter, Button destinationAction,
        Func<bool> destinationIsOpen, Action<Size> destinationResize, Action<PreviewTextShare> destinationShare)
    {
        DismissSelectionPopup();
        _spelling?.InvalidatePendingChecks();
        var content = body.Content;
        var scrollOffset = (content as LongPlainTextPreview)?.VerticalOffset;
        body.Content = null;
        ApplyBodyLayout(body, footer, footerAction, link: false, files: false, background: "PreviewBodyBrush");
        destination.Content = content;
        destinationFooter.Text = footer.Text;
        footer.Text = "";
        (body, footer, footerAction, isOpen, resizePreview, shareSelection) =
            (destination, destinationFooter, destinationAction, destinationIsOpen, destinationResize, destinationShare);
        UpdateLayout();
        if (PreferredLongTextSize is { } size) resizePreview(size);
        if (scrollOffset is double offset && content is LongPlainTextPreview text)
            _ = destination.Dispatcher.InvokeAsync(() =>
            {
                if (ReferenceEquals(body.Content, text) && isOpen()) text.ScrollToVerticalOffset(offset);
            }, DispatcherPriority.Loaded);
    }

    internal static Size SizeFor(ClipboardKind kind, Size? monitorSize = null)
    {
        var screen = monitorSize ?? new Size(SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight);
        return kind switch
        {
            ClipboardKind.Link or ClipboardKind.Files => new Size(Math.Max(380, screen.Width / 2) + 10, Math.Max(240, screen.Height / 2) + 76),
            ClipboardKind.Color => new Size(Math.Max(380, SystemParameters.PrimaryScreenWidth / 4) + 10,
                Math.Max(240, SystemParameters.PrimaryScreenHeight / 4) + 76),
            _ => new Size(390, 316)
        };
    }

    internal void Reset()
    {
        DismissSelectionPopup();
        CancelSpelling();
        CancelCardPreviewRead();
        PreferredLongTextSize = null;
        footer.Text = "";
        body.Content = null;
        _linkTarget = null;
        _fileEntryId = null;
        _filePaths = null;
        _backgroundKey = "PreviewBodyBrush";
        UpdateLayout();
    }

    internal async Task InvokeFooterActionAsync(Action close, Action<IReadOnlyList<string>> reveal)
    {
        if (!isOpen()) return;
        if (_linkTarget is { } link)
        {
            openTarget(link.AbsoluteUri);
            return;
        }
        if (_fileEntryId is not long fileId) return;
        var paths = _filePaths;
        close();
        if (paths is null)
        {
            // Closing cancels the body load. The explicit locator action still needs the clicked record's paths.
            try { paths = (await ReadFilesAsync(repository, fileId, CancellationToken.None)).Paths; }
            catch (Exception exception) when (IsPreviewReadError(exception)) { return; }
        }
        if (paths.Length > 0) reveal(paths);
    }

    private void UpdateLayout()
    {
        var link = body.Content is LinkPreviewView;
        var files = body.Content is FilePreviewView;
        ApplyBodyLayout(body, footer, footerAction, link, files, _backgroundKey,
            text: body.Content is TextBox or RichCardPreview or LongPlainTextPreview);
        if (!link && !files) return;
        footerAction.Content = link ? _linkCaption : RevealFilesCaption;
        footerAction.IsEnabled = files || _linkTarget is not null;
        System.Windows.Automation.AutomationProperties.SetName(footerAction,
            link ? LinkPreviewBrowser.DefaultCaption : RevealFilesCaption);
    }

    private static void ApplyBodyLayout(ContentControl content, TextBlock label, Button action, bool link, bool files,
        string background, bool text = false)
    {
        var hasAction = link || files;
        if (content.Parent is Border frame)
        {
            if (hasAction) frame.Background = Brushes.Transparent;
            else frame.SetResourceReference(Border.BackgroundProperty, background);
            if (frame.Parent is Grid layout)
            {
                layout.RowDefinitions[1].Height = link ? new GridLength(240) : new GridLength(1, GridUnitType.Star);
                layout.RowDefinitions[2].Height = link ? new GridLength(1, GridUnitType.Star) : GridLength.Auto;
            }
        }
        label.SetResourceReference(TextBlock.ForegroundProperty, hasAction ? "PreviewLinkFooterForeground" : "PanelDetailText");
        label.TextWrapping = files ? TextWrapping.Wrap : TextWrapping.NoWrap;
        label.Margin = files ? new Thickness(0, 11, 0, 11) : new Thickness(text ? 1 : 0, 0, 0, 0);
        label.FontSize = text ? 13 : 12;
        Typography.SetNumeralAlignment(label, text ? FontNumeralAlignment.Tabular : FontNumeralAlignment.Normal);
        label.MaxHeight = files ? 96 : double.PositiveInfinity;
        action.Visibility = hasAction ? Visibility.Visible : Visibility.Collapsed;
    }

    private void CancelCardPreviewRead()
    {
        _previewCancellation?.Cancel();
        _previewCancellation?.Dispose();
        _previewCancellation = null;
    }

    internal async Task LoadAsync(ClipboardEntry entry)
    {
        DismissSelectionPopup();
        CancelSpelling();
        CancelCardPreviewRead();
        if (PreferredLongTextSize is not null)
        {
            PreferredLongTextSize = null;
            resizePreview(SizeFor(entry.Kind, panel.PreviewMonitorSize));
        }
        _backgroundKey = entry.Kind == ClipboardKind.Image ? "PreviewCheckerboard" : "PreviewBodyBrush";
        _linkTarget = null;
        _linkCaption = LinkPreviewBrowser.DefaultCaption;
        _fileEntryId = entry.Kind == ClipboardKind.Files ? entry.Id : null;
        _filePaths = null;
        if (entry.ColorRgb is int rgb)
        {
            body.Content = new Border
            {
                Background = CardAppearanceConverter.SwatchBrush(rgb),
                CornerRadius = new CornerRadius(4),
                Child = new TextBlock
                {
                    Text = CardAppearanceConverter.SwatchCode(rgb), FontFamily = new FontFamily("Consolas"), FontSize = 22,
                    Foreground = CardAppearanceConverter.IsLightSwatch(rgb) ? Brushes.Black : Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
                }
            };
            footer.Text = ColorDetails(rgb);
            UpdateLayout();
            return;
        }
        _previewCancellation = new CancellationTokenSource();
        var token = _previewCancellation.Token;
        footer.Text = "";
        body.Content = entry.Kind switch
        {
            ClipboardKind.Text => PreviewText(entry.Preview),
            ClipboardKind.Link => new LinkPreviewView(entry, panel),
            ClipboardKind.Files => new FilePreviewView(entry.FileCount > 1),
            ClipboardKind.Image when entry.HasThumbnail => new ThumbnailView { Path = entry.ThumbnailPath, Margin = new Thickness(8) },
            _ => PreviewMessage("正在加载…")
        };
        UpdateLayout();
        try
        {
            if (body.Content is LinkPreviewView link)
            {
                await LoadLinkAsync(entry, link, token);
                return;
            }
            if (body.Content is FilePreviewView files)
            {
                await LoadFilesAsync(entry, files, token);
                return;
            }
            if (entry.Kind != ClipboardKind.Image)
            {
                if (entry.Kind == ClipboardKind.Text && await TryLoadRichTextPreviewAsync(entry.Id, token)) return;
                if (!token.IsCancellationRequested) await LoadPlainTextPreviewAsync(entry, token);
                return;
            }
            var content = await ReadImagePreviewAsync(entry.Id, token);
            if (token.IsCancellationRequested || !isOpen()) return;
            footer.Text = content.Footer;
            if (content.Body is { } image)
            {
                body.Content = CreateImageCanvas(image);
            }
            else if (body.Content is not ThumbnailView)
                body.Content = PreviewMessage("无法预览此内容");
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception exception) when (IsPreviewReadError(exception))
        {
            if (!token.IsCancellationRequested && isOpen())
            {
                if (body.Content is FilePreviewView files)
                {
                    _filePaths ??= [];
                    files.ShowUnavailable("");
                }
                else if (entry.Kind == ClipboardKind.Image && body.Content is not ThumbnailView)
                    body.Content = PreviewMessage("无法预览此内容");
            }
        }
    }

    private static bool IsPreviewReadError(Exception exception) => exception is IOException or UnauthorizedAccessException or
        NotSupportedException or ArgumentException or FileFormatException or JsonException or Microsoft.Data.Sqlite.SqliteException;

    private async Task LoadLinkAsync(ClipboardEntry entry, LinkPreviewView view, CancellationToken token)
    {
        footer.Text = entry.LinkAddress;
        var records = await repository.ReadOpenTargetsAsync([entry.Id], token);
        if (token.IsCancellationRequested || !isOpen() || !ReferenceEquals(body.Content, view)) return;
        if (records.Count == 0 || !Uri.TryCreate(records[0].Value, UriKind.Absolute, out var target)) return;

        _linkTarget = target;
        view.SetAddress(target.AbsoluteUri);
        footer.Text = target.AbsoluteUri;
        footerAction.IsEnabled = true;
        var caption = await Task.Run(() => LinkPreviewBrowser.CaptionFor(target), token);
        if (token.IsCancellationRequested || !isOpen() || !ReferenceEquals(body.Content, view)) return;
        _linkCaption = caption;
        footerAction.Content = caption;
    }

    private async Task LoadFilesAsync(ClipboardEntry entry, FilePreviewView view, CancellationToken token)
    {
        footer.Text = DescribeFiles(entry.FileCount > 1 ? "多个文件" : entry.FilePath, entry.FirstFileSize);
        var (paths, size) = await ReadFilesAsync(repository, entry.Id, token);
        if (token.IsCancellationRequested || !isOpen() || !ReferenceEquals(body.Content, view)) return;
        _filePaths = paths;
        if (paths.Length == 0)
        {
            view.ShowUnavailable("");
            return;
        }
        var description = paths.Length == 1 ? paths[0] : "多个文件";
        footer.Text = DescribeFiles(description, size);
        if (paths.Length > 1 && entry.FileCount is not > 1) view.ShowDocuments(true);
        if (paths.Length > 1 && size is not null) return;

        var info = await Task.Run(() =>
        {
            var local = FileCardPreview.TryReadLocalPath(paths[0]);
            return (Local: local, Size: size ?? FileCardPreview.ReadLocalFileSize(local));
        }, token);
        if (token.IsCancellationRequested || !isOpen() || !ReferenceEquals(body.Content, view)) return;
        if (size is null) footer.Text = DescribeFiles(description, info.Size);
        if (paths.Length > 1) return;
        if (info.Local is not { } single)
        {
            view.ShowUnavailable(Path.GetFileName(paths[0]));
            return;
        }
        if (!single.IsDirectory && Path.GetExtension(single.Path).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            var document = await PdfPreviewDocument.OpenAsync(single.Path, token);
            if (token.IsCancellationRequested || !isOpen() || !ReferenceEquals(body.Content, view)) return;
            if (document is null) view.ShowUnavailable(Path.GetFileName(single.Path));
            else view.Child = new PdfFilePreview(document, token, copyImageText);
            return;
        }
        var preview = single.IsDirectory ? null :
            await FileCardPreview.LoadLocalPreviewAsync(single.Path, 768, LocalFileTextLimit, token);
        if (token.IsCancellationRequested || !isOpen() || !ReferenceEquals(body.Content, view)) return;
        if (preview is not null) view.ShowContent(preview);
        else view.ShowDocuments(false);
    }

    internal static async Task<(string[] Paths, long? Size)> ReadFilesAsync(ClipboardRepository repository, long id,
        CancellationToken token)
    {
        var stored = await repository.ReadFilePreviewAsync(id, 512 * 1024, token).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        if (stored is not { IsComplete: true } data) return ([], null);
        var paths = (JsonSerializer.Deserialize<string[]>(data.Bytes) ?? [])
            .Where(path => !string.IsNullOrEmpty(path)).ToArray();
        return (paths, data.FirstFileSize);
    }

    private static string DescribeFiles(string description, long? bytes) =>
        bytes is > 0 ? description + "  ·  " + FormatFileSize(bytes.Value) : description;

    private static string FormatFileSize(long bytes)
    {
        if (bytes < 1000) return $"{bytes:N0}字节";
        string[] units = ["KB", "MB", "GB", "TB", "PB", "EB"];
        var unit = 0;
        var size = bytes / 1000d;
        while (size >= 1000 && unit + 1 < units.Length)
        {
            size /= 1000;
            unit++;
        }
        return $"{size:0.#} {units[unit]}";
    }

    private ImagePreviewCanvas CreateImageCanvas(PreviewBitmap preview)
    {
        var canvas = new ImagePreviewCanvas();
        canvas.ShowImage(preview.Source, preview.Size, preview.Source.PixelWidth < preview.Size.Width ||
            preview.Source.PixelHeight < preview.Size.Height
            ? token => ImagePreviewCanvas.ReadFullSizeAsync(preview.Data, token) : null);
        canvas.EnableImageText(preview.Data, copyImageText, openTarget);
        return canvas;
    }

    internal static string ColorDetails(int rgb)
    {
        var color = System.Drawing.Color.FromArgb(rgb | unchecked((int)0xFF000000));
        var maximum = Math.Max(color.R, Math.Max(color.G, color.B));
        var minimum = Math.Min(color.R, Math.Min(color.G, color.B));
        var brightness = maximum / 255.0;
        var saturation = maximum == 0 ? 0 : (maximum - minimum) / (double)maximum;
        var hue = Round(color.GetHue());
        var saturationPercent = Round(saturation * 100);
        var lightness = Round((2 - saturation) * brightness * 50);
        return $"RGB {Round(color.R * 256.0 / 255)}, {Round(color.G * 256.0 / 255)}, {Round(color.B * 256.0 / 255)}" +
            $"  ·  HSL {hue}, {saturationPercent}, {lightness}  ·  HSB {hue}, {saturationPercent}, {Round(brightness * 100)}";

        static int Round(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
    }

    private async Task<bool> TryLoadRichTextPreviewAsync(long id, CancellationToken token)
    {
        try
        {
            var rtf = await repository.ReadPreviewFormatAsync(id, DataFormats.Rtf, PreviewRtfLimit, token);
            if (token.IsCancellationRequested || !isOpen() || rtf is not { IsComplete: true } format) return false;
            var document = new FlowDocument { PagePadding = new Thickness(0) };
            using var data = new MemoryStream(format.Bytes, writable: false);
            new TextRange(document.ContentStart, document.ContentEnd).Load(data, DataFormats.Rtf);
            var range = new TextRange(document.ContentStart, document.ContentEnd);
            if (range.IsEmpty) return false;
            var preview = new RichCardPreview(document);
            PreviewTextContextMenu.Attach(preview, panel, LookupSelectionAsync, TranslateSelectionAsync, ShareCurrentSelection, SpeakPreviewText, CheckSpellingAsync);
            body.Content = preview;
            var text = range.Text;
            var summary = await Task.Run(() => TextPreviewMetrics.CountDocumentText(text), token);
            if (!token.IsCancellationRequested && isOpen()) footer.Text = summary.ToString();
            return true;
        }
        catch (Exception exception) when (exception is ArgumentException or FileFormatException or
            NotSupportedException or IOException or UnauthorizedAccessException or System.Windows.Markup.XamlParseException)
        {
            return false;
        }
    }

    private async Task LoadPlainTextPreviewAsync(ClipboardEntry entry, CancellationToken token)
    {
        var text = await repository.ReadPlainTextPreviewAsync(entry.Id, token);
        if (token.IsCancellationRequested || !isOpen()) return;
        if (text is null)
        {
            if (body.Content is not TextBox) body.Content = PreviewText(entry.Preview);
            return;
        }

        var current = body.Content as TextBox;
        if (text.Length > PlainTextBoxLimit)
        {
            var hadFocus = current?.IsKeyboardFocusWithin == true;
            var preview = new LongPlainTextPreview(text);
            PreviewTextContextMenu.Attach(preview, panel, LookupSelectionAsync, TranslateSelectionAsync, ShareCurrentSelection, SpeakPreviewText, CheckSpellingAsync);
            if (current is not null)
            {
                preview.FontFamily = current.FontFamily;
                preview.FontSize = current.FontSize;
            }
            var size = MeasureLongTextPreview(preview, text);
            PreferredLongTextSize = size;
            resizePreview(size);
            body.Content = preview;
            if (hadFocus)
            {
                if (current is not null && text.StartsWith(current.Text, StringComparison.Ordinal))
                    preview.SelectOriginalRange(current.SelectionStart, current.SelectionLength);
                preview.Focus();
            }
        }
        else if (current is null) body.Content = PreviewText(text);
        else if (current.Text != text) current.Text = text;

        var summary = await Task.Run(() => TextPreviewMetrics.Count(text, token), token);
        if (!token.IsCancellationRequested && isOpen()) footer.Text = summary.ToString();
    }

    private Size MeasureLongTextPreview(Control preview, string text)
    {
        var screen = panel.PreviewMonitorSize ?? new Size(SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight);
        var maxWidth = Math.Max(380, screen.Width / 2);
        var maxHeight = Math.Max(240, screen.Height / 2);
        var sampleLength = char.IsHighSurrogate(text[1999]) ? 1999 : 2000;
        var sample = new FormattedText(text[..sampleLength], CultureInfo.CurrentCulture, preview.FlowDirection,
            new Typeface(preview.FontFamily, preview.FontStyle, preview.FontWeight, preview.FontStretch),
            preview.FontSize, Brushes.Black, VisualTreeHelper.GetDpi(body).PixelsPerDip)
        {
            MaxTextWidth = maxWidth,
            MaxTextHeight = maxHeight
        };
        return new Size(Math.Clamp(Math.Ceiling(sample.Width) + 30, 390, maxWidth + 10),
            Math.Clamp(Math.Ceiling(sample.Height) + 76, 316, maxHeight + 76));
    }

    private async Task<(PreviewBitmap? Body, string Footer)> ReadImagePreviewAsync(long id, CancellationToken token)
    {
        var result = await repository.ReadPreviewFormatAsync(id, ClipboardService.ImageFormat,
            ClipboardService.MaximumBytes, token).ConfigureAwait(false);
        if (result is not { IsComplete: true } payload) return (null, "");
        return await Task.Run(() =>
        {
            var data = payload.Bytes;
            using var stream = new MemoryStream(data, writable: false);
            var image = FileCardPreview.ReadBitmap(stream, 768, out var originalSize, 32_000_000);
            return (image is null ? null : new PreviewBitmap(image, originalSize, data),
                $"{originalSize.Width:0} × {originalSize.Height:0}");
        }, token).ConfigureAwait(false);
    }

    internal static string TextDetails(string text, string wordUnit = "个词")
    {
        var characters = new StringInfo(text).LengthInTextElements;
        var words = 0;
        var lines = text.Length == 0 ? 0 : 1;
        var inWord = false;
        var carriageReturn = false;
        foreach (var character in text)
        {
            if (character is '\r' or '\v' or '\f' or '\u0085' or '\u2028' or '\u2029' ||
                character == '\n' && !carriageReturn) lines++;
            var hasText = !char.IsWhiteSpace(character);
            if (hasText && !inWord) words++;
            inWord = hasText;
            carriageReturn = character == '\r';
        }
        return $"{characters} 个字符  ·  {words} {wordUnit}  ·  {lines} 行";
    }

    private TextBox PreviewText(string text)
    {
        var preview = new TextBox
        {
            Text = text,
            IsReadOnly = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(10)
        };
        preview.SetResourceReference(Control.ForegroundProperty, "PanelTextForeground");
        PreviewTextContextMenu.Attach(preview, panel, LookupSelectionAsync, TranslateSelectionAsync, ShareCurrentSelection, SpeakPreviewText, CheckSpellingAsync);
        return preview;
    }

    private void ShareCurrentSelection(TextBoxBase control)
    {
        if (isOpen() && ReferenceEquals(body.Content, control) && PreviewShareContent.CaptureSelection(control) is { } selection)
            shareSelection(selection);
    }

    private Task LookupSelectionAsync(TextBoxBase control, string term)
    {
        if (!isOpen() || !ReferenceEquals(body.Content, control)) return Task.CompletedTask;
        _translation?.Dismiss();
        _spellingPopup?.Dismiss();
        return (_lookup ??= new PreviewLookupPopup(panel)).ShowAsync(control, term);
    }

    private Task TranslateSelectionAsync(TextBoxBase control, string text)
    {
        if (!isOpen() || !ReferenceEquals(body.Content, control)) return Task.CompletedTask;
        _lookup?.Dismiss();
        _spellingPopup?.Dismiss();
        return (_translation ??= new PreviewTranslationPopup(panel)).ShowAsync(control, text);
    }

    private Task CheckSpellingAsync(TextBoxBase control, bool showPanel)
    {
        if (!isOpen() || !ReferenceEquals(body.Content, control)) return Task.CompletedTask;
        if (_spelling?.Editor != control)
        {
            CancelSpelling();
            _spelling = new PreviewSpellingSelection(control);
        }
        if (showPanel)
        {
            _lookup?.Dismiss();
            _translation?.Dismiss();
            return (_spellingPopup ??= new PreviewSpellingPopup(panel)).ShowAsync(_spelling);
        }
        if (_spellingPopup is { IsOpen: true } spellPopup) return spellPopup.AdvanceAsync();
        return _spelling.CheckNextAsync(() => footer.Text = "无法使用 Windows 拼写检查。");
    }

    private void CancelSpelling()
    {
        _spelling?.Dispose();
        _spelling = null;
    }

    private void SpeakPreviewText(TextBoxBase control)
    {
        if (!isOpen() || !ReferenceEquals(body.Content, control)) return;
        var text = control switch
        {
            TextBox plain => plain.SelectionLength == 0 ? plain.Text : plain.SelectedText,
            LongPlainTextPreview longText => longText.ReadSpeechText(),
            RichCardPreview rich => rich.ReadSpeechText(),
            _ => ""
        };
        panel.PreviewSpeech.Start(text, () => _ = control.Dispatcher.InvokeAsync(() =>
        {
            if (isOpen() && ReferenceEquals(body.Content, control)) footer.Text = "无法启动 Windows 语音朗读。";
        }));
    }

    private static TextBlock PreviewMessage(string text)
    {
        var message = new TextBlock
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
        };
        message.SetResourceReference(TextBlock.ForegroundProperty, "PanelDetailText");
        return message;
    }
}
