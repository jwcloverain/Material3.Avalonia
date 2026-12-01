using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Presenters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace Material3.Avalonia.Controls;

[TemplatePart("PART_Content", typeof(ContentPresenter))]
[TemplatePart("PART_Previous", typeof(Button))]
[TemplatePart("PART_Next", typeof(Button))]
[TemplatePart("PART_PipsPager", typeof(M3PipsPager))]
public sealed class M3Carousel : TemplatedControl
{
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<M3Carousel, IEnumerable?>(nameof(ItemsSource));
    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
        AvaloniaProperty.Register<M3Carousel, IDataTemplate?>(nameof(ItemTemplate));
    public static readonly StyledProperty<int> SelectedIndexProperty =
        AvaloniaProperty.Register<M3Carousel, int>(nameof(SelectedIndex), -1);

    private ContentPresenter? _content;
    private Button? _previous;
    private Button? _next;
    private M3PipsPager? _pipsPager;
    private Point? _pointerPressedAt;

    public IEnumerable? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    public IDataTemplate? ItemTemplate { get => GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }
    public int SelectedIndex { get => GetValue(SelectedIndexProperty); set => SetValue(SelectedIndexProperty, value); }
    public int ItemCount => ItemsSource?.Cast<object?>().Count() ?? 0;

    public event EventHandler<M3CarouselSelectionChangedEventArgs>? SelectionChanged;

    static M3Carousel()
    {
        ItemsSourceProperty.Changed.AddClassHandler<M3Carousel>((carousel, _) => carousel.UpdatePage());
        ItemTemplateProperty.Changed.AddClassHandler<M3Carousel>((carousel, _) => carousel.UpdatePage());
        SelectedIndexProperty.Changed.AddClassHandler<M3Carousel>((carousel, args) =>
        {
            carousel.CoerceSelectedIndex();
            carousel.UpdatePage();
            carousel.SelectionChanged?.Invoke(carousel,
                new M3CarouselSelectionChangedEventArgs(args.GetOldValue<int>(), carousel.SelectedIndex));
        });
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_previous is not null) _previous.Click -= OnPreviousClick;
        if (_next is not null) _next.Click -= OnNextClick;
        if (_pipsPager is not null) _pipsPager.SelectedIndexChanged -= OnPipsSelectedIndexChanged;
        base.OnApplyTemplate(e);
        _content = e.NameScope.Find<ContentPresenter>("PART_Content");
        _previous = e.NameScope.Find<Button>("PART_Previous");
        _next = e.NameScope.Find<Button>("PART_Next");
        _pipsPager = e.NameScope.Find<M3PipsPager>("PART_PipsPager");
        if (_previous is not null) _previous.Click += OnPreviousClick;
        if (_next is not null) _next.Click += OnNextClick;
        if (_pipsPager is not null) _pipsPager.SelectedIndexChanged += OnPipsSelectedIndexChanged;
        UpdatePage();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        _pointerPressedAt = e.GetPosition(this);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_pointerPressedAt is not { } origin)
            return;
        var delta = e.GetPosition(this).X - origin.X;
        _pointerPressedAt = null;
        if (Math.Abs(delta) >= 48)
            MoveTo(SelectedIndex + (delta < 0 ? 1 : -1));
    }

    private void OnPreviousClick(object? sender, RoutedEventArgs e) => MoveTo(SelectedIndex - 1);
    private void OnNextClick(object? sender, RoutedEventArgs e) => MoveTo(SelectedIndex + 1);

    private void MoveTo(int index)
    {
        if (ItemCount > 0)
            SetCurrentValue(SelectedIndexProperty, Math.Clamp(index, 0, ItemCount - 1));
    }

    private void CoerceSelectedIndex()
    {
        var count = ItemCount;
        var index = count == 0 ? -1 : Math.Clamp(SelectedIndex, 0, count - 1);
        if (index != SelectedIndex)
            SetCurrentValue(SelectedIndexProperty, index);
    }

    private void UpdatePage()
    {
        CoerceSelectedIndex();
        if (_content is null)
            return;
        var item = SelectedIndex >= 0 ? ItemsSource?.Cast<object?>().ElementAtOrDefault(SelectedIndex) : null;
        _content.Content = item;
        _content.ContentTemplate = ItemTemplate;
        if (_pipsPager is not null)
        {
            _pipsPager.SetCurrentValue(M3PipsPager.PageCountProperty, ItemCount);
            _pipsPager.SetCurrentValue(M3PipsPager.SelectedIndexProperty, SelectedIndex);
        }
    }

    private void OnPipsSelectedIndexChanged(object? sender, M3PipsPageChangedEventArgs e) => MoveTo(e.SelectedIndex);
}

public sealed class M3CarouselPage : ContentControl
{
    protected override Type StyleKeyOverride => typeof(M3CarouselPage);
}

public sealed class M3PipsPager : global::Avalonia.Controls.Control
{
    public static readonly StyledProperty<int> PageCountProperty =
        AvaloniaProperty.Register<M3PipsPager, int>(nameof(PageCount));
    public static readonly StyledProperty<int> SelectedIndexProperty =
        AvaloniaProperty.Register<M3PipsPager, int>(nameof(SelectedIndex), -1);
    public static readonly StyledProperty<IBrush?> IndicatorBrushProperty =
        AvaloniaProperty.Register<M3PipsPager, IBrush?>(nameof(IndicatorBrush), Brushes.Gray);

    public int PageCount { get => GetValue(PageCountProperty); set => SetValue(PageCountProperty, value); }
    public int SelectedIndex { get => GetValue(SelectedIndexProperty); set => SetValue(SelectedIndexProperty, value); }
    public IBrush? IndicatorBrush { get => GetValue(IndicatorBrushProperty); set => SetValue(IndicatorBrushProperty, value); }
    public event EventHandler<M3PipsPageChangedEventArgs>? SelectedIndexChanged;

    static M3PipsPager()
    {
        AffectsRender<M3PipsPager>(PageCountProperty, SelectedIndexProperty, IndicatorBrushProperty);
        SelectedIndexProperty.Changed.AddClassHandler<M3PipsPager>((pager, args) =>
            pager.SelectedIndexChanged?.Invoke(pager, new M3PipsPageChangedEventArgs(args.GetNewValue<int>())));
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var count = Math.Max(0, PageCount);
        if (count == 0)
            return;
        const double diameter = 8;
        const double spacing = 8;
        var totalWidth = count * diameter + (count - 1) * spacing;
        var left = Math.Max(0, (Bounds.Width - totalWidth) / 2);
        var top = Math.Max(0, (Bounds.Height - diameter) / 2);
        for (var index = 0; index < count; index++)
        {
            var brush = IndicatorBrush;
            if (brush is null)
                continue;
            var size = index == SelectedIndex ? diameter : diameter * 0.75;
            context.FillRectangle(brush,
                new Rect(left + index * (diameter + spacing), top + (diameter - size) / 2, size, size), (float)(size / 2));
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var count = Math.Max(0, PageCount);
        if (count == 0)
            return;
        const double pitch = 16;
        var index = (int)(e.GetPosition(this).X / pitch);
        SetCurrentValue(SelectedIndexProperty, Math.Clamp(index, 0, count - 1));
        e.Handled = true;
    }
}

public sealed class M3CarouselSelectionChangedEventArgs(int oldIndex, int newIndex) : EventArgs
{
    public int OldIndex { get; } = oldIndex;
    public int NewIndex { get; } = newIndex;
}

public sealed class M3PipsPageChangedEventArgs(int selectedIndex) : EventArgs
{
    public int SelectedIndex { get; } = selectedIndex;
}
