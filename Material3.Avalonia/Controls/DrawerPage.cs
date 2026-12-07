using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Input;
using Avalonia.Media;
using Material3.Avalonia.Controls.Primitives;

namespace Material3.Avalonia.Controls;

/// <summary>Material navigation drawer surface.</summary>
[TemplatePart("PART_DrawerPresenter", typeof(ContentPresenter))]
[TemplatePart("PART_CompactPaneToggle", typeof(Button))]
public class M3DrawerPage : ContentControl
{
    public static readonly StyledProperty<bool> IsCompactProperty =
        AvaloniaProperty.Register<M3DrawerPage, bool>(nameof(IsCompact));
    public static readonly StyledProperty<bool> IsModalProperty =
        AvaloniaProperty.Register<M3DrawerPage, bool>(nameof(IsModal), OperatingSystem.IsAndroid());
    public static readonly StyledProperty<bool> IsDrawerOpenProperty =
        AvaloniaProperty.Register<M3DrawerPage, bool>(nameof(IsDrawerOpen));
    public static readonly StyledProperty<double> DrawerLengthProperty =
        AvaloniaProperty.Register<M3DrawerPage, double>(nameof(DrawerLength), 360);
    public static readonly StyledProperty<double> CompactDrawerLengthProperty =
        AvaloniaProperty.Register<M3DrawerPage, double>(nameof(CompactDrawerLength), 80);
    public static readonly StyledProperty<IBrush?> DrawerBackgroundProperty =
        AvaloniaProperty.Register<M3DrawerPage, IBrush?>(nameof(DrawerBackground));
    public static readonly StyledProperty<IBrush?> BackdropBrushProperty =
        AvaloniaProperty.Register<M3DrawerPage, IBrush?>(nameof(BackdropBrush));
    public static readonly StyledProperty<object?> DrawerIconProperty =
        AvaloniaProperty.Register<M3DrawerPage, object?>(nameof(DrawerIcon));
    public static readonly StyledProperty<IDataTemplate?> DrawerIconTemplateProperty =
        AvaloniaProperty.Register<M3DrawerPage, IDataTemplate?>(nameof(DrawerIconTemplate));
    public static readonly StyledProperty<object?> DrawerHeaderProperty =
        AvaloniaProperty.Register<M3DrawerPage, object?>(nameof(DrawerHeader));
    public static readonly StyledProperty<IDataTemplate?> DrawerHeaderTemplateProperty =
        AvaloniaProperty.Register<M3DrawerPage, IDataTemplate?>(nameof(DrawerHeaderTemplate));
    public static readonly StyledProperty<IBrush?> DrawerHeaderBackgroundProperty =
        AvaloniaProperty.Register<M3DrawerPage, IBrush?>(nameof(DrawerHeaderBackground));
    public static readonly StyledProperty<IBrush?> DrawerHeaderForegroundProperty =
        AvaloniaProperty.Register<M3DrawerPage, IBrush?>(nameof(DrawerHeaderForeground));
    public static readonly StyledProperty<object?> DrawerProperty =
        AvaloniaProperty.Register<M3DrawerPage, object?>(nameof(Drawer));
    public static readonly StyledProperty<IDataTemplate?> DrawerTemplateProperty =
        AvaloniaProperty.Register<M3DrawerPage, IDataTemplate?>(nameof(DrawerTemplate));
    public static readonly StyledProperty<object?> DrawerFooterProperty =
        AvaloniaProperty.Register<M3DrawerPage, object?>(nameof(DrawerFooter));
    public static readonly StyledProperty<IDataTemplate?> DrawerFooterTemplateProperty =
        AvaloniaProperty.Register<M3DrawerPage, IDataTemplate?>(nameof(DrawerFooterTemplate));
    public static readonly StyledProperty<IBrush?> DrawerFooterBackgroundProperty =
        AvaloniaProperty.Register<M3DrawerPage, IBrush?>(nameof(DrawerFooterBackground));
    public static readonly StyledProperty<IBrush?> DrawerFooterForegroundProperty =
        AvaloniaProperty.Register<M3DrawerPage, IBrush?>(nameof(DrawerFooterForeground));

