using System.Collections;
using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Utilities;
using Avalonia.VisualTree;

namespace Material3.Avalonia.Controls;

/// <summary>A Material data table with column definitions and row selection.</summary>
public sealed class M3DataGrid : ContentControl, IWeakEventSubscriber<NotifyCollectionChangedEventArgs>
{
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<M3DataGrid, IEnumerable?>(nameof(ItemsSource));
    public static readonly StyledProperty<object?> SelectedItemProperty =
        AvaloniaProperty.Register<M3DataGrid, object?>(nameof(SelectedItem));
    public static readonly StyledProperty<double> RowHeightProperty =
        AvaloniaProperty.Register<M3DataGrid, double>(nameof(RowHeight), 52);
    public static readonly StyledProperty<double> ColumnHeaderHeightProperty =
        AvaloniaProperty.Register<M3DataGrid, double>(nameof(ColumnHeaderHeight), 48);

    private const int FirstBodyRow = 2;
    private const int OverscanRows = 2;
    private readonly AvaloniaList<M3DataGridColumn> _columns = [];
    private readonly Grid _table = new();
    private readonly ScrollViewer _scrollViewer;
    private readonly List<Border[]> _realized = [];
    private IList _rows = Array.Empty<object?>();
    private ColumnLayout[] _columnLayout = [];
    private INotifyCollectionChanged? _notifyingItems;
    private int _firstRealized;
    private bool _isAttached;
    private bool _hasAutoColumn;

    private readonly record struct ColumnLayout(string Header, GridLength Width, string? BindingPath, string[]? Segments);

    public IEnumerable? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    public object? SelectedItem { get => GetValue(SelectedItemProperty); set => SetValue(SelectedItemProperty, value); }
    public double RowHeight { get => GetValue(RowHeightProperty); set => SetValue(RowHeightProperty, value); }
    public double ColumnHeaderHeight { get => GetValue(ColumnHeaderHeightProperty); set => SetValue(ColumnHeaderHeightProperty, value); }
    public AvaloniaList<M3DataGridColumn> Columns => _columns;

    static M3DataGrid()
    {
        ItemsSourceProperty.Changed.AddClassHandler<M3DataGrid>((grid, _) => grid.OnItemsSourceChanged());
        RowHeightProperty.Changed.AddClassHandler<M3DataGrid>((grid, _) => grid.UpdateViewport());
        ColumnHeaderHeightProperty.Changed.AddClassHandler<M3DataGrid>((grid, _) => grid.UpdateViewport());
        SelectedItemProperty.Changed.AddClassHandler<M3DataGrid>((grid, _) => grid.UpdateSelectionState());
    }

