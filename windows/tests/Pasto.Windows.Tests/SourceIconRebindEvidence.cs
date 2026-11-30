using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifySourceIconRebindAsync()
    {
        var folder = Directory.CreateTempSubdirectory("pasto-source-rebind-");
        try
        {
            await using var repository = new ClipboardRepository(folder.FullName);
            var rows = new[]
            {
                (Source: "Chrome", Color: Color.FromRgb(73, 135, 197), Icon: SourceRebindPng(32, 32, _ => Color.FromRgb(214, 75, 43)),
                    Accent: 0x4285F4, File: "source-icon-rebind-preset"),
                (Source: "取色测试", Color: Color.FromRgb(133, 192, 157), Icon: SourceRebindPng(64, 64, x => x switch
                    {
                        < 4 => Color.FromRgb(30, 30, 180), < 16 => Color.FromRgb(32, 128, 80),
                        < 48 => Color.FromRgb(170, 170, 170), _ => Color.FromArgb(127, 255, 0, 0)
                    }), Accent: 0x0EC781, File: "source-icon-rebind-sampled"),
                (Source: "未知应用", Color: Color.FromRgb(193, 185, 160), Icon: (byte[]?)null,
                    Accent: 0x8E8E93, File: "source-icon-rebind-missing"),
                (Source: "Notepad", Color: Color.FromRgb(190, 180, 209), Icon: (byte[]?)null,
                    Accent: 0x8E8E93, File: "source-icon-compact-known-no-artwork")
            };
            var ids = new long[rows.Length];
            for (var index = rows.Length - 1; index >= 0; index--)
            {
                var row = rows[index];
                var image = SourceRebindPng(120, 90, _ => row.Color);
                ids[index] = await repository.SaveAsync(new(ClipboardKind.Image, "图片 120 × 90", row.Source,
                    new Dictionary<string, byte[]> { ["PNG"] = image }, Thumbnail: image, SourceIcon: row.Icon));
            }

            var panel = new PanelWindow(repository);
            try
            {
                panel.ApplyPanelAppearance(false);
                var cards = (ListBox)panel.FindName("_cards");
                var slide = (TranslateTransform)((Border)panel.FindName("PanelSurface")).RenderTransform;
                SourceIconView? Icon(int index) => cards.ItemContainerGenerator.ContainerFromIndex(index) is ListBoxItem item
                    ? Descendants<SourceIconView>(item).SingleOrDefault() : null;
                int Rgb(SolidColorBrush brush) => brush.Color.R << 16 | brush.Color.G << 8 | brush.Color.B;
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                await WaitUntilAsync(() => slide.Y == 0 && cards.IsKeyboardFocusWithin && cards.Items.Count == rows.Length &&
                    Descendants<CardThumbnailView>(cards).Count(view => view.Bitmap is not null) == rows.Length &&
                    Icon(0)?.Bitmap is not null && Icon(1)?.Bitmap is not null && Enumerable.Range(0, rows.Length).All(index =>
                        Icon(index)?.Accent is { } brush && Rgb(brush) == rows[index].Accent));
                for (var index = 0; index < rows.Length - 1; index++)
                {
                    if (index > 0) SendChord(0x27);
                    var target = ids[index];
                    await WaitUntilAsync(() => cards.SelectedItem is CardSlot slot && slot.Entry.Id == target);
                    SaveScreenshot(panel, rows[index].File);
                }
                SendChord(0x24);
                await WaitUntilAsync(() => cards.SelectedItem is CardSlot slot && slot.Entry.Id == ids[0]);
                var card = (ListBoxItem)cards.ItemContainerGenerator.ContainerFromIndex(0);
                var header = Descendants<Border>(card).Single(border => border.Name == "CardHeader");
                var activeIcon = Icon(0)!;
                var position = activeIcon.TranslatePoint(new Point(), header);
                Require(Math.Abs(activeIcon.ActualWidth - 62) < 0.6 && Math.Abs(activeIcon.ActualHeight - 48) < 0.6 &&
                    Math.Abs(position.X + activeIcon.ActualWidth - header.ActualWidth) < 0.6 &&
                    Math.Abs(position.Y) < 0.6 && activeIcon.ClipToBounds, "来源图标窗口与常规卡头右上角齐平");
                Require(SourceIconView.IconBounds(new Size(62, 48)) == new Rect(0, -14, 76, 76) &&
                    SourceIconView.IconBounds(new Size(66, 52)) == new Rect(0, -14, 80, 80) &&
                    SourceIconView.IconBounds(new Size(70, 56)) == new Rect(0, -14, 84, 84), "三个常规尺寸采用相同的裁切深度");

                var reused = Icon(0)!;
                var original = reused.Entry!;
                var sampled = Icon(1)!;
                var unknown = Icon(2)!.Entry!;
                var image = Descendants<CardThumbnailView>(card).Single();
                var alternateCard = (ListBoxItem)cards.ItemContainerGenerator.ContainerFromIndex(1);
                var alternateImage = Descendants<CardThumbnailView>(alternateCard).Single();
                var originalPath = image.Path;
                var imageSize = image.RenderSize;
                var iconSize = reused.RenderSize;
                var changes = new List<int>();
                var descriptor = DependencyPropertyDescriptor.FromProperty(SourceIconView.AccentProperty, typeof(SourceIconView));
                EventHandler observe = (_, _) => changes.Add(Rgb(reused.Accent));
                descriptor.AddValueChanged(reused, observe);
                try
                {
                    var frame = await MeasureFrameAsync(() =>
                    {
                        Require(image.IsMeasureValid && reused.IsMeasureValid, "换绑前卡片布局已就绪");
                        image.SetCurrentValue(ThumbnailView.PathProperty, alternateImage.Path);
                        reused.SetCurrentValue(SourceIconView.EntryProperty, sampled.Entry);
                        Require(image.IsMeasureValid && reused.IsMeasureValid, "缓存图片和图标换绑无需重新测量");
                    }, () => ReferenceEquals(image.Bitmap, alternateImage.Bitmap) &&
                        ReferenceEquals(reused.Bitmap, sampled.Bitmap) && ReferenceEquals(reused.Accent, sampled.Accent));
                    Require(image.RenderSize == imageSize && reused.RenderSize == iconSize &&
                        reused.TranslatePoint(new Point(), header) == position, "图片和来源图标换绑后保留原尺寸及图标位置");
                    Require(changes.SequenceEqual(new[] { rows[1].Accent }), "缓存图标只发布目标卡头颜色");
                    SaveScreenshot(panel, "card-bitmaps-rebound");
                    reused.SetCurrentValue(SourceIconView.EntryProperty, sampled.Entry! with { Source = "Chrome" });
                    Require(changes.SequenceEqual(new[] { rows[1].Accent, rows[0].Accent }) &&
                        ReferenceEquals(reused.Bitmap, sampled.Bitmap), "应用名改变时复用位图并更新预设色");
                    reused.SetCurrentValue(SourceIconView.EntryProperty, unknown);
                    Require(changes.SequenceEqual(new[] { rows[1].Accent, rows[0].Accent, rows[2].Accent }) && reused.Bitmap is null,
                        "缺少图标时恢复中性卡头");
                    reused.SetCurrentValue(SourceIconView.EntryProperty, original with { GroupColorIndex = 0 });
                    Require(reused.Entry?.SourceIconPath is not null && reused.Path is null && reused.Bitmap is null,
                        "分组卡片跳过被遮挡的来源图标");
                    reused.SetCurrentValue(SourceIconView.EntryProperty, original);
                    Require(reused.Path == original.SourceIconPath && reused.Bitmap is not null && Rgb(reused.Accent) == rows[0].Accent,
                        "取消分组标记后直接恢复缓存的来源图标");
                    Console.WriteLine(FormattableString.Invariant($"Warm card bitmap and source icon rebind to prepared frame: {frame:F2} ms."));
                }
                finally
                {
                    descriptor.RemoveValueChanged(reused, observe);
                    image.SetCurrentValue(ThumbnailView.PathProperty, originalPath);
                    reused.SetCurrentValue(SourceIconView.EntryProperty, original);
                }

                panel.Dismiss();
                await WaitUntilAsync(() => !panel.IsVisible);
                panel.PreferredPanelHeight = PanelWindow.MinimumPanelHeight;
                panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                await WaitUntilAsync(() => slide.Y == 0 && Icon(0) is { ActualWidth: 20, ActualHeight: 20, Bitmap: not null });
                SendChord(0x24);
                await WaitUntilAsync(() => cards.SelectedItem is CardSlot first && first.Entry.Id == ids[0]);
                var compactIcon = Icon(0)!;
                var compactCard = (ListBoxItem)cards.ItemContainerGenerator.ContainerFromIndex(0);
                var compactHeader = Descendants<Border>(compactCard).Single(border => border.Name == "CardHeader");
                var compactPosition = compactIcon.TranslatePoint(new Point(), compactHeader);
                Require(Math.Abs(compactHeader.ActualWidth - compactPosition.X - compactIcon.ActualWidth - 8) < 0.6 &&
                    compactIcon.Opacity == 0.9 && SourceIconView.IconBounds(compactIcon.RenderSize) == new Rect(0, 0, 20, 20),
                    "紧凑卡头显示完整 20 点图标，右侧留 8 点");
                SaveScreenshot(panel, "source-icon-rebind-compact");

                Border? SourceSlot(int index) => cards.ItemContainerGenerator.ContainerFromIndex(index) is ListBoxItem item
                    ? Descendants<Border>(item).SingleOrDefault(border => border.Name == "CardSource") : null;
                await WaitUntilAsync(() => SourceSlot(2) is { Background: DrawingBrush { IsFrozen: true }, ActualHeight: 20 } &&
                    SourceSlot(3) is { ActualHeight: 20, Background: null } && Icon(3)?.Bitmap is null);
                SendChord(0x27);
                await WaitUntilAsync(() => cards.SelectedItem is CardSlot selected && selected.Entry.Id == ids[1]);
                SendChord(0x27);
                await WaitUntilAsync(() => cards.SelectedItem is CardSlot selected && selected.Entry.Id == ids[2]);
                SaveScreenshot(panel, "source-icon-compact-unknown");
                SendChord(0x27);
                await WaitUntilAsync(() => cards.SelectedItem is CardSlot selected && selected.Entry.Id == ids[3]);
                SaveScreenshot(panel, rows[3].File);

                var group = await repository.CreateGroupAsync("来源占位对照");
                await repository.SetGroupColorAsync(group.Id, 0);
                await repository.AssignGroupAsync(ids[2], group.Id);
                panel.RefreshHistory();
                await WaitUntilAsync(() => SourceSlot(2) is { IsVisible: false } &&
                    cards.ItemContainerGenerator.ContainerFromIndex(2) is ListBoxItem item &&
                    Descendants<System.Windows.Shapes.Ellipse>(item).Any(dot => dot.Name == "CardGroupMark" && dot.IsVisible));
                var grouped = (ListBoxItem)cards.ItemContainerGenerator.ContainerFromIndex(2);
                var marker = Descendants<System.Windows.Shapes.Ellipse>(grouped).Single(dot => dot.Name == "CardGroupMark");
                var groupedHeader = Descendants<Border>(grouped).Single(border => border.Name == "CardHeader");
                var markLeft = marker.TranslatePoint(new Point(), groupedHeader).X;
                var lightStroke = marker.Stroke;
                Require(marker.ActualWidth == 12 && marker.ActualHeight == 12 &&
                    Math.Abs(groupedHeader.ActualWidth - markLeft - 24) < 0.6 &&
                    ReferenceEquals(marker.Fill, panel.GroupColor(0)) &&
                    lightStroke is SolidColorBrush redStroke && redStroke.Color == Color.FromRgb(204, 45, 48),
                    "紧凑分组标记保留 12 点边距和分组色描边");
                panel.ApplyPanelAppearance(true);
                Require(marker.Stroke is SolidColorBrush darkStroke && ReferenceEquals(darkStroke, lightStroke) &&
                    darkStroke.Color == Color.FromRgb(204, 53, 55), "深色更新同一标记画刷");
                panel.ApplyPanelAppearance(false);
                SendChord(0x25);
                await WaitUntilAsync(() => cards.SelectedItem is CardSlot selected && selected.Entry.Id == ids[2]);
                SaveScreenshot(panel, "source-icon-compact-grouped-unknown");
            }
            finally { panel.CloseForExit(); }
        }
        finally { folder.Delete(recursive: true); }
    }

    private static byte[] SourceRebindPng(int width, int height, Func<int, Color> palette)
    {
        var pixels = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var color = palette(x);
            var offset = (y * width + x) * 4;
            pixels[offset] = color.B;
            pixels[offset + 1] = color.G;
            pixels[offset + 2] = color.R;
            pixels[offset + 3] = color.A;
        }
        return ClipboardService.EncodePng(BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4));
    }
}
