using System.Collections;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Presenters;
using Avalonia.Interactivity;
using Avalonia.Utilities;

namespace Material3.Avalonia.Controls;

[TemplatePart("PART_TabHost", typeof(StackPanel))]
[TemplatePart("PART_SelectedContent", typeof(ContentPresenter))]
public class M3TabControl : TemplatedControl, IWeakEventSubscriber<NotifyCollectionChangedEventArgs>
{
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<M3TabControl, IEnumerable?>(nameof(ItemsSource));
    public static readonly StyledProperty<int> SelectedIndexProperty =
        AvaloniaProperty.Register<M3TabControl, int>(nameof(SelectedIndex), -1);
    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
        AvaloniaProperty.Register<M3TabControl, IDataTemplate?>(nameof(ItemTemplate));

    private StackPanel? _tabHost;
    private ContentPresenter? _selectedContent;
    private IList _items = Array.Empty<object?>();
    private INotifyCollectionChanged? _notifyingItems;

    public IEnumerable? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    public int SelectedIndex { get => GetValue(SelectedIndexProperty); set => SetValue(SelectedIndexProperty, value); }
    public IDataTemplate? ItemTemplate { get => GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }
    public event EventHandler<M3TabSelectionChangedEventArgs>? SelectionChanged;

    static M3TabControl()
    {
        ItemsSourceProperty.Changed.AddClassHandler<M3TabControl>((tabs, _) => tabs.OnItemsSourceChanged());
        ItemTemplateProperty.Changed.AddClassHandler<M3TabControl>((tabs, _) => tabs.UpdateContent());
        SelectedIndexProperty.Changed.AddClassHandler<M3TabControl>((tabs, args) =>
        {
            tabs.CoerceSelectedIndex();
            var previous = args.GetOldValue<int>();
            tabs.SetHeaderSelection(previous, false);
            tabs.SetHeaderSelection(tabs.SelectedIndex, true);
            tabs.UpdateContent();
            tabs.SelectionChanged?.Invoke(tabs,
                new M3TabSelectionChangedEventArgs(previous, tabs.SelectedIndex));
        });
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_tabHost is not null)
        {
            _tabHost.RemoveHandler(Button.ClickEvent, OnHeaderClick);
            _tabHost.Children.Clear();
        }
        if (_selectedContent is not null)
            _selectedContent.Content = null;
        base.OnApplyTemplate(e);
        _tabHost = e.NameScope.Find<StackPanel>("PART_TabHost");
        _tabHost?.AddHandler(Button.ClickEvent, OnHeaderClick);
        _selectedContent = e.NameScope.Find<ContentPresenter>("PART_SelectedContent");
        Rebuild();
    }

    private void OnItemsSourceChanged()
    {
        if (_notifyingItems is not null)
            WeakEvents.CollectionChanged.Unsubscribe(_notifyingItems, this);
        _notifyingItems = ItemsSource as INotifyCollectionChanged;
        if (_notifyingItems is not null)
            WeakEvents.CollectionChanged.Subscribe(_notifyingItems, this);
        RefreshItems();
    }

    void IWeakEventSubscriber<NotifyCollectionChangedEventArgs>.OnEvent(
        object? sender, WeakEvent ev, NotifyCollectionChangedEventArgs e) => RefreshItems();

    private void RefreshItems()
    {
        _items = ItemsSource as IList ?? ItemsSource?.Cast<object?>().ToArray() ?? Array.Empty<object?>();
        Rebuild();
    }

    private void CoerceSelectedIndex()
    {
        var count = _items.Count;
        var index = count == 0 ? -1 : Math.Clamp(SelectedIndex, 0, count - 1);
        if (index != SelectedIndex)
            SetCurrentValue(SelectedIndexProperty, index);
    }

    private void Rebuild()
    {
        CoerceSelectedIndex();
        if (_tabHost is not null)
        {
            _tabHost.Children.Clear();
            for (var index = 0; index < _items.Count; index++)
            {
                var item = _items[index];
                var tab = item as M3TabItem;
                var button = new Button
                {
                    Content = tab?.Header ?? item?.ToString(),
                    MinHeight = 48,
                    MinWidth = 90
                };
                button.Classes.Add("m3-tab-header");
                button.Classes.Set("selected", index == SelectedIndex);
                _tabHost.Children.Add(button);
            }
        }
        UpdateContent();
    }

    private void SetHeaderSelection(int index, bool isSelected)
    {
        if (_tabHost is not null && index >= 0 && index < _tabHost.Children.Count)
            _tabHost.Children[index].Classes.Set("selected", isSelected);
    }

    private void OnHeaderClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not StackPanel host || e.Source is not Button button)
            return;

        var index = host.Children.IndexOf(button);
        if (index >= 0)
            SetCurrentValue(SelectedIndexProperty, index);
    }

    private void UpdateContent()
    {
        if (_selectedContent is null)
            return;
        var selected = SelectedIndex >= 0 && SelectedIndex < _items.Count ? _items[SelectedIndex] : null;
        _selectedContent.Content = selected is M3TabItem tab ? tab.Content : selected;
        _selectedContent.ContentTemplate = selected is M3TabItem ? null : ItemTemplate;
    }
}

public sealed class M3TabItem
{
    public object? Header { get; set; }
    public object? Content { get; set; }
}

public sealed class M3TabSelectionChangedEventArgs(int oldIndex, int newIndex) : EventArgs
{
    public int OldIndex { get; } = oldIndex;
    public int NewIndex { get; } = newIndex;
}
