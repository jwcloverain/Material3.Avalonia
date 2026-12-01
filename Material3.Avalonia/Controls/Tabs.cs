using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Presenters;

namespace Material3.Avalonia.Controls;

[TemplatePart("PART_TabHost", typeof(StackPanel))]
[TemplatePart("PART_SelectedContent", typeof(ContentPresenter))]
public class M3TabControl : TemplatedControl
{
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<M3TabControl, IEnumerable?>(nameof(ItemsSource));
    public static readonly StyledProperty<int> SelectedIndexProperty =
        AvaloniaProperty.Register<M3TabControl, int>(nameof(SelectedIndex), -1);
    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
        AvaloniaProperty.Register<M3TabControl, IDataTemplate?>(nameof(ItemTemplate));

    private StackPanel? _tabHost;
    private ContentPresenter? _selectedContent;

    public IEnumerable? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    public int SelectedIndex { get => GetValue(SelectedIndexProperty); set => SetValue(SelectedIndexProperty, value); }
    public IDataTemplate? ItemTemplate { get => GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }
    public event EventHandler<M3TabSelectionChangedEventArgs>? SelectionChanged;

    static M3TabControl()
    {
        ItemsSourceProperty.Changed.AddClassHandler<M3TabControl>((tabs, _) => tabs.Rebuild());
        ItemTemplateProperty.Changed.AddClassHandler<M3TabControl>((tabs, _) => tabs.Rebuild());
        SelectedIndexProperty.Changed.AddClassHandler<M3TabControl>((tabs, args) =>
        {
            tabs.CoerceSelectedIndex();
            tabs.Rebuild();
            tabs.SelectionChanged?.Invoke(tabs,
                new M3TabSelectionChangedEventArgs(args.GetOldValue<int>(), tabs.SelectedIndex));
        });
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _tabHost = e.NameScope.Find<StackPanel>("PART_TabHost");
        _selectedContent = e.NameScope.Find<ContentPresenter>("PART_SelectedContent");
        Rebuild();
    }

    private void CoerceSelectedIndex()
    {
        var count = ItemsSource?.Cast<object?>().Count() ?? 0;
        var index = count == 0 ? -1 : Math.Clamp(SelectedIndex, 0, count - 1);
        if (index != SelectedIndex)
            SetCurrentValue(SelectedIndexProperty, index);
    }

    private void Rebuild()
    {
        CoerceSelectedIndex();
        var items = ItemsSource?.Cast<object?>().ToList() ?? [];
        if (_tabHost is not null)
        {
            _tabHost.Children.Clear();
            for (var index = 0; index < items.Count; index++)
            {
                var item = items[index];
                var tab = item as M3TabItem;
                var button = new Button
                {
                    Content = tab?.Header ?? item?.ToString(),
                    MinHeight = 48,
                    MinWidth = 90,
                    Background = global::Avalonia.Media.Brushes.Transparent,
                    BorderThickness = new Thickness(0)
                };
                button.Classes.Set("selected", index == SelectedIndex);
                var selectedIndex = index;
                button.Click += (_, _) => SetCurrentValue(SelectedIndexProperty, selectedIndex);
                _tabHost.Children.Add(button);
            }
        }
        if (_selectedContent is not null)
        {
            var selected = SelectedIndex >= 0 ? items[SelectedIndex] : null;
            _selectedContent.Content = selected is M3TabItem tab ? tab.Content : selected;
            _selectedContent.ContentTemplate = selected is M3TabItem ? null : ItemTemplate;
        }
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
