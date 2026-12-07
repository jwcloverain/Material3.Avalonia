using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Presenters;
using Avalonia.Threading;
using Material3.Avalonia.Motion;
using Material3.Avalonia.Motion.Transitions;

namespace Material3.Avalonia.Controls;

public class M3ContentPage : ContentControl
{
    public static readonly StyledProperty<object?> TitleProperty = AvaloniaProperty.Register<M3ContentPage, object?>(nameof(Title));
    public object? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
}

public class M3NavigationPage : ContentControl
{
    private readonly Stack<M3ContentPage> _backStack = new();
    public bool CanGoBack => _backStack.Count > 0;
    public void Push(M3ContentPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        if (Content is M3ContentPage current) _backStack.Push(current);
        Content = page;
        UpdateNavigationState();
    }
    public bool GoBack()
    {
        if (!CanGoBack) return false;
        Content = _backStack.Pop();
        UpdateNavigationState();
        return true;
    }

    /// <summary>Releases the navigation history while keeping the current page.</summary>
    public void ClearBackStack()
    {
        _backStack.Clear();
        _backStack.TrimExcess();
        UpdateNavigationState();
    }

    private void UpdateNavigationState() => PseudoClasses.Set(":can-go-back", CanGoBack);
}

public class M3TabbedPage : M3TabControl
{
    protected override Type StyleKeyOverride => typeof(M3TabControl);
}

public class M3TransitioningContentControl : ContentControl
{
    public static readonly StyledProperty<bool> IsTransitionEnabledProperty =
        AvaloniaProperty.Register<M3TransitioningContentControl, bool>(nameof(IsTransitionEnabled), true);

    public bool IsTransitionEnabled
    {
        get => GetValue(IsTransitionEnabledProperty);
        set => SetValue(IsTransitionEnabledProperty, value);
    }

    private ContentPresenter? _presenter;
    private DispatcherOperation? _pendingFade;

    static M3TransitioningContentControl()
    {
        ContentProperty.Changed.AddClassHandler<M3TransitioningContentControl>((control, _) => control.AnimateContent());
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        CancelPendingFade();
        base.OnApplyTemplate(e);
        _presenter = e.NameScope.Find<ContentPresenter>("PART_Content");
        if (_presenter is not null && _presenter.Transitions is null)
        {
            _presenter.Transitions =
            [
                new SpringDoubleTransition
                {
                    Property = OpacityProperty,
                    Style = MotionStyle.Effects,
                    Speed = MotionSpeed.Fast
                }
            ];
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        CancelPendingFade();
        base.OnDetachedFromVisualTree(e);
    }

    private void AnimateContent()
    {
        var presenter = _presenter;
        if (presenter is null || VisualRoot is null || !IsTransitionEnabled || MotionSettings.ReduceMotion)
        {
            CancelPendingFade();
            return;
        }

        presenter.Opacity = 0;
        _pendingFade ??= Dispatcher.UIThread.InvokeAsync(() =>
        {
            _pendingFade = null;
            presenter.Opacity = 1;
        }, DispatcherPriority.Render);
    }

    private void CancelPendingFade()
    {
        _pendingFade?.Abort();
        _pendingFade = null;
        if (_presenter is not null)
            _presenter.Opacity = 1;
    }
}

public class ContentPage : M3ContentPage { }
public class NavigationPage : M3NavigationPage { }
public class TabbedPage : M3TabbedPage { }
public class TransitioningContentControl : M3TransitioningContentControl { }
