using System.Collections;
using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Utilities;
using Avalonia.VisualTree;

namespace Material3.Avalonia.Controls;

[TemplatePart("PART_ItemsHost", typeof(StackPanel))]
[TemplatePart("PART_VirtualItemsHost", typeof(ContentControl))]
public sealed class M3TreeView : TemplatedControl, IWeakEventSubscriber<NotifyCollectionChangedEventArgs>
{
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<M3TreeView, IEnumerable?>(nameof(ItemsSource));
    public static readonly StyledProperty<object?> SelectedItemProperty =
        AvaloniaProperty.Register<M3TreeView, object?>(nameof(SelectedItem));
    public static readonly StyledProperty<string> ChildrenPathProperty =
        AvaloniaProperty.Register<M3TreeView, string>(nameof(ChildrenPath), "Children");
    public static readonly StyledProperty<string?> HeaderPathProperty =
        AvaloniaProperty.Register<M3TreeView, string?>(nameof(HeaderPath));

    private static readonly object Expanded = new();
    private readonly ConditionalWeakTable<object, object> _expandedItems = new();
    private readonly AvaloniaList<Entry> _entries = [];
    private INotifyCollectionChanged? _notifyingItems;
    private ContentControl? _virtualHost;
    private StackPanel? _legacyHost;
    private TreeItems? _itemsControl;
    private string[]? _childrenPath = ["Children"];
    private string[]? _headerPath;
    private bool _attached;

    private sealed class Entry(object item, int depth)
    {
        public object? Item { get; set; } = item;
        public int Depth { get; } = depth;
    }

    public IEnumerable? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    public object? SelectedItem { get => GetValue(SelectedItemProperty); set => SetValue(SelectedItemProperty, value); }
    /// <summary>Gets or sets the path to the child collection on each node.</summary>
    /// <remarks>In trimmed applications, preserve the public model properties referenced by this path.</remarks>
    public string ChildrenPath { get => GetValue(ChildrenPathProperty); set => SetValue(ChildrenPathProperty, value); }
    /// <summary>Gets or sets the path to the value displayed for each node.</summary>
    /// <remarks>In trimmed applications, preserve the public model properties referenced by this path.</remarks>
    public string? HeaderPath { get => GetValue(HeaderPathProperty); set => SetValue(HeaderPathProperty, value); }
    public event EventHandler<M3TreeSelectionChangedEventArgs>? SelectedItemChanged;

    static M3TreeView()
    {
        ItemsSourceProperty.Changed.AddClassHandler<M3TreeView>((tree, _) => tree.OnItemsSourceChanged());
        ChildrenPathProperty.Changed.AddClassHandler<M3TreeView>((tree, _) =>
        {
            tree._childrenPath = SplitPath(tree.ChildrenPath);
            tree.Rebuild();
        });
        HeaderPathProperty.Changed.AddClassHandler<M3TreeView>((tree, _) =>
        {
            tree._headerPath = SplitPath(tree.HeaderPath);
            tree.RefreshRows();
        });
        SelectedItemProperty.Changed.AddClassHandler<M3TreeView>((tree, args) =>
        {
            foreach (var row in tree.RealizedRows())
                row.UpdateSelection(tree.SelectedItem);
            tree.SelectedItemChanged?.Invoke(tree,
                new M3TreeSelectionChangedEventArgs(args.GetOldValue<object?>(), args.GetNewValue<object?>()));
        });
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        ReleaseItemsControl();
        _legacyHost?.RemoveHandler(Button.ClickEvent, OnRowClick);
        base.OnApplyTemplate(e);
        _virtualHost = e.NameScope.Find<ContentControl>("PART_VirtualItemsHost");
        _legacyHost = e.NameScope.Find<StackPanel>("PART_ItemsHost");
        _legacyHost?.AddHandler(Button.ClickEvent, OnRowClick);
        if (_attached)
            Rebuild();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _attached = true;
        Rebuild();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _attached = false;
        ReleaseItemsControl();
        base.OnDetachedFromVisualTree(e);
    }

    private void ReleaseItemsControl()
    {
        if (_itemsControl is { } items)
        {
            foreach (var row in items.GetRealizedContainers().OfType<TreeRow>())
                row.Clear();
            items.RemoveHandler(Button.ClickEvent, OnRowClick);
            items.ItemsSource = null;
            if (_virtualHost is not null)
                _virtualHost.Content = null;
            _itemsControl = null;
        }
        ClearLegacyRows();
        ClearEntries();
        _entries.Capacity = 0;
    }

