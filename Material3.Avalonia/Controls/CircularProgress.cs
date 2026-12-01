using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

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

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private double _rotation;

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
    }

    public CircularProgress()
    {
        _timer.Tick += (_, _) =>
        {
            _rotation = (_rotation + 6) % 360;
            InvalidateVisual();
        };
        AttachedToVisualTree += (_, _) => UpdateAnimation();
        DetachedFromVisualTree += (_, _) => _timer.Stop();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var diameter = Math.Min(Bounds.Width, Bounds.Height) - StrokeThickness;
        if (diameter <= 0 || StrokeThickness <= 0) return;

        var center = new Point(Bounds.Width / 2, Bounds.Height / 2);
        var radius = diameter / 2;
        var trackPen = new Pen(TrackBrush, StrokeThickness, lineCap: PenLineCap.Round);
        var indicatorPen = new Pen(IndicatorBrush, StrokeThickness, lineCap: PenLineCap.Round);
        context.DrawEllipse(null, trackPen, center, radius, radius);

        var sweep = IsIndeterminate ? 90 : GetProgress() * 360;
        if (sweep <= 0) return;
        var start = IsIndeterminate ? _rotation - 90 : -90;
        context.DrawGeometry(null, indicatorPen, CreateArc(center, radius, start, sweep));
    }

    private double GetProgress() => Maximum <= Minimum ? 0 : Math.Clamp((Value - Minimum) / (Maximum - Minimum), 0, 1);

    private static StreamGeometry CreateArc(Point center, double radius, double startAngle, double sweep)
    {
        var geometry = new StreamGeometry();
        using var path = geometry.Open();
        var start = PointOnCircle(center, radius, startAngle);
        path.BeginFigure(start, false);
        var segments = Math.Max(2, (int)Math.Ceiling(sweep / 6));
        for (var i = 1; i <= segments; i++)
            path.LineTo(PointOnCircle(center, radius, startAngle + sweep * i / segments));
        path.EndFigure(false);
        return geometry;
    }

    private static Point PointOnCircle(Point center, double radius, double angle)
    {
        var radians = angle * Math.PI / 180;
        return new Point(center.X + Math.Cos(radians) * radius, center.Y + Math.Sin(radians) * radius);
    }

    private void UpdateAnimation()
    {
        if (IsIndeterminate && IsVisible && VisualRoot is not null) _timer.Start();
        else _timer.Stop();
    }
}
