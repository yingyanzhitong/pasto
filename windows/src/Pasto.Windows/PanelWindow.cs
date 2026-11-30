using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Pasto.Core;

namespace Pasto.Windows;

internal enum CardUse { Copy, Paste, DirectPaste }

internal sealed partial class PanelWindow : Window
{
    internal const double DefaultPanelHeight = 324;
    internal const double MinimumPanelHeight = 244;
    internal const double MaximumPanelHeight = 404;
    private readonly KeySpline _panelRevealCurve = new(0.2, 0.8, 0.2, 1);
    private readonly KeySpline _panelDismissCurve = new(0.42, 0, 0.58, 1);
    private readonly TranslateTransform _panelSlide = new();
    private readonly ClipboardRepository _repository;
    private ObservableCollection<CardSlot> _items = [];
    private HashSet<long> _itemIds = [];
    private ClipboardPage? _appliedFirstPage;
    private ScrollViewer? _cardScroller;
    private readonly HorizontalWheelScroll _cardWheel = new();
    private readonly DispatcherTimer _statusTimer = new() { Interval = TimeSpan.FromSeconds(3) };
    private readonly DispatcherTimer _closedSearchTimer = new() { Interval = TimeSpan.FromSeconds(10) };
    private CancellationTokenSource? _queryCancellation;
    private DispatcherOperation? _searchUpdate;
    private DispatcherOperation? _captureRefresh;
    private bool _capturesChanged;
    private int _queryVersion;
    private int _pageStart;
    private readonly HashSet<Key> _heldQuickPasteKeys = [];
    private int _offset;
    private bool _hasMore;
    private bool _loading;
    private bool _composing;
    private bool _allowClose;
    private bool _dismissing;
    private bool _cardPasteOwnsMouseCapture;
    private bool _preparedFirstOpen;
    private readonly CancellationTokenSource _initialPreviewCancellation = new();
    internal Task InitialLayoutPreparation { get; private set; } = Task.CompletedTask;
    private (double From, double To, double DurationMs, KeySpline Curve, long RequestedAt, bool StartsHidden, long? Origin)? _slideMotion;
    private int _transition;
    private ClipboardSearchScope _appliedScope = new("", null, null);
    private ContextMenu? _cardMenu;
    private (double ScreenY, double Height, double RequestedHeight, bool ResumeMotion)? _panelResize;
    private (IntPtr Handle, double From, double To, long StartedAt, double Duration)? _panelHeightMotion;

    internal event Action<IReadOnlyList<ClipboardEntry>, CardUse, bool, int>? UseRequested;
    internal event Action? DismissRequested;
    internal event Action<IReadOnlyList<string>>? OpenTargetsRequested;
    internal event Action<IReadOnlyList<ClipboardEntry>>? StackRequested;
    internal event Action<double>? PanelHeightChanged;
    internal event Action? ExpiredHistoryContentQueued;
    internal double PreferredPanelHeight { get; set; } = DefaultPanelHeight;
    internal int HistoryDays { get; set; }

    public static readonly DependencyProperty CardSideProperty = DependencyProperty.Register(
        nameof(CardSide), typeof(double), typeof(PanelWindow), new PropertyMetadata(DefaultPanelHeight - 92));
    public static readonly DependencyProperty ShowLinkPreviewsProperty = DependencyProperty.Register(
        nameof(ShowLinkPreviews), typeof(bool), typeof(PanelWindow), new PropertyMetadata(true));

    public bool ShowLinkPreviews
    {
        get => (bool)GetValue(ShowLinkPreviewsProperty);
        set => SetValue(ShowLinkPreviewsProperty, value);
    }
    public double CardSide => (double)GetValue(CardSideProperty);
    internal event Action? SettingsRequested;
    private bool _preparingHiddenWindow;
    internal bool IsPanelOpen => IsVisible && !_dismissing && !_preparingHiddenWindow;
    internal bool IsPanelSlideActive => _slideMotion is not null;
    internal event Action<string, long>? OpenStageMeasured;

