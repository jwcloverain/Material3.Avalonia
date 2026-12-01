using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace Material3.Avalonia.Controls;

public class M3CommandBar : ItemsControl
{
    public static readonly StyledProperty<bool> IsBottomBarProperty = AvaloniaProperty.Register<M3CommandBar, bool>(nameof(IsBottomBar));
    public bool IsBottomBar { get => GetValue(IsBottomBarProperty); set => SetValue(IsBottomBarProperty, value); }

    static M3CommandBar()
    {
        IsBottomBarProperty.Changed.AddClassHandler<M3CommandBar>((bar, args) =>
            bar.Classes.Set("bottom", args.GetNewValue<bool>()));
    }
}

public class M3CommandBarButton : Button
{
}

public class M3CommandBarToggleButton : ToggleButton
{
}

public class M3CommandBarSeparator : Separator
{
}

public class CommandBar : M3CommandBar { }
public class CommandBarButton : M3CommandBarButton { }
public class CommandBarToggleButton : M3CommandBarToggleButton { }
public class CommandBarSeparator : M3CommandBarSeparator { }
