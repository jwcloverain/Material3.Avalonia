using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Media;

namespace Material3.Avalonia.Controls;

/// <summary>A Material expandable content section.</summary>
public sealed class M3Expander : ContentControl
{
    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<M3Expander, object?>(nameof(Header));

    public static readonly StyledProperty<IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.Register<M3Expander, IDataTemplate?>(nameof(HeaderTemplate));

    public static readonly StyledProperty<bool> IsExpandedProperty =
        AvaloniaProperty.Register<M3Expander, bool>(nameof(IsExpanded));

    public object? Header { get => GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }
    public IDataTemplate? HeaderTemplate { get => GetValue(HeaderTemplateProperty); set => SetValue(HeaderTemplateProperty, value); }
    public bool IsExpanded { get => GetValue(IsExpandedProperty); set => SetValue(IsExpandedProperty, value); }

    static M3Expander()
    {
        IsExpandedProperty.Changed.AddClassHandler<M3Expander>((expander, args) =>
            expander.Classes.Set("expanded", args.GetNewValue<bool>()));
    }
}

/// <summary>A Material content group with a labeled outline.</summary>
public sealed class M3GroupBox : ContentControl
{
    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<M3GroupBox, object?>(nameof(Header));

    public static readonly StyledProperty<IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.Register<M3GroupBox, IDataTemplate?>(nameof(HeaderTemplate));

    public object? Header { get => GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }
    public IDataTemplate? HeaderTemplate { get => GetValue(HeaderTemplateProperty); set => SetValue(HeaderTemplateProperty, value); }
}

/// <summary>A Material grid divider that resizes adjacent row or column definitions.</summary>
public sealed class M3GridSplitter : Control
{
    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<M3GridSplitter, Orientation>(nameof(Orientation), Orientation.Vertical);

    public static readonly StyledProperty<IBrush?> BackgroundProperty =
        AvaloniaProperty.Register<M3GridSplitter, IBrush?>(nameof(Background));

    private Point? _dragStart;
    private double _firstTrackSize;
    private double _secondTrackSize;
    private int _firstTrackIndex;
    private int _secondTrackIndex;
    private Grid? _parentGrid;

    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    public IBrush? Background { get => GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }

    static M3GridSplitter()
    {
        OrientationProperty.Changed.AddClassHandler<M3GridSplitter>((splitter, args) =>
        {
            splitter.Classes.Set("vertical", args.GetNewValue<Orientation>() == Orientation.Vertical);
            splitter.Classes.Set("horizontal", args.GetNewValue<Orientation>() == Orientation.Horizontal);
            splitter.InvalidateMeasure();
        });
    }

    public M3GridSplitter()
    {
        Focusable = true;
        MinWidth = 8;
        MinHeight = 8;
        Classes.Add("vertical");
    }

    protected override Size MeasureOverride(Size availableSize) => Orientation == Orientation.Vertical
        ? new Size(8, availableSize.Height)
        : new Size(availableSize.Width, 8);

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || !IsEffectivelyEnabled)
            return;

        _parentGrid = Parent as Grid;
        if (_parentGrid is null || !TryGetTracks(_parentGrid, out _firstTrackIndex, out _secondTrackIndex))
            return;

        if (Orientation == Orientation.Vertical)
        {
            _firstTrackSize = _parentGrid.ColumnDefinitions[_firstTrackIndex].ActualWidth;
            _secondTrackSize = _parentGrid.ColumnDefinitions[_secondTrackIndex].ActualWidth;
        }
        else
        {
            _firstTrackSize = _parentGrid.RowDefinitions[_firstTrackIndex].ActualHeight;
            _secondTrackSize = _parentGrid.RowDefinitions[_secondTrackIndex].ActualHeight;
        }

        _dragStart = e.GetPosition(_parentGrid);
        e.Pointer.Capture(this);
        PseudoClasses.Set(":pressed", true);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_dragStart is not { } start || _parentGrid is null || e.Pointer.Captured != this)
            return;

        var position = e.GetPosition(_parentGrid);
        var delta = Orientation == Orientation.Vertical ? position.X - start.X : position.Y - start.Y;
        ResizeTracks(_parentGrid, delta);
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_dragStart is null)
            return;

        _dragStart = null;
        _parentGrid = null;
        PseudoClasses.Set(":pressed", false);
        e.Pointer.Capture(null);
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _dragStart = null;
        _parentGrid = null;
        PseudoClasses.Set(":pressed", false);
    }

    private bool TryGetTracks(Grid grid, out int firstIndex, out int secondIndex)
    {
        var splitterIndex = Orientation == Orientation.Vertical ? Grid.GetColumn(this) : Grid.GetRow(this);
        var trackCount = Orientation == Orientation.Vertical ? grid.ColumnDefinitions.Count : grid.RowDefinitions.Count;
        firstIndex = splitterIndex - 1;
        secondIndex = splitterIndex;
        if (firstIndex >= 0 && secondIndex < trackCount)
            return true;

        firstIndex = splitterIndex;
        secondIndex = splitterIndex + 1;
        return firstIndex >= 0 && secondIndex < trackCount;
    }

    private void ResizeTracks(Grid grid, double delta)
    {
        if (Orientation == Orientation.Vertical)
        {
            var first = grid.ColumnDefinitions[_firstTrackIndex];
            var second = grid.ColumnDefinitions[_secondTrackIndex];
            var maximumFirst = Math.Max(first.MinWidth, _firstTrackSize + _secondTrackSize - second.MinWidth);
            var nextFirst = Math.Clamp(_firstTrackSize + delta, first.MinWidth, maximumFirst);
            first.Width = new GridLength(nextFirst);
            second.Width = new GridLength(_firstTrackSize + _secondTrackSize - nextFirst);
        }
        else
        {
            var first = grid.RowDefinitions[_firstTrackIndex];
            var second = grid.RowDefinitions[_secondTrackIndex];
            var maximumFirst = Math.Max(first.MinHeight, _firstTrackSize + _secondTrackSize - second.MinHeight);
            var nextFirst = Math.Clamp(_firstTrackSize + delta, first.MinHeight, maximumFirst);
            first.Height = new GridLength(nextFirst);
            second.Height = new GridLength(_firstTrackSize + _secondTrackSize - nextFirst);
        }
    }
}
