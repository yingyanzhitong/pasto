using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;

namespace Pasto.Windows;

internal sealed partial class PanelWindow
{
    internal event Action? AboutRequested;
    internal event Action? QuitRequested;
    internal event Action<int?>? CapturePauseRequested;
    internal event Action? CaptureResumeRequested;
    internal Func<bool>? IsCapturePaused { get; set; }

    private void BuildMoreMenu()
    {
        var menu = CreatePanelMenu("PanelMoreMenu");
        menu.PlacementTarget = MenuButton;
        menu.Placement = PlacementMode.Custom;
        menu.CustomPopupPlacementCallback = (popup, button, _) =>
        [
            new(new Point(button.Width - popup.Width, button.Height), PopupPrimaryAxis.Horizontal),
            new(new Point(button.Width - popup.Width, -popup.Height), PopupPrimaryAxis.Horizontal)
        ];
        menu.Items.Add(ActionItem("关于 Pasto", "M 8,1 A 7,7 0 1 1 7.99,1 M 8,7 L 8,11.5 M 8,4.5 L 8,5", () => AboutRequested?.Invoke()));
        AddDivider();
        menu.Items.Add(ActionItem("新文本项", "M 9,2 H 3 A 1,1 0 0 0 2,3 V 13 A 1,1 0 0 0 3,14 H 13 A 1,1 0 0 0 14,13 V 7 M 6,10 L 7,7 L 13,1 L 15,3 L 9,9 Z",
            OpenNewTextEditor, "Ctrl+N"));
        menu.Items.Add(ActionItem("设置…", "M 6,2 H 10 L 10.5,4.2 L 12.5,4 L 14.5,7.5 L 13,9 L 14,11 L 11.5,13.5 L 9.5,12.8 L 8,14 L 5.5,13.5 L 5,11.5 L 3,11 L 2,7.5 L 4,6 L 4,4 Z M 8,5.5 A 2.5,2.5 0 1 1 7.99,5.5",
            () => SettingsRequested?.Invoke(), "Ctrl+,"));
        AddDivider();
        var pause = ActionItem("暂停 Pasto", "M 8,1 A 7,7 0 1 1 7.99,1 M 6,5 V 11 M 10,5 V 11");
        var suspend = CreateMenuItem("暂停", "PanelMoreMenuItem");
        suspend.Click += (_, _) => CapturePauseRequested?.Invoke(null);
        pause.Items.Add(suspend);
        foreach (var minutes in new[] { 15, 30, 60, 180, 480 })
        {
            var item = CreateMenuItem(minutes < 60 ? $"暂停 {minutes}分钟" : $"暂停 {minutes / 60}小时", "PanelMoreMenuItem");
            item.Click += (_, _) => CapturePauseRequested?.Invoke(minutes);
            pause.Items.Add(item);
        }
        var resume = CreateMenuItem("继续 Pasto", "PanelMoreMenuItem");
        resume.Click += (_, _) => CaptureResumeRequested?.Invoke();
        pause.Items.Add(resume);
        menu.Items.Add(pause);
        menu.Items.Add(ActionItem("退出 Pasto", "M 2,2 H 14 V 14 H 2 Z M 5,5 L 11,11 M 11,5 L 5,11", () => QuitRequested?.Invoke()));

        menu.Opened += (_, _) => UpdatePauseItems();
        pause.SubmenuOpened += (_, _) => UpdatePauseItems();
        MenuButton.ContextMenu = menu;
        MenuButton.Click += (_, _) => menu.IsOpen = true;

        MenuItem ActionItem(string label, string geometry, Action? action = null, string shortcut = "")
        {
            var item = CreateMenuItem(label, "PanelMoreMenuItem");
            var icon = new Path
            {
                Data = Geometry.Parse(geometry), Stretch = Stretch.Uniform, StrokeThickness = 1.35,
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
                Width = 12, Height = 12
            };
            icon.SetResourceReference(Shape.StrokeProperty, "MenuText");
            item.Icon = icon;
            item.InputGestureText = shortcut;
            if (action is not null) item.Click += (_, _) => action();
            return item;
        }
        void AddDivider() => menu.Items.Add(new Separator { Style = (Style)FindResource("PanelGroupMenuDivider") });
        void UpdatePauseItems()
        {
            var paused = IsCapturePaused?.Invoke() == true;
            foreach (MenuItem item in pause.Items)
                item.Visibility = (ReferenceEquals(item, resume) == paused) ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
