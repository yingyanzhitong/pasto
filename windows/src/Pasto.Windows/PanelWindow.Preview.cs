using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed partial class PanelWindow
{
    private readonly Dictionary<long, CardEditorWindow> _textEditors = [];
    private readonly HashSet<CardEditorWindow> _newTextEditors = [];
    private readonly Dictionary<long, CardPreviewWindow> _previewWindows = [];
    private CardPreviewContent _previewContent = null!;
    private PreviewTitleEditor _previewTitleEditor = null!;
    private PreviewShareSession _previewShareSession = null!;
    private bool _openingSelectedEditors;
    private DispatcherOperation? _previewUpdate;
    private long? _previewId;
    private CardSlot? _menuPreviewCard;
    private CardSlot? PreviewCard => _menuPreviewCard ?? PrimarySelectedCard;
    private CardPreviewRequest? _pendingCardPreview;

    private sealed class CardPreviewRequest(long id)
    {
        internal long Id { get; } = id;
        internal bool ReadyToPlace { get; set; }
    }

    private bool _showPreviewsDuringCapture = true;
    internal bool ShowPreviewsDuringCapture
    {
        get => _showPreviewsDuringCapture;
        set
        {
            if (_showPreviewsDuringCapture == value) return;
            _showPreviewsDuringCapture = value;
            if (value) QueueNativeBackdrop();
            else HideNativeBackdrop();
        }
    }
    internal PreviewSpeechSession PreviewSpeech { get; }
    internal PreviewTranslationSession PreviewTranslation { get; } = new();
    internal Func<string, Task>? WritePreviewTextAsync { get; set; }
    internal event Action<string>? ImageTextCopyRequested;

    private void InitializeCardPreview()
    {
        _previewShareSession = new PreviewShareSession(this, _repository, SetStatus);
        _previewContent = CreateAnchoredPreviewContent();
        _previewTitleEditor = new PreviewTitleEditor(CardPreviewTitle, () => _cards.Focus());
        _previewTitleEditor.CommitRequested += (entry, title) => _ = SaveCardTitleAsync(entry, title);
        CardPreview.PlacementTarget = this;
        CardPreview.CustomPopupPlacementCallback = (popup, anchor, _) =>
        [
            new CustomPopupPlacement(new Point((anchor.Width - popup.Width) / 2, -popup.Height - 8), PopupPrimaryAxis.Horizontal),
            new CustomPopupPlacement(new Point((anchor.Width - popup.Width) / 2, anchor.Height + 8), PopupPrimaryAxis.Horizontal)
        ];
        CardPreview.Opened += (_, _) =>
        {
            // The popup owns a separate HWND. Keep it empty until its capture policy is applied.
            var affinityApplied = PresentationSource.FromVisual(CardPreviewSurface) is HwndSource source &&
                NativeMethods.SetWindowDisplayAffinity(source.Handle, ShowPreviewsDuringCapture ? 0u : 0x11u);
            if (!affinityApplied && !ShowPreviewsDuringCapture)
            {
                CloseCardPreview();
                SetStatus("无法隐藏屏幕共享中的预览。");
                return;
            }
            QueueCardPreviewUpdate();
        };
        CardPreview.Closed += (_, _) =>
        {
            if (!CardPreview.IsOpen) CloseCardPreview();
        };
        CloseCardPreviewButton.Click += (_, _) => ClosePreviewAndFocusCard();
        CardPreviewAction.Click += async (_, _) => await _previewContent.InvokeFooterActionAsync(
            ClosePreviewAndFocusCard, paths => RevealFilesRequested?.Invoke(paths));
        CloseCardPreviewButton.PreviewMouseLeftButtonDown += (_, _) => _previewTitleEditor.Cancel();
        EditCardPreviewButton.Click += (_, _) => OpenCardEditor();
        CardPreviewGroup.Click += (_, _) =>
        {
            if (PreviewCard is { } slot && slot.Entry.Id == _previewId)
                _ = ShowPreviewGroupsAsync(CardPreviewGroup, slot.Entry);
        };
        CardPreviewShare.Click += (_, _) =>
        {
            if (PreviewCard is { } slot && slot.Entry.Id == _previewId)
                _previewShareSession.Show(slot.Entry);
        };
        Point? pressPosition = null;
        CardPreviewHeader.MouseLeftButtonDown += (_, args) =>
        {
            if (_previewId is null || !CardPreviewHeader.CaptureMouse()) return;
            pressPosition = args.GetPosition(CardPreviewSurface);
            args.Handled = true;
        };
        CardPreviewHeader.MouseLeftButtonUp += (_, _) => CardPreviewHeader.ReleaseMouseCapture();
        CardPreviewHeader.LostMouseCapture += (_, _) => pressPosition = null;
        CardPreviewHeader.MouseMove += (_, args) =>
        {
            if (pressPosition is not { } start || args.LeftButton != MouseButtonState.Pressed) return;
            var cursor = args.GetPosition(CardPreviewSurface);
            if (Math.Abs(cursor.X - start.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(cursor.Y - start.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            CardPreviewHeader.ReleaseMouseCapture();
            args.Handled = true;
            DetachCardPreview(start, cursor);
        };
        CardPreviewSurface.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Escape)
            {
                args.Handled = true;
                if (!_previewContent.DismissSelectionPopup()) ClosePreviewAndFocusCard();
            }
            else if (args.Key == Key.R && Keyboard.Modifiers == ModifierKeys.Control && _previewTitleEditor.Begin())
                args.Handled = true;
            else if (args.Key == Key.E && Keyboard.Modifiers == ModifierKeys.Control)
            {
                args.Handled = true;
                if (!args.IsRepeat) OpenCardEditor();
            }
        };
    }

    private Size? _previewMonitorSize;
    internal Size? PreviewMonitorSize => _previewMonitorSize;
    internal event Action<IReadOnlyList<string>>? RevealFilesRequested;

    private CardPreviewContent CreateAnchoredPreviewContent() =>
        new(_repository, CardPreviewBody, CardPreviewFooter, CardPreviewAction, this,
            () => CardPreview.IsOpen, ResizeAnchoredPreview, CopyImageText, OpenPreviewTarget, _previewShareSession.ShowSelection);

    private void ResizeAnchoredPreview(Size size)
    {
        CardPreviewSurface.Width = size.Width;
        CardPreviewSurface.Height = size.Height;
    }

    private void CopyImageText(string text) => ImageTextCopyRequested?.Invoke(text);
    private void OpenPreviewTarget(string uri) => OpenTargetsRequested?.Invoke([uri]);

    private void OpenCardEditor()
    {
        if (!CardPreview.IsOpen || PreviewCard is not { } slot || slot.Entry.Id != _previewId ||
            !slot.Entry.CanEdit || PresentationSource.FromVisual(CardPreviewSurface)?.CompositionTarget is not { } target) return;
        var position = target.TransformFromDevice.Transform(CardPreviewSurface.PointToScreen(new Point()));
        ShowCardEditor(slot.Entry, new Rect(position, CardPreviewSurface.RenderSize), fromPreview: true);
    }

    private async Task OpenSelectedCardEditorsAsync(ClipboardEntry? menuEntry = null)
    {
        if (_openingSelectedEditors) return;
        _openingSelectedEditors = true;
        try
        {
            if (menuEntry is null && !await CompletePendingSelectionAsync()) return;
            var editable = menuEntry is { } clicked ? new[] { clicked } : SelectedEntries().Where(entry => entry.CanEdit).ToArray();
            if (editable.Length == 0)
            {
                System.Media.SystemSounds.Beep.Play();
                return;
            }
            var workArea = EditorWorkArea();
            for (var index = 0; index < editable.Length && !_allowClose; index++)
            {
                var entry = editable[index];
                var size = CardPreviewContent.SizeFor(entry.Kind, _previewMonitorSize);
                var depth = _textEditors.Count + _previewWindows.Count + (_previewWindows.ContainsKey(entry.Id) ? 0 : 1);
                var offset = depth * 30d;
                var left = Math.Clamp(workArea.Left + (workArea.Width - size.Width) / 2 + offset,
                    workArea.Left, Math.Max(workArea.Left, workArea.Right - size.Width));
                var top = Math.Clamp(workArea.Top + (workArea.Height - size.Height) / 2 + offset,
                    workArea.Top, Math.Max(workArea.Top, workArea.Bottom - size.Height));
                ShowCardEditor(entry, new Rect(new Point(left, top), size));
                if (index + 1 < editable.Length) await Dispatcher.Yield(DispatcherPriority.Background);
            }
        }
        finally { _openingSelectedEditors = false; }
    }

    private Rect EditorWorkArea()
    {
        if (PresentationSource.FromVisual(this) is not HwndSource { CompositionTarget: { } target } source)
            return SystemParameters.WorkArea;
        var monitor = NativeMethods.MonitorFromWindow(source.Handle, 2);
        var info = new NativeMethods.MonitorInfo { Size = Marshal.SizeOf<NativeMethods.MonitorInfo>() };
        if (!NativeMethods.GetMonitorInfo(monitor, ref info)) return SystemParameters.WorkArea;
        var transform = target.TransformFromDevice;
        return new Rect(transform.Transform(new Point(info.Work.Left, info.Work.Top)),
            transform.Transform(new Point(info.Work.Right, info.Work.Bottom)));
    }

    private void ShowCardEditor(ClipboardEntry entry, Rect placement, bool fromPreview = false)
    {
        if (_textEditors.TryGetValue(entry.Id, out var existing))
        {
            if (fromPreview) CloseCardPreview();
            existing.Activate();
            return;
        }
        _previewWindows.TryGetValue(entry.Id, out var preview);
        if (preview?.IsEditing == true)
        {
            if (fromPreview) CloseCardPreview();
            preview.Activate();
            return;
        }
        var editor = new CardEditorWindow(_repository, entry, (Style)FindResource("ToolbarButton"),
            () => ShowPreviewsDuringCapture, openLink: OpenPreviewTarget)
        {
            Left = placement.Left, Top = placement.Top, Width = placement.Width, Height = placement.Height
        };
        if (fromPreview) editor.EditorView.ShowInitialImage(CardPreviewBody.Content);
        if (!ShowPreviewsDuringCapture && !editor.ApplyCaptureVisibility(show: false))
        {
            editor.Close();
            SetStatus("无法隐藏屏幕共享中的编辑窗口。");
            return;
        }
        _textEditors.Add(entry.Id, editor);
        editor.Saved += RefreshHistory;
        editor.Closed += (_, _) => _textEditors.Remove(entry.Id);
        preview?.Close();
        if (fromPreview) CloseCardPreview();
        editor.Show();
    }

    internal void OpenNewTextEditor()
    {
        if (_allowClose) return;
        var editor = new CardEditorWindow(_repository, null, (Style)FindResource("ToolbarButton"),
            () => ShowPreviewsDuringCapture, () => _groupId);
        if (!ShowPreviewsDuringCapture && !editor.ApplyCaptureVisibility(show: false))
        {
            editor.Close();
            SetStatus("无法隐藏屏幕共享中的编辑窗口。");
            return;
        }
        _newTextEditors.Add(editor);
        editor.Saved += RefreshHistory;
        editor.Closed += (_, _) => _newTextEditors.Remove(editor);
        Dismiss();
        editor.Show();
    }

    internal void ShowStandaloneCardPreview(ClipboardEntry entry)
    {
        if (_previewWindows.TryGetValue(entry.Id, out var existing))
        {
            existing.Activate();
            return;
        }
        _ = EnsureGroupsAsync();
        CreateStandaloneCardPreview(entry)?.Show();
    }

    private CardPreviewWindow? CreateStandaloneCardPreview(ClipboardEntry entry)
    {
        var window = new CardPreviewWindow(this, _repository, entry, (Style)FindResource("ToolbarButton"),
            CardPreviewContent.SizeFor(entry.Kind, _previewMonitorSize), () => ShowPreviewsDuringCapture, CopyImageText, OpenPreviewTarget);
        window.ApplyPreviewAppearance(_darkPanel ? _darkPanelColors : null);
        window.Resources["PanelMenu"] = FindResource("PanelMenu");
        window.Resources["PanelMenuItem"] = FindResource("PanelMenuItem");
        if (!ShowPreviewsDuringCapture &&
            !NativeMethods.SetWindowDisplayAffinity(new WindowInteropHelper(window).EnsureHandle(), 0x11u))
        {
            window.Close();
            SetStatus("无法隐藏屏幕共享中的预览。");
            return null;
        }
        _previewWindows.Add(entry.Id, window);
        window.Closed += (_, _) => _previewWindows.Remove(entry.Id);
        window.Saved += RefreshHistory;
        window.RevealFilesRequested += paths => RevealFilesRequested?.Invoke(paths);
        window.RenameRequested += (entryToRename, title) => _ = SaveCardTitleAsync(entryToRename, title);
        window.GroupRequested += (button, current) => _ = ShowPreviewGroupsAsync(button, current);
        window.EditRequested += () =>
        {
            if (_textEditors.TryGetValue(entry.Id, out var existing)) existing.Activate();
            else window.BeginEditing();
        };
        return window;
    }

    private void DetachCardPreview(Point start, Point cursor)
    {
        if (!CardPreview.IsOpen || PreviewCard is not { } slot || slot.Entry.Id != _previewId ||
            PresentationSource.FromVisual(CardPreviewSurface)?.CompositionTarget is not { } target) return;
        var entry = slot.Entry;
        if (_previewWindows.TryGetValue(entry.Id, out var existing))
        {
            CloseCardPreview();
            existing.Activate();
            existing.DragFromAnchor();
            return;
        }
        var position = target.TransformFromDevice.Transform(CardPreviewSurface.PointToScreen(new Point())) + (cursor - start);
        var window = CreateStandaloneCardPreview(entry);
        if (window is null) return;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = position.X;
        window.Top = position.Y;
        window.TakeContent(_previewContent);
        _previewContent = CreateAnchoredPreviewContent();
        CloseCardPreview();
        window.Show();
        window.DragFromAnchor();
    }

    internal IEnumerable<IntPtr> PreviewWindowHandles =>
        _textEditors.Values.Cast<Window>().Concat(_newTextEditors).Concat(_previewWindows.Values)
            .Concat(_cardRenameDialog is { } dialog ? new Window[] { dialog } : [])
            .Select(window => new WindowInteropHelper(window).Handle)
            .Concat(_textEditors.Values.Select(editor => editor.EditorView.ColorPickerHandle)
                .Concat(_previewWindows.Values.Select(window => window.ColorPickerHandle)).Where(handle => handle != IntPtr.Zero));

    private void CloseCardEditors()
    {
        foreach (var editor in _textEditors.Values.ToArray()) editor.CloseForExit();
        foreach (var editor in _newTextEditors.ToArray()) editor.CloseForExit();
        foreach (var preview in _previewWindows.Values.ToArray()) preview.CloseForExit();
    }

    private void ClosePreviewAndFocusCard()
    {
        CloseCardPreview();
        if (!IsPanelOpen) return;
        Activate();
        if (PrimarySelectedCard is not null) _cards.Focus();
    }

    private async Task ToggleCardPreviewAsync(CardSlot? menuCard = null)
    {
        if (CardPreview.IsOpen)
        {
            CloseCardPreview();
            return;
        }
        if (!await CompletePendingSelectionAsync() || CardPreview.IsOpen ||
            (menuCard ?? PrimarySelectedCard) is not { } slot) return;
        _menuPreviewCard = menuCard;
        var id = slot.Entry.Id;
        if (PlaceCardPreview(slot))
        {
            _pendingCardPreview = null;
            CardPreview.IsOpen = true;
            return;
        }
        if (_pendingCardPreview?.Id == id) return;

        var request = new CardPreviewRequest(id);
        _pendingCardPreview = request;
        var loaded = await EnsureCardLoadedAsync(id);
        if (!ReferenceEquals(_pendingCardPreview, request)) return;
        var selected = PreviewCard;
        var index = selected?.Entry.Id == id ? _items.IndexOf(selected) : -1;
        if (!loaded || index < 0)
        {
            _pendingCardPreview = null;
            return;
        }
        request.ReadyToPlace = true;
        if (!IsRevealingCard(id)) RevealCard(index, animated: true);
        QueueCardPreviewUpdate();
    }

    private bool PlaceCardPreview(CardSlot slot)
    {
        if (_cards.ItemContainerGenerator.ContainerFromItem(slot) is not ListBoxItem card || !card.IsVisible ||
            card.ActualWidth <= 0 || GetCardScroller() is not { ViewportWidth: > 0 } scroller)
            return false;
        var left = card.TranslatePoint(new Point(), scroller).X;
        if (left + card.ActualWidth <= 0 || left >= scroller.ViewportWidth) return false;
        var size = (_previewId == slot.Entry.Id ? _previewContent.PreferredLongTextSize : null) ??
            CardPreviewContent.SizeFor(slot.Entry.Kind, _previewMonitorSize);
        ResizeAnchoredPreview(size);
        CardPreview.PlacementRectangle = card.TransformToAncestor(this).TransformBounds(new Rect(card.RenderSize));
        return true;
    }

    private bool PreviewOwnsForeground() => CardPreview.IsOpen &&
        PresentationSource.FromVisual(CardPreviewSurface) is HwndSource source &&
        NativeMethods.GetForegroundWindow() == source.Handle;

    private void UpdateCardPreviewSelection()
    {
        _menuPreviewCard = null;
        if (_pendingCardPreview is { } pending && PrimarySelectedCard?.Entry.Id != pending.Id)
            _pendingCardPreview = null;
        QueueCardPreviewUpdate();
    }

    private void QueueCardPreviewUpdate()
    {
        if ((!CardPreview.IsOpen && _pendingCardPreview is null) || _previewUpdate is not null) return;
        _previewUpdate = Dispatcher.InvokeAsync(() =>
        {
            _previewUpdate = null;
            if (!IsPanelOpen || !SelectionMatchesQuery || PreviewCard is not { } slot)
            {
                CloseCardPreview();
                return;
            }
            if (_pendingCardPreview is { } pending)
            {
                if (pending.Id != slot.Entry.Id)
                {
                    _pendingCardPreview = null;
                    return;
                }
                if (!pending.ReadyToPlace) return;
            }
            else if (!CardPreview.IsOpen) return;

            if (!PlaceCardPreview(slot))
            {
                if (!IsRevealingCard(slot.Entry.Id)) CloseCardPreview();
                return;
            }
            if (!CardPreview.IsOpen)
            {
                _pendingCardPreview = null;
                CardPreview.IsOpen = true;
                return;
            }
            if (_previewId != slot.Entry.Id) _ = LoadCardPreviewAsync(slot.Entry);
            else
            {
                _previewTitleEditor.SetEntry(slot.Entry);
                CardPreviewGroup.ShowGroup(GroupColor(slot.Entry.GroupColorIndex));
                CardPreviewShare.SetEntry(_repository, slot.Entry);
            }
        }, DispatcherPriority.Loaded);
    }

    internal void CloseCardPreview()
    {
        if (!CardPreview.IsOpen && _pendingCardPreview is null && _previewUpdate is null && _previewId is null) return;
        ResetCardPreview();
        CardPreview.IsOpen = false;
    }

    private void ResetCardPreview()
    {
        _previewUpdate?.Abort();
        _previewUpdate = null;
        _pendingCardPreview = null;
        _menuPreviewCard = null;
        _previewContent.Reset();
        _previewId = null;
        _previewTitleEditor.SetEntry(null);
        if (CardPreviewGroup.ContextMenu is { } menu) menu.IsOpen = false;
        CardPreviewGroup.ShowGroup(null);
        CardPreviewShare.SetEntry(null, null);
        _previewShareSession.Reset();
        EditCardPreviewButton.Visibility = Visibility.Hidden;
    }

    private Task LoadCardPreviewAsync(ClipboardEntry entry)
    {
        if (CardPreviewGroup.ContextMenu is { } menu) menu.IsOpen = false;
        if (_previewWindows.TryGetValue(entry.Id, out var existing) && !existing.IsEditing)
            existing.Close();
        _previewId = entry.Id;
        _previewTitleEditor.SetEntry(entry);
        CardPreviewGroup.ShowGroup(GroupColor(entry.GroupColorIndex));
        CardPreviewShare.SetEntry(_repository, entry);
        EditCardPreviewButton.Visibility = Visibility.Visible;
        return _previewContent.LoadAsync(entry);
    }
}
