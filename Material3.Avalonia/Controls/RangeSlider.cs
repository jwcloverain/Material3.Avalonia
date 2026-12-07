using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Material3.Avalonia.Controls.Primitives;

namespace Material3.Avalonia.Controls;

/// <summary>A Material range slider with independently adjustable lower and upper values.</summary>
public sealed class RangeSlider : Control
{
    public static readonly StyledProperty<double> MinimumProperty =
        AvaloniaProperty.Register<RangeSlider, double>(nameof(Minimum), validate: double.IsFinite);

    public static readonly StyledProperty<double> MaximumProperty =
        AvaloniaProperty.Register<RangeSlider, double>(nameof(Maximum), 100, validate: double.IsFinite);

    public static readonly StyledProperty<double> LowerValueProperty =
        AvaloniaProperty.Register<RangeSlider, double>(nameof(LowerValue), 25, validate: double.IsFinite);

    public static readonly StyledProperty<double> UpperValueProperty =
        AvaloniaProperty.Register<RangeSlider, double>(nameof(UpperValue), 75, validate: double.IsFinite);

    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<RangeSlider, Orientation>(nameof(Orientation), Orientation.Horizontal);

    public static readonly StyledProperty<bool> IsDirectionReversedProperty =
        AvaloniaProperty.Register<RangeSlider, bool>(nameof(IsDirectionReversed));

    public static readonly StyledProperty<IBrush?> TrackBrushProperty =
        AvaloniaProperty.Register<RangeSlider, IBrush?>(nameof(TrackBrush));

    public static readonly StyledProperty<IBrush?> ActiveTrackBrushProperty =
        AvaloniaProperty.Register<RangeSlider, IBrush?>(nameof(ActiveTrackBrush));

    public static readonly StyledProperty<IBrush?> ThumbBrushProperty =
        AvaloniaProperty.Register<RangeSlider, IBrush?>(nameof(ThumbBrush));

    private const double TrackThickness = 4;
    private const double ThumbRadius = 10;
    private static double TrackInset => OperatingSystem.IsAndroid() ? 2 : ThumbRadius;

    private bool _dragging;
    private bool _draggingLower;

