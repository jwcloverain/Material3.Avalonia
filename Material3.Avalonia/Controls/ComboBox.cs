using System.Collections;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Utilities;

namespace Material3.Avalonia.Controls;

[TemplatePart("PART_SelectedItem", typeof(ContentPresenter))]
[TemplatePart("PART_ToggleButton", typeof(Button))]
[TemplatePart("PART_Popup", typeof(Popup))]
public sealed class M3ComboBox : TemplatedControl, IWeakEventSubscriber<NotifyCollectionChangedEventArgs>
{
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<M3ComboBox, IEnumerable?>(nameof(ItemsSource));
    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
        AvaloniaProperty.Register<M3ComboBox, IDataTemplate?>(nameof(ItemTemplate));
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
    public IDataTemplate? ItemTemplate { get => GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }
    public object? SelectedItem { get => GetValue(SelectedItemProperty); set => SetValue(SelectedItemProperty, value); }
    public int SelectedIndex { get => GetValue(SelectedIndexProperty); set => SetValue(SelectedIndexProperty, value); }
    public bool IsDropDownOpen { get => GetValue(IsDropDownOpenProperty); set => SetValue(IsDropDownOpenProperty, value); }
    public string? PlaceholderText { get => GetValue(PlaceholderTextProperty); set => SetValue(PlaceholderTextProperty, value); }
    public double MaxDropDownHeight { get => GetValue(MaxDropDownHeightProperty); set => SetValue(MaxDropDownHeightProperty, value); }

    static M3ComboBox()
    {
        ItemsSourceProperty.Changed.AddClassHandler<M3ComboBox>((combo, args) => combo.OnItemsSourceChanged(args));
        ItemTemplateProperty.Changed.AddClassHandler<M3ComboBox>((combo, _) =>
        {
            combo.UpdateSelectionPresenter();
            if (combo.GetPopupItems() is { } items)
                items.ItemTemplate = combo.ItemTemplate;
        });
        SelectedItemProperty.Changed.AddClassHandler<M3ComboBox>((combo, _) => combo.SyncFromSelectedItem());
        SelectedIndexProperty.Changed.AddClassHandler<M3ComboBox>((combo, _) => combo.SyncFromSelectedIndex());
        IsDropDownOpenProperty.Changed.AddClassHandler<M3ComboBox>((combo, _) => combo.UpdatePopup());
    }

    public M3ComboBox()
    {
        if (OperatingSystem.IsAndroid())
            SizeChanged += (_, e) =>
            {
                if (_popup?.Child is Border surface)
                    surface.Width = e.NewSize.Width;
            };
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_toggleButton is not null)
            _toggleButton.Click -= OnToggleClick;
        if (_popup is not null)
        {
            _popup.Closed -= OnPopupClosed;
            _popup.IsOpen = false;
            ReleasePopupContent(_popup);
        }
        base.OnApplyTemplate(e);
        _selectedItemPresenter = e.NameScope.Find<ContentPresenter>("PART_SelectedItem");
        _toggleButton = e.NameScope.Find<Button>("PART_ToggleButton");
        _popup = e.NameScope.Find<Popup>("PART_Popup");
        if (_toggleButton is not null)
        {
            _toggleButton.Click += OnToggleClick;
            if (OperatingSystem.IsAndroid())
            {
                Grid.SetColumn(_toggleButton, 0);
                Grid.SetColumnSpan(_toggleButton, 2);
                _toggleButton.HorizontalAlignment = HorizontalAlignment.Stretch;
                _toggleButton.VerticalAlignment = VerticalAlignment.Stretch;
                _toggleButton.HorizontalContentAlignment = HorizontalAlignment.Right;
                _toggleButton.Padding = new Thickness(0, 0, 14, 0);
                if (_selectedItemPresenter is not null)
                {
                    _selectedItemPresenter.ZIndex = 1;
                    _selectedItemPresenter.IsHitTestVisible = false;
                }
            }
        }
        if (_popup is not null)
        {
            _popup.Closed += OnPopupClosed;
            UpdatePopup();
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
            WeakEvents.CollectionChanged.Unsubscribe(_notifyingItems, this);
        _notifyingItems = args.GetNewValue<IEnumerable?>() as INotifyCollectionChanged;
        if (_notifyingItems is not null)
            WeakEvents.CollectionChanged.Subscribe(_notifyingItems, this);
        SyncSelection();
        if (GetPopupItems() is { } items)
            items.ItemsSource = ItemsSource;
    }

    void IWeakEventSubscriber<NotifyCollectionChangedEventArgs>.OnEvent(
        object? sender, WeakEvent ev, NotifyCollectionChangedEventArgs e)
        => SyncSelection();