    internal PanelWindow(ClipboardRepository repository,
        Func<ClipboardSearchScope, int, int, CancellationToken, Task<ClipboardPage>>? readFirstPage = null,
        Func<IPreviewSpeechVoice>? createSpeechVoice = null)
    {
        _repository = repository;
        _readFirstPage = readFirstPage ?? repository.SearchAsync;
        PreviewSpeech = new PreviewSpeechSession(createSpeechVoice);
        Closed += (_, _) =>
        {
            PreviewSpeech.Dispose();
            PreviewTranslation.Dispose();
        };
        Title = "Pasto · Windows 开发版";
        Width = 1100;
        Height = DefaultPanelHeight;
        MinWidth = 320;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Topmost = true;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        UseLayoutRounding = true;
        BuildContent();
        RetrySearchButton.Click += async (_, _) => await RetryCurrentSearchAsync();
        RegisterPanelColors();
        InitializeCardPreview();
        PanelSurface.RenderTransform = _panelSlide;
        PreviewKeyDown += HandleKey;
        ConfigureShortcutHints();
        AddHandler(PreviewKeyUpEvent, new KeyEventHandler((_, args) =>
            _heldQuickPasteKeys.Remove(args.Key == Key.System ? args.SystemKey : args.Key)), handledEventsToo: true);
        Closing += HandleClosing;
        Deactivated += (_, _) =>
        {
            if (MenuButton.ContextMenu?.IsOpen != true && _cardMenu?.IsOpen != true &&
                _groupMenu?.IsOpen != true && _previewGroupMenu?.IsOpen != true && !_previewShareSession.IsShowing &&
                !SearchFilterPopup.IsOpen && !_previewContent.IsSelectionPopupOpen && !PreviewOwnsForeground() &&
                (CardPreviewBody.Content as FrameworkElement)?.ContextMenu?.IsOpen != true &&
                _draggedCards is null && _draggedTab is null && _cardRenameDialog is null) Dismiss();
        };
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible || _preparingHiddenWindow) return;
            HideNativeBackdrop();
            EndCardPasteMouseCapture();
            CancelSelectedCardPress();
            _dragStart = null;
            StopGroupKeyHook();
            CancelCardReveal();
            CancelWheelScroll();
            _groupWheel.Cancel();
            CancelSearchToolbarMotion();
            StopGroupReveal();
            StopPanelHeightMotion();
            DismissSearchSuggestions();
            CloseCardPreview();
            StopPanelSlide();
            _transition++;
            _dismissing = false;
            _panelSlide.Y = 0;
            PanelSurface.IsHitTestVisible = true;
            if (MenuButton.ContextMenu is { } menu) menu.IsOpen = false;
            if (_cardMenu is { } cardMenu) cardMenu.IsOpen = false;
            if (_groupMenu is { } groupMenu) groupMenu.IsOpen = false;
            SearchFilterPopup.IsOpen = false;
            if (HasDeletionConfirmation) DismissDeletion();
        };
        _statusTimer.Tick += (_, _) =>
        {
            _status.Visibility = Visibility.Collapsed;
            _statusTimer.Stop();
        };
        _closedSearchTimer.Tick += (_, _) =>
        {
            _closedSearchTimer.Stop();
            if (IsPanelOpen || _allowClose || !IsSearchActive) return;
            ClearSearchQuery(preserveHistory: false);
            SetSearchToolbarExpanded(false);
            _ = ReloadAsync();
        };
    }

    internal void OpenOnMonitor(IntPtr target)
    {
        var requestedAt = Stopwatch.GetTimestamp();
        var measure = OpenStageMeasured;
        void Mark(string stage) => measure?.Invoke(stage, Stopwatch.GetTimestamp());
        measure?.Invoke("request", requestedAt);
        _closedSearchTimer.Stop();
        _heldQuickPasteKeys.Clear();
        _suggestionSourceVersion++;
        var wasVisible = IsVisible;
        var wasDismissing = _dismissing;
        var start = _panelSlide.Y;
        _dismissing = false;
        PanelSurface.IsHitTestVisible = true;
        var handle = new WindowInteropHelper(this).EnsureHandle();
        SetPanelMousePassthrough(handle, false);
        Mark("handle");
        var revealHeight = FitToMonitor(handle, target).Height;
        Mark("fit");
        if (!wasVisible)
        {
            // Position the content before showing the layered window to avoid a flash.
            _panelSlide.Y = revealHeight;
            Show();
        }
        Mark("show");
        if (NativeMethods.GetForegroundWindow() != handle) Activate();
        Mark("activate");
        if (wasVisible && wasDismissing)
            Slide(start, 0, 150, _panelRevealCurve, requestedAt);
        else if (wasVisible && _slideMotion is { StartsHidden: true, Origin: null } pending)
        {
            // Reuse the pending reveal when a second request arrives before rendering.
            _panelSlide.Y = revealHeight;
            _slideMotion = pending with { From = revealHeight };
        }
        StartGroupKeyHook(handle);
        Mark("keyboard-hook");
        if (_searchToolbarExpanded) _search.Focus();
        else _cards.Focus();
        Mark("focus");
        if (!_preparedFirstOpen)
        {
            _ = EnsureGroupsAsync();
            _ = ReloadAsync();
        }
        _preparedFirstOpen = false;
        // Show and Activate can synchronously render the initially hidden window.
        // Arm the reveal after the open request has finished setting up the panel.
        if (!wasVisible && IsPanelOpen)
            Slide(revealHeight, 0, 150, _panelRevealCurve, requestedAt, startsHidden: true);
        if (_calibratedBackdropRequested) QueueNativeBackdrop();
        Mark("armed");
    }

    private Size FitToMonitor(IntPtr handle, IntPtr target, double? resizeHeight = null)
    {
        var monitor = NativeMethods.MonitorFromWindow(target, 2);
        var info = new NativeMethods.MonitorInfo { Size = Marshal.SizeOf<NativeMethods.MonitorInfo>() };
        if (NativeMethods.GetMonitorInfo(monitor, ref info))
        {
            // Move to the destination monitor first so GetDpiForWindow reflects its scale.
            if (NativeMethods.MonitorFromWindow(handle, 2) != monitor)
                NativeMethods.SetWindowPos(handle, IntPtr.Zero, info.Work.Left, info.Work.Top, 0, 0, 0x0001 | 0x0004 | 0x0010);
            var scale = NativeMethods.GetDpiForWindow(handle) / 96.0;
            _previewMonitorSize = new Size((info.Monitor.Right - info.Monitor.Left) / scale,
                (info.Monitor.Bottom - info.Monitor.Top) / scale);
            var width = info.Work.Right - info.Work.Left - (int)(16 * scale);
            var height = Math.Max(1, Math.Min(info.Work.Bottom - info.Work.Top - (int)(16 * scale),
                (int)Math.Round((resizeHeight ?? PreferredPanelHeight) * scale)));
            var left = info.Work.Left + (info.Work.Right - info.Work.Left - width) / 2;
            var top = info.Work.Bottom - height - (int)(8 * scale);
            if (!NativeMethods.GetWindowRect(handle, out var bounds) ||
                bounds.Left != left || bounds.Top != top || bounds.Right != left + width || bounds.Bottom != top + height)
                NativeMethods.SetWindowPos(handle, IntPtr.Zero, left, top, width, height, 0x0004 | 0x0010);
            return new Size(width / scale, height / scale);
        }
        return new Size(Width, Height);
    }

    internal void PrepareFirstOpen()
    {
        _preparedFirstOpen = true;
        InitialLayoutPreparation = PrepareFirstLayoutAsync();
        _ = EnsureGroupsAsync();
    }

    private async Task PrepareFirstLayoutAsync()
    {
        var token = _initialPreviewCancellation.Token;
        await ReloadAsync();
        var firstScreen = await Dispatcher.InvokeAsync(() =>
        {
            if (!_preparedFirstOpen || _allowClose) return Array.Empty<ClipboardEntry>();
            var handle = new WindowInteropHelper(this).EnsureHandle();
            var size = FitToMonitor(handle, NativeMethods.GetForegroundWindow());
            UpdatePanelLayout(size);
            PanelSurface.Measure(size);
            PanelSurface.Arrange(new Rect(size));
            PrepareHiddenWindow(handle, size.Height);
            QueueNativeBackdrop();
            var visibleCards = Math.Clamp((int)Math.Ceiling(_cards.ActualWidth / CardColumnStep()), 0, 16);
            return _items.Take(visibleCards).Select(slot => slot.Entry).ToArray();
        }, DispatcherPriority.Background);
        await FileCardPreview.PrepareSavedPreviewsAsync(firstScreen, token);
    }

    private void PrepareHiddenWindow(IntPtr handle, double height)
    {
        if (IsVisible || HwndSource.FromHwnd(handle)?.RootVisual is not null) return;
        var opacity = Opacity;
        var showActivated = ShowActivated;
        var hitTestVisible = PanelSurface.IsHitTestVisible;
        var offset = _panelSlide.Y;
        _preparingHiddenWindow = true;
        try
        {
            // EnsureHandle creates the HWND. WPF attaches the actual root on Show.
            // Warm that work while the window is transparent and accepts no input.
            ShowActivated = false;
            Opacity = 0;
            _panelSlide.Y = height;
            PanelSurface.IsHitTestVisible = false;
            SetPanelMousePassthrough(handle, true);
            Show();
        }
        finally
        {
            if (IsVisible) Hide();
            SetPanelMousePassthrough(handle, false);
            PanelSurface.IsHitTestVisible = hitTestVisible;
            _panelSlide.Y = offset;
            Opacity = opacity;
            ShowActivated = showActivated;
            _preparingHiddenWindow = false;
        }
    }

    internal void Dismiss()
    {
        if (!IsPanelOpen) return;
        var requestedAt = Stopwatch.GetTimestamp();
        if (!_calibratedBackdropRequested) HideNativeBackdrop();
        EndCardPasteMouseCapture();
        CancelSelectedCardPress();
        _dragStart = null;
        DismissSearchSuggestions();
        CancelCardReveal();
        CancelWheelScroll();
        _groupWheel.Cancel(keepVisibleOffset: true);
        StopGroupReveal();
        FinishPanelResize(animate: false);
        StopPanelHeightMotion();
        CloseDragPreview();
        _ = FinishActiveGroupEditAsync();
        _dismissing = true;
        RefreshShortcutHints();
        if (IsSearchActive) _closedSearchTimer.Start();
        _cardRenameDialog?.Close();
        SearchFilterPopup.IsOpen = false;
        CloseCardPreview();
        PanelSurface.IsHitTestVisible = false;
        SetPanelMousePassthrough(new WindowInteropHelper(this).Handle, true);
        if (_slideMotion is { StartsHidden: true, Origin: null })
            CompleteSlide(ActualHeight);
        else
            Slide(_panelSlide.Y, ActualHeight, 200, _panelDismissCurve, requestedAt);
    }

    private static void SetPanelMousePassthrough(IntPtr handle, bool passThrough)
    {
        const int extendedStyle = -20;
        const long transparent = 0x20;
        var style = NativeMethods.GetWindowLongPtr(handle, extendedStyle).ToInt64();
        var next = passThrough ? style | transparent : style & ~transparent;
        if (next != style) NativeMethods.SetWindowLongPtr(handle, extendedStyle, new IntPtr(next));
    }

    private void Slide(double from, double to, double durationMs, KeySpline curve, long requestedAt, bool startsHidden = false)
    {
        _transition++;
        if (Math.Abs(from - to) < 0.5)
        {
            CompleteSlide(to);
            return;
        }
        if (_slideMotion is null) CompositionTarget.Rendering += RenderPanelSlide;
        _slideMotion = (from, to, durationMs, curve, requestedAt, startsHidden, null);
        _panelSlide.Y = from;
    }

    private void RenderPanelSlide(object? sender, EventArgs args)
    {
        if (_slideMotion is not { } motion) return;
        var now = Stopwatch.GetTimestamp();
        // WPF can deliver several rendering-clock ticks together. Use actual elapsed
        // time so those callbacks do not advance through multiple visible positions.
        var origin = motion.Origin ?? PanelSlideOrigin(now, motion.RequestedAt);
        if (motion.Origin is null) _slideMotion = motion with { Origin = origin };
        var progress = Math.Clamp(Stopwatch.GetElapsedTime(origin, now).TotalMilliseconds / motion.DurationMs, 0, 1);
        if (progress >= 1) CompleteSlide(motion.To);
        else
        {
            _panelSlide.Y = motion.From + (motion.To - motion.From) * motion.Curve.GetSplineProgress(progress);
            FollowCalibratedBackdropSlide();
        }
    }

    // Prepare some movement on the first frame without spending the animation on cold layout.
    private static long PanelSlideOrigin(long firstFrame, long requestedAt) =>
        Math.Max(requestedAt, firstFrame - Stopwatch.Frequency / 60);

    private void CompleteSlide(double offset)
    {
        StopPanelSlide();
        if (_dismissing)
        {
            HideNativeBackdrop();
            Hide();
            return;
        }
        _panelSlide.Y = offset;
        FollowCalibratedBackdropSlide();
        QueueCardPreviewUpdate();
        QueueNativeBackdrop();
    }

    private void StopPanelSlide()
    {
        if (_slideMotion is null) return;
        _slideMotion = null;
        CompositionTarget.Rendering -= RenderPanelSlide;
    }

    internal void SetStatus(string message)
    {
        _status.Text = message;
        _status.Visibility = Visibility.Visible;
        _statusTimer.Stop();
        _statusTimer.Start();
    }

    internal void RefreshHistory()
    {
        if (IsVisible || _preparedFirstOpen) _ = ReloadAsync();
    }

    internal void CloseExpiredHistoryPreviews(IReadOnlyList<long> expired)
    {
        foreach (var id in expired)
        {
            if (_previewId == id) CloseCardPreview();
            if (_previewWindows.TryGetValue(id, out var preview)) preview.Close();
        }
    }

    internal void RefreshAfterHistoryExpiry(IReadOnlyList<long> expired)
    {
        if (expired.Count == 0 || _allowClose) return;
        CloseExpiredHistoryPreviews(expired);
        if (VisibleGroupId is null) QueueCaptureRefresh();
        else _suggestionSourceVersion++;
    }

    internal void ApplyHistoryClear(ClipboardHistoryClear result)
    {
        if (_allowClose || result.DeletedIds.Count == 0 && result.UnlistedIds.Count == 0) return;
        if (_previewId is long open && result.DeletedIds.Contains(open)) CloseCardPreview();
        foreach (var id in _previewWindows.Keys.ToArray())
            if (result.DeletedIds.Contains(id)) _previewWindows[id].Close();

        if (_loading || !SelectionMatchesQuery || VisibleGroupId is null)
        {
            QueueCaptureRefresh();
            return;
        }
        foreach (var slot in _items.Concat(_selectedCards))
        {
            var entry = slot.Entry;
            if (result.UnlistedIds.Contains(entry.Id) && entry.IsInHistory)
                slot.Entry = entry with { IsInHistory = false };
        }
        _suggestionSourceVersion++;
    }

    internal void CloseForExit()
    {
        _allowClose = true;
        EndCardPasteMouseCapture();
        CancelSelectedCardPress();
        _initialPreviewCancellation.Cancel();
        _initialPreviewCancellation.Dispose();
        StopGroupKeyHook();
        StopPanelSlide();
        StopPanelHeightMotion();
        DismissSearchSuggestions();
        CloseDragPreview();
        CloseCardPreview();
        CloseCardEditors();
        _statusTimer.Stop();
        _closedSearchTimer.Stop();
        _searchUpdate?.Abort();
        _captureRefresh?.Abort();
        CancelWheelScroll();
        _groupWheel.Cancel();
        _queryCancellation?.Cancel();
        _queryCancellation?.Dispose();
        Close();
    }

    private void BuildContent()
    {
        InitializeComponent();
        UpdateBackdropBrush();
        var cardAppearance = (CardAppearanceConverter)FindResource("CardAppearance");
        cardAppearance.ResolveGroupColor = GroupColor;
        cardAppearance.ResolveGroupMarkStroke = GroupMarkStroke;
        BuildGroups();
        GroupViewport.RenderTransform = _searchTabsMotion;
        SearchButton.RenderTransform = _searchButtonMotion;
        SearchToolbar.RenderTransform = _searchFieldMotion;
        SizeChanged += (_, args) =>
        {
            if (args.WidthChanged) UpdateToolbarLayout(args.NewSize.Width);
            if (args.HeightChanged) UpdateCardSide(args.NewSize.Height);
        };
        PanelResizeHandle.LostMouseCapture += (_, _) => FinishPanelResize();
        SearchButton.Click += (_, _) => FocusSearch();
        BuildMoreMenu();
        BuildSearchControls();
        BuildSearchSuggestions();
        BuildSearchEditHistory();
        _search.TextChanged += (_, _) =>
        {
            if (_applyingSearchEdit) return;
            ObserveSearchTextEdit();
            _suggestionDismissed = false;
            UpdateSearchControls();
            if (!_composing) QueueSearchUpdate();
            QueueSearchSuggestions();
        };
        _search.LostKeyboardFocus += (_, _) =>
        {
            DismissSearchSuggestions();
            if (!_composing) return;
            _composing = false;
            ObserveSearchTextEdit();
            _ = ReloadAsync();
        };
        TextCompositionManager.AddPreviewTextInputStartHandler(_search, (_, _) => _composing = true);
        TextCompositionManager.AddPreviewTextInputHandler(_search, (_, _) =>
        {
            if (!_composing) return;
            _composing = false;
            QueueSearchUpdate();
            QueueSearchSuggestions();
        });
        _cards.PreviewTextInput += (_, args) =>
        {
            if (!IsPanelOpen || !_cards.IsKeyboardFocusWithin || HasDeletionConfirmation ||
                _cardTitleEditor?.IsKeyboardFocusWithin == true ||
                string.IsNullOrWhiteSpace(args.Text) || args.Text.Any(char.IsControl)) return;
            var text = string.Join(' ', args.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries));
            FocusSearch();
            ApplySearchEdit(new(text, text.Length, 0, []), record: true, atomic: IsSearchActive);
            _suggestionDismissed = false;
            QueueSearchUpdate();
            QueueSearchSuggestions();
            args.Handled = true;
        };
        _cards.ItemsSource = _items;
        _cards.SelectionChanged += SyncCardSelection;
        BuildCardMenu();
        _cardPressTimer.Tick += (_, _) => CompleteSelectedCardPress();
        _cards.PreviewMouseLeftButtonDown += (_, args) =>
        {
            CancelCardReveal();
            CancelWheelScroll();
            var firstClick = _titleEditFromFirstClick;
            _titleEditFromFirstClick = null;
            _dragStart = null;
            CancelSelectedCardPress();
            if (!SelectionMatchesQuery) return;
            var container = ItemsControl.ContainerFromElement(_cards, args.OriginalSource as DependencyObject) as ListBoxItem;
            if (container?.DataContext is not CardSlot slot) return;
            var finishingTitleDoubleClick = args.ClickCount == 2 && ReferenceEquals(firstClick?.Slot, slot);
            if (_cardTitleEditor?.IsMouseOver == true && !finishingTitleDoubleClick) return;
            if (args.ClickCount == 2)
            {
                if (finishingTitleDoubleClick) firstClick?.Cancel();
                SelectCard(slot, ModifierKeys.None);
                container.Focus();
                // Keep this gesture's mouse-up routed to the panel even outside its bounds.
                if (UseRequested is not null && Mouse.Captured is null)
                    _cardPasteOwnsMouseCapture = Mouse.Capture(_cards, CaptureMode.SubTree);
                args.Handled = true;
                UseRequested?.Invoke([slot.Entry], CardUse.Paste, Shortcuts.UsesPlainText(Keyboard.Modifiers), 0);
                return;
            }
            var modifiers = Keyboard.Modifiers;
            var title = args.ClickCount == 1 && modifiers == ModifierKeys.None
                ? args.OriginalSource switch
                {
                    TextBlock { Name: "CardTitle" } label => label,
                    FrameworkContentElement { Parent: TextBlock { Name: "CardTitle" } label } => label,
                    _ => null
                }
                : null;
            if (title is null && modifiers == ModifierKeys.None && _selectedCards.Count > 1 && _selectedCards.Contains(slot))
                DeferSelectedCardPress(slot);
            else SelectCard(slot, modifiers);
            container.Focus();
            if (title is not null)
                BeginCardTitleEdit(slot.Entry, title, slot);
            else
                _dragStart = (container, args.GetPosition(this), null, slot);
            args.Handled = true;
        };
        _cards.AddHandler(PreviewMouseLeftButtonUpEvent,
            new MouseButtonEventHandler((_, _) => EndCardPasteMouseCapture()), handledEventsToo: true);
        _cards.LostMouseCapture += (_, _) =>
        {
            if (!ReferenceEquals(Mouse.Captured, _cards)) _cardPasteOwnsMouseCapture = false;
        };
        PreviewMouseMove += (_, args) =>
        {
            if (_dragStart?.Card is not null) StartInternalDrag(_cards, args);
        };
        ConfigureCardReordering();
        PreviewMouseLeftButtonUp += (_, _) => _dragStart = null;
        _cards.PreviewMouseWheel += (_, args) =>
        {
            args.Handled = ScrollCardsByWheel(-args.Delta);
        };
        SourceInitialized += (_, _) =>
        {
            HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)?.AddHook(HandleHorizontalWheel);
        };
        _cards.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, args) =>
        {
            var scroller = GetCardScroller();
            if (scroller is null || !ReferenceEquals(args.OriginalSource, scroller) && !ReferenceEquals(args.Source, scroller)) return;
            _cardWheel.Confirm(scroller, args.HorizontalOffset);
            if (args.HorizontalChange != 0) QueueCardPreviewUpdate();
            var prefetchDistance = Math.Max(300, args.ViewportWidth);
            if (args.HorizontalChange < 0 && args.HorizontalOffset <= prefetchDistance)
                _ = LoadPageAsync(earlier: true);
            else if (args.HorizontalChange > 0 && args.HorizontalOffset + args.ViewportWidth >= args.ExtentWidth - prefetchDistance)
                _ = LoadMoreAsync();
        }));
    }

    private ScrollViewer? GetCardScroller()
    {
        if (_cardScroller is { IsLoaded: true }) return _cardScroller;
        static ScrollViewer? FindScroller(DependencyObject visual)
        {
            for (var index = 0; index < VisualTreeHelper.GetChildrenCount(visual); index++)
            {
                var child = VisualTreeHelper.GetChild(visual, index);
                if ((child as ScrollViewer ?? FindScroller(child)) is { } found) return found;
            }
            return null;
        }
        return _cardScroller = FindScroller(_cards);
    }

    private void EndCardPasteMouseCapture()
    {
        if (!_cardPasteOwnsMouseCapture) return;
        _cardPasteOwnsMouseCapture = false;
        if (ReferenceEquals(Mouse.Captured, _cards)) _cards.ReleaseMouseCapture();
    }

    private IntPtr HandleHorizontalWheel(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int horizontalWheel = 0x020E;
        if (message != horizontalWheel || !IsPanelOpen) return IntPtr.Zero;
        var packed = lParam.ToInt64();
        var screenPoint = new Point(unchecked((short)packed), unchecked((short)(packed >> 16)));
        var delta = unchecked((short)(wParam.ToInt64() >> 16));
        if (GroupViewport.IsVisible && new Rect(GroupViewport.RenderSize).Contains(GroupViewport.PointFromScreen(screenPoint)))
            handled = ScrollGroupsByWheel(delta);
        else if (new Rect(_cards.RenderSize).Contains(_cards.PointFromScreen(screenPoint)))
            handled = ScrollCardsByWheel(delta);
        return IntPtr.Zero;
    }

    private bool ScrollCardsByWheel(int delta)
    {
        if (!IsPanelOpen || HasDeletionConfirmation || delta == 0 || GetCardScroller() is not { } scroller) return false;
        var lines = SystemParameters.WheelScrollLines;
        if (lines == 0 || scroller.ScrollableWidth <= 0) return false;
        CancelCardReveal();
        CloseCardPreview();
        var distance = lines < 0 ? scroller.ViewportWidth : lines * 48.0;
        _cardWheel.Queue(scroller, delta * distance / 120.0);
        return true;
    }

    private void CancelWheelScroll() => _cardWheel.Cancel(keepVisibleOffset: true);

    private void UpdatePanelLayout(Size size)
    {
        UpdateToolbarLayout(size.Width);
        UpdateCardSide(size.Height);
    }

    private void UpdateCardSide(double height) => SetValue(CardSideProperty, Math.Max(0, height - 92));

    private void UpdateToolbarLayout(double width)
    {
        if (_searchToolbarExpanded)
        {
            // Preserve space for a compact tab and the trailing menu on narrow monitors.
            SearchToolbar.Width = Math.Max(0, Math.Min(Math.Max(400, width * 0.25), width - 224));
            SearchToolbarSlot.Width = SearchToolbar.Width;
            Canvas.SetLeft(SearchButton, Math.Max(0, (SearchToolbar.Width - SearchButton.Width) / 2));
            SearchFilterChipViewport.MaxWidth = SearchToolbar.Width * 0.55;
            var side = (width - SearchToolbar.Width) / 2;
            HistoryToolbar.HorizontalAlignment = HorizontalAlignment.Left;
            HistoryToolbar.Margin = new Thickness(Math.Max(0, side - 16), 0, 0, 0);
            GroupViewport.MaxWidth = Math.Max(0, side - 83);
        }
        else
        {
            SearchToolbarSlot.Width = 67;
            SearchToolbar.Width = SearchButton.Width;
            Canvas.SetLeft(SearchButton, 0);
            HistoryToolbar.HorizontalAlignment = HorizontalAlignment.Center;
            HistoryToolbar.Margin = new Thickness();
            GroupViewport.MaxWidth = Math.Max(0, width - 187);
        }
    }

    private void StartPanelResize(object sender, MouseButtonEventArgs args)
    {
        if (!IsPanelOpen || HasDeletionConfirmation || _panelSlide.Y > 0.5) return;
        args.Handled = true;
        CancelCardReveal();
        CloseCardPreview();
        if (args.ClickCount == 2)
        {
            ApplyPanelHeight(DefaultPanelHeight);
            return;
        }
        if (PanelResizeHandle.CaptureMouse())
        {
            _panelResize = (PointToScreen(args.GetPosition(this)).Y, ActualHeight, ActualHeight, _panelHeightMotion is not null);
            if (!_calibratedBackdropRequested) HideNativeBackdrop();
            StopPanelHeightMotion();
        }
    }

    private void ResizePanel(object sender, MouseEventArgs args)
    {
        if (_panelResize is not { } drag) return;
        var handle = new WindowInteropHelper(this).Handle;
        var scale = NativeMethods.GetDpiForWindow(handle) / 96.0;
        var offset = (drag.ScreenY - PointToScreen(args.GetPosition(this)).Y) / scale;
        var requested = drag.Height + offset;
        _panelResize = (drag.ScreenY, drag.Height, requested, drag.ResumeMotion);
        FitToMonitor(handle, handle, RubberBandPanelHeight(requested));
        args.Handled = true;
    }

    private static double RubberBandPanelHeight(double requested)
    {
        var limit = Math.Clamp(requested, MinimumPanelHeight, MaximumPanelHeight);
        var excess = requested - limit;
        if (excess == 0) return requested;
        return limit + Math.Sign(excess) * Math.Round(Math.Sqrt(Math.Abs(excess)), MidpointRounding.AwayFromZero);
    }

    private void EndPanelResize(object sender, MouseButtonEventArgs args)
    {
        if (_panelResize is null) return;
        FinishPanelResize();
        args.Handled = true;
    }

    private void FinishPanelResize(bool animate = true)
    {
        if (_panelResize is not { } drag) return;
        _panelResize = null;
        PanelResizeHandle.ReleaseMouseCapture();
        if (Math.Abs(drag.RequestedHeight - drag.Height) >= 0.5)
            ApplyPanelHeight(Math.Clamp(drag.RequestedHeight, MinimumPanelHeight, MaximumPanelHeight), animate);
        else if (drag.ResumeMotion)
            ApplyPanelHeight(PreferredPanelHeight, animate);
        QueueNativeBackdrop();
    }

    private void ApplyPanelHeight(double height, bool animate = true)
    {
        var changed = Math.Abs(PreferredPanelHeight - height) >= 0.5;
        PreferredPanelHeight = height;
        var handle = new WindowInteropHelper(this).Handle;
        StopPanelHeightMotion();
        // WM_SIZE can be queued behind mouse-up, so take the latest native bounds.
        var dpi = NativeMethods.GetDpiForWindow(handle);
        var currentHeight = dpi > 0 && NativeMethods.GetWindowRect(handle, out var bounds)
            ? (bounds.Bottom - bounds.Top) * 96.0 / dpi : ActualHeight;
        var distance = Math.Abs(height - currentHeight);
        if (animate && IsPanelOpen && SystemParameters.ClientAreaAnimation && distance >= 0.5)
        {
            if (!_calibratedBackdropRequested) HideNativeBackdrop();
            _panelHeightMotion = (handle, currentHeight, height, Stopwatch.GetTimestamp(), PanelHeightMotionMilliseconds(distance));
            CompositionTarget.Rendering += AnimatePanelHeight;
        }
        else FitToMonitor(handle, handle);
        if (changed) PanelHeightChanged?.Invoke(height);
    }

    // Approximate AppKit's measured duration for height-only frame changes in this size range.
    private static double PanelHeightMotionMilliseconds(double distance) => 241 * Math.Log(1 + distance / 100);

    private void AnimatePanelHeight(object? sender, EventArgs args)
    {
        if (_panelHeightMotion is not { } motion) return;
        var progress = Math.Min(1, Stopwatch.GetElapsedTime(motion.StartedAt).TotalMilliseconds / motion.Duration);
        var eased = progress * progress * (3 - 2 * progress);
        FitToMonitor(motion.Handle, motion.Handle, motion.From + (motion.To - motion.From) * eased);
        if (progress >= 1)
        {
            StopPanelHeightMotion();
            QueueNativeBackdrop();
        }
    }

    private void StopPanelHeightMotion()
    {
        if (_panelHeightMotion is null) return;
        _panelHeightMotion = null;
        CompositionTarget.Rendering -= AnimatePanelHeight;
    }

    private void FocusSearch()
    {
        CancelCardReveal();
        CloseCardPreview();
        SetSearchToolbarExpanded(true);
        _search.Focus();
    }

    private void UpdateSearchControls() => ClearSearchButton.Visibility = IsSearchActive ? Visibility.Visible : Visibility.Collapsed;

    private void ResetSearch(bool keepOpen, bool selectHistory = false)
    {
        ClearSearchInput(keepOpen);
        if (selectHistory && _groupId is not null) SelectGroup(null);
        else _ = ReloadAsync();
    }

    private void ClearSearchInput(bool keepOpen)
    {
        ClearSearchQuery(preserveHistory: keepOpen);
        if (keepOpen) _search.Focus();
        else
        {
            SetSearchToolbarExpanded(false);
            _cards.Focus();
        }
    }

    private void ClearSearchQuery(bool preserveHistory = true)
    {
        ApplySearchEdit(new("", 0, 0, []), record: preserveHistory);
        if (!preserveHistory) _searchHistory.Clear();
    }

    private ContextMenu CreatePanelMenu(string styleKey = "PanelMenu")
    {
        var menu = new ContextMenu { Style = (Style)FindResource(styleKey) };
        menu.Resources.MergedDictionaries.Add(Resources);
        return menu;
    }

    private MenuItem CreateMenuItem(string title, string styleKey = "PanelMenuItem") =>
        new() { Header = title, Style = (Style)FindResource(styleKey) };

    private void QueueSearchUpdate()
    {
        if (_searchUpdate is not null) return;
        _searchUpdate = Dispatcher.InvokeAsync(() =>
        {
            _searchUpdate = null;
            if (_composing) return;
            ObserveSearchTextEdit();
            _ = ReloadAsync();
        }, DispatcherPriority.Input);
    }

    private bool IsSearchActive => _search.Text.Length != 0 || _searchFilters is not null;
    private long? VisibleGroupId => IsSearchActive ? null : _groupId;
    private ClipboardSearchScope CurrentCardScope => new(_search.Text, VisibleGroupId, null, _searchFilters);

    private Task _reloadTask = Task.CompletedTask;

    private Task ReloadAsync(ClipboardCardLocation? location = null, double? revealOffset = null)
    {
        _capturesChanged = false;
        return _reloadTask = ReloadFirstPageAsync(location, revealOffset, captureRefresh: false);
    }

    private async Task ReloadFirstPageAsync(ClipboardCardLocation? location, double? revealOffset, bool captureRefresh)
    {
        RefreshShortcutHints();
        if (_deletingCards is not null && _deletingCards.Value.Scope != CurrentCardScope) DismissDeletion();
        if (!captureRefresh)
        {
            CancelCardReveal();
            CancelWheelScroll();
            if (!SelectionMatchesQuery) CloseCardPreview();
            else QueueCardPreviewUpdate();
            _searchUpdate?.Abort();
            _searchUpdate = null;
            _queryCancellation?.Cancel();
            _queryCancellation?.Dispose();
            _queryCancellation = new CancellationTokenSource();
            _queryVersion++;
            _pendingSelection = null;
        }
        var token = _queryCancellation?.Token ?? default;
        var version = _queryVersion;
        var colorVersion = _groupColorVersion;
        var scope = CurrentCardScope;
        BeginSearchRead(scope);
        _loading = true;
        try
        {
            const int pageSize = 60;
            var position = location;
            var scroller = GetCardScroller();
            var step = CardColumnStep();
            var offset = scroller?.HorizontalOffset ?? 0;
            var visibleIndex = _items.Count == 0 ? 0 : Math.Clamp((int)(offset / step), 0, _items.Count - 1);
            if (position is null && !IsSearchActive && (_pageStart > 0 || captureRefresh && visibleIndex >= pageSize) &&
                !_resetCollectionSelection && scope == _appliedScope && scroller is not null && _items.Count > 0)
            {
                revealOffset = visibleIndex * step + 4 - offset;
                position = await _repository.LocateCardInListAsync(_items[visibleIndex].Entry.Id, scope.GroupId, token);
            }
            var limit = captureRefresh ? Math.Clamp(_items.Count, pageSize, 180) : pageSize;
            var searchOffset = captureRefresh && IsSearchActive && (_pageStart > 0 || visibleIndex >= limit)
                ? Math.Max(0, (_pageStart + visibleIndex) / pageSize * pageSize - pageSize)
                : 0;
            var result = position?.Page ?? await _readFirstPage(scope, searchOffset, limit, token);
            if (version != _queryVersion || token.IsCancellationRequested || scope != CurrentCardScope ||
                captureRefresh && !IsPanelOpen && !_preparedFirstOpen) return;
            if (captureRefresh && !CanApplyCaptureRefresh)
            {
                _capturesChanged = true;
                return;
            }
            var start = position?.StartOffset ?? searchOffset;
            var complete = start == 0 && !result.HasMore;
            var queryChanged = scope != _appliedScope;
            var switchingGroup = !IsSearchActive && scope.GroupId != _appliedScope.GroupId;
            var resetSelection = _resetCollectionSelection || (!queryChanged && !IsSearchActive && _items.Count == 0);
            if (!resetSelection && !queryChanged && colorVersion == _groupColorVersion &&
                ReferenceEquals(result, _appliedFirstPage))
            {
                ShowSearchResults();
                return;
            }
            ClipboardSelectionUpdate? selectionUpdate = null;
            if (!resetSelection && (queryChanged || (!complete && _selectedCards.Any(slot =>
                    !result.Items.Any(item => item.Id == slot.Entry.Id)))))
            {
                var selectedIds = _selectedCards.Select(slot => slot.Entry.Id).ToArray();
                var previous = _hasMore || _pageStart > 0 ? null : _items.Select(slot => slot.Entry.Id).ToArray();
                var current = complete ? result.Items.Select(item => item.Id).ToArray() : null;
                selectionUpdate = previous is not null && current is not null
                    ? ClipboardSelectionUpdate.Compare(previous, current, selectedIds)
                    : await _repository.ReadSearchSelectionAsync(_appliedScope, scope, previous, current, selectedIds, token);
                if (version != _queryVersion || token.IsCancellationRequested || scope != CurrentCardScope) return;
                if (captureRefresh && (!CanApplyCaptureRefresh ||
                    !selectedIds.SequenceEqual(_selectedCards.Select(slot => slot.Entry.Id))))
                {
                    _capturesChanged = true;
                    return;
                }
                resetSelection = _resetCollectionSelection || selectionUpdate.SelectFirst;
            }
            _resetCollectionSelection = false;
            _appliedFirstPage = result;
            _appliedScope = scope;
            var cards = ResolveGroupColors(result.Items, colorVersion);
            if (resetSelection || queryChanged || start != _pageStart || !_items.Select(slot => slot.Entry).SequenceEqual(cards))
            {
                if (!captureRefresh) CloseCardPreview();
                var selected = resetSelection ? [] : SelectedEntries();
                var anchor = queryChanged ? null : _selectionAnchor?.Entry.Id;
                var restoreCardFocus = _cards.IsKeyboardFocusWithin;
                var viewportOffset = scroller?.HorizontalOffset ?? 0;
                if (captureRefresh || switchingGroup)
                {
                    var replace = switchingGroup && !_items.Select(slot => slot.Entry.Id).SequenceEqual(cards.Select(card => card.Id));
                    ApplyCardPage(cards, start, replace, switchingGroup);
                }
                else if (position is not null || _pageStart > 0 || (_items.Count == 0 && result.Items.Count > 0))
                {
                    // Bind the initial or located page at once to avoid one notification per card.
                    _items = new ObservableCollection<CardSlot>(cards.Select(item => new CardSlot(item)));
                    _cards.ItemsSource = _items;
                }
                else
                {
                    var sharedCount = Math.Min(_items.Count, cards.Count);
                    for (var index = 0; index < sharedCount; index++) _items[index].Entry = cards[index];
                    while (_items.Count > cards.Count) _items.RemoveAt(_items.Count - 1);
                    for (var index = sharedCount; index < cards.Count; index++) _items.Add(new(cards[index]));
                }
                _itemIds = result.Items.Select(item => item.Id).ToHashSet();
                if (location is { } target)
                    SelectCard(_items[target.Index - start], ModifierKeys.None, newGesture: false);
                else RestoreCardSelection(selected, anchor, resetSelection, selectionUpdate?.RetainedPositions);
                if (captureRefresh && scroller is not null)
                    ShiftCardScrollAfterPrepend(scroller, viewportOffset, (_pageStart - start) * CardColumnStep());
                else if (position is { } visible) RevealLocatedCard(visible.Index - start, revealOffset);
                else if ((resetSelection || queryChanged || _pageStart > 0) && GetCardScroller() is { HorizontalOffset: > 0 } initialScroller)
                    initialScroller.ScrollToHorizontalOffset(0);
                if (restoreCardFocus && IsPanelOpen && !_cards.IsKeyboardFocusWithin) _cards.Focus();
            }
            SetCardPageStart(start);
            RefreshShortcutHints();
            _offset = start + result.Items.Count;
            _hasMore = result.HasMore;
            ShowSearchResults();
        }
        catch (OperationCanceledException) { }
        catch (Exception exception)
        {
            if (version != _queryVersion || token.IsCancellationRequested || scope != CurrentCardScope) return;
            if (IsSearchActive) ShowSearchReadFailure(scope);
            else SetStatus("读取失败。" + exception.Message);
        }
        finally
        {
            FinishCardLoad(version);
        }
    }

    private Task LoadMoreAsync() => LoadPageAsync(earlier: false);

    private const int CardPageBatchSize = 12;
    private CardPageProgress? _cardPageProgress;

    private sealed class CardPageProgress(int version, bool earlier)
    {
        private TaskCompletionSource? _waiting;
        internal int Version { get; } = version;
        internal bool Earlier { get; } = earlier;

        internal Task WaitForBatch() =>
            (_waiting ??= new(TaskCreationOptions.RunContinuationsAsynchronously)).Task;

        internal void PublishBatch()
        {
            var waiting = _waiting;
            _waiting = null;
            waiting?.SetResult();
        }
    }

    private Task LoadPageAsync(bool earlier)
    {
        if (_completeResultsVersion == _queryVersion && _completeResultsTask is { IsCompleted: false } pending) return pending;
        if (_loading) return _reloadTask.IsCompleted ? _loadingMoreTask : _reloadTask;
        if (!SelectionMatchesQuery || (earlier ? _pageStart == 0 : !_hasMore)) return Task.CompletedTask;
        var progress = _cardPageProgress = new CardPageProgress(_queryVersion, earlier);
        return _loadingMoreTask = earlier ? LoadEarlierPageAsync(progress) : LoadNextPageAsync(progress);
    }

    private async Task LoadEarlierPageAsync(CardPageProgress progress)
    {
        _loading = true;
        var version = progress.Version;
        var colorVersion = _groupColorVersion;
        var count = Math.Min(60, _pageStart);
        var start = _pageStart - count;
        try
        {
            var page = await _repository.SearchAsync(_appliedScope, start, count, _queryCancellation?.Token ?? default);
            if (version != _queryVersion || !SelectionMatchesQuery) return;
            if (page.Items.Count != count || page.Items.Any(item => _itemIds.Contains(item.Id)))
            {
                await ReloadAsync();
                return;
            }
            for (var end = page.Items.Count; end > 0;)
            {
                await Dispatcher.Yield(DispatcherPriority.Background);
                if (version != _queryVersion || !SelectionMatchesQuery) return;
                var first = Math.Max(0, end - CardPageBatchSize);
                var scroller = GetCardScroller();
                var offset = scroller?.HorizontalOffset ?? 0;
                var realizedSelection = false;
                // Publish the closest cards first while keeping the loaded range contiguous.
                for (var index = end - 1; index >= first; index--)
                {
                    var slot = new CardSlot(ResolveGroupColor(page.Items[index], colorVersion));
                    _itemIds.Add(slot.Entry.Id);
                    _items.Insert(0, slot);
                    realizedSelection |= AttachSelectedCard(slot);
                }
                SetCardPageStart(start + first);
                if (realizedSelection) ApplyVisibleCardSelection();
                if (scroller is not null)
                {
                    ShiftCardScrollAfterPrepend(scroller, offset, (end - first) * CardColumnStep());
                    // A resumed arrow must calculate its reveal from the adjusted viewport.
                    await Dispatcher.Yield(DispatcherPriority.Loaded);
                    if (version != _queryVersion || !SelectionMatchesQuery) return;
                }
                progress.PublishBatch();
                end = first;
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception error) { if (version == _queryVersion) SetStatus("加载失败。" + error.Message); }
        finally { FinishPageLoad(progress); }
    }

    private async Task LoadNextPageAsync(CardPageProgress progress)
    {
        _loading = true;
        var version = progress.Version;
        var colorVersion = _groupColorVersion;
        try
        {
            var result = await _repository.SearchAsync(_appliedScope, _offset, cancellationToken: _queryCancellation?.Token ?? default);
            foreach (var batch in result.Items.Chunk(CardPageBatchSize))
            {
                await Dispatcher.Yield(DispatcherPriority.Background);
                if (version != _queryVersion || !SelectionMatchesQuery) return;
                var previousCount = _items.Count;
                var realizedSelection = false;
                foreach (var item in batch)
                {
                    if (!_itemIds.Add(item.Id)) continue;
                    var slot = new CardSlot(ResolveGroupColor(item, colorVersion));
                    _items.Add(slot);
                    realizedSelection |= AttachSelectedCard(slot);
                }
                if (realizedSelection) ApplyVisibleCardSelection();
                if (_items.Count > previousCount) progress.PublishBatch();
            }
            if (version != _queryVersion || !SelectionMatchesQuery) return;
            _offset += result.Items.Count;
            _hasMore = result.HasMore;
        }
        catch (OperationCanceledException) { }
        catch (Exception exception) { if (version == _queryVersion) SetStatus("加载失败。" + exception.Message); }
        finally { FinishPageLoad(progress); }
    }

    private void FinishPageLoad(CardPageProgress progress)
    {
        if (ReferenceEquals(_cardPageProgress, progress)) _cardPageProgress = null;
        FinishCardLoad(progress.Version);
        progress.PublishBatch();
    }

    private void HandleKey(object sender, KeyEventArgs args)
    {
        if (_dismissing) { args.Handled = true; return; }
        var key = args.Key == Key.System ? args.SystemKey : args.Key;
        if (_heldQuickPasteKeys.Contains(key))
        {
            if (args.IsRepeat) { args.Handled = true; return; }
            _heldQuickPasteKeys.Remove(key);
        }
        if (SearchFilterPopup.IsOpen && HandleSearchFilterKey(args)) return;
        if (args.Key == Key.OemComma && Keyboard.Modifiers == ModifierKeys.Control &&
            !_composing && !HasDeletionConfirmation)
        {
            SettingsRequested?.Invoke();
            args.Handled = true;
            return;
        }
        if (_groupEditor?.IsKeyboardFocusWithin == true || _cardTitleEditor?.IsKeyboardFocusWithin == true ||
            _previewTitleEditor.IsEditing) return;
        if (HasDeletionConfirmation)
        {
            if (args.Key == Key.Escape || (_confirmingHistoryDeletion && args.Key == Key.Enter &&
                Keyboard.Modifiers == ModifierKeys.None)) { DismissDeletion(); args.Handled = true; }
            else if (_deletingCards is not null && args.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None)
            { _ = ConfirmDeletionAsync(); args.Handled = true; }
            else if (args.Key is not (Key.Tab or Key.Space or Key.Enter)) args.Handled = true;
            return;
        }
        if (_composing) return;
        if (HandleSearchSuggestionKey(args)) return;
        var modifiers = Keyboard.Modifiers;
        if (_search.IsKeyboardFocusWithin && ShortcutPreferences.IsSearchHistoryChord(key, modifiers))
        {
            MoveSearchHistory(redo: key == Key.Y || (modifiers & ModifierKeys.Shift) != 0);
            args.Handled = true;
            return;
        }
        var direction = CanCycleGroupsFromKeyboard ? GroupDirection(key, modifiers) : 0;
        if (direction != 0)
        { _ = CycleGroupAsync(direction); args.Handled = true; return; }
        var quickIndex = ShortcutPreferences.QuickIndex(key);
        var plainText = Shortcuts.UsesPlainText(modifiers);
        if (quickIndex >= 0 && Shortcuts.IsQuickPasteModifier(modifiers) && SelectionMatchesQuery)
        {
            args.Handled = true;
            if (args.IsRepeat) return;
            _heldQuickPasteKeys.Add(key);
            QuickPasteCard(quickIndex, plainText, KeyInterop.VirtualKeyFromKey(key));
            return;
        }
        if (args.Key == Key.Escape)
        {
            if (CardPreview.IsOpen) CloseCardPreview();
            else if (IsSearchActive) ResetSearch(keepOpen: false);
            else
            {
                DismissRequested?.Invoke();
                Dismiss();
            }
            args.Handled = true;
        }
        else if (args.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            if (_search.IsKeyboardFocusWithin) ToggleSearchFilters();
            else FocusSearch();
            args.Handled = true;
        }
        else if (key == Key.Space && modifiers == ModifierKeys.None && _cards.IsKeyboardFocusWithin)
        { _ = ToggleCardPreviewAsync(); args.Handled = true; }
        else if (key is Key.Delete or Key.Back && modifiers == ModifierKeys.None && _cards.IsKeyboardFocusWithin)
        { _ = RequestCardDeletionAsync(); args.Handled = true; }
        else if (key == Key.R && modifiers == ModifierKeys.Control && _cards.IsKeyboardFocusWithin)
        {
            if (CardPreview.IsOpen) _previewTitleEditor.Begin();
            else BeginSelectedCardRename();
            args.Handled = true;
        }
        else if (key == Key.E && modifiers == ModifierKeys.Control && (CardPreview.IsOpen || _cards.IsKeyboardFocusWithin))
        {
            if (!args.IsRepeat)
            {
                if (CardPreview.IsOpen) OpenCardEditor();
                else _ = OpenSelectedCardEditorsAsync();
            }
            args.Handled = true;
        }
        else if (key == Key.N && modifiers == ModifierKeys.Control)
        {
            if (!args.IsRepeat) OpenNewTextEditor();
            args.Handled = true;
        }
        else if (key == Key.G && modifiers == ModifierKeys.Control && _cards.IsKeyboardFocusWithin)
        { _ = LocateSelectedCardAsync(); args.Handled = true; }
        else if (key == Key.O && modifiers == ModifierKeys.Control && !_search.IsKeyboardFocusWithin)
        {
            if (!args.IsRepeat) _ = OpenSelectedCardsAsync();
            args.Handled = true;
        }
        else if (args.Key == Key.N && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) &&
            CreateGroupButton.Visibility == Visibility.Visible)
        { _ = CreateGroupAsync(); args.Handled = true; }
        else if (args.Key == Key.Down && _search.IsKeyboardFocusWithin)
        {
            if (SelectionMatchesQuery)
                SelectRelativeCard(PrimarySelectedCard is null ? 1 : 0, ModifierKeys.None);
            args.Handled = true;
        }
        else if (ShortcutPreferences.IsSelectAllChord(key, modifiers) && _cards.IsKeyboardFocusWithin)
        {
            if ((modifiers & ModifierKeys.Shift) != 0)
                DeselectAllCards();
            else BeginSelectAllCards();
            args.Handled = true;
        }
        else if (ShortcutPreferences.IsBoundaryChord(key, modifiers) && _cards.IsKeyboardFocusWithin)
        {
            _pendingSelection = SelectBoundaryCardAsync(key is Key.End or Key.Down, modifiers & ModifierKeys.Shift);
            _pendingSelectionGesture = _selectionGesture;
            args.Handled = true;
        }
        else if (ShortcutPreferences.IsRelativeChord(key, modifiers) && _cards.IsKeyboardFocusWithin)
        {
            SelectRelativeCard(key == Key.Right ? 1 : -1, modifiers);
            args.Handled = true;
        }
        else if (key == Key.Enter && (_cards.IsKeyboardFocusWithin || _search.IsKeyboardFocusWithin)
            && (modifiers == ModifierKeys.None || modifiers == Shortcuts.PlainText))
        { if (!args.IsRepeat) UseSelectedCard(CardUse.Paste, plainText); args.Handled = true; }
        else if (Shortcuts.IsCopyChord(key, modifiers) && _cards.IsKeyboardFocusWithin)
        { UseSelectedCard(CardUse.Copy, plainText: modifiers != ModifierKeys.Control); args.Handled = true; }
        else if (key == Key.V && modifiers == ModifierKeys.Control && _cards.IsKeyboardFocusWithin)
        { if (!args.IsRepeat) UseSelectedCard(CardUse.DirectPaste); args.Handled = true; }
    }

    private async Task<bool> CompletePendingSelectionAsync()
    {
        if (PendingCardSelection is { } selection)
        {
            var gesture = _selectionGesture;
            var query = _queryVersion;
            if (!await selection || gesture != _selectionGesture || query != _queryVersion ||
                !ReferenceEquals(selection, PendingCardSelection)) return false;
        }
        return IsPanelOpen && SelectionMatchesQuery;
    }

    private void QuickPasteCard(int index, bool plainText, int virtualKey)
    {
        var gesture = ++_selectionGesture;
        if (_pageStart > 0)
        {
            _ = PasteFromFirstPageAsync(index, plainText, virtualKey, gesture);
            return;
        }
        var first = _items.FirstOrDefault();
        if (first is null) return;
        if (index < _items.Count) UseRequested?.Invoke([_items[index].Entry], CardUse.Paste, plainText, virtualKey);
        if (_selectedCards.Count == 1 && ReferenceEquals(_selectedCards[0], first)) return;
        SelectCard(first, ModifierKeys.None, newGesture: false);
        // The panel may begin closing as soon as the shortcut is released.
        RevealCard(0, animated: false);
    }

    private async Task PasteFromFirstPageAsync(int index, bool plainText, int virtualKey, int gesture)
    {
        var version = _queryVersion;
        try
        {
            var page = await _repository.SearchAsync(_appliedScope, cancellationToken: _queryCancellation?.Token ?? default);
            if (version != _queryVersion || gesture != _selectionGesture || !IsPanelOpen || !SelectionMatchesQuery || page.Items.Count == 0)
                return;
            if (index < page.Items.Count) UseRequested?.Invoke([page.Items[index]], CardUse.Paste, plainText, virtualKey);
            // Bind the same first page used for dispatch so a later history promotion cannot change the selected identity.
            _resetCollectionSelection = true;
            await ReloadAsync(new ClipboardCardLocation(_appliedScope.GroupId, Index: 0, StartOffset: 0, Page: page));
        }
        catch (OperationCanceledException) { }
        catch (Exception error) { if (version == _queryVersion) SetStatus("读取失败。" + error.Message); }
    }

    private async void UseSelectedCard(CardUse use, bool plainText = false)
    {
        if (await CompletePendingSelectionAsync() && _selectedCards.Count > 0)
            UseRequested?.Invoke(SelectedEntries(), use, plainText, 0);
    }

    private bool SelectionMatchesQuery => _failedSearchScope is null && _search.Text == _appliedScope.Query && VisibleGroupId == _appliedScope.GroupId &&
        ReferenceEquals(_searchFilters, _appliedScope.Filters);

    private void FocusCard(int index, ModifierKeys modifiers, bool animated)
    {
        if (index < 0 || index >= _items.Count)
        {
            _cards.Focus();
            return;
        }
        SelectCard(_items[index], modifiers, newGesture: false);
        // The list owns the ordered selection. Focusing a ListBoxItem would run WPF's keyboard selection again.
        if (!_cards.IsKeyboardFocused) _cards.Focus();
        RevealCard(index, animated);
    }

    private void HandleClosing(object? sender, CancelEventArgs args)
    {
        if (_allowClose) return;
        args.Cancel = true;
        Dismiss();
    }

}

