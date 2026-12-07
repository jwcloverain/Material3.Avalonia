using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Material3.Avalonia.Controls.Primitives;

namespace Material3.Avalonia.Controls;

/// <summary>A Material modal dialog surface with optional primary and secondary actions.</summary>
[TemplatePart("PART_Backdrop", typeof(Button))]
[TemplatePart("PART_SecondaryButton", typeof(Button))]
[TemplatePart("PART_PrimaryButton", typeof(Button))]
public sealed class M3Dialog : ContentControl
{
    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<M3Dialog, bool>(nameof(IsOpen));

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<M3Dialog, string?>(nameof(Title));

    public static readonly StyledProperty<string?> SupportingTextProperty =
        AvaloniaProperty.Register<M3Dialog, string?>(nameof(SupportingText));

    public static readonly StyledProperty<string?> PrimaryButtonTextProperty =
        AvaloniaProperty.Register<M3Dialog, string?>(nameof(PrimaryButtonText));

    public static readonly StyledProperty<string?> SecondaryButtonTextProperty =
        AvaloniaProperty.Register<M3Dialog, string?>(nameof(SecondaryButtonText));

    public static readonly StyledProperty<ICommand?> PrimaryCommandProperty =
        AvaloniaProperty.Register<M3Dialog, ICommand?>(nameof(PrimaryCommand));

    public static readonly StyledProperty<ICommand?> SecondaryCommandProperty =
        AvaloniaProperty.Register<M3Dialog, ICommand?>(nameof(SecondaryCommand));

    public static readonly StyledProperty<bool> CloseOnBackdropClickProperty =
        AvaloniaProperty.Register<M3Dialog, bool>(nameof(CloseOnBackdropClick), true);

    private Button? _backdrop;
    private Button? _primaryButton;
    private Button? _secondaryButton;
    private readonly ModalDismissal _dismissal;

    public event EventHandler<RoutedEventArgs>? PrimaryAction;
    public event EventHandler<RoutedEventArgs>? SecondaryAction;

    public bool IsOpen { get => GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }
    public string? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? SupportingText { get => GetValue(SupportingTextProperty); set => SetValue(SupportingTextProperty, value); }
    public string? PrimaryButtonText { get => GetValue(PrimaryButtonTextProperty); set => SetValue(PrimaryButtonTextProperty, value); }
    public string? SecondaryButtonText { get => GetValue(SecondaryButtonTextProperty); set => SetValue(SecondaryButtonTextProperty, value); }
    public ICommand? PrimaryCommand { get => GetValue(PrimaryCommandProperty); set => SetValue(PrimaryCommandProperty, value); }
    public ICommand? SecondaryCommand { get => GetValue(SecondaryCommandProperty); set => SetValue(SecondaryCommandProperty, value); }
    public bool CloseOnBackdropClick { get => GetValue(CloseOnBackdropClickProperty); set => SetValue(CloseOnBackdropClickProperty, value); }

    static M3Dialog()
    {
        IsOpenProperty.Changed.AddClassHandler<M3Dialog>((dialog, args) =>
        {
            var isOpen = args.GetNewValue<bool>();
            dialog.SetCurrentValue(IsVisibleProperty, isOpen);
            dialog._dismissal.SetActive(isOpen);
        });
        PrimaryButtonTextProperty.Changed.AddClassHandler<M3Dialog>((dialog, args) =>
            dialog.Classes.Set("has-primary-action", !string.IsNullOrWhiteSpace(args.GetNewValue<string?>())));
        SecondaryButtonTextProperty.Changed.AddClassHandler<M3Dialog>((dialog, args) =>
            dialog.Classes.Set("has-secondary-action", !string.IsNullOrWhiteSpace(args.GetNewValue<string?>())));
        TitleProperty.Changed.AddClassHandler<M3Dialog>((dialog, args) =>
            dialog.Classes.Set("has-title", !string.IsNullOrWhiteSpace(args.GetNewValue<string?>())));
        SupportingTextProperty.Changed.AddClassHandler<M3Dialog>((dialog, args) =>
            dialog.Classes.Set("has-supporting-text", !string.IsNullOrWhiteSpace(args.GetNewValue<string?>())));
    }

    public M3Dialog()
    {
        _dismissal = new ModalDismissal(this, Close);
        SetCurrentValue(IsVisibleProperty, IsOpen);
        Classes.Set("has-title", !string.IsNullOrWhiteSpace(Title));
        Classes.Set("has-supporting-text", !string.IsNullOrWhiteSpace(SupportingText));
        Classes.Set("has-primary-action", !string.IsNullOrWhiteSpace(PrimaryButtonText));
        Classes.Set("has-secondary-action", !string.IsNullOrWhiteSpace(SecondaryButtonText));
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        DetachTemplateHandlers();
        base.OnApplyTemplate(e);
        _backdrop = e.NameScope.Find<Button>("PART_Backdrop");
        _primaryButton = e.NameScope.Find<Button>("PART_PrimaryButton");
        _secondaryButton = e.NameScope.Find<Button>("PART_SecondaryButton");
        if (_backdrop is not null) _backdrop.Click += OnBackdropClick;
        if (_primaryButton is not null) _primaryButton.Click += OnPrimaryClick;
        if (_secondaryButton is not null) _secondaryButton.Click += OnSecondaryClick;
    }

    private void OnBackdropClick(object? sender, RoutedEventArgs e)
    {
        if (CloseOnBackdropClick)
            Close();
    }

    private void OnPrimaryClick(object? sender, RoutedEventArgs e)
    {
        var action = new RoutedEventArgs(e.RoutedEvent, this);
        PrimaryAction?.Invoke(this, action);
        if (!action.Handled)
            Close();
    }

    private void OnSecondaryClick(object? sender, RoutedEventArgs e)
    {
        SecondaryAction?.Invoke(this, e);
        Close();
    }

    private void Close() => SetCurrentValue(IsOpenProperty, false);

    private void DetachTemplateHandlers()
    {
        if (_backdrop is not null) _backdrop.Click -= OnBackdropClick;
        if (_primaryButton is not null) _primaryButton.Click -= OnPrimaryClick;
        if (_secondaryButton is not null) _secondaryButton.Click -= OnSecondaryClick;
        _backdrop = null;
        _primaryButton = null;
        _secondaryButton = null;
    }
}
