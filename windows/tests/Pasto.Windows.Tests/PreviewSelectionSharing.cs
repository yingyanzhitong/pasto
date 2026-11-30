using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using Pasto.Core;
using Pasto.Windows;
using Windows.ApplicationModel.DataTransfer;

internal static partial class Program
{
    private static async Task VerifyPreviewSelectionShareAsync()
    {
        const string fixture = "Alpha beta gamma\n下一行 今日阅读。";
        var clipboard = NativeMethods.GetClipboardSequenceNumber();
        await VerifySelectionSharePayloadAsync(fixture);
        Require(NativeMethods.GetClipboardSequenceNumber() == clipboard, "选择及包装分享数据不改写剪贴板");

        var directory = Directory.CreateTempSubdirectory("pasto-preview-selection-share-");
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            var id = await repository.SaveAsync(new(ClipboardKind.Text, fixture, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(fixture) }));
            var panel = new PanelWindow(repository);
            try
            {
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                var cards = (ListBox)panel.FindName("_cards");
                var popup = (Popup)panel.FindName("CardPreview");
                var attachedBody = (ContentControl)panel.FindName("CardPreviewBody");
                await WaitUntilAsync(() => cards.IsKeyboardFocusWithin && cards.SelectedItem is CardSlot slot && slot.Entry.Id == id);
                SendChord(0x20);
                await WaitUntilAsync(() => popup.IsOpen && attachedBody.Content is TextBox { Text: fixture, IsArrangeValid: true });
                var text = (TextBox)attachedBody.Content;
                await ShareFromMenuAsync("anchored", panel, text);
                Require(popup.IsOpen && panel.IsPanelOpen && ReferenceEquals(attachedBody.Content, text), "取消附着预览分享后仍可操作原预览");

                var header = (FrameworkElement)panel.FindName("CardPreviewHeader");
                var press = header.PointToScreen(new Point(header.ActualWidth / 2, header.ActualHeight / 2));
                await DragScreenToAsync(header, new Point(press.X + 90, press.Y - 16), null);
                await WaitUntilAsync(() => !popup.IsOpen &&
                    Application.Current.Windows.OfType<CardPreviewWindow>().Any(window => window.IsVisible));
                var detached = Application.Current.Windows.OfType<CardPreviewWindow>().Single(window => window.IsVisible);
                var detachedBody = (ContentControl)detached.FindName("PreviewBody");
                Require(ReferenceEquals(detachedBody.Content, text), "拖离复用已绑定正文菜单的同一个控件");
                await ShareFromMenuAsync("detached", detached, text);
                Require(detached.IsVisible && !popup.IsOpen && ReferenceEquals(detachedBody.Content, text), "取消分享后保留独立窗口");
                SaveScreenshot(detached.Surface, "preview-selection-share-cancelled");
                detached.Close();
            }
            finally { panel.CloseForExit(); }
        }
        finally { directory.Delete(recursive: true); }

        async Task ShareFromMenuAsync(string state, Window owner, TextBox editor)
        {
            editor.Select(0, "Alpha beta".Length);
            var hit = editor.GetRectFromCharacterIndex(8);
            ClickScreen(editor.PointToScreen(new Point(hit.Left + 1, hit.Top + hit.Height / 2)), rightButton: true);
            await WaitUntilAsync(() => editor.ContextMenu is { IsOpen: true, ActualHeight: > 0 });
            var menu = editor.ContextMenu;
            var share = menu.Items.OfType<MenuItem>().Single(item => Equals(item.Header, "分享…"));
            Require(share.IsEnabled && editor.SelectedText == "Alpha beta", "从已有正文选区打开分享");
            SaveScreenshot(menu, "preview-selection-share-menu-" + state);
            var fromClick = System.Diagnostics.Stopwatch.StartNew();
            ClickScreen(share.PointToScreen(new Point(share.ActualWidth / 2, share.ActualHeight / 2)));
            var sheet = IntPtr.Zero;
            await WaitUntilAsync(() =>
            {
                var foreground = NativeMethods.GetForegroundWindow();
                NativeMethods.GetWindowThreadProcessId(foreground, out var process);
                if (process == 0 || process == Environment.ProcessId ||
                    !NativeMethods.GetWindowRect(foreground, out var bounds) || bounds.Right <= bounds.Left || bounds.Bottom <= bounds.Top)
                    return false;
                sheet = foreground;
                return true;
            });
            Console.WriteLine(FormattableString.Invariant($"Preview selection share {state} click to native foreground: {fromClick.Elapsed.TotalMilliseconds:F2} ms."));
            SaveNativePasteScreenshot(sheet, "preview-selection-share-system-" + state);
            SendChord(0x1B);
            var ownerHandle = new WindowInteropHelper(owner).Handle;
            var editorHandle = (PresentationSource.FromVisual(editor) as HwndSource)?.Handle;
            await WaitUntilAsync(() =>
            {
                var foreground = NativeMethods.GetForegroundWindow();
                return foreground == ownerHandle || foreground == editorHandle;
            });
            Require(!menu.IsOpen && editor.SelectedText == "Alpha beta" && NativeMethods.GetClipboardSequenceNumber() == clipboard,
                "关闭分享窗口时选区与剪贴板序号保持原值");
        }
    }

    private static async Task VerifySelectionSharePayloadAsync(string fixture)
    {
        var shortText = new TextBox { Text = fixture };
        Require(PreviewShareContent.CaptureSelection(shortText) is null, "空选区没有分享数据");
        shortText.Select(0, 10);
        var snapshot = PreviewShareContent.CaptureSelection(shortText)!.Value;
        shortText.Select(11, 5);
        var plain = new DataPackage();
        Require(PreviewShareContent.FillSelection(snapshot, plain) && plain.Properties.Title == "文本选区" &&
            plain.RequestedOperation == DataPackageOperation.Copy && await plain.GetView().GetTextAsync() == "Alpha beta" &&
            !plain.GetView().Contains(StandardDataFormats.Rtf), "数据包保持点击时的选区并排除正文其他内容");

        const string raw = "甲\r\n乙 🧑🏽‍💻";
        var longText = new LongPlainTextPreview("开头 " + raw + " 结尾");
        longText.SelectOriginalRange("开头 ".Length, raw.Length);
        var longPackage = new DataPackage();
        Require(PreviewShareContent.FillSelection(PreviewShareContent.CaptureSelection(longText)!.Value, longPackage) &&
            await longPackage.GetView().GetTextAsync() == raw, "长文本选区分享保留 CRLF 与 Unicode");

        var authorColor = Color.FromRgb(34, 68, 170);
        var styled = new Run("beta") { Foreground = new SolidColorBrush(authorColor), FontWeight = FontWeights.Bold };
        var document = new FlowDocument(new Paragraph());
        var inlines = ((Paragraph)document.Blocks.FirstBlock).Inlines;
        inlines.Add(new Run("Alpha "));
        inlines.Add(styled);
        inlines.Add(new Run(" gamma"));
        var rich = new RichCardPreview(document);
        rich.Resources["PreviewRichBodyBrush"] = new SolidColorBrush(Color.FromRgb(20, 20, 20));
        var displayColor = ((SolidColorBrush)styled.Foreground).Color;
        Require(displayColor != authorColor, "验证用正文已应用深色配色");
        rich.Selection.Select(styled.ContentStart, styled.ContentEnd);
        var richPackage = new DataPackage();
        Require(PreviewShareContent.FillSelection(PreviewShareContent.CaptureSelection(rich)!.Value, richPackage) &&
            ((SolidColorBrush)styled.Foreground).Color == displayColor, "导出后恢复当前深色正文配色");
        var view = richPackage.GetView();
        Require(await view.GetTextAsync() == "beta" && view.Contains(StandardDataFormats.Rtf), "富文本选区提供文字与 RTF");
        var decoded = ClipboardSelectionFormats.ReadRichText(Encoding.UTF8.GetBytes(await view.GetRtfAsync()));
        Require(decoded is not null && ClipboardSelectionFormats.DocumentText(decoded) == "beta", "RTF 同样只包含选区");
        var range = new TextRange(decoded!.ContentStart.GetInsertionPosition(LogicalDirection.Forward),
            decoded.ContentStart.GetInsertionPosition(LogicalDirection.Forward).GetPositionAtOffset(1)!);
        Require(range.GetPropertyValue(TextElement.ForegroundProperty) is SolidColorBrush brush && brush.Color == authorColor &&
            Equals(range.GetPropertyValue(TextElement.FontWeightProperty), FontWeights.Bold), "富文本选区保留原作字色和粗体");
    }
}