    private void OnItemsSourceChanged()
    {
        if (_notifyingItems is not null)
            WeakEvents.CollectionChanged.Unsubscribe(_notifyingItems, this);
        _notifyingItems = ItemsSource as INotifyCollectionChanged;
        if (_notifyingItems is not null)
            WeakEvents.CollectionChanged.Subscribe(_notifyingItems, this);
        Rebuild();
    }

    void IWeakEventSubscriber<NotifyCollectionChangedEventArgs>.OnEvent(
        object? sender, WeakEvent ev, NotifyCollectionChangedEventArgs e) => Rebuild();

    private void Rebuild()
    {
        if (!_attached || _virtualHost is null && _legacyHost is null)
            return;

        List<Entry> entries = [];
        if (ItemsSource is { } items)
            AddEntries(entries, items, 0, new HashSet<object>(ReferenceEqualityComparer.Instance));
        foreach (var row in RealizedRows())
            row.Clear();
        ClearEntries();
        _entries.AddRange(entries);
        if (_virtualHost is not null && _itemsControl is null)
        {
            _itemsControl = new TreeItems(this) { ItemsSource = _entries };
            _itemsControl.AddHandler(Button.ClickEvent, OnRowClick);
            _virtualHost.Content = _itemsControl;
        }
        UpdateLegacyRows();
    }

    private void ClearEntries()
    {
        foreach (var entry in _entries)
            entry.Item = null;
        _entries.Clear();
    }

    private void AddEntries(List<Entry> result, IEnumerable source, int depth, HashSet<object> ancestors)
    {
        foreach (var item in source)
        {
            if (item is null || ancestors.Contains(item))
                continue;
            result.Add(new Entry(item, depth));
            if (_expandedItems.TryGetValue(item, out _) && ReadProperty(item, _childrenPath) is IEnumerable children)
            {
                ancestors.Add(item);
                AddEntries(result, children, depth + 1, ancestors);
                ancestors.Remove(item);
            }
        }
    }

    private void ToggleBranch(TreeRow row)
    {
        var index = _itemsControl?.IndexFromContainer(row) ?? _legacyHost?.Children.IndexOf(row) ?? -1;
        if ((uint)index >= (uint)_entries.Count)
            return;

        var entry = _entries[index];
        if (entry.Item is not { } item)
            return;
        var expanded = !_expandedItems.Remove(item);
        if (expanded)
            _expandedItems.Add(item, Expanded);

        // The expansion state is shared if the same object appears more than once.
        for (var other = 0; other < _entries.Count; other++)
        {
            if (other != index && ReferenceEquals(_entries[other].Item, item))
            {
                Rebuild();
                return;
            }
        }

        if (expanded && ReadProperty(item, _childrenPath) is IEnumerable children)
        {
            var ancestors = new HashSet<object>(ReferenceEqualityComparer.Instance) { item };
            var depth = entry.Depth;
            for (var previous = index - 1; previous >= 0 && depth > 0; previous--)
            {
                var ancestor = _entries[previous];
                if (ancestor.Depth < depth && ancestor.Item is { } parent)
                {
                    ancestors.Add(parent);
                    depth = ancestor.Depth;
                }
            }
            List<Entry> added = [];
            AddEntries(added, children, entry.Depth + 1, ancestors);
            _entries.InsertRange(index + 1, added);
        }
        else
        {
            var end = index + 1;
            while (end < _entries.Count && _entries[end].Depth > entry.Depth)
                end++;
            for (var removed = index + 1; removed < end; removed++)
                _entries[removed].Item = null;
            _entries.RemoveRange(index + 1, end - index - 1);
        }

        row.UpdateExpansion(expanded);
        UpdateLegacyRows();
    }

    private void OnRowClick(object? sender, RoutedEventArgs e)
    {
        if (e.Source is not Button button || button.GetVisualParent() is not TreeRow { Item: { } item } row ||
            (_itemsControl?.IndexFromContainer(row) ?? _legacyHost?.Children.IndexOf(row) ?? -1) < 0)
            return;

        if (row.Expander == button)
            ToggleBranch(row);
        else if (row.Label == button)
            SetCurrentValue(SelectedItemProperty, item);
    }

