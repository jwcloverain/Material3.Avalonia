using System.Collections;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Utilities;

namespace Material3.Avalonia.Controls;

/// <summary>A Material table view for read-only tabular data.</summary>
public sealed class M3TableView : ContentControl, IWeakEventSubscriber<NotifyCollectionChangedEventArgs>
{
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<M3TableView, IEnumerable?>(nameof(ItemsSource));

    private readonly AvaloniaList<M3TableViewColumn> _columns = [];
    private readonly M3DataGrid _table = new();

    public IEnumerable? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    public AvaloniaList<M3TableViewColumn> Columns => _columns;

    static M3TableView()
    {
        ItemsSourceProperty.Changed.AddClassHandler<M3TableView>((view, args) =>
            view._table.SetCurrentValue(M3DataGrid.ItemsSourceProperty, args.GetNewValue<IEnumerable?>()));
    }

    public M3TableView()
    {
        WeakEvents.CollectionChanged.Subscribe(_columns, this);
        _table.Classes.Add("m3-table-view-grid");
        Content = _table;
    }

    void IWeakEventSubscriber<NotifyCollectionChangedEventArgs>.OnEvent(
        object? sender, WeakEvent ev, NotifyCollectionChangedEventArgs e) => SyncColumns();

    private void SyncColumns()
    {
        _table.Columns.Clear();
        _table.Columns.AddRange(_columns.Select(column => new M3DataGridColumn
        {
            Header = column.Header,
            BindingPath = column.BindingPath,
            Width = column.Width
        }));
    }
}

public sealed class M3TableViewColumn
{
    public string Header { get; set; } = string.Empty;
    public string? BindingPath { get; set; }
    public GridLength Width { get; set; } = GridLength.Star;
}
