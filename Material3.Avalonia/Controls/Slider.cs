using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Input;
using Avalonia.Media;
using Material3.Avalonia.Controls.Primitives;

namespace Material3.Avalonia.Controls;

/// <summary>A Material 3 slider implemented with a native drawing and input surface.</summary>
[PseudoClasses(":pressed", ":pointerover")]
public sealed class M3Slider : Control
{
    public static readonly StyledProperty<double> MinimumProperty =
        AvaloniaProperty.Register<M3Slider, double>(nameof(Minimum), validate: double.IsFinite);

    public static readonly StyledProperty<double> MaximumProperty =
        AvaloniaProperty.Register<M3Slider, double>(nameof(Maximum), 100, validate: double.IsFinite);

    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<M3Slider, double>(nameof(Value), validate: double.IsFinite);

    public static readonly StyledProperty<double> SmallChangeProperty =
        AvaloniaProperty.Register<M3Slider, double>(nameof(SmallChange), 1,
            validate: value => double.IsFinite(value) && value > 0);

    public static readonly StyledProperty<double> LargeChangeProperty =
        AvaloniaProperty.Register<M3Slider, double>(nameof(LargeChange), 10,
            validate: value => double.IsFinite(value) && value > 0);

    public static readonly StyledProperty<double> TickFrequencyProperty =
        AvaloniaProperty.Register<M3Slider, double>(nameof(TickFrequency), 1,
            validate: value => double.IsFinite(value) && value > 0);

    public static readonly StyledProperty<bool> IsSnapToTickEnabledProperty =
        AvaloniaProperty.Register<M3Slider, bool>(nameof(IsSnapToTickEnabled));

    public static readonly StyledProperty<bool> IsDirectionReversedProperty =
        AvaloniaProperty.Register<M3Slider, bool>(nameof(IsDirectionReversed));

    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<M3Slider, Orientation>(nameof(Orientation), Orientation.Horizontal);

    public static readonly StyledProperty<IBrush?> TrackBrushProperty =
        AvaloniaProperty.Register<M3Slider, IBrush?>(nameof(TrackBrush));

    public static readonly StyledProperty<IBrush?> ActiveTrackBrushProperty =
        AvaloniaProperty.Register<M3Slider, IBrush?>(nameof(ActiveTrackBrush));

    public static readonly StyledProperty<IBrush?> ThumbBrushProperty =
        AvaloniaProperty.Register<M3Slider, IBrush?>(nameof(ThumbBrush));

    private const double TrackThickness = 4;
    private const double ThumbRadius = 10;
    private static double TrackInset => OperatingSystem.IsAndroid() ? 2 : 20;
    private bool _isDragging;
    private bool _isPointerOver;

