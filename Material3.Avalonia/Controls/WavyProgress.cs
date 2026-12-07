using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using Material3.Avalonia.Controls.Primitives;

namespace Material3.Avalonia.Controls;

/// <summary>Displays a Material wavy progress indicator.</summary>
public sealed class WavyProgress : Control
{
    private const double Wavelength = 32;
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

    private IndicatorAnimationClock? _animationClock;
    private double _phase;
    private Pen? _trackPen;
    private Pen? _indicatorPen;
    private StreamGeometry? _track;
    private StreamGeometry? _indicator;
    private Size _waveSize;
    private double _waveAmplitude;
    private double _wavePhase;
    private double _indicatorEnd;
    private StreamGeometry? _animatedWave;
    private Size _animatedSize;
    private double _animatedAmplitude;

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
        TrackBrushProperty.Changed.AddClassHandler<WavyProgress>((control, _) => control._trackPen = null);
        IndicatorBrushProperty.Changed.AddClassHandler<WavyProgress>((control, _) => control._indicatorPen = null);
        StrokeThicknessProperty.Changed.AddClassHandler<WavyProgress>((control, _) =>
        {
            control._trackPen = null;
            control._indicatorPen = null;
        });
    }

    public WavyProgress()
    {
        AttachedToVisualTree += (_, _) => UpdateAnimation();
        DetachedFromVisualTree += (_, _) =>
        {
            StopAnimation();
            _track = null;
            _indicator = null;
            _animatedWave = null;
        };
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (Bounds.Width <= 0 || Bounds.Height <= 0 || StrokeThickness <= 0) return;

        var size = Bounds.Size;
        var centerY = size.Height / 2;
        var amplitude = Math.Max(1, (Bounds.Height - StrokeThickness) * 0.3);
        _trackPen ??= new Pen(TrackBrush, StrokeThickness, lineCap: PenLineCap.Round);
        _indicatorPen ??= new Pen(IndicatorBrush, StrokeThickness, lineCap: PenLineCap.Round);
        if (IsIndeterminate)
        {
            RenderAnimatedWave(context, size, amplitude);
            return;
        }
        _animatedWave = null;
        if (_track is null || _waveSize != size || _waveAmplitude != amplitude || _wavePhase != _phase)
        {
            _track = BuildWave(centerY, amplitude, size.Width, _phase);
            _indicator = null;
            _waveSize = size;
            _waveAmplitude = amplitude;
            _wavePhase = _phase;
        }
        context.DrawGeometry(null, _trackPen, _track);

        var progress = GetProgress();
        if (progress <= 0) return;
        var end = size.Width * progress;
        if (_indicator is null || _indicatorEnd != end)
        {
            _indicator = BuildWave(centerY, amplitude, end, _phase);
            _indicatorEnd = end;
        }
        using (context.PushClip(new Rect(size)))
            context.DrawGeometry(null, _indicatorPen, _indicator);
    }

    private void RenderAnimatedWave(DrawingContext context, Size size, double amplitude)
    {
        var cacheTrack = TrackBrush is ISolidColorBrush;
        var cacheIndicator = IndicatorBrush is ISolidColorBrush;
        if ((cacheTrack || cacheIndicator) &&
            (_animatedWave is null || _animatedSize != size || _animatedAmplitude != amplitude))
        {
            _animatedWave = BuildWave(size.Height / 2, amplitude, size.Width + Wavelength, 0);
            _animatedSize = size;
            _animatedAmplitude = amplitude;
            _track = _indicator = null;
        }

        var cycle = _phase / (2 * Math.PI);
        var transform = Matrix.CreateTranslation(-Wavelength * cycle, 0);
        if (cacheTrack)
        {
            using (context.PushClip(new Rect(size)))
            using (context.PushTransform(transform))
                context.DrawGeometry(null, _trackPen, _animatedWave!);
        }
        else if (TrackBrush is not null)
            context.DrawGeometry(null, _trackPen, BuildWave(size.Height / 2, amplitude, size.Width, _phase));

        var start = size.Width * cycle;
        var length = Math.Min(size.Width * 0.32, size.Width - start);
        using (context.PushClip(new Rect(size)))
        {
            if (cacheIndicator)
            {
                using (context.PushClip(new Rect(start, 0, length, size.Height)))
                using (context.PushTransform(transform))
                    context.DrawGeometry(null, _indicatorPen, _animatedWave!);
            }
            else if (IndicatorBrush is not null)
            {
                // A gradient or tile brush maps to the moving segment's own bounds.
                var path = BuildWave(size.Height / 2, amplitude, length, _phase, start);
                context.DrawGeometry(null, _indicatorPen, path);
            }
        }
    }

    private double GetProgress() => Maximum <= Minimum ? 0 : Math.Clamp((Value - Minimum) / (Maximum - Minimum), 0, 1);

    private static StreamGeometry BuildWave(double centerY, double amplitude, double width, double phase, double start = 0)
    {
        var geometry = new StreamGeometry();
        using var path = geometry.Open();
        path.BeginFigure(WavePoint(start), false);
        var steps = Math.Max(2, (int)Math.Ceiling(width / 3));
        for (var i = 1; i <= steps; i++)
        {
            path.LineTo(WavePoint(start + width * i / steps));
        }
        path.EndFigure(false);
        return geometry;

        Point WavePoint(double x) => new(x, centerY + Math.Sin(x / Wavelength * (2 * Math.PI) + phase) * amplitude);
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

        _phase = (_phase + 0.12) % (2 * Math.PI);
        InvalidateVisual();
    }
}
