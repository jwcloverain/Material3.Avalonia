using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace Material3.Avalonia.Controls;

public enum M3SplitViewMode
{
    Overlay,
    CompactOverlay,
    Inline,
    CompactInline
}

public enum M3PanePlacement
{
    Left,
    Right,
    Top,
    Bottom
}

/// <summary>A Material side sheet with overlay and inline presentation modes.</summary>
[TemplatePart("PART_Backdrop", typeof(Button))]
public sealed class M3SplitView : ContentControl
{
    public static readonly StyledProperty<object?> PaneProperty =
        AvaloniaProperty.Register<M3SplitView, object?>(nameof(Pane));

    public static readonly StyledProperty<IDataTemplate?> PaneTemplateProperty =
        AvaloniaProperty.Register<M3SplitView, IDataTemplate?>(nameof(PaneTemplate));

    public static readonly StyledProperty<bool> IsPaneOpenProperty =
        AvaloniaProperty.Register<M3SplitView, bool>(nameof(IsPaneOpen), true);

    public static readonly StyledProperty<double> OpenPaneLengthProperty =
        AvaloniaProperty.Register<M3SplitView, double>(nameof(OpenPaneLength), 360);

    public static readonly StyledProperty<double> CompactPaneLengthProperty =
        AvaloniaProperty.Register<M3SplitView, double>(nameof(CompactPaneLength), 80);

    public static readonly StyledProperty<M3SplitViewMode> ModeProperty =
        AvaloniaProperty.Register<M3SplitView, M3SplitViewMode>(nameof(Mode), M3SplitViewMode.Overlay);

    public static readonly StyledProperty<M3PanePlacement> PanePlacementProperty =
        AvaloniaProperty.Register<M3SplitView, M3PanePlacement>(nameof(PanePlacement), M3PanePlacement.Left);

    public static readonly StyledProperty<IBrush?> PaneBackgroundProperty =
        AvaloniaProperty.Register<M3SplitView, IBrush?>(nameof(PaneBackground));

    private Button? _backdrop;

    public object? Pane { get => GetValue(PaneProperty); set => SetValue(PaneProperty, value); }
    public IDataTemplate? PaneTemplate { get => GetValue(PaneTemplateProperty); set => SetValue(PaneTemplateProperty, value); }
    public bool IsPaneOpen { get => GetValue(IsPaneOpenProperty); set => SetValue(IsPaneOpenProperty, value); }
    public double OpenPaneLength { get => GetValue(OpenPaneLengthProperty); set => SetValue(OpenPaneLengthProperty, value); }
    public double CompactPaneLength { get => GetValue(CompactPaneLengthProperty); set => SetValue(CompactPaneLengthProperty, value); }
    public M3SplitViewMode Mode { get => GetValue(ModeProperty); set => SetValue(ModeProperty, value); }
    public M3PanePlacement PanePlacement { get => GetValue(PanePlacementProperty); set => SetValue(PanePlacementProperty, value); }
    public IBrush? PaneBackground { get => GetValue(PaneBackgroundProperty); set => SetValue(PaneBackgroundProperty, value); }

    static M3SplitView()
    {
        IsPaneOpenProperty.Changed.AddClassHandler<M3SplitView>((view, args) =>
            view.Classes.Set("open", args.GetNewValue<bool>()));
        ModeProperty.Changed.AddClassHandler<M3SplitView>((view, args) => view.UpdateModeClasses(args.GetNewValue<M3SplitViewMode>()));
        PanePlacementProperty.Changed.AddClassHandler<M3SplitView>((view, args) => view.UpdatePlacementClasses(args.GetNewValue<M3PanePlacement>()));
    }

    public M3SplitView()
    {
        UpdateModeClasses(Mode);
        UpdatePlacementClasses(PanePlacement);
        Classes.Set("open", IsPaneOpen);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_backdrop is not null)
            _backdrop.Click -= OnBackdropClick;
        base.OnApplyTemplate(e);
        _backdrop = e.NameScope.Find<Button>("PART_Backdrop");
        if (_backdrop is not null)
            _backdrop.Click += OnBackdropClick;
    }

    private void OnBackdropClick(object? sender, RoutedEventArgs e) => IsPaneOpen = false;

    private void UpdateModeClasses(M3SplitViewMode mode)
    {
        Classes.Set("overlay", mode == M3SplitViewMode.Overlay);
        Classes.Set("compactoverlay", mode == M3SplitViewMode.CompactOverlay);
        Classes.Set("inline", mode == M3SplitViewMode.Inline);
        Classes.Set("compactinline", mode == M3SplitViewMode.CompactInline);
    }

    private void UpdatePlacementClasses(M3PanePlacement placement)
    {
        Classes.Set("right", placement == M3PanePlacement.Right);
        Classes.Set("top", placement == M3PanePlacement.Top);
        Classes.Set("bottom", placement == M3PanePlacement.Bottom);
    }
}