    private IEnumerable<TreeRow> RealizedRows() => _itemsControl is { } items
        ? items.GetRealizedContainers().OfType<TreeRow>()
        : _legacyHost?.Children.OfType<TreeRow>() ?? Enumerable.Empty<TreeRow>();

    private void RefreshRows()
    {
        foreach (var row in RealizedRows())
            row.UpdateHeader(_headerPath);
    }

    private void ClearLegacyRows()
    {
        if (_legacyHost is not { } host)
            return;
        foreach (var row in host.Children.OfType<TreeRow>())
            row.Clear();
        host.Children.Clear();
    }

    private void UpdateLegacyRows()
    {
        if (_virtualHost is not null || _legacyHost is not { } host)
            return;
        ClearLegacyRows();
        foreach (var entry in _entries)
        {
            var row = new TreeRow();
            PrepareRow(row, entry);
            host.Children.Add(row);
        }
    }

    private void PrepareRow(TreeRow row, Entry entry)
    {
        if (entry.Item is not { } item)
        {
            row.Clear();
            return;
        }
        row.Item = item;
        row.Margin = new Thickness(entry.Depth * 16, 0, 0, 0);
        row.Expander.IsVisible = ReadProperty(item, _childrenPath) is IEnumerable children &&
                                 children.Cast<object?>().Any();
        row.UpdateExpansion(_expandedItems.TryGetValue(item, out _));
        row.UpdateHeader(_headerPath);
        row.UpdateSelection(SelectedItem);
    }

    private static string[]? SplitPath(string? path) =>
        string.IsNullOrWhiteSpace(path) ? null : path.Split('.');

    [UnconditionalSuppressMessage("Trimming", "IL2075",
        Justification = "Applications that trim must preserve the public model properties named by ChildrenPath and HeaderPath.")]
    private static object? ReadProperty(object item, string[]? path)
    {
        if (path is null)
            return item;
        object? value = item;
        foreach (var segment in path)
            value = value?.GetType().GetProperty(segment, BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase)?.GetValue(value);
        return value;
    }

    private sealed class TreeItems : ItemsControl
    {
        private static readonly FuncTemplate<Panel?> VirtualPanel = new(() => new VirtualizingStackPanel());
        private static readonly FuncControlTemplate<TreeItems> PresenterTemplate = new((_, scope) =>
            new ItemsPresenter { Name = "PART_ItemsPresenter", ItemsPanel = VirtualPanel }.RegisterInNameScope(scope));

        private readonly M3TreeView _tree;

        public TreeItems(M3TreeView tree)
        {
            _tree = tree;
            Template = PresenterTemplate;
        }

        protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
        {
            recycleKey = typeof(TreeRow);
            return true;
        }

        protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) =>
            new TreeRow();

        protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
        {
            _tree.PrepareRow((TreeRow)container, (Entry)item!);
        }

        protected override void ClearContainerForItemOverride(Control container) => ((TreeRow)container).Clear();
    }

    private sealed class TreeRow : Grid
    {
        public Button Expander { get; }
        public Button Label { get; }
        public object? Item { get; set; }

        public TreeRow()
        {
            ColumnDefinitions.Add(new ColumnDefinition(new GridLength(40)));
            ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            Expander = new Button { Background = Brushes.Transparent, BorderThickness = new Thickness(0), MinWidth = 40 };
            Label = new Button
            {
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                MinHeight = 48
            };
            Label.Classes.Add("m3-tree-item-label");
            Grid.SetColumn(Label, 1);
            Children.Add(Expander);
            Children.Add(Label);
        }

        public void Clear()
        {
            Item = null;
            Label.Content = null;
        }

        public void UpdateExpansion(bool expanded) => Expander.Content = expanded ? "⌄" : "›";

        public void UpdateSelection(object? selectedItem)
        {
            var selected = Item is not null && ReferenceEquals(Item, selectedItem);
            Classes.Set("selected", selected);
            Label.Classes.Set("selected", selected);
        }

        public void UpdateHeader(string[]? path) =>
            Label.Content = Item is { } item ? ReadProperty(item, path)?.ToString() ?? item.ToString() : null;
    }
}

public sealed class M3TreeSelectionChangedEventArgs(object? oldItem, object? newItem) : EventArgs
{
    public object? OldItem { get; } = oldItem;
    public object? NewItem { get; } = newItem;
}