    public M3DataGrid()
    {
        WeakEvents.CollectionChanged.Subscribe(_columns, this);
        _scrollViewer = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = _table
        };
        _scrollViewer.Bind(ThemeProperty, new DynamicResourceExtension(typeof(ScrollViewer)));
        Content = _scrollViewer;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _isAttached = true;
        _table.PointerPressed += OnTablePointerPressed;
        _scrollViewer.ScrollChanged += OnScrollChanged;
        RefreshRows();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _isAttached = false;
        _table.PointerPressed -= OnTablePointerPressed;
        _scrollViewer.ScrollChanged -= OnScrollChanged;
        ClearTable();
        _rows = Array.Empty<object?>();
        base.OnDetachedFromVisualTree(e);
    }

    private void OnItemsSourceChanged()
    {
        if (_notifyingItems is not null && !ReferenceEquals(_notifyingItems, _columns))
            WeakEvents.CollectionChanged.Unsubscribe(_notifyingItems, this);
        _notifyingItems = ItemsSource as INotifyCollectionChanged;
        if (_notifyingItems is not null && !ReferenceEquals(_notifyingItems, _columns))
            WeakEvents.CollectionChanged.Subscribe(_notifyingItems, this);
        RefreshRows();
    }

    void IWeakEventSubscriber<NotifyCollectionChangedEventArgs>.OnEvent(
        object? sender, WeakEvent ev, NotifyCollectionChangedEventArgs e) => RefreshRows();

    private void RefreshRows()
    {
        if (!_isAttached)
            return;
        if (!CanReuseColumns())
            BuildColumns();
        _rows = _columnLayout.Length == 0 ? Array.Empty<object?>() :
            ItemsSource as IList ?? ItemsSource?.Cast<object?>().ToArray() ?? Array.Empty<object?>();
        UpdateViewport(refreshContent: true);
    }

    private bool CanReuseColumns()
    {
        if (_columnLayout.Length != _columns.Count)
            return false;
        for (var index = 0; index < _columns.Count; index++)
        {
            var column = _columns[index];
            var layout = _columnLayout[index];
            if (layout.Header != column.Header || layout.Width != column.Width || layout.BindingPath != column.BindingPath)
                return false;
        }
        return true;
    }

    private void ClearTable()
    {
        foreach (var row in _realized)
            foreach (var cell in row)
                CellPresenter(cell).Content = null;
        _table.Children.Clear();
        _table.ColumnDefinitions.Clear();
        _table.RowDefinitions.Clear();
        _realized.Clear();
        _realized.TrimExcess();
        _columnLayout = [];
        _firstRealized = 0;
    }

    private void BuildColumns()
    {
        ClearTable();
        _hasAutoColumn = false;
        if (_columns.Count == 0)
            return;

        _table.RowDefinitions.Add(new RowDefinition());
        _table.RowDefinitions.Add(new RowDefinition());
        _table.RowDefinitions.Add(new RowDefinition());
        _columnLayout = new ColumnLayout[_columns.Count];
        for (var index = 0; index < _columns.Count; index++)
        {
            var column = _columns[index];
            var path = column.BindingPath;
            _columnLayout[index] = new ColumnLayout(column.Header, column.Width, path,
                string.IsNullOrWhiteSpace(path) ? null : path.Split('.'));
            _hasAutoColumn |= column.Width.IsAuto;
            _table.ColumnDefinitions.Add(new ColumnDefinition(column.Width));
            var header = CreateCell("m3-grid-header");
            CellPresenter(header).Content = column.Header;
            Grid.SetColumn(header, index);
            _table.Children.Add(header);
        }
    }

    private void OnScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if (e.Source == _scrollViewer && (e.OffsetDelta.Y != 0 || e.ViewportDelta.Y != 0))
            UpdateViewport();
    }

    private void UpdateViewport(bool refreshContent = false)
    {
        if (!_isAttached || _columnLayout.Length == 0)
            return;

        var rowHeight = RowHeight;
        var headerHeight = ColumnHeaderHeight;
        var (first, end) = GetRealizedRange(rowHeight, headerHeight);
        var count = end - first;
        var oldCount = _realized.Count;
        var oldFirst = _firstRealized;
        var definitions = _table.RowDefinitions;
        var headerLength = new GridLength(headerHeight);
        var bodyLength = new GridLength(rowHeight);
        var leadingSpace = new GridLength(first * rowHeight);
        var trailingSpace = new GridLength((_rows.Count - end) * rowHeight);
        if (!refreshContent && count == oldCount && first == oldFirst &&
            definitions[0].Height == headerLength && definitions[1].Height == leadingSpace &&
            definitions[^1].Height == trailingSpace && (count == 0 || definitions[FirstBodyRow].Height == bodyLength))
            return;

        definitions[0].Height = headerLength;
        definitions[1].Height = leadingSpace;
        while (definitions.Count > count + FirstBodyRow + 1)
            definitions.RemoveAt(definitions.Count - 2);
        while (definitions.Count < count + FirstBodyRow + 1)
            definitions.Insert(definitions.Count - 1, new RowDefinition());
        definitions[^1].Height = trailingSpace;

        // When the window moves, clear outgoing values before rebinding. A cell value can itself be a Control.
        if (first != oldFirst || refreshContent)
            for (var index = 0; index < oldCount; index++)
                foreach (var cell in _realized[index])
                    if (CellPresenter(cell).Content is Control)
                        CellPresenter(cell).Content = null;

        while (_realized.Count > count)
        {
            var row = _realized[^1];
            foreach (var cell in row)
            {
                CellPresenter(cell).Content = null;
                _table.Children.Remove(cell);
            }
            _realized.RemoveAt(_realized.Count - 1);
        }
        _firstRealized = first;
        for (var index = 0; index < count; index++)
        {
            definitions[index + FirstBodyRow].Height = bodyLength;
            if (index == _realized.Count)
                _realized.Add(CreateRow(index + FirstBodyRow));
            if (first != oldFirst || refreshContent || index >= oldCount)
                UpdateRow(_realized[index], _rows[first + index]);
        }
    }

    private (int First, int End) GetRealizedRange(double rowHeight, double headerHeight)
    {
        // Auto widths are calculated by Grid across the entire column so they stay stable during scrolling.
        if (_hasAutoColumn || rowHeight == 0 || !double.IsFinite(_scrollViewer.Viewport.Height))
            return (0, _rows.Count);

        var start = Math.Max(0, _scrollViewer.Offset.Y - headerHeight);
        var end = Math.Max(0, _scrollViewer.Offset.Y + _scrollViewer.Viewport.Height - headerHeight);
        var first = (int)Math.Clamp(Math.Floor(start / rowHeight) - OverscanRows, 0, _rows.Count);
        var last = (int)Math.Clamp(Math.Ceiling(end / rowHeight) + OverscanRows, first, _rows.Count);
        return (first, last);
    }

    private Border[] CreateRow(int gridRow)
    {
        var cells = new Border[_columnLayout.Length];
        for (var index = 0; index < cells.Length; index++)
        {
            var cell = CreateCell("m3-grid-cell");
            cell.Classes.Add("m3-grid-row");
            Grid.SetRow(cell, gridRow);
            Grid.SetColumn(cell, index);
            _table.Children.Add(cell);
            cells[index] = cell;
        }
        return cells;
    }

    private void UpdateRow(Border[] row, object? item)
    {
        var selected = Equals(item, SelectedItem);
        for (var index = 0; index < row.Length; index++)
        {
            var cell = row[index];
            CellPresenter(cell).Content = ReadCellValue(item, _columnLayout[index].Segments);
            cell.Classes.Set("selected", selected);
        }
    }

    private void OnTablePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var cell = e.Source as Visual;
        while (cell is not null && cell.GetVisualParent() != _table)
            cell = cell.GetVisualParent();

        if (cell is not Border border)
            return;
        var realizedIndex = Grid.GetRow(border) - FirstBodyRow;
        if ((uint)realizedIndex >= (uint)_realized.Count || _firstRealized + realizedIndex >= _rows.Count)
            return;

        SetCurrentValue(SelectedItemProperty, _rows[_firstRealized + realizedIndex]);
        e.Handled = true;
    }

    private static ContentPresenter CellPresenter(Border cell) => (ContentPresenter)cell.Child!;

    private static Border CreateCell(string styleClass)
    {
        var border = new Border
        {
            Child = new ContentPresenter
            {
                Padding = new Thickness(16, 8),
                VerticalContentAlignment = VerticalAlignment.Center,
                HorizontalContentAlignment = HorizontalAlignment.Stretch
            },
            BorderThickness = new Thickness(0, 0, 0, 1)
        };
        border.Classes.Add(styleClass);
        return border;
    }

    private void UpdateSelectionState()
    {
        for (var index = 0; index < _realized.Count && _firstRealized + index < _rows.Count; index++)
        {
            var selected = Equals(_rows[_firstRealized + index], SelectedItem);
            foreach (var cell in _realized[index])
                cell.Classes.Set("selected", selected);
        }
    }

    [UnconditionalSuppressMessage("Trimming", "IL2075",
        Justification = "Applications that trim must preserve the public model properties named by column BindingPath values.")]
    private static object? ReadCellValue(object? item, string[]? path)
    {
        if (item is null || path is null)
            return item;
        object? value = item;
        foreach (var segment in path)
        {
            if (value is null)
                return null;
            var property = value.GetType().GetProperty(segment,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
            value = property?.GetValue(value);
        }
        return value;
    }
}

public sealed class M3DataGridColumn
{
    public string Header { get; set; } = string.Empty;
    /// <summary>Gets or sets the path to the value displayed in this column.</summary>
    /// <remarks>In trimmed applications, preserve the public model properties referenced by this path.</remarks>
    public string? BindingPath { get; set; }
    public GridLength Width { get; set; } = GridLength.Star;
}
