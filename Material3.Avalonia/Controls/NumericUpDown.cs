using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace Material3.Avalonia.Controls;

/// <summary>A Material numeric input with text editing and independent step buttons.</summary>
[TemplatePart("PART_TextBox", typeof(TextBox))]
[TemplatePart("PART_IncreaseButton", typeof(Button))]
[TemplatePart("PART_DecreaseButton", typeof(Button))]
public sealed class M3NumericUpDown : TemplatedControl
{
    public static readonly StyledProperty<double> MinimumProperty =
        AvaloniaProperty.Register<M3NumericUpDown, double>(nameof(Minimum), validate: double.IsFinite);

    public static readonly StyledProperty<double> MaximumProperty =
        AvaloniaProperty.Register<M3NumericUpDown, double>(nameof(Maximum), 100, validate: double.IsFinite);

    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<M3NumericUpDown, double>(nameof(Value), validate: double.IsFinite);

    public static readonly StyledProperty<double> IncrementProperty =
        AvaloniaProperty.Register<M3NumericUpDown, double>(nameof(Increment), 1,
            validate: value => double.IsFinite(value) && value > 0);

    public static readonly StyledProperty<string?> WatermarkProperty =
        AvaloniaProperty.Register<M3NumericUpDown, string?>(nameof(Watermark));

    public static readonly StyledProperty<bool> IsReadOnlyProperty =
        AvaloniaProperty.Register<M3NumericUpDown, bool>(nameof(IsReadOnly));

    public static readonly StyledProperty<TextAlignment> TextAlignmentProperty =
        AvaloniaProperty.Register<M3NumericUpDown, TextAlignment>(nameof(TextAlignment));

    private TextBox? _textBox;
    private Button? _increaseButton;
    private Button? _decreaseButton;
    private bool _updatingText;
    private bool _isEditingText;

    public event EventHandler<M3NumericValueChangedEventArgs>? ValueChanged;

    public double Minimum { get => GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public double Maximum { get => GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public double Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Increment { get => GetValue(IncrementProperty); set => SetValue(IncrementProperty, value); }
    public string? Watermark { get => GetValue(WatermarkProperty); set => SetValue(WatermarkProperty, value); }
    public bool IsReadOnly { get => GetValue(IsReadOnlyProperty); set => SetValue(IsReadOnlyProperty, value); }
    public TextAlignment TextAlignment { get => GetValue(TextAlignmentProperty); set => SetValue(TextAlignmentProperty, value); }
    static M3NumericUpDown()
    {
        MinimumProperty.Changed.AddClassHandler<M3NumericUpDown>((control, _) => control.CoerceValue());
        MaximumProperty.Changed.AddClassHandler<M3NumericUpDown>((control, _) => control.CoerceValue());
        ValueProperty.Changed.AddClassHandler<M3NumericUpDown>((control, args) =>
        {
            var newValue = Math.Clamp(args.GetNewValue<double>(), control.Minimum, control.Maximum);
            if (newValue != args.GetNewValue<double>())
            {
                control.SetCurrentValue(ValueProperty, newValue);
                return;
            }
            control.SyncText();
            control.ValueChanged?.Invoke(control,
                new M3NumericValueChangedEventArgs(args.GetOldValue<double>(), newValue));
        });
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        DetachTemplateHandlers();
        base.OnApplyTemplate(e);
        _textBox = e.NameScope.Find<TextBox>("PART_TextBox");
        _increaseButton = e.NameScope.Find<Button>("PART_IncreaseButton");
        _decreaseButton = e.NameScope.Find<Button>("PART_DecreaseButton");
        if (_textBox is not null)
        {
            _textBox.TextChanged += OnTextChanged;
            _textBox.LostFocus += OnTextBoxLostFocus;
            _textBox.KeyDown += OnTextBoxKeyDown;
        }
        if (_increaseButton is not null) _increaseButton.Click += OnIncreaseClick;
        if (_decreaseButton is not null) _decreaseButton.Click += OnDecreaseClick;
        SyncText();
    }

    private void CoerceValue()
    {
        if (Maximum < Minimum)
            SetCurrentValue(MaximumProperty, Minimum);
        SetCurrentValue(ValueProperty, Math.Clamp(Value, Minimum, Maximum));
    }

    private void SyncText()
    {
        if (_textBox is null || _isEditingText)
            return;
        _updatingText = true;
        _textBox.Text = Value.ToString(CultureInfo.CurrentCulture);
        _updatingText = false;
    }

    private void OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_updatingText || _textBox is null || !double.TryParse(_textBox.Text, NumberStyles.Number,
                CultureInfo.CurrentCulture, out var value))
            return;
        _isEditingText = true;
        SetCurrentValue(ValueProperty, Math.Clamp(value, Minimum, Maximum));
        _isEditingText = false;
    }

    private void OnTextBoxLostFocus(object? sender, RoutedEventArgs e)
    {
        if (_textBox is not null && !double.TryParse(_textBox.Text, NumberStyles.Number,
                CultureInfo.CurrentCulture, out _))
            SyncText();
    }

    private void OnTextBoxKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;
        if (_textBox is not null && double.TryParse(_textBox.Text, NumberStyles.Number,
                CultureInfo.CurrentCulture, out var value))
            SetCurrentValue(ValueProperty, Math.Clamp(value, Minimum, Maximum));
        SyncText();
        e.Handled = true;
    }

    private void OnIncreaseClick(object? sender, RoutedEventArgs e) => ChangeValue(Increment);
    private void OnDecreaseClick(object? sender, RoutedEventArgs e) => ChangeValue(-Increment);
    private void ChangeValue(double delta)
    {
        if (!IsReadOnly)
            SetCurrentValue(ValueProperty, Math.Clamp(Value + delta, Minimum, Maximum));
    }

    private void DetachTemplateHandlers()
    {
        if (_textBox is not null)
        {
            _textBox.TextChanged -= OnTextChanged;
            _textBox.LostFocus -= OnTextBoxLostFocus;
            _textBox.KeyDown -= OnTextBoxKeyDown;
        }
        if (_increaseButton is not null) _increaseButton.Click -= OnIncreaseClick;
        if (_decreaseButton is not null) _decreaseButton.Click -= OnDecreaseClick;
        _textBox = null;
        _increaseButton = null;
        _decreaseButton = null;
    }
}

public sealed class M3NumericValueChangedEventArgs(double oldValue, double newValue) : EventArgs
{
    public double OldValue { get; } = oldValue;
    public double NewValue { get; } = newValue;
}
