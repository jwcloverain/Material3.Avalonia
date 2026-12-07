using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Material3.Avalonia.Controls;

public class M3ColorPicker : TemplatedControl
{
    public static readonly StyledProperty<Color> ColorProperty = AvaloniaProperty.Register<M3ColorPicker, Color>(nameof(Color), Colors.Blue);
    private M3ColorSpectrum? _spectrum;
    private M3ColorSlider? _hueSlider;
    public Color Color { get => GetValue(ColorProperty); set => SetValue(ColorProperty, value); }

    static M3ColorPicker() => ColorProperty.Changed.AddClassHandler<M3ColorPicker>((picker, _) => picker.UpdateControls());

    protected override void OnApplyTemplate(global::Avalonia.Controls.Primitives.TemplateAppliedEventArgs e)
    {
        if (_spectrum is not null) _spectrum.ColorChanged -= OnSpectrumColorChanged;
        if (_hueSlider is not null) _hueSlider.ValueChanged -= OnHueChanged;
        base.OnApplyTemplate(e);
        _spectrum = e.NameScope.Find<M3ColorSpectrum>("PART_Spectrum");
        _hueSlider = e.NameScope.Find<M3ColorSlider>("PART_Hue");
        if (_spectrum is not null) _spectrum.ColorChanged += OnSpectrumColorChanged;
        if (_hueSlider is not null) _hueSlider.ValueChanged += OnHueChanged;
        UpdateControls();
    }

    private void OnSpectrumColorChanged(object? sender, Color color) => SetCurrentValue(ColorProperty, color);
    private void OnHueChanged(object? sender, double hue)
    {
        if (_spectrum is null) return;
        _spectrum.Hue = hue;
        var (saturation, value) = SaturationAndValueFromColor(Color);
        SetCurrentValue(ColorProperty, FromHsv(hue, saturation, value));
    }

    private void UpdateControls()
    {
        if (_spectrum is not null) _spectrum.SetCurrentValue(M3ColorSpectrum.ColorProperty, Color);
        if (_hueSlider is not null) _hueSlider.SetCurrentValue(M3ColorSlider.ValueProperty, HueFromColor(Color));
    }

    private static double HueFromColor(Color color)
    {
        var r = color.R / 255d;
        var g = color.G / 255d;
        var b = color.B / 255d;
        var maximum = Math.Max(r, Math.Max(g, b));
        var minimum = Math.Min(r, Math.Min(g, b));
        var delta = maximum - minimum;
        if (delta == 0) return 0;
        if (maximum == r) return 60 * (((g - b) / delta % 6 + 6) % 6);
        if (maximum == g) return 60 * ((b - r) / delta + 2);
        return 60 * ((r - g) / delta + 4);
    }

    private static (double Saturation, double Value) SaturationAndValueFromColor(Color color)
    {
        var red = color.R / 255d;
        var green = color.G / 255d;
        var blue = color.B / 255d;
        var maximum = Math.Max(red, Math.Max(green, blue));
        var minimum = Math.Min(red, Math.Min(green, blue));
        return (maximum == 0 ? 0 : (maximum - minimum) / maximum, maximum);
    }

    private static Color FromHsv(double hue, double saturation, double value)
    {
        var chroma = value * saturation;
        var x = chroma * (1 - Math.Abs(hue / 60 % 2 - 1));
        var offset = value - chroma;
        var (red, green, blue) = hue switch
        {
            < 60 => (chroma, x, 0d),
            < 120 => (x, chroma, 0d),
            < 180 => (0d, chroma, x),
            < 240 => (0d, x, chroma),
            < 300 => (x, 0d, chroma),
            _ => (chroma, 0d, x)
        };
        return global::Avalonia.Media.Color.FromRgb((byte)((red + offset) * 255), (byte)((green + offset) * 255),
            (byte)((blue + offset) * 255));
    }
}

public class M3ColorView : M3ColorPicker
{
    protected override Type StyleKeyOverride => typeof(M3ColorPicker);
}

public class M3ColorPreviewer : Control
{
    public static readonly StyledProperty<Color> ColorProperty = AvaloniaProperty.Register<M3ColorPreviewer, Color>(nameof(Color), Colors.Blue);
    public Color Color { get => GetValue(ColorProperty); set => SetValue(ColorProperty, value); }
    private ImmutableSolidColorBrush? _previewBrush;

    static M3ColorPreviewer() => AffectsRender<M3ColorPreviewer>(ColorProperty);

    public override void Render(global::Avalonia.Media.DrawingContext context)
    {
        base.Render(context);
        var color = Color;
        if (_previewBrush?.Color != color)
            _previewBrush = new ImmutableSolidColorBrush(color);
        context.FillRectangle(_previewBrush, new Rect(Bounds.Size), 12f);
    }
}

