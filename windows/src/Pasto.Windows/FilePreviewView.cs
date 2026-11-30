using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Pasto.Windows;

internal sealed class FilePreviewView : Border
{
    private Viewbox? _documentIcon;

    internal FilePreviewView(bool multiple)
    {
        SetResourceReference(BorderBrushProperty, "PreviewLinkOutline");
        BorderThickness = new Thickness(0.5);
        CornerRadius = new CornerRadius(5);
        if (multiple) ShowDocuments(true);
        else Child = Caption("正在加载…");
    }

    internal void ShowDocuments(bool multiple)
    {
        var art = multiple ? FileDocumentArtwork.StackedPreview : FileDocumentArtwork.UnavailablePreview;
        _documentIcon ??= new Viewbox
        {
            Child = new Image { Stretch = Stretch.None },
            StretchDirection = StretchDirection.DownOnly,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        ((Image)_documentIcon.Child).Source = art;
        _documentIcon.ToolTip = null;
        System.Windows.Automation.AutomationProperties.SetName(_documentIcon, multiple ? "多个文件" : "文件");
        if (!ReferenceEquals(Child, _documentIcon)) Child = _documentIcon;
    }

    internal void ShowUnavailable(string fileName)
    {
        ShowDocuments(false);
        var message = fileName.Length == 0 ? "文件不可用" : $"文件不可用 · {fileName}";
        System.Windows.Automation.AutomationProperties.SetName(Child, message);
        if (Child is FrameworkElement icon) icon.ToolTip = message;
    }

    internal void ShowContent(object preview)
    {
        if (preview is BitmapSource source)
        {
            Child = new Image { Source = source, Margin = new Thickness(8), Stretch = Stretch.Uniform };
            return;
        }
        var text = new TextBox
        {
            Text = (string)preview, IsReadOnly = true, IsUndoEnabled = false, BorderThickness = new Thickness(0),
            Padding = new Thickness(7, 2, 7, 2), FontSize = 12,
            TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        text.SetResourceReference(Control.BackgroundProperty, "PreviewRichBodyBrush");
        text.SetResourceReference(Control.ForegroundProperty, "PanelTextForeground");
        Child = text;
    }

    private static TextBlock Caption(string text)
    {
        var caption = new TextBlock { Text = text, HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center };
        caption.SetResourceReference(TextBlock.ForegroundProperty, "PanelDetailText");
        return caption;
    }
}