    private ContentPresenter? _drawerPresenter;
    private Button? _compactPaneToggle;
    private Button? _openButton;
    private Button? _scrim;
    private readonly ModalDismissal _dismissal;
    private readonly TranslateTransform _drawerTranslation = new();

    public double DrawerLength { get => GetValue(DrawerLengthProperty); set => SetValue(DrawerLengthProperty, value); }
    public double CompactDrawerLength { get => GetValue(CompactDrawerLengthProperty); set => SetValue(CompactDrawerLengthProperty, value); }
    public IBrush? DrawerBackground { get => GetValue(DrawerBackgroundProperty); set => SetValue(DrawerBackgroundProperty, value); }
    public IBrush? BackdropBrush { get => GetValue(BackdropBrushProperty); set => SetValue(BackdropBrushProperty, value); }
    public object? DrawerIcon { get => GetValue(DrawerIconProperty); set => SetValue(DrawerIconProperty, value); }
    public IDataTemplate? DrawerIconTemplate { get => GetValue(DrawerIconTemplateProperty); set => SetValue(DrawerIconTemplateProperty, value); }
    public object? DrawerHeader { get => GetValue(DrawerHeaderProperty); set => SetValue(DrawerHeaderProperty, value); }
    public IDataTemplate? DrawerHeaderTemplate { get => GetValue(DrawerHeaderTemplateProperty); set => SetValue(DrawerHeaderTemplateProperty, value); }
    public IBrush? DrawerHeaderBackground { get => GetValue(DrawerHeaderBackgroundProperty); set => SetValue(DrawerHeaderBackgroundProperty, value); }
    public IBrush? DrawerHeaderForeground { get => GetValue(DrawerHeaderForegroundProperty); set => SetValue(DrawerHeaderForegroundProperty, value); }
    public object? Drawer { get => GetValue(DrawerProperty); set => SetValue(DrawerProperty, value); }
    public IDataTemplate? DrawerTemplate { get => GetValue(DrawerTemplateProperty); set => SetValue(DrawerTemplateProperty, value); }
    public object? DrawerFooter { get => GetValue(DrawerFooterProperty); set => SetValue(DrawerFooterProperty, value); }
    public IDataTemplate? DrawerFooterTemplate { get => GetValue(DrawerFooterTemplateProperty); set => SetValue(DrawerFooterTemplateProperty, value); }
    public IBrush? DrawerFooterBackground { get => GetValue(DrawerFooterBackgroundProperty); set => SetValue(DrawerFooterBackgroundProperty, value); }
    public IBrush? DrawerFooterForeground { get => GetValue(DrawerFooterForegroundProperty); set => SetValue(DrawerFooterForegroundProperty, value); }
    public bool IsCompact { get => GetValue(IsCompactProperty); set => SetValue(IsCompactProperty, value); }
    /// <summary>Gets or sets whether the drawer overlays the page and blocks interaction behind it.</summary>
    public bool IsModal { get => GetValue(IsModalProperty); set => SetValue(IsModalProperty, value); }
    /// <summary>Gets or sets whether the modal drawer is open.</summary>
    public bool IsDrawerOpen { get => GetValue(IsDrawerOpenProperty); set => SetValue(IsDrawerOpenProperty, value); }

