using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using Material3.Avalonia.Controls.Primitives;

namespace Material3.Avalonia.Controls;

/// <summary>Displays the Material loading indicator made from animated dots.</summary>
public sealed class LoadingIndicator : Control
{
    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        AvaloniaProperty.Register<LoadingIndicator, IBrush?>(nameof(Foreground), Brushes.Black);

    private IndicatorAnimationClock? _animationClock;
    private int _frame;

    public IBrush? Foreground { get => GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }

    static LoadingIndicator()
    {
        AffectsRender<LoadingIndicator>(ForegroundProperty);
        IsVisibleProperty.Changed.AddClassHandler<LoadingIndicator>((control, _) => control.UpdateAnimation());
    }

    public LoadingIndicator()
    {
        AttachedToVisualTree += (_, _) => UpdateAnimation();
        DetachedFromVisualTree += (_, _) => StopAnimation();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var center = new Point(Bounds.Width / 2, Bounds.Height / 2);
        var radius = Math.Min(Bounds.Width, Bounds.Height) * 0.32;
        var dotRadius = Math.Max(1.5, radius * 0.16);
        for (var i = 0; i < 3; i++)
        {
            var phase = (_frame + i * 4) % 12;
            var distance = radius * (0.58 + 0.42 * Math.Sin(phase * Math.PI / 6));
            var x = center.X + Math.Cos(i * 2 * Math.PI / 3 - Math.PI / 2) * distance;
            var y = center.Y + Math.Sin(i * 2 * Math.PI / 3 - Math.PI / 2) * distance;
            var scale = 0.72 + 0.28 * Math.Sin(phase * Math.PI / 6);
            context.DrawEllipse(Foreground, null, new Point(x, y), dotRadius * scale, dotRadius * scale);
        }
    }

    private void UpdateAnimation()
    {
        if (!IsVisible || VisualRoot is null)
        {
            StopAnimation();
            return;
        }

        if (_animationClock is not null)
            return;
        _animationClock = IndicatorAnimationClock.For(Dispatcher);
        _animationClock.Subscribe(OnAnimationTick, loading: true);
    }

    private void StopAnimation()
    {
        if (_animationClock is not { } clock)
            return;
        _animationClock = null;
        clock.Unsubscribe(OnAnimationTick, loading: true);
    }

    private void OnAnimationTick(object? sender, EventArgs e)
    {
        if (!IsEffectivelyVisible)
            return;

        _frame = (_frame + 1) % 12;
        InvalidateVisual();
    }
}
