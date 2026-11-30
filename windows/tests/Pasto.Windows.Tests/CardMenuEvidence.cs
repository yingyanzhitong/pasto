using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using Pasto.Core;
using Pasto.Windows;

internal static partial class Program
{
    private static async Task VerifyCardMenuAsync()
    {
        var directory = Directory.CreateTempSubdirectory("pasto-card-menu-");
        try
        {
            await using var repository = new ClipboardRepository(directory.FullName);
            var group = await repository.CreateGroupAsync("已有分组");
            var text = "Pasto 菜单对照";
            var textId = await repository.SaveAsync(new(ClipboardKind.Text, text, "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.UnicodeText] = Encoding.UTF8.GetBytes(text) }), group.Id);
            var paths = new[] { Path.Combine(directory.FullName, "测试 A.txt"), Path.Combine(directory.FullName, "测试 B.txt") };
            foreach (var path in paths) File.WriteAllText(path, text);
            var fileId = await repository.SaveAsync(new(ClipboardKind.Files, string.Join('\n', paths), "测试应用",
                new Dictionary<string, byte[]> { [DataFormats.FileDrop] = JsonSerializer.SerializeToUtf8Bytes(paths) }));
            using var asset = typeof(Program).Assembly.GetManifestResourceStream("Pasto.Windows.Tests.ocr-preview.png")!;
            using var sample = new MemoryStream();
            await asset.CopyToAsync(sample);
            var imageId = await repository.SaveAsync(new(ClipboardKind.Image, "OCR 样本", "测试应用",
                new Dictionary<string, byte[]> { [ClipboardService.ImageFormat] = sample.ToArray() }));

            var panel = new PanelWindow(repository);
            try
            {
                var list = (ListBox)panel.FindName("_cards");
                string? recognized = null;
                IReadOnlyList<string>? opened = null;
                IReadOnlyList<string>? revealed = null;
                panel.CardImageTextCopyRequested += (value, id) =>
                {
                    if (id == imageId) recognized = value;
                };
                panel.OpenTargetsRequested += values => opened = values;
                panel.RevealFilesRequested += values => revealed = values;
                ContextMenu? VisibleMenu() => PresentationSource.CurrentSources.OfType<HwndSource>()
                    .Where(source => source.RootVisual is not null)
                    .SelectMany(source => Descendants<ContextMenu>(source.RootVisual!))
                    .FirstOrDefault(menu => menu.IsOpen && menu.IsVisible && menu.ActualHeight > 0);
                async Task ShowPanelAsync()
                {
                    panel.OpenOnMonitor(NativeMethods.GetForegroundWindow());
                    await WaitUntilAsync(() => list.Items.Count == 3 && list.IsKeyboardFocusWithin);
                }
                async Task<ContextMenu> ShowMenuAsync(long id, string? screenshot = null)
                {
                    var slot = list.Items.OfType<CardSlot>().Single(card => card.Entry.Id == id);
                    list.ScrollIntoView(slot);
                    await WaitUntilAsync(() => list.ItemContainerGenerator.ContainerFromItem(slot) is FrameworkElement { ActualWidth: > 0 });
                    var target = (FrameworkElement)list.ItemContainerGenerator.ContainerFromItem(slot);
                    var point = target.PointToScreen(new Point(target.ActualWidth / 2, target.ActualHeight / 2));
                    var elapsed = await MeasureFrameAsync(() => ClickScreen(point, rightButton: true), () => VisibleMenu() is not null);
                    var menu = VisibleMenu()!;
                    if (screenshot is not null) SaveScreenshot(menu, screenshot);
                    Console.WriteLine(FormattableString.Invariant($"Card menu {slot.Entry.Kind} input to first frame: {elapsed:F2} ms."));
                    return menu;
                }
                static MenuItem Item(ItemsControl menu, string title) => menu.Items.OfType<MenuItem>()
                    .Single(item => Equals(item.Header, title));
                static void Click(MenuItem item) => ClickScreen(item.PointToScreen(new Point(item.ActualWidth / 2, item.ActualHeight / 2)));
                static IEnumerable<string> Titles(ItemsControl menu) => menu.Items.OfType<MenuItem>()
                    .Where(item => item.Visibility == Visibility.Visible).Select(item => (string)item.Header);

                await ShowPanelAsync();
                var menu = await ShowMenuAsync(textId, "card-context-text");
                Require(Titles(menu).SequenceEqual(["拷贝", "复制为纯文本", "粘贴", "以纯文本粘贴", "预览", "编辑…", "重命名…", "副本",
                    "添加到 Pasto", "添加到 Pasto Stack", "全选", "取消全选", "删除"]), "文字菜单条目按原生顺序显示");
                Click(Item(menu, "全选"));
                await WaitUntilAsync(() => list.SelectedItems.Count == 3 && VisibleMenu() is null);
                menu = await ShowMenuAsync(textId);
                Require(list.SelectedItems.Count == 3, "右键已选卡片保留全部选区");
                var assignment = Item(menu, "添加到 Pasto");
                assignment.IsSubmenuOpen = true;
                var popup = (Popup)assignment.Template.FindName("PART_Popup", assignment);
                await WaitUntilAsync(() => popup.IsOpen && popup.Child is Border { ActualHeight: > 0 });
                Require(Item(assignment, group.Name) is { IsChecked: true, Tag: "MixedGroupMembership" } &&
                    Titles(assignment).SequenceEqual([group.Name, "创建 Pasto…", "取消固定"]), "分组子菜单显示混合选中、创建和取消固定");
                SaveScreenshot((Border)popup.Child, "card-context-assignment");
                menu.IsOpen = false;
                await WaitUntilAsync(() => VisibleMenu() is null);
                menu = await ShowMenuAsync(textId);
                Click(Item(menu, "取消全选"));
                await WaitUntilAsync(() => list.SelectedItems.Count == 0 && VisibleMenu() is null);
                menu = await ShowMenuAsync(textId);
                Click(Item(menu, "编辑…"));
                await WaitUntilAsync(() => Application.Current.Windows.OfType<CardEditorWindow>().Any(window => window.IsVisible));
                var editor = Application.Current.Windows.OfType<CardEditorWindow>().Single();
                SaveScreenshot(editor, "card-context-edit");
                editor.Close();
                await ShowPanelAsync();

                menu = await ShowMenuAsync(imageId, "card-context-image");
                Require(!Item(menu, "复制为纯文本").IsEnabled && !Titles(menu).Contains("编辑…"), "图片菜单显示识别并禁用纯文本入口");
                Click(Item(menu, "复制图中文字"));
                await MeasureFrameAsync(() => { }, () => recognized?.Contains("PASTO OCR TEST") == true, TimeSpan.FromSeconds(20));

                menu = await ShowMenuAsync(fileId, "card-context-files");
                Require(Titles(menu).Skip(7).Take(2).SequenceEqual(["打开", "在文件资源管理器中显示"]), "文件操作紧随副本");
                Click(Item(menu, "打开"));
                await WaitUntilAsync(() => opened is not null && !panel.IsVisible);
                Require(opened!.SequenceEqual(paths), "打开使用单张文件卡的全部原始路径");
                await ShowPanelAsync();
                menu = await ShowMenuAsync(fileId);
                Click(Item(menu, "在文件资源管理器中显示"));
                await WaitUntilAsync(() => revealed is not null);
                Require(revealed!.SequenceEqual(paths), "资源管理器入口使用同一组原始路径");
            }
            finally { panel.CloseForExit(); }
        }
        finally { directory.Delete(recursive: true); }
    }
}
