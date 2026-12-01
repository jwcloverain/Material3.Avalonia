using Avalonia;
using Avalonia.Controls;

namespace Material3.Avalonia.Controls;

/// <summary>A selectable Material segmented button group.</summary>
public sealed class SegmentedButtonGroup : M3ListBox
{
    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<SegmentedButtonGroup, Orientation>(nameof(Orientation), Orientation.Horizontal);

    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    static SegmentedButtonGroup()
    {
        OrientationProperty.Changed.AddClassHandler<SegmentedButtonGroup>((group, args) =>
        {
            group.Classes.Set("vertical", args.GetNewValue<Orientation>() == Orientation.Vertical);
            group.Classes.Set("horizontal", args.GetNewValue<Orientation>() == Orientation.Horizontal);
        });
    }

    public SegmentedButtonGroup()
    {
        Classes.Add("horizontal");
        SelectionMode = SelectionMode.Single;
    }

    protected override Type StyleKeyOverride => typeof(SegmentedButtonGroup);

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey)
    {
        return item is SegmentedButton or SegmentedListItem
            ? base.CreateContainerForItemOverride(item, index, recycleKey)
            : new SegmentedButton();
    }

    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        base.PrepareContainerForItemOverride(container, item, index);
        UpdateContainerClasses(container, index);
    }

    protected override void ContainerForItemPreparedOverride(Control container, object? item, int index)
    {
        base.ContainerForItemPreparedOverride(container, item, index);
        UpdateRealizedContainerClasses();
    }

    protected override void ContainerIndexChangedOverride(Control container, int oldIndex, int newIndex)
    {
        base.ContainerIndexChangedOverride(container, oldIndex, newIndex);
        UpdateRealizedContainerClasses();
    }

    private void UpdateRealizedContainerClasses()
    {
        for (var index = 0; index < ItemCount; index++)
        {
            if (ContainerFromIndex(index) is { } container)
                UpdateContainerClasses(container, index);
        }
    }

    private void UpdateContainerClasses(Control container, int index)
    {
        container.Classes.Set("m3-segment-first", index == 0);
        container.Classes.Set("m3-segment-last", index == ItemCount - 1);
        container.Classes.Set("m3-segment-middle", index > 0 && index < ItemCount - 1);
    }
}

/// <summary>A selectable Material segmented button item.</summary>
public sealed class SegmentedButton : ListBoxItem
{
    protected override Type StyleKeyOverride => typeof(SegmentedButton);
}

/// <summary>A selectable Material segmented list item.</summary>
public sealed class SegmentedListItem : ListBoxItem
{
    protected override Type StyleKeyOverride => typeof(SegmentedListItem);
}
