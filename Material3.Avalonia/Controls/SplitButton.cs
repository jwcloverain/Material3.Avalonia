using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;

namespace Material3.Avalonia.Controls;

[TemplatePart("PART_Primary", typeof(Button))]
[TemplatePart("PART_Toggle", typeof(ToggleButton))]
public class M3SplitButton : TemplatedControl
{
    public static readonly StyledProperty<object?> ContentProperty = AvaloniaProperty.Register<M3SplitButton, object?>(nameof(Content));
    public static readonly StyledProperty<ICommand?> CommandProperty = AvaloniaProperty.Register<M3SplitButton, ICommand?>(nameof(Command));
    public static readonly StyledProperty<object?> MenuProperty = AvaloniaProperty.Register<M3SplitButton, object?>(nameof(Menu));
    public static readonly StyledProperty<IDataTemplate?> MenuTemplateProperty = AvaloniaProperty.Register<M3SplitButton, IDataTemplate?>(nameof(MenuTemplate));

    private Button? _primary;
    private ToggleButton? _toggle;

    public object? Content { get => GetValue(ContentProperty); set => SetValue(ContentProperty, value); }
    public ICommand? Command { get => GetValue(CommandProperty); set => SetValue(CommandProperty, value); }
    public object? Menu { get => GetValue(MenuProperty); set => SetValue(MenuProperty, value); }
    public IDataTemplate? MenuTemplate { get => GetValue(MenuTemplateProperty); set => SetValue(MenuTemplateProperty, value); }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_primary is not null) _primary.Click -= OnPrimaryClick;
        if (_toggle is not null) _toggle.Click -= OnToggleClick;
        base.OnApplyTemplate(e);
        _primary = e.NameScope.Find<Button>("PART_Primary");
        _toggle = e.NameScope.Find<ToggleButton>("PART_Toggle");
        if (_primary is not null) _primary.Click += OnPrimaryClick;
        if (_toggle is not null) _toggle.Click += OnToggleClick;
    }

    private void OnPrimaryClick(object? sender, RoutedEventArgs e)
    {
        if (Command?.CanExecute(null) == true) Command.Execute(null);
    }

    private void OnToggleClick(object? sender, RoutedEventArgs e)
    {
        if (_toggle?.Flyout is { } flyout)
        {
            if (_toggle.IsChecked == true) flyout.ShowAt(_toggle);
            else flyout.Hide();
        }
    }
}

public class M3ToggleSplitButton : M3SplitButton
{
    public static readonly StyledProperty<bool> IsCheckedProperty = AvaloniaProperty.Register<M3ToggleSplitButton, bool>(nameof(IsChecked));
    public bool IsChecked { get => GetValue(IsCheckedProperty); set => SetValue(IsCheckedProperty, value); }
    private Button? _primary;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_primary is not null) _primary.Click -= OnPrimaryClick;
        base.OnApplyTemplate(e);
        _primary = e.NameScope.Find<Button>("PART_Primary");
        if (_primary is not null) _primary.Click += OnPrimaryClick;
    }

    private void OnPrimaryClick(object? sender, RoutedEventArgs e) => SetCurrentValue(IsCheckedProperty, !IsChecked);

    static M3ToggleSplitButton()
    {
        IsCheckedProperty.Changed.AddClassHandler<M3ToggleSplitButton>((button, args) =>
            button.Classes.Set("checked", args.GetNewValue<bool>()));
    }
}

public class SplitButton : M3SplitButton { }
public class ToggleSplitButton : M3ToggleSplitButton { }
