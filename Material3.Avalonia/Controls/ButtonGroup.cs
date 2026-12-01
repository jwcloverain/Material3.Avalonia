using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace Material3.Avalonia.Controls;

/// <summary>Groups Material buttons into a connected horizontal or vertical set.</summary>
public sealed class ButtonGroup : StackPanel
{
    public ButtonGroup()
    {
        Orientation = Orientation.Horizontal;
        Spacing = 0;
        Children.CollectionChanged += (_, _) => UpdateChildClasses();
        UpdateOrientationClass();
    }

    static ButtonGroup()
    {
        OrientationProperty.Changed.AddClassHandler<ButtonGroup>((group, _) =>
        {
            group.UpdateOrientationClass();
            group.UpdateChildClasses();
        });
    }

    private void UpdateOrientationClass()
    {
        Classes.Set("horizontal", Orientation == Orientation.Horizontal);
        Classes.Set("vertical", Orientation == Orientation.Vertical);
    }

    private void UpdateChildClasses()
    {
        var buttons = Children.OfType<Control>().Where(child => child is Button or ToggleButton).ToArray();
        for (var index = 0; index < buttons.Length; index++)
        {
            var button = buttons[index];
            button.Classes.Set("m3-button-group-first", index == 0);
            button.Classes.Set("m3-button-group-last", index == buttons.Length - 1);
            button.Classes.Set("m3-button-group-middle", index > 0 && index < buttons.Length - 1);
        }
    }
}