    public double Minimum { get => GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public double Maximum { get => GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public double Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double SmallChange { get => GetValue(SmallChangeProperty); set => SetValue(SmallChangeProperty, value); }
    public double LargeChange { get => GetValue(LargeChangeProperty); set => SetValue(LargeChangeProperty, value); }
    public double TickFrequency { get => GetValue(TickFrequencyProperty); set => SetValue(TickFrequencyProperty, value); }
    public bool IsSnapToTickEnabled { get => GetValue(IsSnapToTickEnabledProperty); set => SetValue(IsSnapToTickEnabledProperty, value); }
    public bool IsDirectionReversed { get => GetValue(IsDirectionReversedProperty); set => SetValue(IsDirectionReversedProperty, value); }
    public Orientation Orientation { get => GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }
    public IBrush? TrackBrush { get => GetValue(TrackBrushProperty); set => SetValue(TrackBrushProperty, value); }
    public IBrush? ActiveTrackBrush { get => GetValue(ActiveTrackBrushProperty); set => SetValue(ActiveTrackBrushProperty, value); }
    public IBrush? ThumbBrush { get => GetValue(ThumbBrushProperty); set => SetValue(ThumbBrushProperty, value); }

    static M3Slider()
    {
        AffectsRender<M3Slider>(MinimumProperty, MaximumProperty, ValueProperty, OrientationProperty,
            IsDirectionReversedProperty, TickFrequencyProperty, TrackBrushProperty,
            ActiveTrackBrushProperty, ThumbBrushProperty);
        MinimumProperty.Changed.AddClassHandler<M3Slider>((slider, _) => slider.CoerceValue());
        MaximumProperty.Changed.AddClassHandler<M3Slider>((slider, _) => slider.CoerceValue());
        ValueProperty.Changed.AddClassHandler<M3Slider>((slider, _) => slider.CoerceValue());
        OrientationProperty.Changed.AddClassHandler<M3Slider>((slider, args) =>
        {
            slider.Classes.Set("vertical", args.GetNewValue<Orientation>() == Orientation.Vertical);
            slider.Classes.Set("horizontal", args.GetNewValue<Orientation>() == Orientation.Horizontal);
            slider.InvalidateMeasure();
        });
    }

    public M3Slider()
    {
        Focusable = true;
        ClipToBounds = false;
        MinWidth = 100;
        MinHeight = 48;
        Classes.Add("horizontal");
    }

    protected override Size MeasureOverride(Size availableSize) => Orientation == Orientation.Horizontal
        ? new Size(Math.Min(availableSize.Width, 240), 48)
        : new Size(48, Math.Min(availableSize.Height, 240));

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (TrackBrush is null || ActiveTrackBrush is null || ThumbBrush is null)
            return;

        var isHorizontal = Orientation == Orientation.Horizontal;
        var length = Math.Max(0, (isHorizontal ? Bounds.Width : Bounds.Height) - TrackInset * 2);
        var fraction = GetValueFraction(Value);
        if (!isHorizontal)
            fraction = 1 - fraction;

        var valuePosition = TrackInset + length * fraction;
        var crossPosition = (isHorizontal ? Bounds.Height : Bounds.Width) / 2;
        var startPosition = TrackInset;
        var endPosition = TrackInset + length;
        if (OperatingSystem.IsAndroid())
        {
            var activeAtStart = isHorizontal != IsDirectionReversed;
            var leftBrush = activeAtStart ? ActiveTrackBrush : TrackBrush;
            var rightBrush = activeAtStart ? TrackBrush : ActiveTrackBrush;
            var gap = AndroidSliderTrack.ThumbGap + (_isDragging ? 1 : 2);
            AndroidSliderTrack.DrawSegment(context, leftBrush, startPosition, valuePosition - gap,
                crossPosition, isHorizontal, roundedStart: true, roundedEnd: false);
            AndroidSliderTrack.DrawSegment(context, rightBrush, valuePosition + gap, endPosition,
                crossPosition, isHorizontal, roundedStart: false, roundedEnd: true);
            DrawTicks(context, startPosition, endPosition, crossPosition, isHorizontal);
            AndroidSliderTrack.DrawThumb(context, ThumbBrush, valuePosition, crossPosition, isHorizontal, _isDragging);
            return;
        }

        var thumbRadius = _isDragging ? 14 : _isPointerOver ? 12 : ThumbRadius;

        if (isHorizontal)
        {
            DrawTrack(context, TrackBrush, startPosition, crossPosition, endPosition - startPosition, true);
            var activeStart = IsDirectionReversed ? valuePosition : startPosition;
            var activeLength = IsDirectionReversed ? endPosition - valuePosition : valuePosition - startPosition;
            DrawTrack(context, ActiveTrackBrush, activeStart, crossPosition, activeLength, true);
            DrawTicks(context, startPosition, endPosition, crossPosition, true);
            context.DrawEllipse(ThumbBrush, null, new Point(valuePosition, crossPosition), thumbRadius, thumbRadius);
        }
        else
        {
            DrawTrack(context, TrackBrush, crossPosition, startPosition, endPosition - startPosition, false);
            var activeStart = IsDirectionReversed ? startPosition : valuePosition;
            var activeLength = IsDirectionReversed ? valuePosition - startPosition : endPosition - valuePosition;
            DrawTrack(context, ActiveTrackBrush, crossPosition, activeStart, activeLength, false);
            DrawTicks(context, startPosition, endPosition, crossPosition, false);
            context.DrawEllipse(ThumbBrush, null, new Point(crossPosition, valuePosition), thumbRadius, thumbRadius);
        }
    }

    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        _isPointerOver = true;
        PseudoClasses.Set(":pointerover", true);
        InvalidateVisual();
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _isPointerOver = false;
        if (!_isDragging)
            PseudoClasses.Set(":pointerover", false);
        InvalidateVisual();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || !IsEffectivelyEnabled)
            return;

