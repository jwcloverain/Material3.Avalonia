using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Input.TextInput;
using Avalonia.Layout;
using Material3.Avalonia.Attached.Controls;
using Material3.Avalonia.Controls.Primitives;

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
    private bool _syncing;

    public DateTime? SelectedDate { get => GetValue(SelectedDateProperty); set => SetValue(SelectedDateProperty, value); }
    public DateTime DisplayDate { get => GetValue(DisplayDateProperty); set => SetValue(DisplayDateProperty, value); }
    public string SelectedDateFormat { get => GetValue(SelectedDateFormatProperty); set => SetValue(SelectedDateFormatProperty, value); }

    static M3DatePicker()
    {
        SelectedDateProperty.Changed.AddClassHandler<M3DatePicker>((picker, args) =>
        {
            picker.SyncCalendar();
            picker.SyncButton();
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
        _calendar = null;
        if (OperatingSystem.IsAndroid())
        {
            if (_dateButton is { } button)
            {
                button.SetCurrentValue(Button.FlyoutProperty, null);
                button.Click += OnDateButtonClick;
            }
        }
        else
        {
            _calendar = (_dateButton?.Flyout as Flyout)?.Content as M3Calendar;
            if (_calendar is not null)
                _calendar.SelectedDateChanged += OnCalendarDateChanged;
        }
        SyncCalendar();
        SyncButton();
    }

    private void OnDateButtonClick(object? sender, RoutedEventArgs e)
    {
        if (_dateButton is { } anchor)
            OpenDateDialog(anchor);
    }

    private void OnCalendarDateChanged(object? sender, M3CalendarDateChangedEventArgs e)
    {
        if (_syncing)
            return;

        SetCurrentValue(SelectedDateProperty, e.NewDate);
        SetCurrentValue(DisplayDateProperty, e.NewDate ?? DisplayDate);
        _dateButton?.Flyout?.Hide();
    }

    private void SyncCalendar()
    {
        if (_calendar is null)
            return;
        _syncing = true;
        try
        {
            _calendar.SetCurrentValue(M3Calendar.SelectedDateProperty, SelectedDate);
            _calendar.SetCurrentValue(M3Calendar.DisplayDateProperty, DisplayDate);
        }
        finally
        {
            _syncing = false;
        }
    }

    private void OpenDateDialog(Button anchor)
    {
        var culture = CultureInfo.CurrentCulture;
        var calendar = new M3Calendar(false, SelectedDate ?? DisplayDate, SelectedDate);
        TextBox? dateInput = null;

        var headline = new TextBlock { FontSize = 28, LineHeight = 36, VerticalAlignment = VerticalAlignment.Center };
        var mode = new PickerButton { Content = "Enter date", HorizontalAlignment = HorizontalAlignment.Right };
        mode.Classes.Add("text");
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { headline, mode } };
        Grid.SetColumn(mode, 1);
        var panel = new StackPanel { Spacing = 12, Children = { header, calendar } };
        var dialog = new M3Dialog
        {
            Title = "Select date",
            PrimaryButtonText = "OK",
            SecondaryButtonText = "Cancel",
            Content = new ScrollViewer { Content = panel, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled }
        };

        headline.Text = calendar.SelectedDate?.ToString("MMM d, yyyy", culture) ?? "Select date";
        calendar.SelectedDateChanged += (_, e) => headline.Text = e.NewDate?.ToString("MMM d, yyyy", culture) ?? "Select date";
        mode.Click += (_, _) =>
        {
            if (dateInput is { IsVisible: true })
            {
                if (DateTime.TryParse(dateInput.Text, culture, DateTimeStyles.None, out var date))
                {
                    calendar.SelectedDate = date.Date;
                    calendar.DisplayDate = date.Date;
                }
                dateInput.IsVisible = false;
                calendar.IsVisible = true;
                mode.Content = "Enter date";
                return;
            }

            if (dateInput is null)
            {
                dateInput = new TextBox { Classes = { "outlined" }, PlaceholderText = culture.DateTimeFormat.ShortDatePattern };
                TextFieldAssist.SetLabel(dateInput, "Date");
                TextInputOptions.SetReturnKeyType(dateInput, TextInputReturnKeyType.Done);
                panel.Children.Add(dateInput);
            }
            dateInput.Text = calendar.SelectedDate?.ToString("d", culture);
            TextFieldAssist.SetSupportingText(dateInput, null);
            dateInput.IsVisible = true;
            calendar.IsVisible = false;
            mode.Content = "Calendar";
            dateInput.Focus();
        };
        dialog.PrimaryAction += (_, e) =>
        {
            var date = calendar.SelectedDate;
            if (dateInput is { IsVisible: true })
                date = DateTime.TryParse(dateInput.Text, culture, DateTimeStyles.None, out var typed) ? typed.Date : null;
            if (date is null)
            {
                e.Handled = true;
                if (dateInput is { IsVisible: true })
                    TextFieldAssist.SetSupportingText(dateInput, "Enter a valid date");
                return;
            }

            SetCurrentValue(SelectedDateProperty, date);
            SetCurrentValue(DisplayDateProperty, date.Value);
        };
        PickerDialog.Show(this, anchor, dialog);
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
