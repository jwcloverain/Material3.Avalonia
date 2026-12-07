using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using Material3.Avalonia.Controls.Primitives;

namespace Material3.Avalonia.Controls;

/// <summary>A Material linear progress indicator with determinate and indeterminate modes.</summary>
public sealed class M3LinearProgress : Control
{
    public static readonly StyledProperty<double> MinimumProperty =
        AvaloniaProperty.Register<M3LinearProgress, double>(nameof(Minimum), 0, validate: double.IsFinite);

    public static readonly StyledProperty<double> MaximumProperty =
        AvaloniaProperty.Register<M3LinearProgress, double>(nameof(Maximum), 100, validate: double.IsFinite);

    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<M3LinearProgress, double>(nameof(Value), validate: double.IsFinite);

    public static readonly StyledProperty<bool> IsIndeterminateProperty =
        AvaloniaProperty.Register<M3LinearProgress, bool>(nameof(IsIndeterminate));

    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<M3LinearProgress, Orientation>(nameof(Orientation), Orientation.Horizontal);

    public static readonly StyledProperty<IBrush?> TrackBrushProperty =
        AvaloniaProperty.Register<M3LinearProgress, IBrush?>(nameof(TrackBrush));

    public static readonly StyledProperty<IBrush?> IndicatorBrushProperty =
        AvaloniaProperty.Register<M3LinearProgress, IBrush?>(nameof(IndicatorBrush));

    private IndicatorAnimationClock? _animationClock;
    private double _phase;

    public double Minimum { get => GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public double Maximum { get => GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public double Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public bool IsIndeterminate { get => GetValue(IsIndeterminateProperty); set => SetValue(IsIndeterminateProperty, value); }
    public Orientation Orientation { get => GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }
    public IBrush? TrackBrush { get => GetValue(TrackBrushProperty); set => SetValue(TrackBrushProperty, value); }
    public IBrush? IndicatorBrush { get => GetValue(IndicatorBrushProperty); set => SetValue(IndicatorBrushProperty, value); }

    static M3LinearProgress()
    {
        AffectsRender<M3LinearProgress>(MinimumProperty, MaximumProperty, ValueProperty,
            IsIndeterminateProperty, OrientationProperty, TrackBrushProperty, IndicatorBrushProperty);
        IsIndeterminateProperty.Changed.AddClassHandler<M3LinearProgress>((bar, _) => bar.UpdateAnimation());
        IsVisibleProperty.Changed.AddClassHandler<M3LinearProgress>((bar, _) => bar.UpdateAnimation());
        OrientationProperty.Changed.AddClassHandler<M3LinearProgress>((bar, args) =>
        {
            bar.Classes.Set("vertical", args.GetNewValue<Orientation>() == Orientation.Vertical);
            bar.Classes.Set("horizontal", args.GetNewValue<Orientation>() == Orientation.Horizontal);
            bar.InvalidateMeasure();
        });
    }

    public M3LinearProgress()
    {
        MinWidth = 160;
        MinHeight = 4;
        Classes.Add("horizontal");
        AttachedToVisualTree += (_, _) => UpdateAnimation();
        DetachedFromVisualTree += (_, _) => StopAnimation();
    }

    protected override Size MeasureOverride(Size availableSize) => Orientation == Orientation.Horizontal
        ? new Size(Math.Min(availableSize.Width, 240), 4)
        : new Size(4, Math.Min(availableSize.Height, 240));

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (TrackBrush is null || IndicatorBrush is null || Bounds.Width <= 0 || Bounds.Height <= 0)
            return;

        var horizontal = Orientation == Orientation.Horizontal;
        var length = horizontal ? Bounds.Width : Bounds.Height;
        var thickness = horizontal ? Bounds.Height : Bounds.Width;
        var trackRect = horizontal
            ? new Rect(0, (Bounds.Height - thickness) / 2, length, thickness)
            : new Rect((Bounds.Width - thickness) / 2, 0, thickness, length);
        context.DrawRectangle(TrackBrush, null, trackRect, thickness / 2, thickness / 2);

        var progress = Maximum <= Minimum ? 0 : Math.Clamp((Value - Minimum) / (Maximum - Minimum), 0, 1);
        var indicatorLength = IsIndeterminate ? length * 0.32 : length * progress;
        var start = IsIndeterminate ? _phase * (length + indicatorLength) - indicatorLength : 0;
        var indicatorRect = horizontal
            ? new Rect(start, (Bounds.Height - thickness) / 2, indicatorLength, thickness)
            : new Rect((Bounds.Width - thickness) / 2, start, thickness, indicatorLength);
        using (context.PushClip(new Rect(Bounds.Size)))
            context.DrawRectangle(IndicatorBrush, null, indicatorRect, thickness / 2, thickness / 2);
    }

    private void UpdateAnimation()
    {
        if (!IsIndeterminate || !IsVisible || VisualRoot is null)
        {
            StopAnimation();
            return;
        }

        if (_animationClock is not null)
            return;
        _animationClock = IndicatorAnimationClock.For(Dispatcher);
        _animationClock.Subscribe(OnAnimationTick);
    }

    private void StopAnimation()
    {
        if (_animationClock is not { } clock)
            return;
        _animationClock = null;
        clock.Unsubscribe(OnAnimationTick);
    }

    private void OnAnimationTick(object? sender, EventArgs e)
    {
        if (!IsEffectivelyVisible)
            return;

        _phase = (_phase + 0.012) % 1;
        InvalidateVisual();
    }
}