        Focus();
        _isDragging = true;
        PseudoClasses.Set(":pressed", true);
        e.Pointer.Capture(this);
        UpdateFromPointer(e.GetPosition(this));
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_isDragging || e.Pointer.Captured != this)
            return;

        UpdateFromPointer(e.GetPosition(this));
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!_isDragging)
            return;

        _isDragging = false;
        PseudoClasses.Set(":pressed", false);
        _isPointerOver = Bounds.Contains(e.GetPosition(this));
        PseudoClasses.Set(":pointerover", _isPointerOver);
        e.Pointer.Capture(null);
        InvalidateVisual();
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _isDragging = false;
        PseudoClasses.Set(":pressed", false);
        _isPointerOver = false;
        PseudoClasses.Set(":pointerover", false);
        InvalidateVisual();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var increase = Orientation == Orientation.Horizontal ? Key.Right : Key.Up;
        var decrease = Orientation == Orientation.Horizontal ? Key.Left : Key.Down;
        if (IsDirectionReversed)
            (increase, decrease) = (decrease, increase);

        if (e.Key == increase)
            SetValueFromUser(Value + SmallChange);
        else if (e.Key == decrease)
            SetValueFromUser(Value - SmallChange);
        else if (e.Key == Key.PageUp)
            SetValueFromUser(Value + LargeChange);
        else if (e.Key == Key.PageDown)
            SetValueFromUser(Value - LargeChange);
        else if (e.Key == Key.Home)
            SetCurrentValue(ValueProperty, Minimum);
        else if (e.Key == Key.End)
            SetCurrentValue(ValueProperty, Maximum);
        else
            return;

        e.Handled = true;
    }

    private void CoerceValue()
    {
        if (Maximum < Minimum)
            SetCurrentValue(MaximumProperty, Minimum);
        SetCurrentValue(ValueProperty, Math.Clamp(Value, Minimum, Maximum));
        InvalidateVisual();
    }

    private void UpdateFromPointer(Point point)
    {
        var length = Math.Max(0, (Orientation == Orientation.Horizontal ? Bounds.Width : Bounds.Height) - TrackInset * 2);
        var coordinate = Orientation == Orientation.Horizontal ? point.X : point.Y;
        var fraction = length == 0 ? 0 : Math.Clamp((coordinate - TrackInset) / length, 0, 1);
        if (Orientation == Orientation.Vertical)
            fraction = 1 - fraction;
        if (IsDirectionReversed)
            fraction = 1 - fraction;
        SetValueFromUser(Minimum + fraction * (Maximum - Minimum));
    }

    private void SetValueFromUser(double value)
    {
        if (IsSnapToTickEnabled)
            value = Minimum + Math.Round((value - Minimum) / TickFrequency) * TickFrequency;
        SetCurrentValue(ValueProperty, Math.Clamp(value, Minimum, Maximum));
    }

    private double GetValueFraction(double value)
    {
        if (Maximum <= Minimum)
            return 0;
        var fraction = (value - Minimum) / (Maximum - Minimum);
        return IsDirectionReversed ? 1 - fraction : fraction;
    }

    private void DrawTicks(DrawingContext context, double start, double end, double cross, bool horizontal)
    {
        if (!IsSnapToTickEnabled || TickFrequency <= 0 || Maximum <= Minimum)
            return;

        var tickCount = (int)Math.Min(100, Math.Floor((Maximum - Minimum) / TickFrequency));
        for (var index = 0; index <= tickCount; index++)
        {
            var value = Math.Min(Maximum, Minimum + index * TickFrequency);
            var position = start + (end - start) * GetValueFraction(value);
            if (horizontal)
                context.DrawEllipse(TrackBrush, null, new Point(position, cross), 2, 2);
            else
                context.DrawEllipse(TrackBrush, null, new Point(cross, position), 2, 2);
        }
    }

    private static void DrawTrack(DrawingContext context, IBrush brush, double x, double y, double length,
        bool horizontal)
    {
        var rect = horizontal
            ? new Rect(x, y - TrackThickness / 2, Math.Max(0, length), TrackThickness)
            : new Rect(x - TrackThickness / 2, y, TrackThickness, Math.Max(0, length));
        context.DrawRectangle(brush, null, rect, TrackThickness / 2, TrackThickness / 2);
    }
}
