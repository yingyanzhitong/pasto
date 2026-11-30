using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed partial class PanelWindow
{
    private static readonly (int Light, int Dark)[] GroupPalette = [
        (0xFF383C, 0xFF4245), (0x0088FF, 0x0091FF), (0x34C759, 0x30D158),
        (0xFF8D28, 0xFF9230), (0xCB30E0, 0xDB34F2), (0xFF2D55, 0xFF375F),
        (0xF2B600, 0xF2B600), (0x8E8E93, 0x98989D)
    ];
    private static readonly (string Name, int Index)[] GroupColorChoices = [
        ("红色", 0), ("橙色", 3), ("黄色", 6), ("绿色", 2), ("蓝色", 1), ("紫色", 4), ("粉色", 5), ("灰色", 7)
    ];
    private readonly SolidColorBrush[] _groupColors = GroupPalette
        .Select(color => new SolidColorBrush(GroupRgb(color.Light))).ToArray();
    private readonly SolidColorBrush[] _groupMarkStrokes = GroupPalette
        .Select(color => new SolidColorBrush(GroupStrokeColor(GroupRgb(color.Light)))).ToArray();

    internal Brush GroupColor(int index) => _groupColors[Math.Clamp(index, 0, _groupColors.Length - 1)];
    internal Brush? GroupColor(int? index) => index is int value ? GroupColor(value) : null;
    private Brush GroupMarkStroke(int index) => _groupMarkStrokes[Math.Clamp(index, 0, _groupMarkStrokes.Length - 1)];

    private void UpdateGroupColors(bool dark)
    {
        for (var index = 0; index < GroupPalette.Length; index++)
        {
            var (light, darkColor) = GroupPalette[index];
            var color = GroupRgb(dark ? darkColor : light);
            _groupColors[index].Color = color;
            _groupMarkStrokes[index].Color = GroupStrokeColor(color);
        }
    }

    private static Color GroupRgb(int rgb) => Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
    private static Color GroupStrokeColor(Color color) => Color.FromRgb(
        (byte)Math.Round(color.R * 0.8), (byte)Math.Round(color.G * 0.8), (byte)Math.Round(color.B * 0.8));
    private IReadOnlyList<ClipboardGroup> _groups = [];
    private int _historyTabIndex;
    private int _tabLayoutVersion;
    private int _groupColorVersion;
    private long? _groupId;
    private ClipboardGroup? _deletingGroup;
    private ContextMenu? _groupMenu;
    private int _groupMenuRequest;
    private Task? _groupsLoad;
    private TextBox? _groupEditor;
    private Grid? _groupEditingTab;
    private ClipboardGroup? _editingGroup;
    private TextBox? _outsideGroupPress;
    private bool _groupMutation;
    private const long NewGroupDraftId = -1;
    private const double GroupEditOutline = 3;
    private static readonly KeySpline GroupRevealCurve = new(0, 0, 0.58, 1);
    private (TimeSpan? Start, double From, double To)? _groupReveal;
    private DispatcherOperation? _groupRevealAfterLayout;
    private readonly HorizontalWheelScroll _groupWheel = new();

    public static readonly DependencyProperty CompactGroupTabsProperty = DependencyProperty.RegisterAttached(
        "CompactGroupTabs", typeof(bool), typeof(PanelWindow), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

    public static bool GetCompactGroupTabs(DependencyObject target) => (bool)target.GetValue(CompactGroupTabsProperty);
    public static void SetCompactGroupTabs(DependencyObject target, bool value) => target.SetValue(CompactGroupTabsProperty, value);

    private void BuildGroups()
    {
        HistoryTab.Click += (_, _) =>
        {
            if (_searchToolbarExpanded) ResetSearch(keepOpen: false, selectHistory: true);
            else SelectGroup(null);
        };
        ConfigureDragTab(HistoryTab, 0);
        HistoryTab.ContextMenu = BuildGroupMenu(HistoryTab);
        HistoryTab.PreviewMouseLeftButtonDown += (_, args) =>
        {
            if (args.ClickCount != 2 || _searchToolbarExpanded || _groupMutation || _groupEditor is not null ||
                !HistoryTitle.IsVisible || !new Rect(HistoryTitle.RenderSize).Contains(args.GetPosition(HistoryTitle))) return;
            args.Handled = true;
            BeginGroupEdit(new ClipboardGroup(0, HistoryTitle.Text, 0));
        };
        CreateGroupButton.Click += async (_, _) => await CreateGroupAsync();
        CancelDeletionButton.Click += (_, _) => DismissDeletion();
        ConfirmDeletionButton.Click += (_, _) => _ = ConfirmDeletionAsync();
        ConfirmationScrim.MouseLeftButtonDown += (_, _) => DismissDeletion();
        AddHandler(PreviewMouseDownEvent, new MouseButtonEventHandler((_, _) =>
        {
            _outsideGroupPress = _groupEditor is { IsMouseOver: false } editor ? editor : null;
        }), handledEventsToo: true);
        AddHandler(PreviewMouseUpEvent, new MouseButtonEventHandler((_, _) =>
        {
            if (_outsideGroupPress is not { } editor) return;
            // Let the pressed control finish its click before a changed tab width moves it.
            _ = Dispatcher.InvokeAsync(() => FinishActiveGroupEditAsync(editor), DispatcherPriority.Input);
        }), handledEventsToo: true);
        GroupViewport.PreviewMouseWheel += (_, e) =>
        {
            e.Handled = ScrollGroupsByWheel(-e.Delta);
        };
        GroupViewport.ScrollChanged += (_, e) =>
        {
            if (ReferenceEquals(e.OriginalSource, GroupViewport)) _groupWheel.Confirm(GroupViewport, e.HorizontalOffset);
        };
    }

    private bool ScrollGroupsByWheel(int delta)
    {
        if (!IsPanelOpen || HasDeletionConfirmation || _draggedCards is not null || _draggedTab is not null ||
            delta == 0 || GroupViewport.ScrollableWidth <= 0) return false;
        StopGroupReveal();
        _groupWheel.Queue(GroupViewport, delta / 2.0);
        return true;
    }

    private Task EnsureGroupsAsync() => _groupsLoad is { IsCompleted: false } pending ? pending : _groupsLoad = LoadGroupsAsync();

    private async Task LoadGroupsAsync()
    {
        try
        {
            var version = _tabLayoutVersion;
            var layout = await _repository.ReadTabsAsync();
            if (version != _tabLayoutVersion) return;
            if (HistoryTitle.Text != layout.HistoryName) SetHistoryTitle(layout.HistoryName);
            if (_historyTabIndex != layout.HistoryIndex || !_groups.SequenceEqual(layout.Groups))
                ApplyGroupLayout(layout.Groups, layout.HistoryIndex);
        }
        catch (Exception error)
        {
            _groupsLoad = null;
            SetStatus("读取分组失败。" + error.Message);
        }
    }

    private async Task CycleGroupAsync(int direction)
    {
        if (_groups.Count == 0 && _groupsLoad is { IsCompleted: false } loading) await loading;
        if (!IsPanelOpen) return;
        var index = GroupTabIndex(_groupId);
        var count = _groups.Count + 1;
        var next = ((index < 0 ? _historyTabIndex : index) + direction + count) % count;
        SelectGroup(GroupAtTabIndex(next));
    }

    private int GroupTabIndex(long? id)
    {
        if (id is null) return _historyTabIndex;
        for (var index = 0; index < _groups.Count; index++)
        {
            if (_groups[index].Id == id) return index < _historyTabIndex ? index : index + 1;
        }
        return -1;
    }

    private long? GroupAtTabIndex(int index) =>
        index == _historyTabIndex ? null : _groups[index < _historyTabIndex ? index : index - 1].Id;

    private bool ApplyGroupLayout(IReadOnlyList<ClipboardGroup> groups, int historyIndex)
    {
        var previousIndex = GroupTabIndex(_groupId);
        _groups = groups;
        _historyTabIndex = historyIndex;
        if (_groupEditor is null && !_groupMutation) RenderGroupTabs();
        if (GroupTabIndex(_groupId) >= 0) return false;

        // The selected tab's former position becomes the next tab, or the new last tab.
        var fallback = previousIndex < 0 ? historyIndex : Math.Min(previousIndex, groups.Count);
        SelectGroup(GroupAtTabIndex(fallback));
        return true;
    }

    private void SelectGroup(long? id, ClipboardCardLocation? location = null, double? revealOffset = null)
    {
        if (_deletingCards is not null) DismissDeletion();
        if (_groupId == id && location is null)
        {
            if (IsPanelOpen && !_search.IsKeyboardFocusWithin) _cards.Focus();
            ResetSelectionForSelectedTab();
            return;
        }
        CloseCardPreview();
        StopGroupReveal(keepVisibleOffset: true);
        _groupWheel.Cancel(keepVisibleOffset: true);
        _groupId = id;
        Selector.SetIsSelected(HistoryTab, id is null);
        var selectedTab = id is null ? HistoryTab : null;
        foreach (var tab in GroupTabs.Children.OfType<Button>())
        {
            if (ReferenceEquals(tab, HistoryTab)) continue;
            var selected = id is not null && Equals(tab.Tag, id);
            if (Selector.GetIsSelected(tab) != selected) Selector.SetIsSelected(tab, selected);
            if (selected) selectedTab = tab;
        }
        if (selectedTab is not null)
        {
            if (!IsPanelOpen) selectedTab.BringIntoView();
            else if (GroupTabs.IsArrangeValid) RevealGroupTab(selectedTab);
            else _groupRevealAfterLayout = Dispatcher.InvokeAsync(() =>
            {
                _groupRevealAfterLayout = null;
                if (IsPanelOpen && Selector.GetIsSelected(selectedTab) && GroupTabs.Children.Contains(selectedTab))
                    RevealGroupTab(selectedTab);
            }, DispatcherPriority.Loaded);
        }
        if (IsPanelOpen && !_search.IsKeyboardFocusWithin) _cards.Focus();
        _resetCollectionSelection = true;
        if (!IsSearchActive) _ = ReloadAsync(location, revealOffset);
        else ResetSelectionForSelectedTab();
    }

    private void RevealGroupTab(Button tab)
    {
        if (GroupViewport.ScrollableWidth <= 0) return;
        var from = GroupViewport.HorizontalOffset;
        var left = tab.TranslatePoint(new Point(), GroupTabs).X;
        var right = left + tab.ActualWidth;
        var visibleRight = from + GroupViewport.ViewportWidth;
        const double inset = 17;
        var to = from;
        if (left - inset < from) to = left - inset;
        else if (right + inset > visibleRight) to = right + inset - GroupViewport.ViewportWidth;
        to = Math.Clamp(to, 0, GroupViewport.ScrollableWidth);
        if (Math.Abs(to - from) < 0.5) return;
        if (!SystemParameters.ClientAreaAnimation)
        {
            GroupViewport.ScrollToHorizontalOffset(to);
            return;
        }
        _groupReveal = (null, from, to);
        CompositionTarget.Rendering += RenderGroupReveal;
    }

    private void RenderGroupReveal(object? sender, EventArgs args)
    {
        if (_groupReveal is not { } motion || args is not RenderingEventArgs frame) return;
        if (motion.Start is null) _groupReveal = motion with { Start = frame.RenderingTime };
        var progress = Math.Min(1, (frame.RenderingTime - (motion.Start ?? frame.RenderingTime)).TotalMilliseconds / 150);
        var offset = motion.From + (motion.To - motion.From) * GroupRevealCurve.GetSplineProgress(progress);
        GroupViewport.ScrollToHorizontalOffset(offset);
        if (progress >= 1) StopGroupReveal();
    }

    private void StopGroupReveal(bool keepVisibleOffset = false)
    {
        _groupRevealAfterLayout?.Abort();
        _groupRevealAfterLayout = null;
        if (_groupReveal is null) return;
        _groupReveal = null;
        CompositionTarget.Rendering -= RenderGroupReveal;
        if (keepVisibleOffset) GroupViewport.ScrollToHorizontalOffset(GroupViewport.HorizontalOffset);
    }

    private void ResetSelectionForSelectedTab()
    {
        if (_pageStart > 0 && !IsSearchActive)
        {
            _resetCollectionSelection = true;
            _ = ReloadAsync();
            return;
        }
        _resetCollectionSelection = !SelectionMatchesQuery;
        if (_resetCollectionSelection) return;
        if (_items.Count != 0)
        {
            SelectCard(_items[0], ModifierKeys.None);
            _cards.ScrollIntoView(_items[0]);
        }
    }

    private void RenderGroupTabs()
    {
        if (_groupEditor is not null) return;
        Selector.SetIsSelected(HistoryTab, _groupId is null);
        var existing = GroupTabs.Children.OfType<Button>().Where(tab => tab.DataContext is ClipboardGroup)
            .ToDictionary(tab => (ClipboardGroup)tab.DataContext);
        var current = _groups.Select(group => existing.TryGetValue(group, out var tab) ? tab : BuildGroupTab(group)).ToList();
        current.Insert(_historyTabIndex, HistoryTab);
        var keep = current.ToHashSet();
        for (var index = GroupTabs.Children.Count - 1; index >= 0; index--)
        {
            if (GroupTabs.Children[index] is not Button tab || !keep.Contains(tab))
                GroupTabs.Children.RemoveAt(index);
        }
        for (var index = 0; index < current.Count; index++)
        {
            var tab = current[index];
            tab.Margin = new Thickness(index == 0 ? 0 : 8, 0, 0, 0);
            if (index < GroupTabs.Children.Count && ReferenceEquals(GroupTabs.Children[index], tab))
                continue;
            GroupTabs.Children.Remove(tab);
            GroupTabs.Children.Insert(index, tab);
        }
    }

    private List<long> DisplayedTabIds()
    {
        var ids = _groups.Select(group => group.Id).ToList();
        ids.Insert(_historyTabIndex, 0);
        return ids;
    }

    private async Task MoveDisplayedTabAsync(long sourceId, long targetId)
    {
        var order = DisplayedTabIds();
        var from = order.IndexOf(sourceId);
        var to = order.IndexOf(targetId);
        if (_groupMutation || from < 0 || to < 0 || from == to) return;
        var previousGroups = _groups;
        var previousHistory = _historyTabIndex;
        var byId = previousGroups.ToDictionary(group => group.Id);
        order.RemoveAt(from);
        order.Insert(to, sourceId);
        _groupMutation = true;
        _tabLayoutVersion++;
        try
        {
            _groups = order.Where(id => id != 0).Select(id => byId[id]).ToArray();
            _historyTabIndex = order.IndexOf(0);
            var tab = GroupTabs.Children[from];
            GroupTabs.Children.RemoveAt(from);
            GroupTabs.Children.Insert(to, tab);
            RenderGroupTabs();
            if ((_groupId ?? 0) == sourceId) ((FrameworkElement)tab).BringIntoView();
            var committed = await _repository.MoveTabAsync(sourceId, targetId);
            _groups = committed.Groups;
            _historyTabIndex = committed.HistoryIndex;
            SetHistoryTitle(committed.HistoryName);
        }
        catch (Exception error)
        {
            _groups = previousGroups;
            _historyTabIndex = previousHistory;
            SetStatus("保存标签顺序失败。" + error.Message);
        }
        finally
        {
            _groupMutation = false;
            if (!_allowClose) RenderGroupTabs();
        }
    }

    private bool RemoveGroupFromSnapshot(long id)
    {
        var index = GroupTabIndex(id);
        if (index < 0) return false;
        _tabLayoutVersion++;
        var historyIndex = index < _historyTabIndex ? _historyTabIndex - 1 : _historyTabIndex;
        return ApplyGroupLayout(_groups.Where(group => group.Id != id).ToArray(), historyIndex);
    }

    private void BeginGroupEdit(ClipboardGroup group)
    {
        if (_groupEditor is not null) return;
        var isNew = group.Id == NewGroupDraftId;
        var tab = isNew ? null : group.Id == 0 ? HistoryTab :
            GroupTabs.Children.OfType<Button>().FirstOrDefault(button => Equals(button.Tag, group.Id));
        if (tab is null && !isNew) return;
        var index = isNew ? GroupTabs.Children.Count : GroupTabs.Children.IndexOf(tab!);
        if (index < 0) return;
        StopGroupReveal(keepVisibleOffset: true);
        _groupWheel.Cancel(keepVisibleOffset: true);
        var editor = new TextBox
        {
            Name = "GroupNameEditor", Text = group.Name, Style = (Style)FindResource("GroupNameField"),
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0)
        };
        AutomationProperties.SetName(editor, group.Id == 0 ? "剪贴板名称" : "分组名称");
        _groupEditor = editor;
        _editingGroup = group;
        var composing = false;
        TextCompositionManager.AddPreviewTextInputStartHandler(editor, (_, _) => composing = true);
        TextCompositionManager.AddPreviewTextInputHandler(editor, (_, _) => composing = false);
        editor.LostKeyboardFocus += async (_, _) =>
        {
            if (!ReferenceEquals(_outsideGroupPress, editor))
                await FinishGroupEditAsync(group, editor, save: true);
        };
        editor.PreviewKeyDown += async (_, e) =>
        {
            if (composing || e.Key is not (Key.Enter or Key.Escape)) return;
            e.Handled = true;
            await FinishGroupEditAsync(group, editor, save: e.Key == Key.Enter, returnFocus: true);
        };
        var label = MakeGroupLabel(group);
        label.Children.Add(editor);
        var editingTab = new Grid
        {
            Height = (double)FindResource("GroupTabHeight"), VerticalAlignment = VerticalAlignment.Center,
            Margin = tab?.Margin ?? new Thickness(8, 0, 0, 0)
        };
        _groupEditingTab = editingTab;
        var surface = new Border
        {
            Name = "GroupEditingSurface", Child = label, Padding = new Thickness(8, 0, 8, 0),
            CornerRadius = (CornerRadius)FindResource("GroupTabRadius")
        };
        surface.SetResourceReference(Border.BackgroundProperty, "ToolbarHover");
        editingTab.Children.Add(surface);
        var ring = new Border
        {
            Name = "GroupEditingRing", BorderBrush = (Brush)FindResource("ToolbarFocus"),
            CornerRadius = new CornerRadius(surface.CornerRadius.TopLeft + GroupEditOutline),
            BorderThickness = new Thickness(GroupEditOutline),
            Margin = new Thickness(-GroupEditOutline), IsHitTestVisible = false
        };
        editingTab.Children.Add(ring);
        // The outline extends outside the tab, including at the scroll area's first and last edges.
        SetGroupEditingInset(GroupEditOutline);
        editingTab.SizeChanged += (_, args) =>
        {
            if (args.WidthChanged && ReferenceEquals(_groupEditingTab, editingTab)) ring.BringIntoView();
        };
        if (!isNew) GroupTabs.Children.RemoveAt(index);
        GroupTabs.Children.Insert(index, editingTab);
        editor.Focus();
        editor.SelectAll();
    }

    private void SetGroupEditingInset(double inset)
    {
        var margin = GroupTabs.Margin;
        GroupTabs.Margin = new Thickness(inset, margin.Top, inset, margin.Bottom);
    }

    private StackPanel MakeGroupLabel(ClipboardGroup group)
    {
        var label = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        if (group.Id == 0)
        {
            label.Children.Add(new TextBlock { Style = (Style)FindResource("HistoryTabIcon") });
            return label;
        }
        label.Children.Add(new Ellipse
        {
            Width = 12, Height = 12, Fill = GroupColor(group.ColorIndex)
        });
        return label;
    }

    private Button BuildGroupTab(ClipboardGroup group)
    {
        var label = MakeGroupLabel(group);
        var title = new TextBlock { Text = group.Name, TextTrimming = TextTrimming.CharacterEllipsis,
            MaxWidth = 200, Style = (Style)FindResource("GroupTabName") };
        label.Children.Add(title);
        var tab = new Button { Style = (Style)FindResource("GroupTab"), Content = label,
            Margin = new Thickness(8, 0, 0, 0), Tag = group.Id, DataContext = group };
        Selector.SetIsSelected(tab, _groupId == group.Id);
        AutomationProperties.SetName(tab, group.Name);
        tab.Click += (_, _) => SelectGroup(group.Id);
        tab.ContextMenu = BuildGroupMenu(tab, group);
        tab.PreviewMouseLeftButtonDown += (_, args) =>
        {
            if (args.ClickCount != 2 || _searchToolbarExpanded || _groupMutation || _groupEditor is not null ||
                !title.IsVisible || !new Rect(title.RenderSize).Contains(args.GetPosition(title))) return;
            args.Handled = true;
            BeginGroupEdit(group);
        };
        ConfigureDragTab(tab, group.Id);
        return tab;
    }

    private ContextMenu BuildGroupMenu(Button tab, ClipboardGroup? group = null)
    {
        var isHistory = group is null;
        var menu = CreatePanelMenu("PanelGroupMenu");
        var rename = CreateMenuItem("重命名", "PanelGroupMenuItem");
        rename.Click += (_, _) =>
        {
            if (!_groupMutation) BeginGroupEdit(group ?? new ClipboardGroup(0, HistoryTitle.Text, 0));
        };
        var delete = CreateMenuItem(isHistory ? "删除历史…" : "删除", "PanelGroupMenuItem");
        delete.Click += async (_, _) =>
        {
            if (group is null) RequestHistoryDeletion();
            else await RequestGroupDeletionAsync(group);
        };
        menu.Items.Add(rename);
        menu.Items.Add(delete);
        if (group is not null)
        {
            var colors = CreateMenuItem("颜色", "PanelGroupMenuItem");
            foreach (var (name, index) in GroupColorChoices)
            {
                var color = CreateMenuItem(name, "PanelGroupColorItem");
                color.Icon = new Ellipse { Width = 12, Height = 12, Fill = GroupColor(index) };
                color.IsCheckable = true;
                color.IsChecked = group.ColorIndex == index;
                color.Click += async (_, _) =>
                {
                    // Keep the mark on the saved color while the menu closes.
                    color.IsChecked = group.ColorIndex == index;
                    await ChangeGroupColorAsync(group, index);
                };
                colors.Items.Add(color);
            }
            menu.Items.Add(new Separator { Style = (Style)FindResource("PanelGroupMenuDivider") });
            menu.Items.Add(colors);
        }
        tab.ContextMenuOpening += async (_, args) =>
        {
            args.Handled = true;
            var request = ++_groupMenuRequest;
            var transition = _transition;
            var fromKeyboard = args.CursorLeft < 0 && args.CursorTop < 0;
            var anchor = Mouse.GetPosition(tab);
            bool IsCurrent() => IsPanelOpen && !_allowClose && _transition == transition &&
                _groupMenuRequest == request && tab.IsVisible && !HasDeletionConfirmation;
            try
            {
                var hasItems = await _repository.ReadTabMenuHasItemsAsync(group?.Id);
                if (!IsCurrent()) return;
                if (isHistory) delete.Visibility = hasItems ? Visibility.Visible : Visibility.Collapsed;
                else delete.Header = hasItems ? "删除…" : "删除";
                menu.PlacementTarget = tab;
                menu.Placement = fromKeyboard ? PlacementMode.Center : PlacementMode.RelativePoint;
                menu.HorizontalOffset = fromKeyboard ? 0 : anchor.X;
                menu.VerticalOffset = fromKeyboard ? 0 : anchor.Y;
                menu.IsOpen = true;
            }
            catch (Exception error)
            {
                if (IsCurrent()) SetStatus("读取分组失败。" + error.Message);
            }
        };
        menu.Opened += (_, _) => _groupMenu = menu;
        menu.Closed += (_, _) => { if (_groupMenu == menu) _groupMenu = null; };
        return menu;
    }

    private async Task ChangeGroupColorAsync(ClipboardGroup group, int index)
    {
        if (_groupMutation || group.ColorIndex == index) return;
        _groupMutation = true;
        try
        {
            var changed = await _repository.SetGroupColorAsync(group.Id, index);
            _tabLayoutVersion++;
            if (changed == 0)
            {
                await LoadGroupsAsync();
                return;
            }
            _groupColorVersion++;
            _groups = _groups.Select(value => value.Id == group.Id ? value with { ColorIndex = index } : value).ToArray();
            foreach (var slot in _items.Concat(_selectedCards))
            {
                if (slot.Entry.GroupId == group.Id && slot.Entry.GroupColorIndex != index)
                    slot.Entry = slot.Entry with { GroupColorIndex = index };
            }
            if (_previewId is long previewId && PrimarySelectedCard?.Entry is { } entry &&
                entry.Id == previewId && entry.GroupId == group.Id)
                CardPreviewGroup.ShowGroup(GroupColor(index));
            foreach (var preview in _previewWindows.Values)
                preview.UpdateGroupColor(group.Id, index);
            UpdateGroupFilterColor(group.Id, index);
            if (_previewGroupMenu?.Items.OfType<MenuItem>().FirstOrDefault(item => Equals(item.Tag, group.Id))?.Icon is Ellipse dot)
                dot.Fill = GroupColor(index);
        }
        catch (Exception error)
        {
            SetStatus("更新分组颜色失败。" + error.Message);
        }
        finally
        {
            _groupMutation = false;
            if (!_allowClose) RenderGroupTabs();
        }
    }

    private ClipboardEntry ResolveGroupColor(ClipboardEntry entry, int version)
    {
        if (version == _groupColorVersion || entry.GroupId is not long id) return entry;
        var group = _groups.FirstOrDefault(group => group.Id == id);
        return group is not null && group.ColorIndex != entry.GroupColorIndex
            ? entry with { GroupColorIndex = group.ColorIndex } : entry;
    }

    private IReadOnlyList<ClipboardEntry> ResolveGroupColors(IReadOnlyList<ClipboardEntry> entries, int version) =>
        version == _groupColorVersion ? entries : entries.Select(entry => ResolveGroupColor(entry, version)).ToArray();

    private async Task CreateGroupAsync(IReadOnlyList<ClipboardEntry>? entries = null)
    {
        if (_groupMutation || _groupEditor is not null) return;
        if (entries is null)
        {
            var used = _groups.Select(group => group.ColorIndex).ToHashSet();
            var free = Enumerable.Range(0, GroupPalette.Length).Where(index => !used.Contains(index)).ToArray();
            var color = free.Length == 0 ? Random.Shared.Next(GroupPalette.Length) : free[Random.Shared.Next(free.Length)];
            BeginGroupEdit(new ClipboardGroup(NewGroupDraftId, "未命名", color));
            return;
        }
        _groupMutation = true;
        try
        {
            if (_groupsLoad is { IsCompleted: false } loading) await loading;
            var ids = entries.Select(entry => entry.Id).ToArray();
            var (created, current) = await _repository.CreateGroupForItemsAndReadGroupsAsync(ids);
            _groups = current;
            RenderGroupTabs();
            if (ids.Length != 0) QueueCaptureRefresh();
            if (IsPanelOpen) BeginGroupEdit(created);
        }
        catch (Exception error) { SetStatus("新建分组失败。" + error.Message); }
        finally { _groupMutation = false; }
    }

    private Task FinishActiveGroupEditAsync(TextBox? editor = null) =>
        _editingGroup is { } group && _groupEditor is { } current && (editor is null || editor == current)
            ? FinishGroupEditAsync(group, current, save: true) : Task.CompletedTask;

    private async Task FinishGroupEditAsync(ClipboardGroup group, TextBox editor, bool save, bool returnFocus = false)
    {
        if (!ReferenceEquals(_groupEditor, editor)) return;
        var editingTab = _groupEditingTab!;
        _outsideGroupPress = null;
        _editingGroup = null;
        _groupEditor = null;
        _groupEditingTab = null;
        SetGroupEditingInset(0);
        if (group.Id == NewGroupDraftId)
        {
            var draftName = save && !string.IsNullOrWhiteSpace(editor.Text) ? editor.Text : group.Name;
            await CommitNewGroupEditAsync(group with { Name = draftName }, editingTab, returnFocus);
            return;
        }
        if (group.Id == 0)
        {
            await FinishHistoryTabEditAsync(group.Name, editor.Text, save, returnFocus);
            return;
        }
        var current = _groups.FirstOrDefault(value => value.Id == group.Id);
        var name = editor.Text;
        var shouldSave = current is not null && save && !string.IsNullOrWhiteSpace(name) &&
            name != group.Name && name != current.Name;
        var proposed = shouldSave ? current! with { Name = name } : current;
        _groupMutation = true;
        try
        {
            var index = GroupTabs.Children.IndexOf(editingTab);
            if (index >= 0)
            {
                GroupTabs.Children.RemoveAt(index);
                if (proposed is not null)
                {
                    var tab = BuildGroupTab(proposed);
                    tab.Margin = editingTab.Margin;
                    GroupTabs.Children.Insert(index, tab);
                }
            }
            if (IsPanelOpen && IsActive && (returnFocus || Keyboard.FocusedElement is null)) _cards.Focus();
            if (!shouldSave || proposed is null) return;
            if (await _repository.RenameGroupAsync(group.Id, proposed.Name) == 0)
                RemoveGroupFromSnapshot(group.Id);
            else
                _groups = _groups.Select(value => value.Id == group.Id ? value with { Name = proposed.Name } : value).ToArray();
        }
        catch (Exception error) { SetStatus("分组改名失败。" + error.Message); }
        finally
        {
            _groupMutation = false;
            RenderGroupTabs();
        }
    }

    private async Task CommitNewGroupEditAsync(ClipboardGroup draft, Grid editingTab, bool returnFocus)
    {
        _groupMutation = true;
        try
        {
            var index = GroupTabs.Children.IndexOf(editingTab);
            if (index >= 0)
            {
                var pending = BuildGroupTab(draft);
                pending.IsEnabled = false;
                pending.Margin = editingTab.Margin;
                GroupTabs.Children.RemoveAt(index);
                GroupTabs.Children.Insert(index, pending);
            }
            if (IsPanelOpen && IsActive && (returnFocus || Keyboard.FocusedElement is null)) _cards.Focus();
            if (_groupsLoad is { IsCompleted: false } loading) await loading;
            var (_, current) = await _repository.CreateGroupForItemsAndReadGroupsAsync([], draft.Name, draft.ColorIndex);
            _tabLayoutVersion++;
            _groups = current;
        }
        catch (Exception error) { SetStatus("新建分组失败。" + error.Message); }
        finally
        {
            _groupMutation = false;
            if (!_allowClose) RenderGroupTabs();
        }
    }

    private void SetHistoryTitle(string title)
    {
        HistoryTitle.Text = title;
        HistoryTab.ToolTip = title;
        AutomationProperties.SetName(HistoryTab, title);
    }

    private async Task FinishHistoryTabEditAsync(string original, string value, bool save, bool returnFocus)
    {
        var previous = HistoryTitle.Text;
        var name = ClipboardTabLayout.NormalizeHistoryName(value);
        var changed = save && value != original && name != previous;
        if (changed) SetHistoryTitle(name);
        RenderGroupTabs();
        if (IsPanelOpen && IsActive && (returnFocus || Keyboard.FocusedElement is null)) _cards.Focus();
        if (!changed) return;
        _groupMutation = true;
        _tabLayoutVersion++;
        try { await _repository.RenameHistoryTabAsync(name); }
        catch (Exception error)
        {
            SetHistoryTitle(previous);
            SetStatus("剪贴板改名失败。" + error.Message);
        }
        finally
        {
            _groupMutation = false;
            _tabLayoutVersion++;
            if (!_allowClose) RenderGroupTabs();
        }
    }

    private async Task RequestGroupDeletionAsync(ClipboardGroup group)
    {
        if (!IsPanelOpen || HasDeletionConfirmation) return;
        var transition = _transition;
        try
        {
            if (await _repository.TryDeleteEmptyGroupAsync(group.Id))
            {
                if (_allowClose) return;
                if (IsPanelOpen && IsActive && !HasDeletionConfirmation) _cards.Focus();
                if (!RemoveGroupFromSnapshot(group.Id) || IsSearchActive) await ReloadAsync();
                return;
            }
            if (!IsPanelOpen || _transition != transition || HasDeletionConfirmation) return;
            _deletingGroup = group;
            ShowDeletionConfirmation($"删除“{group.Name}”？",
                "仍在剪贴板历史中的项目会保留。只保存于此分组的项目会被删除。", "删除分组");
        }
        catch (Exception error) { SetStatus("删除分组失败。" + error.Message); }
    }

    private async Task ConfirmGroupDeletionAsync()
    {
        if (_deletingGroup is not { } group) return;
        DismissDeletion();
        try
        {
            await _repository.DeleteGroupAsync(group.Id);
            if (!RemoveGroupFromSnapshot(group.Id) || IsSearchActive) await ReloadAsync();
        }
        catch (Exception error) { SetStatus("删除分组失败。" + error.Message); }
    }

    private void BuildAssignMenu(MenuItem menu, IReadOnlyList<ClipboardEntry> entries)
    {
        var previousCount = menu.Items.Count;
        var memberships = entries.Where(entry => entry.GroupId.HasValue)
            .CountBy(entry => entry.GroupId!.Value).ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var group in _groups)
        {
            var count = memberships.GetValueOrDefault(group.Id);
            var option = CreateMenuItem(group.Name, "PanelMoreMenuItem");
            option.Icon = new System.Windows.Shapes.Ellipse { Width = 12, Height = 12, Fill = GroupColor(group.ColorIndex) };
            option.IsChecked = count > 0;
            if (count > 0 && count != entries.Count) option.Tag = "MixedGroupMembership";
            option.Click += async (_, _) => await AssignGroupAsync(entries, group.Id);
            menu.Items.Add(option);
        }
        if (_groups.Count != 0)
            menu.Items.Add(new Separator { Style = (Style)FindResource("PanelMenuDivider") });
        var create = CreateMenuItem("创建 Pasto…", "PanelMoreMenuItem");
        create.IsEnabled = !_groupMutation && _groupEditor is null;
        create.Click += async (_, _) => await CreateGroupAsync(entries);
        menu.Items.Add(create);
        if (memberships.Count != 0)
        {
            var remove = CreateMenuItem("取消固定", "PanelMoreMenuItem");
            remove.Click += async (_, _) => await AssignGroupAsync(entries, null);
            menu.Items.Add(remove);
        }
        // Keep HasItems true while replacing an open submenu's content.
        for (var index = 0; index < previousCount; index++) menu.Items.RemoveAt(0);
    }

    private async Task AssignGroupAsync(IReadOnlyList<ClipboardEntry> entries, long? id)
    {
        try
        {
            await _repository.AssignGroupsAsync(entries.Select(entry => entry.Id).ToArray(), id);
            await ReloadAsync();
        }
        catch (Exception error) { SetStatus("更新项目分组失败。" + error.Message); }
    }

    private async Task DropCardsOnTabAsync(IReadOnlyList<ClipboardEntry> entries, long targetId)
    {
        try
        {
            var ids = entries.Select(entry => entry.Id).ToArray();
            if (targetId == 0)
            {
                var cutoff = HistoryDays > 0 ? DateTimeOffset.UtcNow.AddDays(-HistoryDays) : (DateTimeOffset?)null;
                ApplyHistoryPromotion(await _repository.MoveItemsToHistoryAsync(ids, cutoff));
                return;
            }

            var version = _groupColorVersion;
            if (await _repository.MoveItemsToGroupFrontAsync(ids, targetId) is not { } drop || _allowClose) return;
            var color = drop.ColorIndex;
            if (version != _groupColorVersion && _groups.FirstOrDefault(group => group.Id == targetId) is { } current)
                color = current.ColorIndex;
            if (_previewId is long previewId && drop.MovedIds.Contains(previewId))
                CardPreviewGroup.ShowGroup(GroupColor(color));
            foreach (var id in drop.MovedIds)
                if (_previewWindows.TryGetValue(id, out var preview)) preview.UpdateGroup(targetId, color);

            if (_loading || !SelectionMatchesQuery || VisibleGroupId is not null || _searchFilters?.Groups is { Count: > 0 })
            {
                QueueCaptureRefresh();
                return;
            }

            // Moving a history card changes its badge, not its place in the current list.
            foreach (var slot in _items.Concat(_selectedCards))
            {
                var entry = slot.Entry;
                if (drop.MovedIds.Contains(entry.Id) && (entry.GroupId != targetId || entry.GroupColorIndex != color))
                    slot.Entry = entry with { GroupId = targetId, GroupColorIndex = color };
            }
        }
        catch (Exception error)
        {
            SetStatus((targetId == 0 ? "移至剪贴板失败。" : "更新项目分组失败。") + error.Message);
        }
    }

    internal void ApplyHistoryPromotion(ClipboardHistoryDrop result)
    {
        var (promoted, expired) = result;
        if (promoted.Count == 0 || _allowClose) return;
        CloseExpiredHistoryPreviews(expired);
        if (_loading || !SelectionMatchesQuery || VisibleGroupId is null)
            QueueCaptureRefresh();
        else
            foreach (var slot in _items.Concat(_selectedCards))
            {
                var entry = slot.Entry;
                if (promoted.TryGetValue(entry.Id, out var copiedAt))
                    slot.Entry = entry with { CopiedAt = copiedAt, IsInHistory = true };
            }
        if (expired.Count != 0) ExpiredHistoryContentQueued?.Invoke();
    }

}
