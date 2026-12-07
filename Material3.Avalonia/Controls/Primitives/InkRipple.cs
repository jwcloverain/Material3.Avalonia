using Avalonia;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Rendering.Composition;
using Avalonia.Threading;
using Material3.Avalonia.Attached.Controls.Internal;
using Material3.Avalonia.Motion;
using Material3.Avalonia.Motion.Transitions;

namespace Material3.Avalonia.Controls.Primitives;

public enum RippleStackingMode
{
    All,
    LatestOnly
}

public class InkRipple : Control
{
    private static readonly SplineEasing DefaultGrowEasing = new();
    private static readonly (double X1, double Y1, double X2, double Y2) DefaultSpline = SplinePoints(DefaultGrowEasing);
    private static readonly Lazy<double[]> DefaultSplineSamples = new(() => SampleEasing(new SplineEasing
    {
        X1 = DefaultSpline.X1, Y1 = DefaultSpline.Y1, X2 = DefaultSpline.X2, Y2 = DefaultSpline.Y2
    }));
    private static readonly Lazy<double[]> CubicEaseOutSamples = new(() => SampleEasing(new CubicEaseOut()));
    private static readonly double[] CompletedGrowSamples = [1, 1];

    public static readonly StyledProperty<IBrush?> BrushProperty =
        AvaloniaProperty.Register<InkRipple, IBrush?>(nameof(Brush));

    public static readonly StyledProperty<CornerRadius> CornerRadiusProperty =
        AvaloniaProperty.Register<InkRipple, CornerRadius>(nameof(CornerRadius));

    public static readonly StyledProperty<bool> BoundedProperty =
        AvaloniaProperty.Register<InkRipple, bool>(nameof(Bounded), true);

    /// <summary>Identifies the option to center bounded ripples originating outside their shape.</summary>
    public static readonly StyledProperty<bool> CenterOutsideShapeProperty =
        AvaloniaProperty.Register<InkRipple, bool>(nameof(CenterOutsideShape));

    /// <summary>Identifies the optional element defining the pointer interaction bounds.</summary>
    public static readonly StyledProperty<Control?> InteractionTargetProperty =
        AvaloniaProperty.Register<InkRipple, Control?>(nameof(InteractionTarget));

    public static readonly StyledProperty<double> BaseOpacityProperty =
        AvaloniaProperty.Register<InkRipple, double>(nameof(BaseOpacity), 0.1);

    public static readonly StyledProperty<TimeSpan> GrowDurationProperty =
        AvaloniaProperty.Register<InkRipple, TimeSpan>(nameof(GrowDuration), TimeSpan.FromMilliseconds(300));

    public static readonly StyledProperty<TimeSpan> FadeInDurationProperty =
        AvaloniaProperty.Register<InkRipple, TimeSpan>(nameof(FadeInDuration), TimeSpan.FromMilliseconds(100));

    public static readonly StyledProperty<TimeSpan> FadeOutDurationProperty =
        AvaloniaProperty.Register<InkRipple, TimeSpan>(nameof(FadeOutDuration), TimeSpan.FromMilliseconds(200));

    public static readonly StyledProperty<RippleStackingMode> StackingModeProperty =
        AvaloniaProperty.Register<InkRipple, RippleStackingMode>(nameof(StackingMode));

    public static readonly StyledProperty<Easing?> GrowEasingProperty =
        AvaloniaProperty.Register<InkRipple, Easing?>(nameof(GrowEasing), DefaultGrowEasing);


