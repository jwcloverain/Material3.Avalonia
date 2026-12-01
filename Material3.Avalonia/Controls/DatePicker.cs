using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;

namespace Material3.Avalonia.Controls;

[TemplatePart("PART_DateButton", typeof(Button))]
[TemplatePart("PART_Calendar", typeof(M3Calendar))]
public class M3DatePicker : TemplatedControl
{
    public static readonly StyledProperty<DateTime?> SelectedDateProperty =
        AvaloniaProperty.Register<M3DatePicker, DateTime?>(nameof(SelectedDate));

    public static readonly StyledProperty<DateTime> DisplayDateProperty =
        AvaloniaProperty.Register<M3DatePicker, DateTime>(nameof(DisplayDate), DateTime.Today);

    public static readonly StyledProperty<string> SelectedDateFormatProperty =
        AvaloniaProperty.Register<M3DatePicker, string>(nameof(SelectedDateFormat), "d");

    private Button? _dateButton;
    private M3Calendar? _calendar;

    public DateTime? SelectedDate { get => GetValue(SelectedDateProperty); set => SetValue(SelectedDateProperty, value); }
    public DateTime DisplayDate { get => GetValue(DisplayDateProperty); set => SetValue(DisplayDateProperty, value); }
    public string SelectedDateFormat { get => GetValue(SelectedDateFormatProperty); set => SetValue(SelectedDateFormatProperty, value); }

    static M3DatePicker()
    {
        SelectedDateProperty.Changed.AddClassHandler<M3DatePicker>((picker, args) =>
        {
            picker.SyncCalendar();
            picker.SelectedDateChanged?.Invoke(picker,
                new M3DatePickerDateChangedEventArgs(args.GetOldValue<DateTime?>(), args.GetNewValue<DateTime?>()));
        });
        DisplayDateProperty.Changed.AddClassHandler<M3DatePicker>((picker, _) => picker.SyncCalendar());
        SelectedDateFormatProperty.Changed.AddClassHandler<M3DatePicker>((picker, _) => picker.SyncButton());
    }

    public event EventHandler<M3DatePickerDateChangedEventArgs>? SelectedDateChanged;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_dateButton is not null)
            _dateButton.Click -= OnDateButtonClick;
        if (_calendar is not null)
            _calendar.SelectedDateChanged -= OnCalendarDateChanged;

        base.OnApplyTemplate(e);
        _dateButton = e.NameScope.Find<Button>("PART_DateButton");
        _calendar = (_dateButton?.Flyout as Flyout)?.Content as M3Calendar;
        if (_dateButton is not null)
            _dateButton.Click += OnDateButtonClick;
        if (_calendar is not null)
            _calendar.SelectedDateChanged += OnCalendarDateChanged;
        SyncCalendar();
        SyncButton();
    }

    private void OnDateButtonClick(object? sender, RoutedEventArgs e)
    {
        if (_dateButton?.Flyout is { } flyout)
            flyout.ShowAt(_dateButton);
    }

    private void OnCalendarDateChanged(object? sender, M3CalendarDateChangedEventArgs e)
    {
        SetCurrentValue(SelectedDateProperty, e.NewDate);
        SetCurrentValue(DisplayDateProperty, e.NewDate ?? DisplayDate);
        _dateButton?.Flyout?.Hide();
    }

    private void SyncCalendar()
    {
        if (_calendar is null)
            return;
        _calendar.SetCurrentValue(M3Calendar.SelectedDateProperty, SelectedDate);
        _calendar.SetCurrentValue(M3Calendar.DisplayDateProperty, DisplayDate);
    }

    private void SyncButton()
    {
        if (_dateButton is not null)
            _dateButton.Content = SelectedDate?.ToString(SelectedDateFormat, CultureInfo.CurrentCulture) ?? "Select date";
    }
}

public class CalendarDatePicker : M3DatePicker { }

public sealed class M3DatePickerDateChangedEventArgs(DateTime? oldDate, DateTime? newDate) : EventArgs
{
    public DateTime? OldDate { get; } = oldDate;
    public DateTime? NewDate { get; } = newDate;
}
