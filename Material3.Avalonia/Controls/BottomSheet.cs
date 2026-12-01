using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;

namespace Material3.Avalonia.Controls;

[TemplatePart("PART_Scrim", typeof(Button))]
public class M3BottomSheet : ContentControl
{
    public static readonly StyledProperty<bool> IsOpenProperty = AvaloniaProperty.Register<M3BottomSheet, bool>(nameof(IsOpen));
    public static readonly StyledProperty<bool> IsModalProperty = AvaloniaProperty.Register<M3BottomSheet, bool>(nameof(IsModal), true);
    public static readonly StyledProperty<double> MaximumHeightProperty = AvaloniaProperty.Register<M3BottomSheet, double>(nameof(MaximumHeight), 640d);
    private Button? _scrim;

    public bool IsOpen { get => GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }
    public bool IsModal { get => GetValue(IsModalProperty); set => SetValue(IsModalProperty, value); }
    public double MaximumHeight { get => GetValue(MaximumHeightProperty); set => SetValue(MaximumHeightProperty, value); }

    static M3BottomSheet()
    {
        IsOpenProperty.Changed.AddClassHandler<M3BottomSheet>((sheet, args) =>
        {
            sheet.Classes.Set("open", args.GetNewValue<bool>());
            sheet.UpdateModalClass();
            sheet.IsVisible = args.GetNewValue<bool>();
        });
        IsModalProperty.Changed.AddClassHandler<M3BottomSheet>((sheet, _) => sheet.UpdateModalClass());
    }

    public M3BottomSheet() => IsVisible = IsOpen;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_scrim is not null) _scrim.Click -= OnScrimClick;
        base.OnApplyTemplate(e);
        _scrim = e.NameScope.Find<Button>("PART_Scrim");
        if (_scrim is not null) _scrim.Click += OnScrimClick;
        UpdateModalClass();
    }

    private void UpdateModalClass() => Classes.Set("modal-open", IsOpen && IsModal);
    private void OnScrimClick(object? sender, RoutedEventArgs e) => SetCurrentValue(IsOpenProperty, false);
}

public class BottomSheet : M3BottomSheet { }
