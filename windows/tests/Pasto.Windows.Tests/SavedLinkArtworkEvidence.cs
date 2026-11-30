using System.ComponentModel;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifySavedLinkArtworkAsync()
    {
        const string cover = "https://www.example.com/cover#saved";
        const string icon = "https://www.example.com/icon";
        const string fallback = "https://www.example.com/fallback";
        var coverPng = CreateLinkArtworkFixture(120, 64);
        var iconPng = CreateLinkArtworkFixture(52, 52);
        var html = Encoding.UTF8.GetBytes($"""
            <a href="{cover}"><img src="data:image/png;base64,{Convert.ToBase64String(coverPng)}">长方形封面</a>
            <a href="{icon}"><img src='data:image/png;base64,{Convert.ToBase64String(iconPng)}'>方形图标</a>
            <a href="{fallback}"><img src="https://www.example.com/other.png">链接占位</a>
            """);
        var folder = Directory.CreateTempSubdirectory("pasto-saved-link-artwork-");
        try
        {
            await using var repository = new ClipboardRepository(folder.FullName);
            Task<long> Add(string target) => repository.SaveAsync(new(ClipboardKind.Link, target, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(target), [DataFormats.Html] = html }));
            var bareId = await Add(fallback);
            var iconId = await Add(icon);
            var coverId = await Add(cover);
            var panel = new PanelWindow(repository);
            CardPreviewWindow? preview = null;
            try
            {
                panel.ApplyPanelAppearance(false);
                var cards = (ListBox)panel.FindName("_cards");
                LinkArtworkView? Artwork(long id) => Descendants<LinkArtworkView>(cards).FirstOrDefault(view => view.Entry?.Id == id);
                bool HasCompass(long id) => Descendants<ListBoxItem>(cards).Any(container =>
                    container.DataContext is CardSlot slot && slot.Entry.Id == id &&
                    Descendants<LinkCompassGlyph>(container).Any(glyph => glyph.IsVisible));
                TextBlock? HeaderLabel(long id, string name)
                {
                    var card = Descendants<ListBoxItem>(cards).FirstOrDefault(container =>
                        container.DataContext is CardSlot slot && slot.Entry.Id == id);
                    return card is null ? null : Descendants<TextBlock>(card).FirstOrDefault(label => label.Name == name);
                }
                Color? HeaderInk(long id, string name) => HeaderLabel(id, name)?.Foreground is SolidColorBrush brush ? brush.Color : null;
                bool HasHeaderInk(long id, Color title, Color time) =>
                    HeaderInk(id, "CardTitle") == title && HeaderInk(id, "CardTime") == time;

                var fill = CardThumbnailView.ImageBounds(new Size(160, 100), new Size(120, 100), 0.7);
                var compact = CardThumbnailView.ImageBounds(new Size(100, 150), new Size(120, 60), 0);
                Require(fill.Width == 160 && fill.Height > 100 && fill.Y < 0 && compact == new Rect(-100, 0, 300, 150),
                    "标准封面按 0.7 相似度缩放，紧凑封面铺满并居中裁切");
                var frame = await MeasureFrameAsync(() => panel.OpenOnMonitor(NativeMethods.GetForegroundWindow()),
                    () => Artwork(coverId) is { HasImage: true, IsIcon: false } && Artwork(iconId) is { HasImage: true, IsIcon: true }
                        && Artwork(bareId) is { HasImage: false } && HasCompass(bareId));
                Require(!HasCompass(coverId) && !HasCompass(iconId) && Artwork(coverId)!.Image!.IsFrozen,
                    "封面和小图标替换占位符，远程图片保留指南针");
                Require(HasHeaderInk(coverId, Colors.White, Color.FromArgb(0xCC, 0xFF, 0xFF, 0xFF)) &&
                    HeaderLabel(coverId, "CardTitle")?.FontWeight == FontWeights.Medium,
                    "标准卡头采用中等字重标题和 80% 白色时间");
                var coverView = Artwork(coverId)!;
                var coverEntry = coverView.Entry!;
                var decoded = coverView.Image;
                var coverName = Descendants<SavedLinkNameLabel>(cards).Single(label => label.Entry?.Id == coverId);
                var bareEntry = Artwork(bareId)!.Entry!;
                await WaitUntilAsync(() => coverName.Text == "长方形封面" &&
                    SavedLinkPreview.KeyFor(bareEntry) is { } key && SavedLinkPreview.FindArtwork(key) is { Image: null });
                SaveScreenshot(panel, "saved-link-artwork-card");

                var iconView = Artwork(iconId)!;
                var artworkUpdates = new List<bool>();
                var nameUpdates = new List<string>();
                void RecordArtwork() => artworkUpdates.Add(coverView.HasImage);
                EventHandler recordName = (_, _) => nameUpdates.Add(coverName.Text);
                var nameProperty = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(SavedLinkNameLabel));
                coverView.ArtworkChanged += RecordArtwork;
                nameProperty.AddValueChanged(coverName, recordName);
                try
                {
                    coverView.SetCurrentValue(LinkArtworkView.EntryProperty, iconView.Entry);
                    coverName.SetCurrentValue(SavedLinkNameLabel.EntryProperty, iconView.Entry);
                    Require(coverView.IsIcon && ReferenceEquals(coverView.Image, iconView.Image) &&
                        artworkUpdates.SequenceEqual(new[] { true }) && nameUpdates.SequenceEqual(new[] { "方形图标" }),
                        "已缓存封面直接换绑为图标和新名称，各提交一次，中间不清空");

                    coverView.SetCurrentValue(LinkArtworkView.EntryProperty, bareEntry);
                    Require(!coverView.HasImage && !coverView.IsIcon && artworkUpdates.SequenceEqual(new[] { true, false }),
                        "切换到已缓存的无图链接时清除旧图案并恢复占位");
                }
                finally
                {
                    coverView.ArtworkChanged -= RecordArtwork;
                    nameProperty.RemoveValueChanged(coverName, recordName);
                    coverView.SetCurrentValue(LinkArtworkView.EntryProperty, coverEntry);
                    coverName.SetCurrentValue(SavedLinkNameLabel.EntryProperty, coverEntry);
                }

                panel.ShowLinkPreviews = false;
                await WaitUntilAsync(() => Artwork(coverId) is { IsVisible: false, HasImage: false });
                Require(Descendants<TextBlock>(cards).Any(label => label.Name == "LinkDomain" && label.Text == cover),
                    "关闭图案后仍显示完整网址");
                SaveScreenshot(panel, "saved-link-artwork-card-disabled");
                var restoreFrame = await MeasureFrameAsync(() => panel.ShowLinkPreviews = true,
                    () => ReferenceEquals(Artwork(coverId)?.Image, decoded) &&
                    Artwork(iconId) is { HasImage: true, IsIcon: true } && HasCompass(bareId));
                SaveScreenshot(panel, "saved-link-artwork-card-reenabled");
                panel.Dismiss();
                await WaitUntilAsync(() => !panel.IsVisible);
                panel.PreferredPanelHeight = PanelWindow.MinimumPanelHeight;
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                await WaitUntilAsync(() => Artwork(coverId) is { Compact: true, HasImage: true } && Artwork(iconId) is { IsIcon: true });
                var coverTitle = Color.FromArgb(0xD9, 0xFF, 0xFF, 0xFF);
                var coverTime = Color.FromArgb(0x8C, 0xFF, 0xFF, 0xFF);
                var ordinaryTitle = ((SolidColorBrush)panel.FindResource("PanelControlForeground")).Color;
                var ordinaryTime = ((SolidColorBrush)panel.FindResource("PanelCompactTimestamp")).Color;
                Require(HasHeaderInk(coverId, coverTitle, coverTime) &&
                    HasHeaderInk(iconId, ordinaryTitle, ordinaryTime) && HasHeaderInk(bareId, ordinaryTitle, ordinaryTime),
                    "紧凑尺寸仅长方形封面使用两档白字，方形图标和占位沿用主题色");
                Require(HeaderLabel(coverId, "CardTitle")?.FontWeight == FontWeights.SemiBold, "紧凑卡头采用半粗标题");
                SaveScreenshot(panel, "saved-link-artwork-card-compact");

                coverView = Artwork(coverId)!;
                coverView.SetCurrentValue(LinkArtworkView.EntryProperty, Artwork(iconId)!.Entry);
                await WaitUntilAsync(() => HasHeaderInk(coverId, ordinaryTitle, ordinaryTime));
                coverView.SetCurrentValue(LinkArtworkView.EntryProperty, coverEntry);
                await WaitUntilAsync(() => HasHeaderInk(coverId, coverTitle, coverTime));
                panel.ShowLinkPreviews = false;
                await WaitUntilAsync(() => Artwork(coverId) is { HasImage: false } && HasHeaderInk(coverId, ordinaryTitle, ordinaryTime));
                panel.ShowLinkPreviews = true;
                await WaitUntilAsync(() => ReferenceEquals(Artwork(coverId)?.Image, decoded) && HasHeaderInk(coverId, coverTitle, coverTime));

                cards.SelectedIndex = 0;
                cards.Focus();
                var title = HeaderLabel(coverId, "CardTitle")!;
                TextBox? titleEditor = null;
                var pointerFrame = await MeasureFrameAsync(
                    () => ClickScreen(title.PointToScreen(new Point(5, title.ActualHeight / 2))),
                    () => (titleEditor = Descendants<TextBox>(cards)
                        .SingleOrDefault(box => box.Name == "CardTitleEditor")) is { IsKeyboardFocused: true });
                var activeEditor = titleEditor!;
                bool EditorMatches(Color color) => activeEditor.IsKeyboardFocused &&
                    activeEditor.Foreground is SolidColorBrush ink && ink.Color == color &&
                    activeEditor.CaretBrush is SolidColorBrush caret && caret.Color == color;
                Require(EditorMatches(coverTitle) && activeEditor.FontWeight == title.FontWeight &&
                    activeEditor.FontSize == title.FontSize && activeEditor.MaxWidth == title.MaxWidth,
                    "行内框跟随紧凑标题的颜色、光标、字体和宽度");
                SendUnicodeText("待编辑");
                await WaitUntilAsync(() => activeEditor.Text == "待编辑");
                var pasteRequests = 0;
                panel.UseRequested += (_, _, _, _) => pasteRequests++;
                var editPoint = activeEditor.PointToScreen(new Point(8, activeEditor.ActualHeight / 2));
                ClickScreen(editPoint);
                await Task.Delay(65);
                ClickScreen(editPoint);
                await WaitUntilAsync(() => activeEditor.SelectionLength > 0);
                Require(pasteRequests == 0 && activeEditor.IsKeyboardFocused && activeEditor.Text == "待编辑",
                    "已开始输入的改名框双击时选择文字，保留草稿");
                var caretIndex = activeEditor.CaretIndex;
                var selectionLength = activeEditor.SelectionLength;
                SaveScreenshot(panel, "saved-link-artwork-title-editor-cover");
                var editorFrame = await MeasureFrameAsync(
                    () => coverView.SetCurrentValue(LinkArtworkView.EntryProperty, Artwork(iconId)!.Entry), () => EditorMatches(ordinaryTitle));
                Require(activeEditor.Text == "待编辑" && activeEditor.CaretIndex == caretIndex &&
                    activeEditor.SelectionLength == selectionLength && panel.IsEditingCardTitle,
                    "缓存图案换绑仅更新编辑框样式，保留输入、光标和焦点");
                SaveScreenshot(panel, "saved-link-artwork-title-editor-icon");
                coverView.SetCurrentValue(LinkArtworkView.EntryProperty, coverEntry);
                await WaitUntilAsync(() => EditorMatches(coverTitle));
                SendChord(0x1b);
                await WaitUntilAsync(() => !panel.IsEditingCardTitle && cards.IsKeyboardFocusWithin);
                Require((await repository.ReadEntryAsync(coverId))?.DisplayTitle == coverEntry.DisplayTitle, "Esc 取消改名并保留原标题");

                cards.SelectedItems.Add(cards.Items[1]);
                cards.SelectedItems.Add(cards.Items[2]);
                var iconCard = (ListBoxItem)cards.ItemContainerGenerator.ContainerFromIndex(1);
                var pressPoint = iconCard.PointToScreen(new Point(iconCard.ActualWidth / 2, iconCard.ActualHeight / 2));
                var pressClock = System.Diagnostics.Stopwatch.StartNew();
                ClickScreen(pressPoint);
                await Task.Delay(100);
                Require(cards.SelectedItems.Count == 3, "松开已选卡片后先保留原多选");
                SaveScreenshot(panel, "cards-press-selection-retained");
                await WaitUntilAsync(() => cards.SelectedItems.Count == 1 && ReferenceEquals(cards.SelectedItem, iconCard.DataContext));
                Require(pressClock.ElapsedMilliseconds >= 425, "按下约 450 毫秒后收成当前卡片");
                SaveScreenshot(panel, "cards-press-selection-collapsed");

                cards.SelectedItems.Add(cards.Items[0]);
                if (!SetCursorPos((int)pressPoint.X, (int)pressPoint.Y)) throw new InvalidOperationException("无法定位已选卡片。");
                mouse_event(0x0002, 0, 0, 0, IntPtr.Zero);
                try
                {
                    await Task.Delay(60);
                    if (!SetCursorPos((int)pressPoint.X + 1, (int)pressPoint.Y)) throw new InvalidOperationException("无法移动已按下的鼠标。");
                    await Task.Delay(530);
                    Require(cards.SelectedItems.Count == 2, "阈值内移动取消延迟收起并保留可拖动选区");
                }
                finally { mouse_event(0x0004, 0, 0, 0, IntPtr.Zero); }

                cards.SelectedItems.Add(cards.Items[2]);
                var dragPoint = panel.PointToScreen(new Point(panel.ActualWidth / 2, 25));
                await DragScreenToAsync(iconCard, dragPoint, () =>
                {
                    var drag = Application.Current.Windows.OfType<DragPreviewWindow>().Single(window => window.IsVisible);
                    Require(drag.Content is Image { Opacity: 1, Source: BitmapSource { IsFrozen: true } } &&
                        drag.Width > iconCard.ActualWidth && cards.SelectedItems.Count == 3,
                        "多选拖动合成一次不透明缩略图，保留面板选区");
                    SaveScreenshot((FrameworkElement)drag.Content, "cards-drag-multiple-preview");
                    SendChord(0x1b);
                    return Task.CompletedTask;
                });
                await WaitUntilAsync(() => !Application.Current.Windows.OfType<DragPreviewWindow>().Any(window => window.IsVisible));
                Require(cards.SelectedItems.Count == 3, "取消拖动后保留原多选");

                panel.ShowStandaloneCardPreview((await repository.ReadEntryAsync(coverId))!);
                await WaitUntilAsync(() => (preview = Application.Current.Windows.OfType<CardPreviewWindow>().SingleOrDefault()) is { IsVisible: true } &&
                    Descendants<LinkArtworkView>(preview).Any(view => ReferenceEquals(view.Image, decoded)) &&
                    preview.FindName("PreviewFooter") is TextBlock { Text: cover });
                SaveScreenshot(preview!.Surface, "saved-link-artwork-standalone");
                var saved = (await repository.ReadFormatsAsync(coverId))[DataFormats.Html];
                Require(saved.AsSpan().SequenceEqual(html), "显示图片不更改原始 HTML");
                Console.WriteLine(FormattableString.Invariant($"Saved link artwork first / cached restore frame: {frame:F2} / {restoreFrame:F2} ms."));
                Console.WriteLine(FormattableString.Invariant($"Inline title editor artwork change to WPF frame: {editorFrame:F2} ms."));
                Console.WriteLine(FormattableString.Invariant($"Pointer title edit to WPF frame: {pointerFrame:F2} ms."));
            }
            finally
            {
                preview?.Close();
                panel.CloseForExit();
            }
        }
        finally { folder.Delete(recursive: true); }
    }

    private static byte[] CreateLinkArtworkFixture(int width, int height)
    {
        var pixels = new byte[width * height * 3];
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var offset = (y * width + x) * 3;
            var (red, green, blue) = x < width / 5 ? (246, 190, 67)
                : x >= width * 4 / 5 ? (237, 105, 78)
                : y < height / 2 ? (38, 110, 143) : (66, 154, 138);
            pixels[offset] = (byte)red;
            pixels[offset + 1] = (byte)green;
            pixels[offset + 2] = (byte)blue;
        }
        return ClipboardService.EncodePng(BitmapSource.Create(width, height, 96, 96, PixelFormats.Rgb24, null, pixels, width * 3));
    }
}
