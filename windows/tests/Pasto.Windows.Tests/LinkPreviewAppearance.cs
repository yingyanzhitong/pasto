using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyLinkPreviewAsync(PanelWindow panel, ClipboardRepository repository, Action<bool, string> check)
    {
        const string address = "https://www.example.com/pasto?mode=preview#copy";
        const string caption = "example.com/pasto?mode=preview";
        async Task<CardPreviewWindow> OpenAsync(string url)
        {
            var id = await repository.SaveAsync(new(ClipboardKind.Link, url, "测试应用",
                new Dictionary<string, byte[]>
                {
                    [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(url),
                    [DataFormats.Html] = Encoding.UTF8.GetBytes("已有链接格式")
                }));
            panel.ShowStandaloneCardPreview((await repository.ReadEntryAsync(id))!);
            var window = Application.Current.Windows.OfType<CardPreviewWindow>().Single();
            await WaitUntilAsync(() => window.IsActive && window.FindName("PreviewAction") is Button { IsEnabled: true } &&
                window.FindName("PreviewFooter") is TextBlock footer && footer.Text == url);
            return window;
        }

        static void Click(Button button) =>
            ClickScreen(button.PointToScreen(new Point(button.ActualWidth / 2, button.ActualHeight / 2)));

        panel.ApplyPanelAppearance(false);
        panel.ShowLinkPreviews = true;
        var preview = await OpenAsync(address);
        var body = (ContentControl)preview.FindName("PreviewBody");
        var view = (LinkPreviewView)body.Content;
        var addressText = Descendants<TextBox>(view).Single();
        var compass = Descendants<LinkCompassGlyph>(view).Single();
        var footer = (TextBlock)preview.FindName("PreviewFooter");
        var open = (Button)preview.FindName("PreviewAction");
        string? requested = null;
        void OnOpen(IReadOnlyList<string> items) => requested = items.Single();
        panel.OpenTargetsRequested += OnOpen;
        try
        {
            foreach (var dark in new[] { false, true })
            {
                var appearance = dark ? "dark" : "light";
                panel.ApplyPanelAppearance(dark);
                panel.ShowLinkPreviews = true;
                check(addressText.Text == caption && compass.IsVisible && footer.Text == address,
                    "链接视图显示指南针及简化地址，页脚保留完整网址");
                SaveScreenshot(preview.Surface, $"link-preview-{appearance}-on");
                var frame = await MeasureFrameAsync(() => panel.ShowLinkPreviews = false,
                    () => !compass.IsVisible && addressText.Text == address);
                Console.WriteLine(FormattableString.Invariant($"Link preview ({appearance}) setting change to WPF frame: {frame:F2} ms"));
                check(ReferenceEquals(body.Content, view) && footer.Text == address && open.IsEnabled,
                    "关闭链接预览后复用原视图并保留打开入口");
                SaveScreenshot(preview.Surface, $"link-preview-{appearance}-off");
            }

            panel.ApplyPanelAppearance(false);
            panel.ShowLinkPreviews = true;
            Click(open);
            await WaitUntilAsync(() => requested == address);
            Click((Button)preview.FindName("EditPreview"));
            var editorSurface = (ContentControl)preview.FindName("EditSurface");
            await WaitUntilAsync(() => editorSurface.Content is CardEditorView editor &&
                editor.FindName("EditOpenLink") is Button { IsVisible: true });
            var edit = (CardEditorView)editorSurface.Content;
            var editOpen = (Button)edit.FindName("EditOpenLink");
            var editStatus = (TextBlock)edit.FindName("EditStatus");
            var editText = (RichTextBox)edit.FindName("Editor");
            var draft = new TextRange(editText.Document.ContentStart, editText.Document.ContentEnd);
            check(draft.Text.TrimEnd('\r', '\n') == address && editStatus.Text == address,
                "链接编辑载入完整地址并保留打开按钮");
            SaveScreenshot(preview.Surface, "link-preview-edit");
            draft.Text = "https://example.com/uncommitted";
            requested = null;
            Click(editOpen);
            await WaitUntilAsync(() => requested == address);
            check(preview.IsEditing && editStatus.Text == address, "编辑中打开的是已保存链接");
            Click((Button)edit.FindName("CancelEdit"));
            await WaitUntilAsync(() => !preview.IsEditing);
            check(ReferenceEquals(body.Content, view) && footer.Text == address,
                "取消编辑后复用原链接预览");
            SaveScreenshot(preview.Surface, "link-preview-cancelled");

            Click((Button)preview.FindName("EditPreview"));
            Button? save = null;
            await WaitUntilAsync(() => editorSurface.Content is CardEditorView unchanged &&
                (save = (Button)unchanged.FindName("SaveEdit")).IsEnabled);
            Click(save!);
            await WaitUntilAsync(() => !preview.IsEditing);
            var record = (await repository.SearchAsync(address)).Items.Single(item => item.Kind == ClipboardKind.Link && item.Preview == address);
            var formats = await repository.ReadFormatsAsync(record.Id);
            check(formats.TryGetValue(DataFormats.Html, out var html) && Encoding.UTF8.GetString(html) == "已有链接格式",
                "保存未更改的链接时保留已有剪贴板格式");
            preview.Close();

            var longAddress = "https://example.com/pasto?q=" + new string('a', 800) + "#end";
            preview = await OpenAsync(longAddress);
            requested = null;
            Click((Button)preview.FindName("PreviewAction"));
            await WaitUntilAsync(() => requested == longAddress);
            check(((TextBlock)preview.FindName("PreviewFooter")).Text == longAddress,
                "通过打开入口派发完整长网址，保留参数与片段");
        }
        finally
        {
            panel.OpenTargetsRequested -= OnOpen;
            if (preview.IsVisible) preview.Close();
            panel.ApplyPanelAppearance(false);
            panel.ShowLinkPreviews = true;
        }
    }
}
