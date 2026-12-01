using System.Collections;
using System.Collections.Specialized;
using System.Reflection;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Media;

namespace Material3.Avalonia.Controls;

/// <summary>A Material data table with column definitions and row selection.</summary>
public sealed class M3DataGrid : ContentControl
{
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<M3DataGrid, IEnumerable?>(nameof(ItemsSource));
    public static readonly StyledProperty<object?> SelectedItemProperty =
        AvaloniaProperty.Register<M3DataGrid, object?>(nameof(SelectedItem));
    public static readonly StyledProperty<double> RowHeightProperty =
        AvaloniaProperty.Register<M3DataGrid, double>(nameof(RowHeight), 52);
    public static readonly StyledProperty<double> ColumnHeaderHeightProperty =
        AvaloniaProperty.Register<M3DataGrid, double>(nameof(ColumnHeaderHeight), 48);

    private readonly AvaloniaList<M3DataGridColumn> _columns = [];
    private readonly Grid _table = new();
    private INotifyCollectionChanged? _notifyingItems;

    public IEnumerable? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    public object? SelectedItem { get => GetValue(SelectedItemProperty); set => SetValue(SelectedItemProperty, value); }
    public double RowHeight { get => GetValue(RowHeightProperty); set => SetValue(RowHeightProperty, value); }
    public double ColumnHeaderHeight { get => GetValue(ColumnHeaderHeightProperty); set => SetValue(ColumnHeaderHeightProperty, value); }
    public AvaloniaList<M3DataGridColumn> Columns => _columns;

    static M3DataGrid()
    {
        ItemsSourceProperty.Changed.AddClassHandler<M3DataGrid>((grid, args) => grid.OnItemsSourceChanged(args));
        RowHeightProperty.Changed.AddClassHandler<M3DataGrid>((grid, _) => grid.Rebuild());
        ColumnHeaderHeightProperty.Changed.AddClassHandler<M3DataGrid>((grid, _) => grid.Rebuild());
        SelectedItemProperty.Changed.AddClassHandler<M3DataGrid>((grid, _) => grid.UpdateSelectionState());
    }

    public M3DataGrid()
    {
        _columns.CollectionChanged += OnColumnsChanged;
        Content = new ScrollViewer
        {
            HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            Content = _table
        };
        Rebuild();
    }

    private void OnItemsSourceChanged(AvaloniaPropertyChangedEventArgs args)
    {
        if (_notifyingItems is not null)
            _notifyingItems.CollectionChanged -= OnItemsChanged;
        _notifyingItems = args.GetNewValue<IEnumerable?>() as INotifyCollectionChanged;
        if (_notifyingItems is not null)
            _notifyingItems.CollectionChanged += OnItemsChanged;
        Rebuild();
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e) => Rebuild();
    private void OnColumnsChanged(object? sender, NotifyCollectionChangedEventArgs e) => Rebuild();

    private void Rebuild()
    {
        _table.Children.Clear();
        _table.ColumnDefinitions.Clear();
        _table.RowDefinitions.Clear();
        if (_columns.Count == 0)
            return;

        foreach (var column in _columns)
            _table.ColumnDefinitions.Add(new ColumnDefinition(column.Width));
        var rows = ItemsSource?.Cast<object?>().ToList() ?? [];
        _table.RowDefinitions.Add(new RowDefinition(new GridLength(ColumnHeaderHeight)));
        for (var index = 0; index < rows.Count; index++)
            _table.RowDefinitions.Add(new RowDefinition(new GridLength(RowHeight)));

        for (var columnIndex = 0; columnIndex < _columns.Count; columnIndex++)
        {
            var header = CreateCell(_columns[columnIndex].Header, "m3-grid-header");
            Grid.SetColumn(header, columnIndex);
            _table.Children.Add(header);
        }

        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            var row = rows[rowIndex];
            for (var columnIndex = 0; columnIndex < _columns.Count; columnIndex++)
            {
                var cell = CreateCell(ReadCellValue(row, _columns[columnIndex].BindingPath), "m3-grid-cell");
                cell.Classes.Add("m3-grid-row");
                cell.Classes.Set("selected", Equals(row, SelectedItem));
                Grid.SetRow(cell, rowIndex + 1);
                Grid.SetColumn(cell, columnIndex);
                cell.PointerPressed += (_, e) =>
                {
                    SetCurrentValue(SelectedItemProperty, row);
                    e.Handled = true;
                };
                _table.Children.Add(cell);
            }
        }
    }

    private Border CreateCell(object? value, string styleClass)
    {
        var presenter = new ContentPresenter
        {
            Content = value,
            Padding = new Thickness(16, 8),
            VerticalContentAlignment = global::Avalonia.Layout.VerticalAlignment.Center,
            HorizontalContentAlignment = global::Avalonia.Layout.HorizontalAlignment.Stretch
        };
        var border = new Border
        {
            Child = presenter,
            BorderThickness = new Thickness(0, 0, 0, 1)
        };
        border.Classes.Add(styleClass);
        return border;
    }

    private void UpdateSelectionState()
    {
        foreach (var cell in _table.Children)
        {
            if (cell is Border border && border.Classes.Contains("m3-grid-row"))
            {
                var rowIndex = Grid.GetRow(border) - 1;
                var row = ItemsSource?.Cast<object?>().ElementAtOrDefault(rowIndex);
                border.Classes.Set("selected", Equals(row, SelectedItem));
            }
        }
    }

    private static object? ReadCellValue(object? item, string? path)
    {
        if (item is null || string.IsNullOrWhiteSpace(path))
            return item;
        object? value = item;
        foreach (var segment in path.Split('.'))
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
    public string? BindingPath { get; set; }
    public GridLength Width { get; set; } = GridLength.Star;
}
