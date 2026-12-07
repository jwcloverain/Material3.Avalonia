using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Material3.Avalonia.Controls;

/// <summary>Base control for Material chips.</summary>
public abstract class ChipBase : Button
{
    public static readonly StyledProperty<object?> LeadingContentProperty =
        AvaloniaProperty.Register<ChipBase, object?>(nameof(LeadingContent));

    public static readonly StyledProperty<object?> TrailingContentProperty =
        AvaloniaProperty.Register<ChipBase, object?>(nameof(TrailingContent));

    public static readonly StyledProperty<bool> IsSelectedProperty =
        AvaloniaProperty.Register<ChipBase, bool>(nameof(IsSelected));

    public static readonly StyledProperty<IBrush?> SelectedBackgroundProperty =
        AvaloniaProperty.Register<ChipBase, IBrush?>(nameof(SelectedBackground));

    public object? LeadingContent
    {
        get => GetValue(LeadingContentProperty);
        set => SetValue(LeadingContentProperty, value);
    }

    public object? TrailingContent
    {
        get => GetValue(TrailingContentProperty);
        set => SetValue(TrailingContentProperty, value);
    }

    public bool IsSelected
    {
        get => GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    public IBrush? SelectedBackground
    {
        get => GetValue(SelectedBackgroundProperty);
        set => SetValue(SelectedBackgroundProperty, value);
    }

    static ChipBase()
    {
        IsSelectedProperty.Changed.AddClassHandler<ChipBase>((chip, args) =>
            chip.Classes.Set("selected", args.GetNewValue<bool>()));
    }

    protected ChipBase()
    {
        if (OperatingSystem.IsAndroid())
            Classes.Add("android");
    }

    protected override Type StyleKeyOverride => GetType();
}

/// <summary>An action chip with an optional leading icon.</summary>
public sealed class AssistChip : ChipBase
{
}

/// <summary>A chip that suggests a likely action or search.</summary>
public sealed class SuggestionChip : ChipBase
{
}

/// <summary>A chip that toggles a filter selection when activated.</summary>
public sealed class FilterChip : ChipBase
{
    protected override void OnClick()
    {
        SetCurrentValue(IsSelectedProperty, !IsSelected);
        base.OnClick();
    }
}

/// <summary>A chip representing user-provided input.</summary>
public sealed class InputChip : ChipBase
{
}
