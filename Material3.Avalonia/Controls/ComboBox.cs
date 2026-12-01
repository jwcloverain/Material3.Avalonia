using System.Collections;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Presenters;
using Avalonia.Interactivity;

namespace Material3.Avalonia.Controls;

[TemplatePart("PART_SelectedItem", typeof(ContentPresenter))]
[TemplatePart("PART_ToggleButton", typeof(Button))]
[TemplatePart("PART_Popup", typeof(Popup))]
public sealed class M3ComboBox : TemplatedControl
{
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<M3ComboBox, IEnumerable?>(nameof(ItemsSource));
    public static readonly StyledProperty<DataTemplate?> ItemTemplateProperty =
        AvaloniaProperty.Register<M3ComboBox, DataTemplate?>(nameof(ItemTemplate));
    public static readonly StyledProperty<object?> SelectedItemProperty =
        AvaloniaProperty.Register<M3ComboBox, object?>(nameof(SelectedItem), coerce: CoerceSelectedItem);
    public static readonly StyledProperty<int> SelectedIndexProperty =
        AvaloniaProperty.Register<M3ComboBox, int>(nameof(SelectedIndex), -1);
    public static readonly StyledProperty<bool> IsDropDownOpenProperty =
        AvaloniaProperty.Register<M3ComboBox, bool>(nameof(IsDropDownOpen));
    public static readonly StyledProperty<string?> PlaceholderTextProperty =
        AvaloniaProperty.Register<M3ComboBox, string?>(nameof(PlaceholderText));
    public static readonly StyledProperty<double> MaxDropDownHeightProperty =
        AvaloniaProperty.Register<M3ComboBox, double>(nameof(MaxDropDownHeight), 320);

    private ContentPresenter? _selectedItemPresenter;
    private Button? _toggleButton;
    private Popup? _popup;
    private INotifyCollectionChanged? _notifyingItems;

    public IEnumerable? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    public DataTemplate? ItemTemplate { get => GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }
    public object? SelectedItem { get => GetValue(SelectedItemProperty); set => SetValue(SelectedItemProperty, value); }
    public int SelectedIndex { get => GetValue(SelectedIndexProperty); set => SetValue(SelectedIndexProperty, value); }
    public bool IsDropDownOpen { get => GetValue(IsDropDownOpenProperty); set => SetValue(IsDropDownOpenProperty, value); }
    public string? PlaceholderText { get => GetValue(PlaceholderTextProperty); set => SetValue(PlaceholderTextProperty, value); }
    public double MaxDropDownHeight { get => GetValue(MaxDropDownHeightProperty); set => SetValue(MaxDropDownHeightProperty, value); }

