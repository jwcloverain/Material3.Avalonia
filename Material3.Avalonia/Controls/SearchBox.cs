using Avalonia.Controls;
using Avalonia.Controls.Utils;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia;

namespace Material3.Avalonia.Controls;

/// <summary>Material-styled autocomplete search box.</summary>
public class M3SearchBox : AutoCompleteBox { }

public sealed class M3AutoCompleteSelectionAdapter : M3ListBox, ISelectionAdapter
{
    public new event EventHandler? SelectionChanged;
    public event EventHandler<RoutedEventArgs>? Commit;
    public event EventHandler<RoutedEventArgs>? Cancel;

    static M3AutoCompleteSelectionAdapter()
    {
        SelectedItemProperty.Changed.AddClassHandler<M3AutoCompleteSelectionAdapter>((adapter, _) =>
            adapter.SelectionChanged?.Invoke(adapter, EventArgs.Empty));
    }

    public M3AutoCompleteSelectionAdapter()
    {
        AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Bubble);
    }

    public void HandleKeyDown(KeyEventArgs e) => OnKeyDown(this, e);

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            Commit?.Invoke(this, new RoutedEventArgs());
        else if (e.Key == Key.Escape)
            Cancel?.Invoke(this, new RoutedEventArgs());
    }
}
