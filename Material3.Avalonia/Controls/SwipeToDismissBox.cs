using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Material3.Avalonia.Controls.Primitives;

namespace Material3.Avalonia.Controls;

public class M3SwipeToDismissBox : ContentControl
{
    public static readonly StyledProperty<bool> IsDismissEnabledProperty = AvaloniaProperty.Register<M3SwipeToDismissBox, bool>(nameof(IsDismissEnabled), true);
    public static readonly StyledProperty<double> DismissThresholdProperty =
        AvaloniaProperty.Register<M3SwipeToDismissBox, double>(nameof(DismissThreshold), OperatingSystem.IsAndroid() ? 56 : 96);
    public static readonly DirectProperty<M3SwipeToDismissBox, double> SwipeOffsetProperty =
        AvaloniaProperty.RegisterDirect<M3SwipeToDismissBox, double>(nameof(SwipeOffset), box => box.SwipeOffset);

    private double _swipeOffset;

    public bool IsDismissEnabled { get => GetValue(IsDismissEnabledProperty); set => SetValue(IsDismissEnabledProperty, value); }
    public double DismissThreshold { get => GetValue(DismissThresholdProperty); set => SetValue(DismissThresholdProperty, value); }
    /// <summary>Gets the horizontal translation of the content during an Android swipe.</summary>
    public double SwipeOffset { get => _swipeOffset; private set => SetAndRaise(SwipeOffsetProperty, ref _swipeOffset, value); }
    public event EventHandler<RoutedEventArgs>? Dismissed;

    public M3SwipeToDismissBox()
    {
        if (OperatingSystem.IsAndroid())
            SetCurrentValue(ClipToBoundsProperty, true);

        GestureRecognizers.Add(new DirectionalDragGestureRecognizer(
            (delta, type) => type == PointerType.Mouse || Math.Abs(delta.X) > Math.Abs(delta.Y),
            CompleteSwipe,
            _ => IsDismissEnabled && IsEffectivelyEnabled,
            OperatingSystem.IsAndroid() ? UpdateSwipe : null,
            () => SwipeOffset = 0));
    }

    private void CompleteSwipe(Vector delta, PointerType pointerType)
    {
        SwipeOffset = 0;
        var distance = pointerType == PointerType.Mouse
            ? Math.Max(Math.Abs(delta.X), Math.Abs(delta.Y))
            : Math.Abs(delta.X);
        if (IsDismissEnabled && IsEffectivelyEnabled && distance >= DismissThreshold)
            Dismissed?.Invoke(this, new RoutedEventArgs());
    }

    private void UpdateSwipe(Vector delta) => SwipeOffset = Math.Clamp(delta.X, -Bounds.Width, Bounds.Width);
}

public class SwipeToDismissBox : M3SwipeToDismissBox { }
