using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Material3.Avalonia.Controls.Primitives;

internal sealed class PickerDayButton : Button
{
    public static readonly StyledProperty<IBrush?> FocusBrushProperty =
        AvaloniaProperty.Register<PickerDayButton, IBrush?>(nameof(FocusBrush));

    private FormattedText? _label;

    protected override Type StyleKeyOverride => typeof(PickerDayButton);

    public IBrush? FocusBrush
    {
        get => GetValue(FocusBrushProperty);
        set => SetValue(FocusBrushProperty, value);
    }

    static PickerDayButton()
    {
        AffectsRender<PickerDayButton>(BackgroundProperty, BorderBrushProperty, BorderThicknessProperty,
            ForegroundProperty, ContentProperty, FocusBrushProperty, IsPressedProperty, IsPointerOverProperty);
    }

    public PickerDayButton()
    {
        Template = null;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ContentProperty || change.Property == ForegroundProperty ||
            change.Property == FontFamilyProperty || change.Property == FontStyleProperty ||
            change.Property == FontWeightProperty || change.Property == FontSizeProperty ||
            change.Property == FontStretchProperty || change.Property == FlowDirectionProperty)
        {
            _label = null;
            InvalidateVisual();
        }
    }

    public override void Render(DrawingContext context)
    {
        var bounds = new Rect(Bounds.Size);
        // Draw a transparent hit area for days without a filled background.
        context.FillRectangle(Brushes.Transparent, bounds);
        var radius = Math.Min(bounds.Width, bounds.Height) / 2;
        var dateBorder = BorderThickness.Top;
        if (Background is not null || dateBorder > 0)
        {
            var pen = dateBorder > 0 && BorderBrush is { } brush ? new Pen(brush, dateBorder) : null;
            context.DrawRectangle(Background, pen, bounds.Deflate(dateBorder / 2), radius, radius);
        }

        if (Foreground is not { } foreground || Content is not string text)
            return;

        if (IsEffectivelyEnabled && (IsPressed || Classes.Contains("m3-hovered")))
        {
            using var stateLayer = context.PushOpacity(IsPressed ? 0.10 : 0.08);
            context.DrawRectangle(foreground, null, bounds, radius, radius);
        }

        _label ??= new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection,
            new Typeface(FontFamily, FontStyle, FontWeight, FontStretch), FontSize, foreground);
        context.DrawText(_label, new Point((bounds.Width - _label.Width) / 2, (bounds.Height - _label.Height) / 2));
        if (FocusBrush is { } focus)
            context.DrawRectangle(null, new Pen(focus, 2), bounds.Deflate(1), radius, radius);
    }
}