public class M3ColorSpectrum : Control
{
    private static readonly IImmutableBrush SaturationGradient = new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0, 0.5, RelativeUnit.Relative),
        EndPoint = new RelativePoint(1, 0.5, RelativeUnit.Relative),
        GradientStops = [new GradientStop(Colors.White, 0), new GradientStop(Colors.Transparent, 1)]
    }.ToImmutable();

    private static readonly IImmutableBrush ValueGradient = new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0.5, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(0.5, 1, RelativeUnit.Relative),
        GradientStops = [new GradientStop(Colors.Transparent, 0), new GradientStop(Colors.Black, 1)]
    }.ToImmutable();

    public static readonly StyledProperty<Color> ColorProperty = AvaloniaProperty.Register<M3ColorSpectrum, Color>(nameof(Color), Colors.Blue);
    public static readonly StyledProperty<double> HueProperty = AvaloniaProperty.Register<M3ColorSpectrum, double>(nameof(Hue));
    public Color Color { get => GetValue(ColorProperty); set => SetValue(ColorProperty, value); }
    public double Hue { get => GetValue(HueProperty); set => SetValue(HueProperty, value); }
    public event EventHandler<Color>? ColorChanged;
    private ImmutableSolidColorBrush? _hueBrush;

    static M3ColorSpectrum() => AffectsRender<M3ColorSpectrum>(ColorProperty, HueProperty);

    public override void Render(global::Avalonia.Media.DrawingContext context)
    {
        base.Render(context);
        var bounds = new Rect(Bounds.Size);
        var hueColor = FromHsv(Hue, 1, 1);
        if (_hueBrush?.Color != hueColor)
            _hueBrush = new ImmutableSolidColorBrush(hueColor);
        context.FillRectangle(_hueBrush, bounds, 8);
        context.FillRectangle(SaturationGradient, bounds, 8);
        context.FillRectangle(ValueGradient, bounds, 8);
        var red = Color.R / 255d;
        var green = Color.G / 255d;
        var blue = Color.B / 255d;
        var maximum = Math.Max(red, Math.Max(green, blue));
        var minimum = Math.Min(red, Math.Min(green, blue));
        var saturation = maximum == 0 ? 0 : (maximum - minimum) / maximum;
        var marker = new Point(saturation * Bounds.Width, (1 - maximum) * Bounds.Height);
        ColorPickerMarker.Draw(context, marker, null);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        e.Pointer.Capture(this);
        UpdateColor(e.GetPosition(this));
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (e.Pointer.Captured == this) UpdateColor(e.GetPosition(this));
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.Pointer.Captured == this) e.Pointer.Capture(null);
    }

    private void UpdateColor(Point point)
    {
        var saturation = Math.Clamp(point.X / Math.Max(1, Bounds.Width), 0, 1);
        var value = 1 - Math.Clamp(point.Y / Math.Max(1, Bounds.Height), 0, 1);
        var color = FromHsv(Hue, saturation, value);
        SetCurrentValue(ColorProperty, color);
        ColorChanged?.Invoke(this, color);
    }

    private static Color FromHsv(double hue, double saturation, double value)
    {
        var chroma = value * saturation;
        var x = chroma * (1 - Math.Abs((hue / 60 % 2) - 1));
        var m = value - chroma;
        var (r, g, b) = hue switch
        {
            < 60 => (chroma, x, 0d), < 120 => (x, chroma, 0d), < 180 => (0d, chroma, x),
            < 240 => (0d, x, chroma), < 300 => (x, 0d, chroma), _ => (chroma, 0d, x)
        };
        return global::Avalonia.Media.Color.FromRgb((byte)((r + m) * 255), (byte)((g + m) * 255), (byte)((b + m) * 255));
    }
}

public class M3ColorSlider : Control
{
    private static readonly IImmutableBrush HueGradient = new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0, 0.5, RelativeUnit.Relative),
        EndPoint = new RelativePoint(1, 0.5, RelativeUnit.Relative),
        GradientStops =
        [
            new GradientStop(Colors.Red, 0), new GradientStop(Colors.Yellow, 1d / 6),
            new GradientStop(Colors.Lime, 2d / 6), new GradientStop(Colors.Cyan, 3d / 6),
            new GradientStop(Colors.Blue, 4d / 6), new GradientStop(Colors.Magenta, 5d / 6),
            new GradientStop(Colors.Red, 1)
        ]
    }.ToImmutable();

    public static readonly StyledProperty<double> ValueProperty = AvaloniaProperty.Register<M3ColorSlider, double>(nameof(Value));
    public double Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public event EventHandler<double>? ValueChanged;

    static M3ColorSlider()
    {
        AffectsRender<M3ColorSlider>(ValueProperty);
        ValueProperty.Changed.AddClassHandler<M3ColorSlider>((slider, args) =>
            slider.ValueChanged?.Invoke(slider, args.GetNewValue<double>()));
    }

    public override void Render(global::Avalonia.Media.DrawingContext context)
    {
        base.Render(context);
        context.FillRectangle(HueGradient, new Rect(Bounds.Size), (float)(Bounds.Height / 2));
        var markerX = Math.Clamp(Value / 360, 0, 1) * Bounds.Width;
        ColorPickerMarker.Draw(context, new Point(markerX, Bounds.Height / 2), Brushes.White);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        e.Pointer.Capture(this);
        UpdateValue(e.GetPosition(this));
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (e.Pointer.Captured == this) UpdateValue(e.GetPosition(this));
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.Pointer.Captured == this) e.Pointer.Capture(null);
    }

    private void UpdateValue(Point point) => SetCurrentValue(ValueProperty,
        Math.Clamp(point.X / Math.Max(1, Bounds.Width), 0, 1) * 360);
}

internal static class ColorPickerMarker
{
    private static readonly ImmutablePen LightOutline = new(Brushes.White, 2);
    private static readonly ImmutablePen DarkOutline = new(Brushes.Black);

    internal static void Draw(DrawingContext context, Point position, IBrush? fill)
    {
        context.DrawEllipse(fill, LightOutline, position, 8, 8);
        context.DrawEllipse(null, DarkOutline, position, 8, 8);
    }
}

public class ColorPicker : M3ColorPicker { }
public class ColorView : M3ColorView { }
public class ColorSpectrum : M3ColorSpectrum { }
public class ColorSlider : M3ColorSlider { }
public class ColorPreviewer : M3ColorPreviewer { }