    public IBrush? Brush
    {
        get => GetValue(BrushProperty);
        set => SetValue(BrushProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public bool Bounded
    {
        get => GetValue(BoundedProperty);
        set => SetValue(BoundedProperty, value);
    }

    /// <summary>Centers a bounded ripple when the pointer starts outside its rounded shape.</summary>
    public bool CenterOutsideShape
    {
        get => GetValue(CenterOutsideShapeProperty);
        set => SetValue(CenterOutsideShapeProperty, value);
    }

    /// <summary>Gets or sets the interaction bounds owner, or null to use this ripple's bounds.</summary>
    public Control? InteractionTarget
    {
        get => GetValue(InteractionTargetProperty);
        set => SetValue(InteractionTargetProperty, value);
    }

    public double BaseOpacity
    {
        get => GetValue(BaseOpacityProperty);
        set => SetValue(BaseOpacityProperty, value);
    }

    public TimeSpan GrowDuration
    {
        get => GetValue(GrowDurationProperty);
        set => SetValue(GrowDurationProperty, value);
    }

    public TimeSpan FadeInDuration
    {
        get => GetValue(FadeInDurationProperty);
        set => SetValue(FadeInDurationProperty, value);
    }

    public TimeSpan FadeOutDuration
    {
        get => GetValue(FadeOutDurationProperty);
        set => SetValue(FadeOutDurationProperty, value);
    }

    public RippleStackingMode StackingMode
    {
        get => GetValue(StackingModeProperty);
        set => SetValue(StackingModeProperty, value);
    }

    public Easing? GrowEasing
    {
        get => GetValue(GrowEasingProperty);
        set => SetValue(GrowEasingProperty, value);
    }

    static InkRipple()
    {
        AffectsRender<InkRipple>(BrushProperty, CornerRadiusProperty);
    }

    public InkRipple()
    {
        IsHitTestVisible = false;
        Transitions =
        [
            new SpringBrushTransition
            {
                Property = BrushProperty,
                Style = MotionStyle.Effects,
                Speed = MotionSpeed.Fast
            }
        ];
    }

    private Dictionary<IPointer, Interaction>? _presses;
    private InputElement? _host;
    private TopLevel? _root;
    private bool _observingRoot;
    private CompositionCustomVisual? _visual;
    private Interaction? _keyboardPress;
    private Key? _keyboardKey;
    private long _nextId;
    private int _interactionCommitGeneration;

    private sealed record Interaction(long Id, Point PointerPosition);

    internal Func<bool>? AcceptKeyActivation { get; set; }
    internal Func<bool>? AcceptActivation { get; set; }
    internal event Action? PressEnded;
    internal Func<PointerPressedEventArgs, bool>? AcceptPress { get; set; }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (TemplatedParent is not InputElement host) return;
        if (host is MenuItem)
            EnsureVisual();
        _host = host;
        _root = TopLevel.GetTopLevel(this);
        host.AddHandler(PointerPressedEvent, OnPressed, RoutingStrategies.Tunnel, true);
        host.AddHandler(PointerCaptureLostEvent, OnCaptureLost, RoutingStrategies.Direct | RoutingStrategies.Bubble,
            true);
        host.AddHandler(PointerExitedEvent, OnPointerExited, RoutingStrategies.Direct, true);
        host.AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel, true);
        host.AddHandler(KeyUpEvent, OnKeyUp, RoutingStrategies.Tunnel, true);
        host.AddHandler(PointerReleasedEvent, OnReleased, RoutingStrategies.Tunnel, true);
        host.PropertyChanged += OnHostChanged;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_host is { } host)
        {
            host.RemoveHandler(PointerPressedEvent, OnPressed);
            host.RemoveHandler(PointerCaptureLostEvent, OnCaptureLost);
            host.RemoveHandler(PointerExitedEvent, OnPointerExited);
            host.RemoveHandler(KeyDownEvent, OnKeyDown);
            host.RemoveHandler(KeyUpEvent, OnKeyUp);
            host.RemoveHandler(PointerReleasedEvent, OnReleased);
            host.PropertyChanged -= OnHostChanged;
        }

