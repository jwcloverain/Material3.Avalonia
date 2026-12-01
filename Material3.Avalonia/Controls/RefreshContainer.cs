using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Material3.Avalonia.Controls;

/// <summary>Hosts content and raises a refresh request after a downward pull at the scroll origin.</summary>
public sealed class RefreshContainer : ContentControl
{
    public static readonly StyledProperty<bool> IsRefreshingProperty =
        AvaloniaProperty.Register<RefreshContainer, bool>(nameof(IsRefreshing));

    public static readonly StyledProperty<double> RefreshThresholdProperty =
        AvaloniaProperty.Register<RefreshContainer, double>(nameof(RefreshThreshold), 72,
            validate: value => double.IsFinite(value) && value > 0);

    public static readonly StyledProperty<double> PullDistanceProperty =
        AvaloniaProperty.Register<RefreshContainer, double>(nameof(PullDistance));

    public static readonly StyledProperty<bool> IsPullingProperty =
        AvaloniaProperty.Register<RefreshContainer, bool>(nameof(IsPulling));

    public static readonly StyledProperty<IBrush?> IndicatorBrushProperty =
        AvaloniaProperty.Register<RefreshContainer, IBrush?>(nameof(IndicatorBrush));

    private IPointer? _pointer;
    private Point _pressPoint;
    private ScrollViewer? _scrollViewer;

    public event EventHandler? RefreshRequested;

    public bool IsRefreshing { get => GetValue(IsRefreshingProperty); set => SetValue(IsRefreshingProperty, value); }
    public double RefreshThreshold { get => GetValue(RefreshThresholdProperty); set => SetValue(RefreshThresholdProperty, value); }
    public double PullDistance { get => GetValue(PullDistanceProperty); private set => SetValue(PullDistanceProperty, value); }
    public bool IsPulling { get => GetValue(IsPullingProperty); private set => SetValue(IsPullingProperty, value); }
    public IBrush? IndicatorBrush { get => GetValue(IndicatorBrushProperty); set => SetValue(IndicatorBrushProperty, value); }

    static RefreshContainer()
    {
        IsRefreshingProperty.Changed.AddClassHandler<RefreshContainer>((control, args) =>
        {
            control.Classes.Set("refreshing", args.GetNewValue<bool>());
            if (!args.GetNewValue<bool>())
                control.ResetPull();
        });
        PullDistanceProperty.Changed.AddClassHandler<RefreshContainer>((control, args) =>
        {
            var isPulling = args.GetNewValue<double>() > 0;
            control.IsPulling = isPulling;
            control.Classes.Set("pulling", isPulling);
        });
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (IsRefreshing || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        _scrollViewer = this.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();
        if (_scrollViewer is null || _scrollViewer.Offset.Y > 0)
            return;

        _pointer = e.Pointer;
        _pressPoint = e.GetPosition(this);
        _pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_pointer != e.Pointer || e.Pointer.Captured != this)
            return;

        var distance = Math.Max(0, e.GetPosition(this).Y - _pressPoint.Y);
        PullDistance = Math.Min(distance, RefreshThreshold * 1.5);
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_pointer != e.Pointer)
            return;

        var shouldRefresh = !IsRefreshing && PullDistance >= RefreshThreshold;
        _pointer.Capture(null);
        _pointer = null;
        _scrollViewer = null;

        if (shouldRefresh)
        {
            IsRefreshing = true;
            PullDistance = RefreshThreshold;
            RefreshRequested?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            ResetPull();
        }

        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _pointer = null;
        _scrollViewer = null;
        if (!IsRefreshing)
            ResetPull();
    }

    private void ResetPull() => PullDistance = 0;
}

/// <summary>Visual state presenter used by <see cref="RefreshContainer"/>.</summary>
public sealed class RefreshVisualizer : ContentControl
{
    public static readonly StyledProperty<double> PullProgressProperty =
        AvaloniaProperty.Register<RefreshVisualizer, double>(nameof(PullProgress));

    public static readonly StyledProperty<bool> IsRefreshingProperty =
        AvaloniaProperty.Register<RefreshVisualizer, bool>(nameof(IsRefreshing));

    public static readonly StyledProperty<bool> IsPullingProperty =
        AvaloniaProperty.Register<RefreshVisualizer, bool>(nameof(IsPulling));

    public static readonly StyledProperty<IBrush?> IndicatorBrushProperty =
        AvaloniaProperty.Register<RefreshVisualizer, IBrush?>(nameof(IndicatorBrush));

    static RefreshVisualizer()
    {
        IsRefreshingProperty.Changed.AddClassHandler<RefreshVisualizer>((control, args) =>
            control.Classes.Set("refreshing", args.GetNewValue<bool>()));
        IsPullingProperty.Changed.AddClassHandler<RefreshVisualizer>((control, args) =>
            control.Classes.Set("pulling", args.GetNewValue<bool>()));
    }

    public double PullProgress { get => GetValue(PullProgressProperty); set => SetValue(PullProgressProperty, value); }
    public bool IsRefreshing { get => GetValue(IsRefreshingProperty); set => SetValue(IsRefreshingProperty, value); }
    public bool IsPulling { get => GetValue(IsPullingProperty); set => SetValue(IsPullingProperty, value); }
    public IBrush? IndicatorBrush { get => GetValue(IndicatorBrushProperty); set => SetValue(IndicatorBrushProperty, value); }
}
