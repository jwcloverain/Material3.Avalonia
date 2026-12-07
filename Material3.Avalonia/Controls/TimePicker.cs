using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Material3.Avalonia.Controls.Primitives;

namespace Material3.Avalonia.Controls;

[TemplatePart("PART_Hour", typeof(M3NumericUpDown))]
[TemplatePart("PART_Minute", typeof(M3NumericUpDown))]
[TemplatePart("PART_Period", typeof(ToggleButton))]
public class M3TimePicker : TemplatedControl
{
    public static readonly StyledProperty<TimeSpan?> SelectedTimeProperty = AvaloniaProperty.Register<M3TimePicker, TimeSpan?>(nameof(SelectedTime));
    public static readonly StyledProperty<bool> Use24HourClockProperty = AvaloniaProperty.Register<M3TimePicker, bool>(nameof(Use24HourClock), true);
    public static readonly StyledProperty<int> MinuteIncrementProperty = AvaloniaProperty.Register<M3TimePicker, int>(nameof(MinuteIncrement), 1);
    public static readonly StyledProperty<bool> IsPmProperty = AvaloniaProperty.Register<M3TimePicker, bool>(nameof(IsPm));
    private M3NumericUpDown? _hour;
    private M3NumericUpDown? _minute;
    private ToggleButton? _period;
    private Button? _openButton;
    private bool _syncing;

    public TimeSpan? SelectedTime { get => GetValue(SelectedTimeProperty); set => SetValue(SelectedTimeProperty, value); }
    public bool Use24HourClock { get => GetValue(Use24HourClockProperty); set => SetValue(Use24HourClockProperty, value); }
    public int MinuteIncrement { get => GetValue(MinuteIncrementProperty); set => SetValue(MinuteIncrementProperty, value); }
    public bool IsPm { get => GetValue(IsPmProperty); set => SetValue(IsPmProperty, value); }
    public event EventHandler<M3TimeChangedEventArgs>? SelectedTimeChanged;

    static M3TimePicker()
    {
        SelectedTimeProperty.Changed.AddClassHandler<M3TimePicker>((picker, args) =>
        {
            if (args.GetNewValue<TimeSpan?>() is { } selected)
                picker.SetCurrentValue(IsPmProperty, selected.Hours >= 12);
            picker.UpdateFields();
            picker.SelectedTimeChanged?.Invoke(picker, new M3TimeChangedEventArgs(args.GetNewValue<TimeSpan?>()));
        });
        Use24HourClockProperty.Changed.AddClassHandler<M3TimePicker>((picker, _) => picker.UpdateFields());
        MinuteIncrementProperty.Changed.AddClassHandler<M3TimePicker>((picker, _) => picker.UpdateFields());
        IsPmProperty.Changed.AddClassHandler<M3TimePicker>((picker, _) => picker.UpdateFields());
    }

    public M3TimePicker()
    {
        if (OperatingSystem.IsAndroid())
            Classes.Add("android");
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_hour is not null) _hour.ValueChanged -= OnFieldChanged;
        if (_minute is not null) _minute.ValueChanged -= OnFieldChanged;
        if (_period is not null) _period.Click -= OnPeriodClick;
        if (_openButton is not null) _openButton.Click -= OnOpenClick;
        base.OnApplyTemplate(e);
        _hour = e.NameScope.Find<M3NumericUpDown>("PART_Hour");
        _minute = e.NameScope.Find<M3NumericUpDown>("PART_Minute");
        _period = e.NameScope.Find<ToggleButton>("PART_Period");
        _openButton = e.NameScope.Find<Button>("PART_Open");
        if (_hour is not null) _hour.ValueChanged += OnFieldChanged;
        if (_minute is not null) _minute.ValueChanged += OnFieldChanged;
        if (_period is not null) _period.Click += OnPeriodClick;
        if (_openButton is not null) _openButton.Click += OnOpenClick;
        UpdateFields();
    }

    private void UpdateFields()
    {
        if (_openButton is not null)
            _openButton.Content = SelectedTime is { } selected
                ? DateTime.Today.Add(selected).ToString(Use24HourClock ? "HH:mm" : "h:mm tt")
                : "Select time";
        if (_hour is null || _minute is null) return;
        _syncing = true;
        var time = SelectedTime ?? TimeSpan.Zero;
        _hour.Minimum = Use24HourClock ? 0 : 1;
        _hour.Maximum = Use24HourClock ? 23 : 12;
        _hour.Value = Use24HourClock ? time.Hours : (time.Hours % 12 == 0 ? 12 : time.Hours % 12);
        _minute.Minimum = 0;
        _minute.Maximum = 59;
        _minute.Increment = Math.Max(1, MinuteIncrement);
        _minute.Value = time.Minutes;
        if (_period is not null)
        {
            _period.IsVisible = !Use24HourClock;
            _period.IsChecked = IsPm;
            _period.Content = IsPm ? "PM" : "AM";
        }
        _syncing = false;
    }

    private void OnFieldChanged(object? sender, M3NumericValueChangedEventArgs e)
    {
        if (_syncing || _hour?.Value is not { } hour || _minute?.Value is not { } minute) return;
        var nextHour = (int)hour;
        if (!Use24HourClock)
            nextHour = (nextHour % 12) + (IsPm ? 12 : 0);
        SetCurrentValue(SelectedTimeProperty, new TimeSpan(nextHour, (int)minute, 0));
    }

    private void OnPeriodClick(object? sender, RoutedEventArgs e)
    {
        var time = SelectedTime ?? TimeSpan.Zero;
        SetCurrentValue(SelectedTimeProperty, new TimeSpan(time.Hours % 12 + (IsPm ? 0 : 12), time.Minutes, 0));
    }

    private void OnOpenClick(object? sender, RoutedEventArgs e)
    {
        if (_openButton is not { } anchor)
            return;

        var content = new ClockPicker(SelectedTime ?? DateTime.Now.TimeOfDay, Use24HourClock, MinuteIncrement);
        var dialog = new M3Dialog
        {
            Title = "Select time",
            PrimaryButtonText = "OK",
            SecondaryButtonText = "Cancel",
            Content = new ScrollViewer { Content = content, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled }
        };
        dialog.PrimaryAction += (_, action) =>
        {
            if (content.TryGetTime(out var time))
                SetCurrentValue(SelectedTimeProperty, time);
            else
                action.Handled = true;
        };
        PickerDialog.Show(this, anchor, dialog);
    }
}

public sealed class M3TimeChangedEventArgs(TimeSpan? time) : EventArgs
{
    public TimeSpan? Time { get; } = time;
}

public class TimePicker : M3TimePicker { }
