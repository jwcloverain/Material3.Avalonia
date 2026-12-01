using System.Collections;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;

namespace Material3.Avalonia.Controls;

[TemplatePart("PART_ItemsHost", typeof(StackPanel))]
public sealed class M3TreeView : TemplatedControl
{
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<M3TreeView, IEnumerable?>(nameof(ItemsSource));
    public static readonly StyledProperty<object?> SelectedItemProperty =
        AvaloniaProperty.Register<M3TreeView, object?>(nameof(SelectedItem));
    public static readonly StyledProperty<string> ChildrenPathProperty =
        AvaloniaProperty.Register<M3TreeView, string>(nameof(ChildrenPath), "Children");
    public static readonly StyledProperty<string?> HeaderPathProperty =
        AvaloniaProperty.Register<M3TreeView, string?>(nameof(HeaderPath));

    private StackPanel? _itemsHost;
    private readonly HashSet<object> _expandedItems = new(ReferenceEqualityComparer.Instance);

    public IEnumerable? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    public object? SelectedItem { get => GetValue(SelectedItemProperty); set => SetValue(SelectedItemProperty, value); }
    public string ChildrenPath { get => GetValue(ChildrenPathProperty); set => SetValue(ChildrenPathProperty, value); }
    public string? HeaderPath { get => GetValue(HeaderPathProperty); set => SetValue(HeaderPathProperty, value); }
    public event EventHandler<M3TreeSelectionChangedEventArgs>? SelectedItemChanged;

    static M3TreeView()
    {
        ItemsSourceProperty.Changed.AddClassHandler<M3TreeView>((tree, _) => tree.Rebuild());
        ChildrenPathProperty.Changed.AddClassHandler<M3TreeView>((tree, _) => tree.Rebuild());
        HeaderPathProperty.Changed.AddClassHandler<M3TreeView>((tree, _) => tree.Rebuild());
        SelectedItemProperty.Changed.AddClassHandler<M3TreeView>((tree, args) =>
        {
            tree.Rebuild();
            tree.SelectedItemChanged?.Invoke(tree,
                new M3TreeSelectionChangedEventArgs(args.GetOldValue<object?>(), args.GetNewValue<object?>()));
        });
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _itemsHost = e.NameScope.Find<StackPanel>("PART_ItemsHost");
        Rebuild();
    }

    private void Rebuild()
    {
        if (_itemsHost is null)
            return;
        _itemsHost.Children.Clear();
        if (ItemsSource is not null)
            AddItems(_itemsHost, ItemsSource.Cast<object?>().Where(item => item is not null)!, 0);
    }

    private void AddItems(Panel host, IEnumerable<object?> items, int depth)
    {
        foreach (var item in items)
        {
            if (item is null)
                continue;
            var children = ReadProperty(item, ChildrenPath) as IEnumerable;
            var hasChildren = children?.Cast<object?>().Any() == true;
            var row = new Grid { ColumnDefinitions = { new ColumnDefinition(new GridLength(40)), new ColumnDefinition(GridLength.Star) } };
            row.Classes.Set("selected", ReferenceEquals(item, SelectedItem));
            row.Margin = new Thickness(depth * 16, 0, 0, 0);
            var expander = new Button
            {
                Content = _expandedItems.Contains(item) ? "⌄" : "›",
                IsVisible = hasChildren,
                Background = global::Avalonia.Media.Brushes.Transparent,
                BorderThickness = new Thickness(0),
                MinWidth = 40
            };
            expander.Click += (_, _) =>
            {
                if (!_expandedItems.Add(item))
                    _expandedItems.Remove(item);
                Rebuild();
            };
            var select = new Button
            {
                Content = ReadProperty(item, HeaderPath)?.ToString() ?? item.ToString(),
                HorizontalContentAlignment = global::Avalonia.Layout.HorizontalAlignment.Stretch,
                Background = global::Avalonia.Media.Brushes.Transparent,
                BorderThickness = new Thickness(0),
                MinHeight = 48
            };
            select.Classes.Add("m3-tree-item-label");
            if (ReferenceEquals(item, SelectedItem))
                select.Classes.Add("selected");
            select.Click += (_, _) => SetCurrentValue(SelectedItemProperty, item);
            Grid.SetColumn(select, 1);
            row.Children.Add(expander);
            row.Children.Add(select);
            host.Children.Add(row);
            if (hasChildren && _expandedItems.Contains(item))
                AddItems(host, children!.Cast<object?>(), depth + 1);
        }
    }

    private static object? ReadProperty(object item, string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return item;
        object? value = item;
        foreach (var segment in path.Split('.'))
            value = value?.GetType().GetProperty(segment, BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase)?.GetValue(value);
        return value;
    }
}

public sealed class M3TreeSelectionChangedEventArgs(object? oldItem, object? newItem) : EventArgs
{
    public object? OldItem { get; } = oldItem;
    public object? NewItem { get; } = newItem;
}
