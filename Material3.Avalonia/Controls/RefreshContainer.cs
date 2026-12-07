using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using Material3.Avalonia.Controls.Primitives;

namespace Material3.Avalonia.Controls;

/// <summary>Hosts content and raises a refresh request after a downward pull at the scroll origin.</summary>
public sealed class RefreshContainer : ContentControl
{
    public static readonly StyledProperty<bool> IsRefreshingProperty =
        AvaloniaProperty.Register<RefreshContainer, bool>(nameof(IsRefreshing));

    public static readonly StyledProperty<double> RefreshThresholdProperty =
        AvaloniaProperty.Register<RefreshContainer, double>(nameof(RefreshThreshold), OperatingSystem.IsAndroid() ? 80 : 72,
            validate: value => double.IsFinite(value) && value > 0);

    public static readonly StyledProperty<double> PullDistanceProperty =
        AvaloniaProperty.Register<RefreshContainer, double>(nameof(PullDistance));

    public static readonly StyledProperty<bool> IsPullingProperty =
        AvaloniaProperty.Register<RefreshContainer, bool>(nameof(IsPulling));

    public static readonly StyledProperty<IBrush?> IndicatorBrushProperty =
        AvaloniaProperty.Register<RefreshContainer, IBrush?>(nameof(IndicatorBrush));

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
            var refreshing = args.GetNewValue<bool>();
            control.Classes.Set("refreshing", refreshing);
            control.PullDistance = refreshing ? control.RefreshThreshold : 0;
        });
        PullDistanceProperty.Changed.AddClassHandler<RefreshContainer>((control, args) =>
        {
            var isPulling = args.GetNewValue<double>() > 0;
            control.IsPulling = isPulling;
            control.Classes.Set("pulling", isPulling);
        });
    }

    public RefreshContainer()
    {
        GestureRecognizers.Add(new DirectionalDragGestureRecognizer(
            (delta, _) => delta.Y > Math.Abs(delta.X) && _scrollViewer?.Offset.Y == 0 && !IsRefreshing,
            (delta, _) => CompletePull(delta),
            CanStartPull,
            UpdatePull,
            ResetPull));
    }

    private bool CanStartPull(PointerPressedEventArgs e)
    {
        _scrollViewer = (e.Source as Visual)?.GetSelfAndVisualAncestors()
            .TakeWhile(visual => visual != this).OfType<ScrollViewer>().FirstOrDefault();
        return IsEffectivelyEnabled && !IsRefreshing && _scrollViewer?.Offset.Y == 0;
    }

    private void CompletePull(Vector delta)
    {
        var reachedThreshold = OperatingSystem.IsAndroid()
            ? delta.Y * .5 > RefreshThreshold
            : delta.Y >= RefreshThreshold;
        if (!IsRefreshing && reachedThreshold)
        {
            IsRefreshing = true;
            RefreshRequested?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            ResetPull();
        }
    }

    private void UpdatePull(Vector delta)
    {
        if (IsRefreshing)
            return;
        if (!OperatingSystem.IsAndroid())
        {
            PullDistance = Math.Clamp(delta.Y, 0, RefreshThreshold * 1.5);
            return;
        }

        // Compose applies resistance to the distance beyond its refresh threshold.
        var adjusted = Math.Max(0, delta.Y * .5);
        var tension = Math.Clamp(adjusted / RefreshThreshold - 1, 0, 2);
        PullDistance = Math.Min(adjusted, RefreshThreshold) +
            RefreshThreshold * (tension - tension * tension / 4);
    }

    private void ResetPull()
    {
        if (!IsRefreshing)
            PullDistance = 0;
    }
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
