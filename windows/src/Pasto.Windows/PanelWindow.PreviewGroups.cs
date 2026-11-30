using System.Windows;
using System.Windows.Controls;
using System.Windows.Shapes;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed partial class PanelWindow
{
    private ContextMenu? _previewGroupMenu;
    private readonly HashSet<long> _changingPreviewGroups = [];

    private async Task ShowPreviewGroupsAsync(PreviewGroupButton button, ClipboardEntry entry)
    {
        if (_changingPreviewGroups.Contains(entry.Id)) return;
        if (_groups.Count == 0 && _groupsLoad is { IsCompleted: false } pending) await pending;
        if (!button.IsVisible || (button == CardPreviewGroup && _previewId != entry.Id)) return;

        var menu = CreatePanelMenu();
        foreach (var group in _groups)
        {
            var option = CreateMenuItem(group.Name);
            option.Tag = group.Id;
            option.Icon = new Ellipse { Width = 12, Height = 12, Fill = GroupColor(group.ColorIndex) };
            option.IsChecked = entry.GroupId == group.Id;
            option.Click += (_, _) => _ = SetPreviewGroupAsync(entry, group.Id);
            menu.Items.Add(option);
        }
        if (menu.Items.Count > 0)
            menu.Items.Add(new Separator { Style = (Style)FindResource("PanelMenuDivider") });
        var add = CreateMenuItem("创建 Pasto...");
        add.IsEnabled = !_groupMutation && _groupEditor is null;
        add.Click += (_, _) => _ = SetPreviewGroupAsync(entry, null, create: true);
        menu.Items.Add(add);
        if (entry.GroupId is not null)
        {
            var remove = CreateMenuItem("取消固定");
            remove.Click += (_, _) => _ = SetPreviewGroupAsync(entry, null);
            menu.Items.Add(remove);
        }
        if (_previewGroupMenu is { } previous) previous.IsOpen = false;
        _previewGroupMenu = menu;
        menu.Closed += (_, _) =>
        {
            if (button.ContextMenu == menu) button.ContextMenu = null;
            if (_previewGroupMenu == menu) _previewGroupMenu = null;
        };
        button.OpenMenu(menu);
    }

    private async Task SetPreviewGroupAsync(ClipboardEntry entry, long? group, bool create = false)
    {
        var id = entry.Id;
        if ((create && (_groupMutation || _groupEditor is not null)) || !_changingPreviewGroups.Add(id)) return;
        if (create)
        {
            _groupMutation = true;
            _tabLayoutVersion++;
        }
        try
        {
            var colorVersion = _groupColorVersion;
            (long? GroupId, int? ColorIndex)? membership;
            if (create)
            {
                var (created, groups) = await _repository.CreateGroupAndReadGroupsAsync(id);
                membership = (created.Id, created.ColorIndex);
                _groups = groups;
                RenderGroupTabs();
            }
            else membership = await _repository.AssignGroupAndReadMembershipAsync(id, group);

            if (_allowClose) return;
            if (membership is not { } assigned)
            {
                if (_previewId == id) CloseCardPreview();
                if (_previewWindows.TryGetValue(id, out var deleted)) deleted.Close();
            }
            else
            {
                var current = ResolveGroupColor(entry with { GroupId = assigned.GroupId, GroupColorIndex = assigned.ColorIndex }, colorVersion);
                foreach (var slot in _items.Concat(_selectedCards))
                    if (slot.Entry.Id == id)
                        slot.Entry = slot.Entry with { GroupId = current.GroupId, GroupColorIndex = current.GroupColorIndex };
                if (_previewId == id) CardPreviewGroup.ShowGroup(GroupColor(current.GroupColorIndex));
                if (_previewWindows.TryGetValue(id, out var window)) window.UpdateGroup(current.GroupId, current.GroupColorIndex);
            }
            if (IsPanelOpen && (membership is null || _loading || PreviewGroupAffectsScope(entry.GroupId, membership.Value.GroupId)))
                QueueCaptureRefresh();
        }
        catch (Exception error) { SetStatus("更新项目分组失败。" + error.Message); }
        finally
        {
            if (create) _groupMutation = false;
            _changingPreviewGroups.Remove(id);
        }
    }

    private bool PreviewGroupAffectsScope(long? previous, long? current)
    {
        if (previous == current) return false;
        if (VisibleGroupId is long visible) return visible == previous || visible == current;
        var filteredGroups = _searchFilters?.Groups;
        return filteredGroups is { Count: > 0 } &&
            (previous is long from && filteredGroups.Contains(from)) != (current is long to && filteredGroups.Contains(to));
    }
}
