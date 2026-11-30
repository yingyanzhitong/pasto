using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed partial class CardEditorView : UserControl
{
    private readonly ClipboardRepository _repository;
    private readonly Window _host;
    private readonly long _id;
    private readonly bool _creating;
    private readonly Func<long?>? _destinationGroup;
    private readonly CancellationTokenSource _opening = new();
    private ClipboardTextEdit? _original;
    private string _originalText = "";
    private Uri? _originalLink;
    private bool _preserveRtf;
    private bool _dirty;
    private bool _saving;
    private bool _stopped;
    private DispatcherOperation? _updateDetails;

    internal event Action<bool>? Finished;
    internal bool IsSaving => _saving;

    internal CardEditorView(Window host, ClipboardRepository repository, ClipboardEntry? entry, Style buttonStyle,
        Func<bool> showDuringCapture, Func<long?>? destinationGroup = null, Action<string>? openLink = null)
    {
        _host = host;
        _repository = repository;
        _id = entry?.Id ?? 0;
        _creating = entry is null;
        _destinationGroup = destinationGroup;
        _showDuringCapture = showDuringCapture;
        InitializeComponent();
        if (entry?.Kind == ClipboardKind.Image) InitializeImageEditor(buttonStyle);
        if (entry?.ColorRgb is int rgb)
        {
            _colorMode = true;
            Editor.Visibility = Visibility.Collapsed;
            EditColorSwatch.Visibility = Visibility.Visible;
            DisplayColor(rgb);
            _host.LocationChanged += OnHostLocationChanged;
            EditColorSwatch.MouseLeftButtonDown += (_, _) =>
            {
                if (_colorPicker is { } picker) picker.Activate();
                else if (_original is not null && !_saving) ShowColorPicker(_colorDraft ?? _originalRgb);
            };
        }
        Formatting.Visibility = entry is null || entry.Kind == ClipboardKind.Text ? Visibility.Visible : Visibility.Collapsed;
        Formatting.IsEnabled = false;
        foreach (var button in new[] { CancelEdit, SaveEdit, BoldButton, ItalicButton, UnderlineButton, StrikeButton })
            button.Style = buttonStyle;
        BoldButton.Click += (_, _) => Format(EditingCommands.ToggleBold);
        ItalicButton.Click += (_, _) => Format(EditingCommands.ToggleItalic);
        UnderlineButton.Click += (_, _) => Format(EditingCommands.ToggleUnderline);
        StrikeButton.Click += (_, _) =>
        {
            Editor.Focus();
            var decoration = Editor.Selection.GetPropertyValue(Inline.TextDecorationsProperty) as TextDecorationCollection;
            var next = new TextDecorationCollection(decoration ?? []);
            var strike = next.FirstOrDefault(item => item.Location == TextDecorationLocation.Strikethrough);
            if (strike is null) next.Add(TextDecorations.Strikethrough[0]);
            else next.Remove(strike);
            Editor.Selection.ApplyPropertyValue(Inline.TextDecorationsProperty, next);
            MarkFormatted();
        };
        DataObject.AddPastingHandler(Editor, (_, args) =>
        {
            if (args.FormatToApply != DataFormats.UnicodeText && args.FormatToApply != DataFormats.Text) _preserveRtf = true;
        });
        EditOpenLink.Click += (_, _) =>
        {
            if (_originalLink is { } target) openLink?.Invoke(target.AbsoluteUri);
        };
        CancelEdit.Click += (_, _) => Cancel();
        SaveEdit.Click += (_, _) => _ = SaveAsync();
        EditHeader.MouseLeftButtonDown += (_, args) =>
        {
            if (ReferenceEquals(args.OriginalSource, EditHeader)) _host.DragMove();
        };
        Loaded += (_, _) =>
        {
            if (_stopped) return;
            if (_creating) Editor.Focus();
            else
            {
                Focus();
                _ = LoadAsync();
            }
        };
        _host.PreviewKeyDown += HandleKey;
        _host.Activated += OnHostActivated;
        Editor.TextChanged += (_, _) =>
        {
            if (!_creating && _original is null || _saving) return;
            _dirty = true;
            QueueDetails();
        };
        Editor.SelectionChanged += (_, _) => UpdateFormatting();
        if (_creating)
        {
            EditorSurface.Background = new SolidColorBrush(Color.FromRgb(221, 217, 212));
            EditorSurface.BorderBrush = Brushes.Transparent;
            Editor.FontSize = 14;
            Editor.Padding = new Thickness(13, 8, 10, 8);
            Editor.IsReadOnly = false;
            Editor.IsUndoEnabled = true;
            Formatting.IsEnabled = true;
            SaveEdit.Content = "创建";
            SaveEdit.Width = 48;
            SaveEdit.ToolTip = "创建 · Ctrl+S";
            SaveEdit.ClearValue(BackgroundProperty);
            SaveEdit.ClearValue(ForegroundProperty);
            SaveEdit.Style = (Style)FindResource("CreateTextButton");
            CancelEdit.Width = 44;
            foreach (var button in new[] { CancelEdit, BoldButton, ItalicButton, UnderlineButton, StrikeButton })
                button.FontSize = 14;
            EditStatus.FontSize = 14;
            EditStatus.Foreground = new SolidColorBrush(Color.FromRgb(111, 109, 106));
            UpdateDetails();
        }
    }

    internal void Stop()
    {
        if (_stopped) return;
        _stopped = true;
        _host.PreviewKeyDown -= HandleKey;
        _host.Activated -= OnHostActivated;
        _host.LocationChanged -= OnHostLocationChanged;
        _opening.Cancel();
        _opening.Dispose();
        _updateDetails?.Abort();
        _colorPicker?.Close();
    }

    private void Cancel()
    {
        if (!_saving) Finished?.Invoke(false);
    }

    private TextRange DocumentText => new(Editor.Document.ContentStart, Editor.Document.ContentEnd);

    private string ReadText()
    {
        var text = DocumentText.Text;
        return text.EndsWith("\r\n", StringComparison.Ordinal) ? text[..^2] : text;
    }

    private async Task LoadAsync()
    {
        if (_stopped || _original is not null || _originalImage is not null) return;
        var token = _opening.Token;
        try
        {
            if (_imageMode)
            {
                await LoadImageAsync(token);
                return;
            }
            var original = await _repository.ReadTextEditAsync(_id, token);
            if (token.IsCancellationRequested) return;
            if (original is null || (original.Text is null && original.Rtf is null) ||
                _colorMode != (original.Kind == ClipboardKind.Color))
            {
                EditStatus.Text = "此记录没有可编辑的文本。";
                return;
            }
            if (_colorMode)
            {
                LoadColor(original);
                return;
            }
            if (original.Kind == ClipboardKind.Text && original.Rtf is { } rtf)
            {
                using var source = new MemoryStream(rtf, writable: false);
                DocumentText.Load(source, DataFormats.Rtf);
                _preserveRtf = true;
            }
            else if (original.Text is { } text)
                DocumentText.Text = text;
            _originalText = ReadText();
            _original = original;
            if (original.Kind == ClipboardKind.Link &&
                ClipboardEntry.NormalizeWebLink(_originalText) is { } address && Uri.TryCreate(address, UriKind.Absolute, out var target))
            {
                _originalLink = target;
                EditStatus.SetResourceReference(TextBlock.ForegroundProperty, "PreviewLinkFooterForeground");
                EditOpenLink.Content = LinkPreviewBrowser.DefaultCaption;
                EditOpenLink.Visibility = Visibility.Visible;
            }
            Editor.IsUndoEnabled = true;
            Editor.IsReadOnly = false;
            Formatting.IsEnabled = true;
            if (_host.IsActive) Editor.Focus();
            UpdateDetails();
            if (_originalLink is { } link)
            {
                var caption = await Task.Run(() => LinkPreviewBrowser.CaptionFor(link), token);
                if (!token.IsCancellationRequested) EditOpenLink.Content = caption;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or
            FileFormatException or NotSupportedException or Microsoft.Data.Sqlite.SqliteException or System.Windows.Markup.XamlParseException)
        {
            if (!token.IsCancellationRequested) EditStatus.Text = "无法读取完整的卡片内容。";
        }
    }

    private void OnHostActivated(object? sender, EventArgs args)
    {
        if ((_creating || _original is not null) && !_colorMode && !_imageMode &&
            (!IsKeyboardFocusWithin || IsKeyboardFocused)) Editor.Focus();
    }

    private void HandleKey(object sender, KeyEventArgs args)
    {
        if (args.Handled) return;
        if (args.Key == Key.Escape)
        {
            args.Handled = true;
            Cancel();
            return;
        }
        if (_imageMode && HandleImageKey(args)) return;
        if (Keyboard.Modifiers != ModifierKeys.Control) return;
        if (args.Key == Key.S)
        {
            args.Handled = true;
            _ = SaveAsync();
            return;
        }
        var command = args.Key switch
        {
            Key.B => EditingCommands.ToggleBold,
            Key.I => EditingCommands.ToggleItalic,
            Key.U => EditingCommands.ToggleUnderline,
            _ => null
        };
        if (command is null) return;
        args.Handled = true;
        if ((_creating || _original is { Kind: ClipboardKind.Text }) && !_saving) Format(command);
    }

    private void Format(RoutedCommand command)
    {
        Editor.Focus();
        if (!command.CanExecute(null, Editor)) return;
        command.Execute(null, Editor);
        MarkFormatted();
    }

    private void MarkFormatted()
    {
        _preserveRtf = true;
        _dirty = true;
        QueueDetails();
    }

    private void UpdateFormatting()
    {
        Selector.SetIsSelected(BoldButton, Equals(Editor.Selection.GetPropertyValue(TextElement.FontWeightProperty), FontWeights.Bold));
        Selector.SetIsSelected(ItalicButton, Equals(Editor.Selection.GetPropertyValue(TextElement.FontStyleProperty), FontStyles.Italic));
        var decoration = Editor.Selection.GetPropertyValue(Inline.TextDecorationsProperty) as TextDecorationCollection;
        Selector.SetIsSelected(UnderlineButton, decoration?.Any(item => item.Location == TextDecorationLocation.Underline) == true);
        Selector.SetIsSelected(StrikeButton, decoration?.Any(item => item.Location == TextDecorationLocation.Strikethrough) == true);
    }

    private void QueueDetails()
    {
        if (_updateDetails is not null) return;
        _updateDetails = Dispatcher.InvokeAsync(() =>
        {
            _updateDetails = null;
            if (!_saving) UpdateDetails();
        }, DispatcherPriority.Background);
    }

    private void UpdateDetails()
    {
        var text = ReadText();
        SaveEdit.IsEnabled = CanSave(text);
        EditStatus.Text = _original?.Kind == ClipboardKind.Link ? _originalLink?.AbsoluteUri ?? _originalText :
            CardPreviewContent.TextDetails(text, _creating ? "单词" : "个词");
        UpdateFormatting();
    }

    private bool CanSave(string text)
    {
        if (_creating) return text.Length > 0;
        if (_imageMode) return _originalImage is not null && _imageQuarterTurns != 0;
        if (_colorMode) return _original is not null && _colorDraft is int rgb && rgb != _originalRgb;
        if (_original is not { } original || string.IsNullOrWhiteSpace(text)) return false;
        if (original.Kind == ClipboardKind.Link) return ClipboardEntry.NormalizeWebLink(text) is not null;
        return _dirty && (text != _originalText || (_preserveRtf && Editor.CanUndo));
    }

    private async Task SaveAsync()
    {
        var original = _original;
        var originalImage = _originalImage;
        if (_saving || !_creating && original is null && originalImage is null) return;
        var text = _imageMode ? "" :
            _colorMode ? (_colorDraft is int color ? CardAppearanceConverter.SwatchCode(color) : "") : ReadText();
        if (!CanSave(text)) return;
        if (original?.Kind == ClipboardKind.Link && ClipboardEntry.NormalizeWebLink(text) == _originalLink?.AbsoluteUri)
        {
            Finished?.Invoke(false);
            return;
        }
        _saving = true;
        Editor.IsReadOnly = true;
        if (_colorPicker is not null) _colorPicker.IsEnabled = false;
        Formatting.IsEnabled = ImageRotationTools.IsEnabled = SaveEdit.IsEnabled = CancelEdit.IsEnabled = false;
        EditStatus.Text = "正在保存…";
        try
        {
            byte[]? formatted = null;
            if (_creating || original?.Kind == ClipboardKind.Text && _preserveRtf)
            {
                using var stream = new MemoryStream();
                DocumentText.Save(stream, DataFormats.Rtf);
                formatted = stream.ToArray();
            }
            if (_creating) await _repository.CreateRichTextAsync(text, formatted!, _destinationGroup?.Invoke());
            var saved = _creating || (originalImage is not null
                ? await SaveImageAsync(originalImage)
                : await _repository.UpdateTextEditAsync(original!, text, formatted));
            if (!saved)
            {
                EditStatus.Text = "这条记录已更改或删除。请重新打开后再编辑。";
                return;
            }
            _saving = false;
            if (!_stopped) Finished?.Invoke(true);
        }
        catch (OperationCanceledException) when (_stopped) { }
        catch (Exception exception) when (exception is ArgumentException or IOException or UnauthorizedAccessException or
            InvalidOperationException or NotSupportedException or FileFormatException or Microsoft.Data.Sqlite.SqliteException)
        {
            EditStatus.Text = "未能保存。" + exception.Message;
        }
        finally
        {
            _saving = false;
            if (!_stopped && IsVisible)
            {
                Editor.IsReadOnly = false;
                Formatting.IsEnabled = !_colorMode && !_imageMode;
                ImageRotationTools.IsEnabled = _originalImage is not null;
                CancelEdit.IsEnabled = true;
                SaveEdit.IsEnabled = CanSave(text);
                if (_colorPicker is not null) _colorPicker.IsEnabled = true;
            }
        }
    }
}
