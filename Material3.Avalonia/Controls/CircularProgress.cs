using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using Material3.Avalonia.Controls.Primitives;

namespace Material3.Avalonia.Controls;

/// <summary>Displays Material circular progress.</summary>
public sealed class CircularProgress : Control
{
    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<CircularProgress, double>(nameof(Value), 0,
            validate: value => double.IsFinite(value));

    public static readonly StyledProperty<double> MinimumProperty =
        AvaloniaProperty.Register<CircularProgress, double>(nameof(Minimum), 0);

    public static readonly StyledProperty<double> MaximumProperty =
        AvaloniaProperty.Register<CircularProgress, double>(nameof(Maximum), 100);

    public static readonly StyledProperty<bool> IsIndeterminateProperty =
        AvaloniaProperty.Register<CircularProgress, bool>(nameof(IsIndeterminate));

    public static readonly StyledProperty<IBrush?> IndicatorBrushProperty =
        AvaloniaProperty.Register<CircularProgress, IBrush?>(nameof(IndicatorBrush));

    public static readonly StyledProperty<IBrush?> TrackBrushProperty =
        AvaloniaProperty.Register<CircularProgress, IBrush?>(nameof(TrackBrush));

    public static readonly StyledProperty<double> StrokeThicknessProperty =
        AvaloniaProperty.Register<CircularProgress, double>(nameof(StrokeThickness), 4,
            validate: value => double.IsFinite(value) && value >= 0);

    private IndicatorAnimationClock? _animationClock;
    private double _rotation;
    private Pen? _trackPen;
    private Pen? _indicatorPen;
    private StreamGeometry? _arc;
    private double _arcRadius;
    private double _arcSweep;

    public double Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Minimum { get => GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public double Maximum { get => GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public bool IsIndeterminate { get => GetValue(IsIndeterminateProperty); set => SetValue(IsIndeterminateProperty, value); }
    public IBrush? IndicatorBrush { get => GetValue(IndicatorBrushProperty); set => SetValue(IndicatorBrushProperty, value); }
    public IBrush? TrackBrush { get => GetValue(TrackBrushProperty); set => SetValue(TrackBrushProperty, value); }
    public double StrokeThickness { get => GetValue(StrokeThicknessProperty); set => SetValue(StrokeThicknessProperty, value); }

    static CircularProgress()
    {
        AffectsRender<CircularProgress>(ValueProperty, MinimumProperty, MaximumProperty, IsIndeterminateProperty,
            IndicatorBrushProperty, TrackBrushProperty, StrokeThicknessProperty);
        IsIndeterminateProperty.Changed.AddClassHandler<CircularProgress>((control, _) => control.UpdateAnimation());
        IsVisibleProperty.Changed.AddClassHandler<CircularProgress>((control, _) => control.UpdateAnimation());
        TrackBrushProperty.Changed.AddClassHandler<CircularProgress>((control, _) => control._trackPen = null);
        IndicatorBrushProperty.Changed.AddClassHandler<CircularProgress>((control, _) => control._indicatorPen = null);
        StrokeThicknessProperty.Changed.AddClassHandler<CircularProgress>((control, _) =>
        {
            control._trackPen = null;
            control._indicatorPen = null;
        });
    }

    public CircularProgress()
    {
        AttachedToVisualTree += (_, _) => UpdateAnimation();
        DetachedFromVisualTree += (_, _) => StopAnimation();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var diameter = Math.Min(Bounds.Width, Bounds.Height) - StrokeThickness;
        if (diameter <= 0 || StrokeThickness <= 0) return;

        var center = new Point(Bounds.Width / 2, Bounds.Height / 2);
        var radius = diameter / 2;
        _trackPen ??= new Pen(TrackBrush, StrokeThickness, lineCap: PenLineCap.Round);
        context.DrawEllipse(null, _trackPen, center, radius, radius);

        var sweep = IsIndeterminate ? 90 : GetProgress() * 360;
        if (sweep <= 0) return;
        if (_arc is null || _arcRadius != radius || _arcSweep != sweep)
        {
            _arc = CreateArc(radius, sweep);
            _arcRadius = radius;
            _arcSweep = sweep;
        }

        _indicatorPen ??= new Pen(IndicatorBrush, StrokeThickness, lineCap: PenLineCap.Round);
        var rotation = IsIndeterminate ? Matrix.CreateRotation(_rotation * Math.PI / 180) : Matrix.Identity;
        using (context.PushTransform(rotation * Matrix.CreateTranslation(center.X, center.Y)))
            context.DrawGeometry(null, _indicatorPen, _arc);
    }

    private double GetProgress() => Maximum <= Minimum ? 0 : Math.Clamp((Value - Minimum) / (Maximum - Minimum), 0, 1);

    private static StreamGeometry CreateArc(double radius, double sweep)
    {
        var geometry = new StreamGeometry();
        using var path = geometry.Open();
        const double startAngle = -90;
        path.BeginFigure(PointOnCircle(radius, startAngle), false);
        var segments = Math.Max(2, (int)Math.Ceiling(sweep / 6));
        for (var i = 1; i <= segments; i++)
            path.LineTo(PointOnCircle(radius, startAngle + sweep * i / segments));
        path.EndFigure(false);
        return geometry;
    }

    private static Point PointOnCircle(double radius, double angle)
    {
        var radians = angle * Math.PI / 180;
        return new Point(Math.Cos(radians) * radius, Math.Sin(radians) * radius);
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

        _rotation = (_rotation + 6) % 360;
        InvalidateVisual();
    }
}
