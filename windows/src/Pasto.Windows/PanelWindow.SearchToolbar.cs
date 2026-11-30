using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Pasto.Windows;

internal sealed partial class PanelWindow
{
    private static readonly TimeSpan SearchToolbarMotionDuration = TimeSpan.FromMilliseconds(250);
    private readonly TranslateTransform _searchTabsMotion = new();
    private readonly TranslateTransform _searchButtonMotion = new();
    private readonly TranslateTransform _searchFieldMotion = new();
    private bool _searchToolbarExpanded;
    private int _searchMotionVersion;
    private (double TabsX, double? ButtonX, double FieldX, double FieldWidth)? _searchMotionStart;

    public static readonly DependencyProperty GroupTabTitleOpacityProperty = DependencyProperty.RegisterAttached(
        "GroupTabTitleOpacity", typeof(double), typeof(PanelWindow),
        new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.Inherits));

    public static double GetGroupTabTitleOpacity(DependencyObject element) =>
        (double)element.GetValue(GroupTabTitleOpacityProperty);

    public static void SetGroupTabTitleOpacity(DependencyObject element, double value) =>
        element.SetValue(GroupTabTitleOpacityProperty, value);

    private void SetSearchToolbarExpanded(bool expanded)
    {
        if (_searchToolbarExpanded == expanded) return;
        var animate = IsPanelOpen && GroupViewport.ActualWidth > 0 && SystemParameters.ClientAreaAnimation;
        var buttonOpacity = SearchButton.IsVisible ? SearchButton.Opacity : 0;
        var fieldOpacity = SearchToolbar.IsVisible ? SearchToolbar.Opacity : 0;
        var titleOpacity = GetGroupTabTitleOpacity(GroupViewport);
        var start = animate ? _searchMotionStart ?? (
            GroupViewport.TranslatePoint(new Point(), this).X,
            buttonOpacity > 0 ? SearchButton.TranslatePoint(new Point(), this).X : (double?)null,
            (fieldOpacity > 0 ? SearchToolbar : (FrameworkElement)SearchButton).TranslatePoint(new Point(), this).X,
            fieldOpacity > 0 ? SearchToolbar.ActualWidth : SearchButton.Width) : default;
        CancelSearchToolbarMotion();
        StopGroupReveal(keepVisibleOffset: true);
        _groupWheel.Cancel(keepVisibleOffset: true);

        _searchToolbarExpanded = expanded;
        SearchToolbar.IsHitTestVisible = _search.Focusable = expanded;
        SearchButton.IsHitTestVisible = SearchButton.Focusable = !expanded;
        SearchToolbar.Visibility = animate || expanded ? Visibility.Visible : Visibility.Collapsed;
        SearchButton.Visibility = animate || !expanded ? Visibility.Visible : Visibility.Collapsed;
        SearchToolbar.Opacity = animate ? fieldOpacity : expanded ? 1 : 0;
        SearchButton.Opacity = animate ? buttonOpacity : expanded ? 0 : 1;
        CreateGroupButton.Visibility = expanded ? Visibility.Collapsed : Visibility.Visible;

        SetCompactGroupTabs(GroupViewport, expanded);
        SetGroupTabTitleOpacity(GroupViewport, animate ? titleOpacity : expanded ? 0 : 1);
        GroupViewport.Margin = expanded ? new Thickness(15, 0, 0, 0) : new Thickness();
        UpdateToolbarLayout(ActualWidth);
        if (expanded) GroupViewport.ScrollToLeftEnd();
        else GroupTabs.Children.OfType<Button>().FirstOrDefault(Selector.GetIsSelected)?.BringIntoView();

        if (!animate) return;
        SearchToolbar.Width = start.FieldWidth;
        _searchMotionStart = start;
        CompositionTarget.Rendering += StartSearchTabsMotion;
    }

    private void StartSearchTabsMotion(object? sender, EventArgs args)
    {
        CompositionTarget.Rendering -= StartSearchTabsMotion;
        if (_searchMotionStart is not { } start) return;
        _searchMotionStart = null;
        AnimateSearchPosition(GroupViewport, _searchTabsMotion, start.TabsX);
        AnimateSearchPosition(SearchButton, _searchButtonMotion, start.ButtonX);
        AnimateSearchPosition(SearchToolbar, _searchFieldMotion, start.FieldX);
        var targetWidth = _searchToolbarExpanded ? SearchToolbarSlot.Width : SearchButton.Width;
        SearchToolbar.Width = targetWidth;
        SearchToolbar.BeginAnimation(WidthProperty, SearchToolbarMotion(start.FieldWidth, targetWidth));

        var fieldFade = SearchToolbarMotion(SearchToolbar.Opacity, _searchToolbarExpanded ? 1 : 0);
        var buttonFade = SearchToolbarMotion(SearchButton.Opacity, _searchToolbarExpanded ? 0 : 1);
        var tabMotion = SearchToolbarMotion(GetGroupTabTitleOpacity(GroupViewport), _searchToolbarExpanded ? 0 : 1);
        var version = _searchMotionVersion;
        fieldFade.Completed += (_, _) =>
        {
            if (_searchMotionVersion == version) CancelSearchToolbarMotion();
        };
        SearchToolbar.BeginAnimation(OpacityProperty, fieldFade);
        SearchButton.BeginAnimation(OpacityProperty, buttonFade);
        GroupViewport.BeginAnimation(GroupTabTitleOpacityProperty, tabMotion);
    }

    private void AnimateSearchPosition(UIElement element, TranslateTransform transform, double? start)
    {
        if (start is not double x) return;
        // Final layout is already available. The render transform preserves the visible position.
        var shift = x - element.TranslatePoint(new Point(), this).X;
        if (Math.Abs(shift) > 0.5)
            transform.BeginAnimation(TranslateTransform.XProperty, SearchToolbarMotion(shift, 0));
    }

    private void CancelSearchToolbarMotion()
    {
        _searchMotionVersion++;
        if (_searchMotionStart is not null)
        {
            CompositionTarget.Rendering -= StartSearchTabsMotion;
            _searchMotionStart = null;
        }
        _searchTabsMotion.BeginAnimation(TranslateTransform.XProperty, null);
        _searchButtonMotion.BeginAnimation(TranslateTransform.XProperty, null);
        _searchFieldMotion.BeginAnimation(TranslateTransform.XProperty, null);
        SearchToolbar.BeginAnimation(OpacityProperty, null);
        SearchToolbar.BeginAnimation(WidthProperty, null);
        SearchButton.BeginAnimation(OpacityProperty, null);
        GroupViewport.BeginAnimation(GroupTabTitleOpacityProperty, null);
        SetGroupTabTitleOpacity(GroupViewport, _searchToolbarExpanded ? 0 : 1);
        SearchToolbar.Visibility = _searchToolbarExpanded ? Visibility.Visible : Visibility.Collapsed;
        SearchButton.Visibility = _searchToolbarExpanded ? Visibility.Collapsed : Visibility.Visible;
        SearchToolbar.Opacity = _searchToolbarExpanded ? 1 : 0;
        SearchButton.Opacity = _searchToolbarExpanded ? 0 : 1;
        SearchToolbar.Width = _searchToolbarExpanded ? SearchToolbarSlot.Width : SearchButton.Width;
    }

    private static DoubleAnimationUsingKeyFrames SearchToolbarMotion(double from, double to)
    {
        var animation = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
        animation.KeyFrames.Add(new LinearDoubleKeyFrame(from, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        animation.KeyFrames.Add(new SplineDoubleKeyFrame(to, KeyTime.FromTimeSpan(SearchToolbarMotionDuration),
            new KeySpline(0, 0, 0.58, 1)));
        return animation;
    }
}