    public double Minimum { get => GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public double Maximum { get => GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public double LowerValue { get => GetValue(LowerValueProperty); set => SetValue(LowerValueProperty, value); }
    public double UpperValue { get => GetValue(UpperValueProperty); set => SetValue(UpperValueProperty, value); }
    public Orientation Orientation { get => GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }
    public bool IsDirectionReversed { get => GetValue(IsDirectionReversedProperty); set => SetValue(IsDirectionReversedProperty, value); }
    public IBrush? TrackBrush { get => GetValue(TrackBrushProperty); set => SetValue(TrackBrushProperty, value); }
    public IBrush? ActiveTrackBrush { get => GetValue(ActiveTrackBrushProperty); set => SetValue(ActiveTrackBrushProperty, value); }
    public IBrush? ThumbBrush { get => GetValue(ThumbBrushProperty); set => SetValue(ThumbBrushProperty, value); }

    static RangeSlider()
    {
        AffectsRender<RangeSlider>(TrackBrushProperty, ActiveTrackBrushProperty, ThumbBrushProperty,
            LowerValueProperty, UpperValueProperty, MinimumProperty, MaximumProperty,
            OrientationProperty, IsDirectionReversedProperty);
        MinimumProperty.Changed.AddClassHandler<RangeSlider>((slider, _) => slider.CoerceValues());
        MaximumProperty.Changed.AddClassHandler<RangeSlider>((slider, _) => slider.CoerceValues());
        LowerValueProperty.Changed.AddClassHandler<RangeSlider>((slider, _) => slider.CoerceValues());
        UpperValueProperty.Changed.AddClassHandler<RangeSlider>((slider, _) => slider.CoerceValues());
        OrientationProperty.Changed.AddClassHandler<RangeSlider>((slider, _) => slider.InvalidateMeasure());
        IsDirectionReversedProperty.Changed.AddClassHandler<RangeSlider>((slider, _) => slider.InvalidateVisual());
    }

    public RangeSlider()
    {
        Focusable = true;
        ClipToBounds = false;
        MinWidth = 48;
        MinHeight = 48;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        return Orientation == Orientation.Horizontal
            ? new Size(Math.Min(availableSize.Width, 240), 48)
            : new Size(48, Math.Min(availableSize.Height, 240));
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var horizontal = Orientation == Orientation.Horizontal;
        var length = Math.Max(0, (horizontal ? Bounds.Width : Bounds.Height) - TrackInset * 2);
        var start = TrackInset;
        var lowerPosition = ValueToPosition(LowerValue);
        var upperPosition = ValueToPosition(UpperValue);
        var activeStart = Math.Min(lowerPosition, upperPosition);
        var activeEnd = Math.Max(lowerPosition, upperPosition);
        var cross = (horizontal ? Bounds.Height : Bounds.Width) / 2;
        var trackBrush = TrackBrush;
        var activeBrush = ActiveTrackBrush;
        var thumbBrush = ThumbBrush;

        if (trackBrush is null || activeBrush is null || thumbBrush is null)
            return;

        if (OperatingSystem.IsAndroid())
        {
            var lowerPressed = _dragging && _draggingLower;
            var upperPressed = _dragging && !_draggingLower;
            var startPressed = lowerPosition <= upperPosition ? lowerPressed : upperPressed;
            var endPressed = lowerPosition <= upperPosition ? upperPressed : lowerPressed;
            var startGap = AndroidSliderTrack.ThumbGap + (startPressed ? 1 : 2);
            var endGap = AndroidSliderTrack.ThumbGap + (endPressed ? 1 : 2);
            AndroidSliderTrack.DrawSegment(context, trackBrush, start, activeStart - startGap,
                cross, horizontal, roundedStart: true, roundedEnd: false);
            AndroidSliderTrack.DrawSegment(context, activeBrush, activeStart + startGap, activeEnd - endGap,
                cross, horizontal, roundedStart: false, roundedEnd: false);
            AndroidSliderTrack.DrawSegment(context, trackBrush, activeEnd + endGap, start + length,
                cross, horizontal, roundedStart: false, roundedEnd: true);
            AndroidSliderTrack.DrawThumb(context, thumbBrush, lowerPosition, cross, horizontal, lowerPressed);
            AndroidSliderTrack.DrawThumb(context, thumbBrush, upperPosition, cross, horizontal, upperPressed);
            return;
        }

        if (horizontal)
        {
            context.DrawRectangle(trackBrush, null,
                new Rect(start, cross - TrackThickness / 2, length, TrackThickness), TrackThickness / 2, TrackThickness / 2);
            context.DrawRectangle(activeBrush, null,
                new Rect(activeStart, cross - TrackThickness / 2, activeEnd - activeStart, TrackThickness), TrackThickness / 2, TrackThickness / 2);
            DrawThumb(context, thumbBrush, new Point(lowerPosition, cross));
            DrawThumb(context, thumbBrush, new Point(upperPosition, cross));
        }
        else
        {
            context.DrawRectangle(trackBrush, null,
                new Rect(cross - TrackThickness / 2, start, TrackThickness, length), TrackThickness / 2, TrackThickness / 2);
            context.DrawRectangle(activeBrush, null,
                new Rect(cross - TrackThickness / 2, activeStart, TrackThickness, activeEnd - activeStart), TrackThickness / 2, TrackThickness / 2);
            DrawThumb(context, thumbBrush, new Point(cross, lowerPosition));
            DrawThumb(context, thumbBrush, new Point(cross, upperPosition));
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        Focus();
        var point = e.GetPosition(this);
        var coordinate = Orientation == Orientation.Horizontal ? point.X : point.Y;
        var lowerPosition = ValueToPosition(LowerValue);
        var upperPosition = ValueToPosition(UpperValue);
        _draggingLower = Math.Abs(coordinate - lowerPosition) <= Math.Abs(coordinate - upperPosition);
        _dragging = true;
        e.Pointer.Capture(this);
        UpdateValue(coordinate);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_dragging || e.Pointer.Captured != this)
            return;

        var point = e.GetPosition(this);
        UpdateValue(Orientation == Orientation.Horizontal ? point.X : point.Y);
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!_dragging)
            return;

        _dragging = false;
        e.Pointer.Capture(null);
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _dragging = false;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var delta = Math.Max((Maximum - Minimum) / 100, double.Epsilon);
        var increaseKey = Orientation == Orientation.Horizontal ? Key.Right : Key.Up;
        var decreaseKey = Orientation == Orientation.Horizontal ? Key.Left : Key.Down;
        if (IsDirectionReversed)
            (increaseKey, decreaseKey) = (decreaseKey, increaseKey);

        if (e.Key == increaseKey)
            AdjustActiveValue(delta);
        else if (e.Key == decreaseKey)
            AdjustActiveValue(-delta);
        else if (e.Key == Key.Home)
            SetActiveValue(Minimum);
        else if (e.Key == Key.End)
            SetActiveValue(Maximum);
        else
            return;

        e.Handled = true;
    }

    private void CoerceValues()
    {
        if (Maximum < Minimum)
            SetCurrentValue(MaximumProperty, Minimum);

        var lower = Math.Clamp(LowerValue, Minimum, Maximum);
        var upper = Math.Clamp(UpperValue, Minimum, Maximum);
        if (lower > upper)
        {
            if (LowerValue != lower)
                SetCurrentValue(LowerValueProperty, lower);
            if (lower > UpperValue)
                SetCurrentValue(UpperValueProperty, lower);
        }
        else if (upper < lower)
        {
            SetCurrentValue(LowerValueProperty, upper);
        }
        else
        {
            if (LowerValue != lower)
                SetCurrentValue(LowerValueProperty, lower);
            if (UpperValue != upper)
                SetCurrentValue(UpperValueProperty, upper);
        }

        InvalidateVisual();
    }

    private double GetFraction(double value) => Maximum <= Minimum
        ? 0
        : (IsDirectionReversed ? Maximum - value : value - Minimum) / (Maximum - Minimum);

    private double ValueToPosition(double value)
    {
        var length = Math.Max(0, (Orientation == Orientation.Horizontal ? Bounds.Width : Bounds.Height) - TrackInset * 2);
        var fraction = GetFraction(value);
        if (Orientation == Orientation.Vertical)
            fraction = 1 - fraction;
        return TrackInset + fraction * length;
    }

    private void UpdateValue(double coordinate)
    {
        var length = Math.Max(0, (Orientation == Orientation.Horizontal ? Bounds.Width : Bounds.Height) - TrackInset * 2);
        var fraction = length == 0 ? 0 : Math.Clamp((coordinate - TrackInset) / length, 0, 1);
        if (Orientation == Orientation.Vertical)
            fraction = 1 - fraction;
        var value = IsDirectionReversed
            ? Maximum - fraction * (Maximum - Minimum)
            : Minimum + fraction * (Maximum - Minimum);
        SetActiveValue(value);
    }

    private void AdjustActiveValue(double delta) => SetActiveValue((_draggingLower ? LowerValue : UpperValue) + delta);

    private void SetActiveValue(double value)
    {
        if (_draggingLower)
            SetCurrentValue(LowerValueProperty, Math.Clamp(value, Minimum, UpperValue));
        else
            SetCurrentValue(UpperValueProperty, Math.Clamp(value, LowerValue, Maximum));
    }

    private static void DrawThumb(DrawingContext context, IBrush brush, Point center)
    {
        context.DrawEllipse(brush, null, center, ThumbRadius, ThumbRadius);
    }
}