    public M3DrawerPage()
    {
        _dismissal = new ModalDismissal(this, CloseDrawer);
        SizeChanged += (_, _) => UpdateDrawerWidth();
        GestureRecognizers.Add(new DirectionalDragGestureRecognizer(
            (delta, _) => Math.Abs(delta.X) > Math.Abs(delta.Y) &&
                          (IsDrawerOpen ? delta.X < 0 : delta.X > 0),
            (delta, _) =>
            {
                if (Math.Abs(delta.X) >= Math.Min(72, DrawerLength / 2))
                    SetCurrentValue(IsDrawerOpenProperty, delta.X > 0);
                ResetDrawerTranslation();
            },
            e => IsModal && IsEffectivelyEnabled && e.Pointer.Type == PointerType.Touch &&
                 (IsDrawerOpen || e.GetPosition(this).X <= 24),
            delta =>
            {
                if (IsDrawerOpen)
                    _drawerTranslation.X = Math.Min(0, delta.X);
            },
            ResetDrawerTranslation));
        UpdateDrawerState();
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_compactPaneToggle is not null)
            _compactPaneToggle.Click -= OnCompactPaneToggleClick;
        if (_openButton is not null)
            _openButton.Click -= OnOpenClick;
        if (_scrim is not null)
            _scrim.Click -= OnScrimClick;
        base.OnApplyTemplate(e);
        _drawerPresenter = e.NameScope.Find<ContentPresenter>("PART_DrawerPresenter");
        _compactPaneToggle = e.NameScope.Find<Button>("PART_CompactPaneToggle");
        _openButton = e.NameScope.Find<Button>("PART_OpenDrawer");
        _scrim = e.NameScope.Find<Button>("PART_Scrim");
        if (_compactPaneToggle is not null)
            _compactPaneToggle.Click += OnCompactPaneToggleClick;
        if (_openButton is not null)
            _openButton.Click += OnOpenClick;
        if (_scrim is not null)
            _scrim.Click += OnScrimClick;
        if (_drawerPresenter is not null && IsModal)
            _drawerPresenter.RenderTransform = _drawerTranslation;
        UpdateDrawerState();
    }

    private void OnCompactPaneToggleClick(object? sender, RoutedEventArgs e)
    {
        if (IsModal)
            CloseDrawer();
        else
            SetCurrentValue(IsCompactProperty, !IsCompact);
    }

    private void OnOpenClick(object? sender, RoutedEventArgs e) => SetCurrentValue(IsDrawerOpenProperty, true);
    private void OnScrimClick(object? sender, RoutedEventArgs e) => CloseDrawer();
    private void CloseDrawer() => SetCurrentValue(IsDrawerOpenProperty, false);

    private void UpdateDrawerState()
    {
        var modalOpen = IsModal && IsDrawerOpen;
        Classes.Set("modal", IsModal);
        Classes.Set("drawer-open", modalOpen);
        _dismissal.SetActive(modalOpen);
        if (_drawerPresenter is not null)
            _drawerPresenter.RenderTransform = IsModal ? _drawerTranslation : null;
        ResetDrawerTranslation();
        UpdateDrawerWidth();
    }

    private void ResetDrawerTranslation() => _drawerTranslation.X = 0;

    private void UpdateDrawerWidth()
    {
        if (_drawerPresenter is not null)
        {
            _drawerPresenter.Width = IsModal
                ? Math.Min(DrawerLength, Bounds.Width > 0 ? Math.Max(0, Bounds.Width - 56) : DrawerLength)
                : IsCompact ? CompactDrawerLength : DrawerLength;
        }
    }

    static M3DrawerPage()
    {
        IsCompactProperty.Changed.AddClassHandler<M3DrawerPage>((page, _) => page.UpdateDrawerWidth());
        DrawerLengthProperty.Changed.AddClassHandler<M3DrawerPage>((page, _) => page.UpdateDrawerWidth());
        CompactDrawerLengthProperty.Changed.AddClassHandler<M3DrawerPage>((page, _) => page.UpdateDrawerWidth());
        IsModalProperty.Changed.AddClassHandler<M3DrawerPage>((page, _) => page.UpdateDrawerState());
        IsDrawerOpenProperty.Changed.AddClassHandler<M3DrawerPage>((page, _) => page.UpdateDrawerState());
    }
}
