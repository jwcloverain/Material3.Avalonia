using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Material3.Avalonia.Controls;

public class M3ListBox : SelectingItemsControl
{
    public new static readonly StyledProperty<IBrush?> BackgroundProperty =
        AvaloniaProperty.Register<M3ListBox, IBrush?>(nameof(Background));
    public new static readonly StyledProperty<IBrush?> BorderBrushProperty =
        AvaloniaProperty.Register<M3ListBox, IBrush?>(nameof(BorderBrush));
    public new static readonly StyledProperty<Thickness> BorderThicknessProperty =
        AvaloniaProperty.Register<M3ListBox, Thickness>(nameof(BorderThickness));
    public new static readonly StyledProperty<CornerRadius> CornerRadiusProperty =
        AvaloniaProperty.Register<M3ListBox, CornerRadius>(nameof(CornerRadius));
    public new static readonly StyledProperty<Thickness> PaddingProperty =
        AvaloniaProperty.Register<M3ListBox, Thickness>(nameof(Padding));

    public new IBrush? Background { get => GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }
    public new IBrush? BorderBrush { get => GetValue(BorderBrushProperty); set => SetValue(BorderBrushProperty, value); }
    public new Thickness BorderThickness { get => GetValue(BorderThicknessProperty); set => SetValue(BorderThicknessProperty, value); }
    public new CornerRadius CornerRadius { get => GetValue(CornerRadiusProperty); set => SetValue(CornerRadiusProperty, value); }
    public new Thickness Padding { get => GetValue(PaddingProperty); set => SetValue(PaddingProperty, value); }

    static M3ListBox()
    {
        SelectingItemsControl.SelectedIndexProperty.Changed.AddClassHandler<M3ListBox>((list, _) => list.UpdateSelectedContainer());
        SelectingItemsControl.SelectedItemProperty.Changed.AddClassHandler<M3ListBox>((list, _) => list.UpdateSelectedContainer());
    }

    public M3ListBox()
    {
        AddHandler(InputElement.PointerPressedEvent, OnContainerPointerPressed, RoutingStrategies.Bubble);
        AddHandler(InputElement.KeyDownEvent, OnListKeyDown, RoutingStrategies.Tunnel);
    }

    protected override Type StyleKeyOverride => typeof(M3ListBox);

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) =>
        item is M3ListBoxItem ? (Control)item : new M3ListBoxItem();

    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        base.PrepareContainerForItemOverride(container, item, index);
        if (container is M3ListBoxItem listItem)
            listItem.Classes.Set("selected", index == SelectedIndex);
    }

    private void OnContainerPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var control = e.Source as Control;
        while (control is not null && control != this)
        {
            var index = IndexFromContainer(control);
            if (index >= 0)
            {
                SetCurrentValue(SelectedIndexProperty, index);
                SetCurrentValue(SelectedItemProperty, Items[index]);
                if (control is M3ListBoxItem item)
                    item.Classes.Add("selected");
                e.Handled = true;
                return;
            }
            control = control.GetVisualParent() as Control;
        }
    }

    private void OnListKeyDown(object? sender, KeyEventArgs e)
    {
        // Navigation belongs to the list when focus is on one of its rows, not inside a row's content.
        if (e.Source != this && (e.Source is not M3ListBoxItem item || IndexFromContainer(item) < 0))
            return;

        var count = ItemCount;
        if (count == 0)
            return;
        var nextIndex = e.Key switch
        {
            Key.Down or Key.Right => Math.Min(count - 1, Math.Max(0, SelectedIndex + 1)),
            Key.Up or Key.Left => Math.Max(0, SelectedIndex - 1),
            Key.Home => 0,
            Key.End => count - 1,
            _ => -1
        };
        if (nextIndex < 0)
            return;
        SetCurrentValue(SelectedIndexProperty, nextIndex);
        ScrollIntoView(nextIndex);
        ContainerFromIndex(nextIndex)?.Focus(NavigationMethod.Directional);
        e.Handled = true;
    }

    private void UpdateSelectedContainer()
    {
        var selected = SelectedIndex >= 0 ? ContainerFromIndex(SelectedIndex) : null;
        foreach (var control in GetRealizedContainers())
        {
            if (control is M3ListBoxItem container)
                container.Classes.Set("selected", ReferenceEquals(container, selected));
        }
    }
}

public class M3ListBoxItem : ListBoxItem
{
    protected override Type StyleKeyOverride => typeof(M3ListBoxItem);
}