        CancelPress();
        _presses = null;
        if (_visual is not null)
            ElementComposition.SetElementChildVisual(this, null);
        _visual = null;
        _host = null;
        _root = null;
        base.OnDetachedFromVisualTree(e);
    }

    private void UpdateRootHandlers()
    {
        if (_root is not { } root) return;
        var hasPress = _keyboardKey is not null || _presses is { Count: > 0 };
        if (hasPress == _observingRoot) return;

        // Root events are only needed while a release or cancellation can occur outside the host.
        _observingRoot = hasPress;
        if (hasPress)
        {
            if (root is WindowBase window) window.Deactivated += OnDeactivated;
            root.AddHandler(KeyUpEvent, OnKeyUp, RoutingStrategies.Tunnel, true);
            root.AddHandler(PointerReleasedEvent, OnReleased, RoutingStrategies.Tunnel, true);
            root.AddHandler(PointerMovedEvent, OnMoved, RoutingStrategies.Tunnel, true);
        }
        else
        {
            if (root is WindowBase window) window.Deactivated -= OnDeactivated;
            root.RemoveHandler(KeyUpEvent, OnKeyUp);
            root.RemoveHandler(PointerReleasedEvent, OnReleased);
            root.RemoveHandler(PointerMovedEvent, OnMoved);
        }
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == BoundsProperty || change.Property == BrushProperty ||
            change.Property == CornerRadiusProperty || change.Property == BoundedProperty)
            UpdateVisual();
        if (change.Property == InteractionTargetProperty)
            CancelPress();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        UpdateVisual();
    }

    private void UpdateVisual()
    {
        if (_visual is null) return;
        _visual.Size = new Vector(Bounds.Width, Bounds.Height);
        _visual.SendHandlerMessage(new RippleVisual.Appearance(Brush?.ToImmutable(), CornerRadius, Bounded));
    }

    private void OnDeactivated(object? sender, EventArgs e) => CancelPress();

    private void OnHostChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == IsEffectivelyEnabledProperty && _host?.IsEffectivelyEnabled == false) CancelPress();
        if (e.Property == IsFocusedProperty && _host?.IsFocused == false) EndKeyboardRipple();
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Source != _host || _host?.IsEffectivelyEnabled != true) return;
        var activates = _host is Button or global::Material3.Avalonia.Controls.Card { IsInteractive: true }
            ? e.Key is Key.Enter or Key.Space
            : _host is MenuItem item && (e.Key == Key.Enter ||
                                         e.Key == Key.Space && MenuItemPresentation.GetIsEnabled(item) &&
                                         e.KeyModifiers == KeyModifiers.None);
        if (!activates || AcceptKeyActivation?.Invoke() == false) return;

        if (_keyboardKey == e.Key)
        {
            if (e.Key == Key.Enter) e.Handled = true;
            return;
        }

        if (_keyboardKey is not null) return;
        _keyboardKey = e.Key;
        UpdateRootHandlers();
        if (Brush is not null && AcceptActivation?.Invoke() != false)
        {
            _keyboardPress = CreateRipple(new Rect(Bounds.Size).Center);
            if (e.Key == Key.Enter)
            {
                var press = _keyboardPress;
                Dispatcher.UIThread.Post(() =>
                {
                    if (_keyboardPress == press) EndKeyboardRipple();
                });
            }
        }
    }

    private void OnKeyUp(object? sender, KeyEventArgs e)
    {
        if (e.Key == _keyboardKey) EndKeyboard();
    }

    private void EndKeyboard()
    {
        EndKeyboardRipple();
        _keyboardKey = null;
        UpdateRootHandlers();
    }

    private void EndKeyboardRipple()
    {
        if (_keyboardPress is not { } press) return;
        _keyboardPress = null;
        EndInteraction(press);
    }

    internal void CancelPress()
    {
        _presses?.Clear();
        _keyboardPress = null;
        _keyboardKey = null;
        UpdateRootHandlers();
        SendInteraction(RippleVisual.Clear.Instance);
        PressEnded?.Invoke();
    }

    internal static bool IsPrimaryPress(PointerPressedEventArgs e, Visual relativeTo)
    {
        var point = e.GetCurrentPoint(relativeTo);
        return point.Properties.PointerUpdateKind == PointerUpdateKind.LeftButtonPressed &&
               !point.Properties.IsBarrelButtonPressed && !point.Properties.IsEraser;
    }

    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_host?.IsEffectivelyEnabled != true || Brush is null || !IsPrimaryPress(e, this) ||
            AcceptPress?.Invoke(e) == false) return;
        if (InteractionTarget is { } target && !new Rect(target.Bounds.Size).Contains(e.GetPosition(target)))
            return;
        EndKeyboard();
        EndPointer(e.Pointer);
        (_presses ??= new Dictionary<IPointer, Interaction>())[e.Pointer] = CreateRipple(e.GetPosition(this));
        UpdateRootHandlers();
    }

    private void SendInteraction(object message)
    {
        if (_visual is not { } visual) return;
        var generation = ++_interactionCommitGeneration;
        visual.SendHandlerMessage(message);
        var committed = visual.Compositor.RequestCommitAsync().ConfigureAwait(false).GetAwaiter();
        // Messages install animation-clock work after the batch. Wake idle render loops
        // with a following commit, without scheduling animation frames on the UI thread.
        committed.OnCompleted(() => Dispatcher.UIThread.Post(() =>
        {
            committed.GetResult();
            if (_visual == visual && generation == _interactionCommitGeneration)
                visual.Compositor.RequestCommitAsync();
        }));
    }

    private Interaction CreateRipple(Point position)
    {
        var interaction = new Interaction(++_nextId, position);
        EnsureVisual();
        if (_visual is null) return interaction;

        var origin = ResolveOrigin(position);
        var duration = MotionSettings.ReduceMotion ? TimeSpan.Zero : GrowDuration;
        var easing = GetGrowSamples(GrowEasing, duration);
        SendInteraction(new RippleVisual.Start(interaction.Id, origin, BaseOpacity, duration,
            FadeInDuration, easing, StackingMode == RippleStackingMode.LatestOnly));
        return interaction;
    }

    internal static double[] GetGrowSamples(Easing? easing, TimeSpan duration)
    {
        if (easing is null || easing.GetType() == typeof(CubicEaseOut))
            return duration <= TimeSpan.Zero ? CompletedGrowSamples : CubicEaseOutSamples.Value;
        if (easing is SplineEasing spline && easing.GetType() == typeof(SplineEasing) &&
            SplinePoints(spline) == DefaultSpline)
            return duration <= TimeSpan.Zero ? CompletedGrowSamples : DefaultSplineSamples.Value;

        // Snapshot caller-supplied easings on the UI thread. Custom endpoints can differ from one.
        return duration <= TimeSpan.Zero ? [easing.Ease(1d)] : SampleEasing(easing);
    }

    private static (double X1, double Y1, double X2, double Y2) SplinePoints(SplineEasing spline) =>
        (spline.X1, spline.Y1, spline.X2, spline.Y2);

    private static double[] SampleEasing(Easing easing)
    {
        var samples = new double[1025];
        for (var index = 0; index < samples.Length; index++)
            samples[index] = easing.Ease((double)index / (samples.Length - 1));
        return samples;
    }

    private void EnsureVisual()
    {
        if (_visual is null && ElementComposition.GetElementVisual(this) is { } visual)
        {
            _visual = visual.Compositor.CreateCustomVisual(new RippleVisual());
            ElementComposition.SetElementChildVisual(this, _visual);
            UpdateVisual();
        }
    }

    internal Point ResolveOrigin(Point position)
    {
        var bounds = new Rect(Bounds.Size);
        return CenterOutsideShape && Bounded && !new RoundedRect(bounds, CornerRadius).ContainsExclusive(position)
            ? bounds.Center
            : position;
    }

    private void OnCaptureLost(object? sender, PointerCaptureLostEventArgs e) => EndPointer(e.Pointer);
    private void OnReleased(object? sender, PointerEventArgs e) => EndPointer(e.Pointer);
    private void OnPointerExited(object? sender, PointerEventArgs e) => EndPointer(e.Pointer);

    private void OnMoved(object? sender, PointerEventArgs e)
    {
        if (_presses is null || !_presses.TryGetValue(e.Pointer, out var press)) return;
        var point = e.GetPosition(this);
        var target = InteractionTarget ?? this;
        if (!new Rect(target.Bounds.Size).Contains(e.GetPosition(target)) || e.Pointer.Type == PointerType.Touch &&
            Math.Abs(point.X - press.PointerPosition.X) + Math.Abs(point.Y - press.PointerPosition.Y) > 8)
            EndPointer(e.Pointer);
    }

    private void EndPointer(IPointer pointer)
    {
        if (_presses is null || !_presses.Remove(pointer, out var press)) return;
        UpdateRootHandlers();
        EndInteraction(press);
    }

    private void EndInteraction(Interaction press)
    {
        SendInteraction(new RippleVisual.End(press.Id, FadeOutDuration));
        PressEnded?.Invoke();
    }
}
