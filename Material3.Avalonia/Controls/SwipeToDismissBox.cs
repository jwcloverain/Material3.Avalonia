using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Material3.Avalonia.Controls;

public class M3SwipeToDismissBox : ContentControl
{
    public static readonly StyledProperty<bool> IsDismissEnabledProperty = AvaloniaProperty.Register<M3SwipeToDismissBox, bool>(nameof(IsDismissEnabled), true);
    public static readonly StyledProperty<double> DismissThresholdProperty = AvaloniaProperty.Register<M3SwipeToDismissBox, double>(nameof(DismissThreshold), 96d);
    private Point? _pressedAt;

    public bool IsDismissEnabled { get => GetValue(IsDismissEnabledProperty); set => SetValue(IsDismissEnabledProperty, value); }
    public double DismissThreshold { get => GetValue(DismissThresholdProperty); set => SetValue(DismissThresholdProperty, value); }
    public event EventHandler<RoutedEventArgs>? Dismissed;

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (IsDismissEnabled && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _pressedAt = e.GetPosition(this);
            e.Pointer.Capture(this);
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_pressedAt is not { } start) return;
        _pressedAt = null;
        e.Pointer.Capture(null);
        var delta = e.GetPosition(this) - start;
        if (Math.Abs(delta.X) >= DismissThreshold || Math.Abs(delta.Y) >= DismissThreshold)
            Dismissed?.Invoke(this, new RoutedEventArgs());
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _pressedAt = null;
    }
}

public class SwipeToDismissBox : M3SwipeToDismissBox { }