    static M3ComboBox()
    {
        ItemsSourceProperty.Changed.AddClassHandler<M3ComboBox>((combo, args) => combo.OnItemsSourceChanged(args));
        ItemTemplateProperty.Changed.AddClassHandler<M3ComboBox>((combo, _) => combo.UpdateSelectionPresenter());
        SelectedItemProperty.Changed.AddClassHandler<M3ComboBox>((combo, _) => combo.SyncFromSelectedItem());
        SelectedIndexProperty.Changed.AddClassHandler<M3ComboBox>((combo, _) => combo.SyncFromSelectedIndex());
        IsDropDownOpenProperty.Changed.AddClassHandler<M3ComboBox>((combo, args) =>
        {
            if (combo._popup is not null)
                combo._popup.IsOpen = args.GetNewValue<bool>();
        });
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_toggleButton is not null)
            _toggleButton.Click -= OnToggleClick;
        if (_popup is not null)
            _popup.Closed -= OnPopupClosed;
        base.OnApplyTemplate(e);
        _selectedItemPresenter = e.NameScope.Find<ContentPresenter>("PART_SelectedItem");
        _toggleButton = e.NameScope.Find<Button>("PART_ToggleButton");
        _popup = e.NameScope.Find<Popup>("PART_Popup");
        if (_toggleButton is not null)
            _toggleButton.Click += OnToggleClick;
        if (_popup is not null)
        {
            _popup.Closed += OnPopupClosed;
            _popup.Child = CreatePopupContent();
            _popup.IsOpen = IsDropDownOpen;
        }
        UpdateSelectionPresenter();
    }

    private static object? CoerceSelectedItem(AvaloniaObject control, object? value)
    {
        var combo = (M3ComboBox)control;
        return value is not null && combo.ItemsSource?.Cast<object?>().Contains(value) == true ? value : null;
    }

    private void OnItemsSourceChanged(AvaloniaPropertyChangedEventArgs args)
    {
        if (_notifyingItems is not null)
            _notifyingItems.CollectionChanged -= OnItemsCollectionChanged;
        _notifyingItems = args.GetNewValue<IEnumerable?>() as INotifyCollectionChanged;
        if (_notifyingItems is not null)
            _notifyingItems.CollectionChanged += OnItemsCollectionChanged;
        SyncSelection();
        RebuildPopup();
    }

    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        SyncSelection();
        RebuildPopup();
    }

    private void SyncFromSelectedItem()
    {
        var items = ItemsSource?.Cast<object?>().ToList() ?? [];
        var index = SelectedItem is null ? -1 : items.IndexOf(SelectedItem);
        if (SelectedIndex != index)
            SetCurrentValue(SelectedIndexProperty, index);
        UpdateSelectionPresenter();
    }

    private void SyncFromSelectedIndex()
    {
        var items = ItemsSource?.Cast<object?>().ToList() ?? [];
        var item = SelectedIndex >= 0 && SelectedIndex < items.Count ? items[SelectedIndex] : null;
        if (SelectedItem != item)
            SetCurrentValue(SelectedItemProperty, item);
        UpdateSelectionPresenter();
    }

    private void SyncSelection()
    {
        var items = ItemsSource?.Cast<object?>().ToList() ?? [];
        if (SelectedItem is not null && items.Contains(SelectedItem))
            SetCurrentValue(SelectedIndexProperty, items.IndexOf(SelectedItem));
        else
            SetCurrentValue(SelectedIndexProperty, -1);
        UpdateSelectionPresenter();
    }

    private void UpdateSelectionPresenter()
    {
        if (_selectedItemPresenter is null)
            return;
        _selectedItemPresenter.Content = SelectedItem;
        _selectedItemPresenter.ContentTemplate = ItemTemplate;
        _selectedItemPresenter.FallbackContent = SelectedItem?.ToString() ?? PlaceholderText;
    }

    private Control CreatePopupContent()
    {
        var stack = new StackPanel();
        RebuildPopupItems(stack);
        return new Border
        {
            MinWidth = MinWidth,
            MaxHeight = MaxDropDownHeight,
            Background = Background,
            CornerRadius = new CornerRadius(4),
            Child = new ScrollViewer
            {
                MaxHeight = MaxDropDownHeight,
                VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
                Content = stack
            }
        };
    }

    private void RebuildPopup()
    {
        if (_popup?.Child is Border { Child: ScrollViewer { Content: StackPanel stack } })
            RebuildPopupItems(stack);
    }

    private void RebuildPopupItems(StackPanel stack)
    {
        stack.Children.Clear();
        if (ItemsSource is null)
            return;
        foreach (var item in ItemsSource)
        {
            var button = new Button
            {
                MinHeight = 48,
                HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
                Background = Avalonia.Media.Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Content = new ContentPresenter { Content = item, ContentTemplate = ItemTemplate }
            };
            button.Click += (_, _) =>
            {
                SetCurrentValue(SelectedItemProperty, item);
                SetCurrentValue(IsDropDownOpenProperty, false);
            };
            stack.Children.Add(button);
        }
    }

    private void OnToggleClick(object? sender, RoutedEventArgs e) =>
        SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);

    private void OnPopupClosed(object? sender, EventArgs e) => SetCurrentValue(IsDropDownOpenProperty, false);
}