    private void SyncFromSelectedItem()
    {
        var index = SelectedItem is { } item ? IndexOfItem(item) : -1;
        if (SelectedIndex != index)
            SetCurrentValue(SelectedIndexProperty, index);
        UpdateSelectionPresenter();
    }

    private void SyncFromSelectedIndex()
    {
        var item = SelectedIndex >= 0 ? ItemsSource?.Cast<object?>().ElementAtOrDefault(SelectedIndex) : null;
        if (SelectedItem != item)
            SetCurrentValue(SelectedItemProperty, item);
        UpdateSelectionPresenter();
    }

    private void SyncSelection()
    {
        SetCurrentValue(SelectedIndexProperty, SelectedItem is { } item ? IndexOfItem(item) : -1);
        UpdateSelectionPresenter();
    }

    private int IndexOfItem(object item)
    {
        if (ItemsSource is null)
            return -1;
        var index = 0;
        foreach (var candidate in ItemsSource)
        {
            if (Equals(candidate, item))
                return index;
            index++;
        }
        return -1;
    }

    private void UpdateSelectionPresenter()
    {
        if (_selectedItemPresenter is null)
            return;
        _selectedItemPresenter.Content = SelectedItem ?? PlaceholderText;
        _selectedItemPresenter.ContentTemplate = SelectedItem is null ? null : ItemTemplate;
    }

    private Control CreatePopupContent()
    {
        var items = new DropDownItems { ItemsSource = ItemsSource, ItemTemplate = ItemTemplate };
        items.AddHandler(Button.ClickEvent, OnItemClick);
        var popupSurface = new Border
        {
            MinWidth = MinWidth,
            MaxHeight = MaxDropDownHeight,
            Background = Background,
            CornerRadius = new CornerRadius(4),
            Child = items
        };
        if (OperatingSystem.IsAndroid())
        {
            popupSurface.Width = Bounds.Width;
            items.Padding = new Thickness(0, 8);
        }
        return popupSurface;
    }

    private DropDownItems? GetPopupItems() => (_popup?.Child as Border)?.Child as DropDownItems;

    private void OnItemClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not DropDownItems items || e.Source is not Button button)
            return;
        var index = items.IndexFromContainer(button);
        if (index < 0)
            return;

        SetCurrentValue(SelectedItemProperty, items.ItemsView[index]);
        SetCurrentValue(IsDropDownOpenProperty, false);
    }

    private void OnToggleClick(object? sender, RoutedEventArgs e) =>
        SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);

    private void UpdatePopup()
    {
        if (_popup is null)
            return;
        if (IsDropDownOpen)
            _popup.Child ??= CreatePopupContent();
        _popup.IsOpen = IsDropDownOpen;
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        if (sender is Popup popup)
            ReleasePopupContent(popup);
        SetCurrentValue(IsDropDownOpenProperty, false);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        SetCurrentValue(IsDropDownOpenProperty, false);
        if (_popup is { } popup)
            ReleasePopupContent(popup);
        base.OnDetachedFromVisualTree(e);
    }

    private void ReleasePopupContent(Popup popup)
    {
        if (popup.Child is Border { Child: DropDownItems items })
        {
            items.RemoveHandler(Button.ClickEvent, OnItemClick);
            items.ItemsSource = null;
        }
        popup.Child = null;
    }

    private sealed class DropDownItems : ItemsControl
    {
        private static readonly FuncTemplate<Panel?> VirtualPanel = new(() => new VirtualizingStackPanel());
        private static readonly FuncControlTemplate<DropDownItems> ScrollTemplate = new((owner, scope) =>
            new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = new ItemsPresenter
                {
                    Name = "PART_ItemsPresenter",
                    ItemsPanel = VirtualPanel,
                    Margin = owner.Padding
                }.RegisterInNameScope(scope)
            });

        public DropDownItems() => Template = ScrollTemplate;

        protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
        {
            recycleKey = typeof(Button);
            return true;
        }

        protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) =>
            new DropDownItem();

        protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
        {
            base.PrepareContainerForItemOverride(container, item, index);
            var presenter = ((DropDownItem)container).ItemPresenter;
            presenter.Content = item;
            presenter.ContentTemplate = ItemTemplate;
        }

        protected override void ClearContainerForItemOverride(Control container)
        {
            var presenter = ((DropDownItem)container).ItemPresenter;
            presenter.Content = null;
            presenter.ContentTemplate = null;
            base.ClearContainerForItemOverride(container);
        }
    }

    private sealed class DropDownItem : Button
    {
        public ContentPresenter ItemPresenter { get; } = new();

        protected override Type StyleKeyOverride => typeof(Button);

        public DropDownItem()
        {
            MinHeight = 48;
            HorizontalContentAlignment = HorizontalAlignment.Stretch;
            Background = global::Avalonia.Media.Brushes.Transparent;
            BorderThickness = new Thickness(0);
            Content = ItemPresenter;
        }
    }
}
