using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Material3.Avalonia.Controls.Primitives;

namespace Material3.Avalonia.Controls;

[TemplatePart("PART_Scrim", typeof(Button))]
[TemplatePart("PART_DragHandle", typeof(Control))]
public class M3BottomSheet : ContentControl
{
    public static readonly StyledProperty<bool> IsOpenProperty = AvaloniaProperty.Register<M3BottomSheet, bool>(nameof(IsOpen));
    public static readonly StyledProperty<bool> IsModalProperty = AvaloniaProperty.Register<M3BottomSheet, bool>(nameof(IsModal), true);
    public static readonly StyledProperty<double> MaximumHeightProperty = AvaloniaProperty.Register<M3BottomSheet, double>(nameof(MaximumHeight), 640d);
    private Button? _scrim;
    private Control? _dragHandle;
    private readonly DirectionalDragGestureRecognizer _drag;
    private readonly ModalDismissal _dismissal;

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

    public M3BottomSheet()
    {
        _dismissal = new ModalDismissal(this, Close);
        _drag = new DirectionalDragGestureRecognizer(
            (delta, _) => delta.Y > Math.Abs(delta.X),
            (delta, _) =>
            {
                if (delta.Y >= (OperatingSystem.IsAndroid() ? 56 : 64))
                    Close();
            },
            _ => IsOpen && IsEffectivelyEnabled);
        IsVisible = IsOpen;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_scrim is not null) _scrim.Click -= OnScrimClick;
        _dragHandle?.GestureRecognizers.Remove(_drag);
        base.OnApplyTemplate(e);
        _scrim = e.NameScope.Find<Button>("PART_Scrim");
        _dragHandle = e.NameScope.Find<Control>("PART_DragHandle");
        if (_scrim is not null) _scrim.Click += OnScrimClick;
        _dragHandle?.GestureRecognizers.Add(_drag);
        UpdateModalClass();
    }

    private void UpdateModalClass()
    {
        var modalOpen = IsOpen && IsModal;
        Classes.Set("modal-open", modalOpen);
        _dismissal.SetActive(modalOpen);
    }

    private void OnScrimClick(object? sender, RoutedEventArgs e) => Close();
    private void Close() => SetCurrentValue(IsOpenProperty, false);
}

public class BottomSheet : M3BottomSheet { }
