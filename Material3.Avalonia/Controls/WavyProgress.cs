using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Material3.Avalonia.Controls;

/// <summary>Displays a Material wavy progress indicator.</summary>
public sealed class WavyProgress : Control
{
    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<WavyProgress, double>(nameof(Value), 0,
            validate: value => double.IsFinite(value));

    public static readonly StyledProperty<double> MinimumProperty =
        AvaloniaProperty.Register<WavyProgress, double>(nameof(Minimum), 0);

    public static readonly StyledProperty<double> MaximumProperty =
        AvaloniaProperty.Register<WavyProgress, double>(nameof(Maximum), 100);

    public static readonly StyledProperty<bool> IsIndeterminateProperty =
        AvaloniaProperty.Register<WavyProgress, bool>(nameof(IsIndeterminate));

    public static readonly StyledProperty<IBrush?> IndicatorBrushProperty =
        AvaloniaProperty.Register<WavyProgress, IBrush?>(nameof(IndicatorBrush));

    public static readonly StyledProperty<IBrush?> TrackBrushProperty =
        AvaloniaProperty.Register<WavyProgress, IBrush?>(nameof(TrackBrush));

    public static readonly StyledProperty<double> StrokeThicknessProperty =
        AvaloniaProperty.Register<WavyProgress, double>(nameof(StrokeThickness), 4,
            validate: value => double.IsFinite(value) && value >= 0);

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private double _phase;

    public double Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Minimum { get => GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public double Maximum { get => GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public bool IsIndeterminate { get => GetValue(IsIndeterminateProperty); set => SetValue(IsIndeterminateProperty, value); }
    public IBrush? IndicatorBrush { get => GetValue(IndicatorBrushProperty); set => SetValue(IndicatorBrushProperty, value); }
    public IBrush? TrackBrush { get => GetValue(TrackBrushProperty); set => SetValue(TrackBrushProperty, value); }
    public double StrokeThickness { get => GetValue(StrokeThicknessProperty); set => SetValue(StrokeThicknessProperty, value); }

    static WavyProgress()
    {
        AffectsRender<WavyProgress>(ValueProperty, MinimumProperty, MaximumProperty, IsIndeterminateProperty,
            IndicatorBrushProperty, TrackBrushProperty, StrokeThicknessProperty);
        IsIndeterminateProperty.Changed.AddClassHandler<WavyProgress>((control, _) => control.UpdateAnimation());
        IsVisibleProperty.Changed.AddClassHandler<WavyProgress>((control, _) => control.UpdateAnimation());
    }

    public WavyProgress()
    {
        _timer.Tick += (_, _) =>
        {
            _phase += 0.12;
            InvalidateVisual();
        };
        AttachedToVisualTree += (_, _) => UpdateAnimation();
        DetachedFromVisualTree += (_, _) => _timer.Stop();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (Bounds.Width <= 0 || Bounds.Height <= 0 || StrokeThickness <= 0) return;

        var centerY = Bounds.Height / 2;
        var amplitude = Math.Max(1, (Bounds.Height - StrokeThickness) * 0.3);
        var track = BuildWave(Bounds.Width, centerY, amplitude, 0, Bounds.Width);
        context.DrawGeometry(null, new Pen(TrackBrush, StrokeThickness, lineCap: PenLineCap.Round), track);

        var progress = IsIndeterminate ? 0.32 : GetProgress();
        var start = IsIndeterminate ? ((Bounds.Width * (_phase / (2 * Math.PI))) % Bounds.Width) : 0;
        var length = IsIndeterminate ? Bounds.Width * progress : Bounds.Width * progress;
        if (length <= 0) return;

        using (context.PushClip(new Rect(0, 0, Bounds.Width, Bounds.Height)))
        {
            var wave = BuildWave(Bounds.Width, centerY, amplitude, start, Math.Min(Bounds.Width, start + length));
            context.DrawGeometry(null, new Pen(IndicatorBrush, StrokeThickness, lineCap: PenLineCap.Round), wave);
        }
    }

    private double GetProgress() => Maximum <= Minimum ? 0 : Math.Clamp((Value - Minimum) / (Maximum - Minimum), 0, 1);

    private StreamGeometry BuildWave(double width, double centerY, double amplitude, double start, double end)
    {
        var geometry = new StreamGeometry();
        using var path = geometry.Open();
        path.BeginFigure(WavePoint(start, centerY, amplitude), false);
        var steps = Math.Max(2, (int)Math.Ceiling((end - start) / 3));
        for (var i = 1; i <= steps; i++)
        {
            var x = start + (end - start) * i / steps;
            path.LineTo(WavePoint(x, centerY, amplitude));
        }
        path.EndFigure(false);
        return geometry;
    }

    private Point WavePoint(double x, double centerY, double amplitude) =>
        new(x, centerY + Math.Sin((x / 32 * 2 * Math.PI) + _phase) * amplitude);

    private void UpdateAnimation()
    {
        if (IsIndeterminate && IsVisible && VisualRoot is not null) _timer.Start();
        else _timer.Stop();
    }
}
