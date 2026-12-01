using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;

namespace Material3.Avalonia.Controls;

public sealed class M3FabMenu : ItemsControl
{
    public static readonly StyledProperty<bool> IsOpenProperty = AvaloniaProperty.Register<M3FabMenu, bool>(nameof(IsOpen));
    public static readonly StyledProperty<object?> IconProperty = AvaloniaProperty.Register<M3FabMenu, object?>(nameof(Icon));
    public bool IsOpen { get => GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }
    public object? Icon { get => GetValue(IconProperty); set => SetValue(IconProperty, value); }
    private Button? _toggle;

    static M3FabMenu()
    {
        IsOpenProperty.Changed.AddClassHandler<M3FabMenu>((menu, args) =>
            menu.Classes.Set("open", args.GetNewValue<bool>()));
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_toggle is not null) _toggle.Click -= OnToggleClick;
        base.OnApplyTemplate(e);
        _toggle = e.NameScope.Find<Button>("PART_Toggle");
        if (_toggle is not null) _toggle.Click += OnToggleClick;
    }

    private void OnToggleClick(object? sender, RoutedEventArgs e) => SetCurrentValue(IsOpenProperty, !IsOpen);
}
