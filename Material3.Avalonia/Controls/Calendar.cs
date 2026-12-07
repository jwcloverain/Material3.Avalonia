using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Material3.Avalonia.Controls.Primitives;

namespace Material3.Avalonia.Controls;

/// <summary>A Material calendar with a generated month grid and date selection.</summary>
public sealed class M3Calendar : ContentControl
{
    public static readonly StyledProperty<DateTime?> SelectedDateProperty =
        AvaloniaProperty.Register<M3Calendar, DateTime?>(nameof(SelectedDate));

    public static readonly StyledProperty<DateTime> DisplayDateProperty =
        AvaloniaProperty.Register<M3Calendar, DateTime>(nameof(DisplayDate), DateTime.Today);

    public static readonly StyledProperty<DayOfWeek> FirstDayOfWeekProperty =
        AvaloniaProperty.Register<M3Calendar, DayOfWeek>(nameof(FirstDayOfWeek),
            CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek);

    private readonly Grid _calendarGrid = new();
    private readonly TextBlock[] _weekdayLabels = new TextBlock[7];
    private readonly Button?[] _dayButtons = new Button?[42];
    private readonly bool _showAdjacentMonthDays;
    private readonly TextBlock _monthHeading;
    private readonly Button _previousMonth;
    private readonly Button _nextMonth;
    private DateTime _firstOfMonth;
    private int _monthOffset;
    private DateTime _today;
    private CultureInfo? _culture;

    public event EventHandler<M3CalendarDateChangedEventArgs>? SelectedDateChanged;

    public DateTime? SelectedDate { get => GetValue(SelectedDateProperty); set => SetValue(SelectedDateProperty, value); }
    public DateTime DisplayDate { get => GetValue(DisplayDateProperty); set => SetValue(DisplayDateProperty, value); }
    public DayOfWeek FirstDayOfWeek { get => GetValue(FirstDayOfWeekProperty); set => SetValue(FirstDayOfWeekProperty, value); }

    static M3Calendar()
    {
        SelectedDateProperty.Changed.AddClassHandler<M3Calendar>((calendar, args) =>
        {
            var oldDate = args.GetOldValue<DateTime?>();
            var newDate = args.GetNewValue<DateTime?>();
            calendar.UpdateSelection(oldDate, false);
            calendar.UpdateSelection(newDate, true);
            if (calendar.SelectedDateChanged is { } changed)
                changed(calendar, new M3CalendarDateChangedEventArgs(oldDate, newDate));
        });
        DisplayDateProperty.Changed.AddClassHandler<M3Calendar>((calendar, _) => calendar.UpdateMonth());
        FirstDayOfWeekProperty.Changed.AddClassHandler<M3Calendar>((calendar, _) =>
        {
            calendar.UpdateWeekdays();
            calendar.UpdateMonth();
        });
    }

    public M3Calendar() : this(true)
    {
    }

    internal M3Calendar(bool showAdjacentMonthDays, DateTime? displayDate = null, DateTime? selectedDate = null)
    {
        _showAdjacentMonthDays = showAdjacentMonthDays;
        Classes.Set("picker", !showAdjacentMonthDays);
        for (var column = 0; column < 7; column++)
            _calendarGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        _calendarGrid.RowDefinitions.Add(new RowDefinition(new GridLength(48)));
        _calendarGrid.RowDefinitions.Add(new RowDefinition(new GridLength(40)));
        for (var row = 0; row < 6; row++)
            _calendarGrid.RowDefinitions.Add(new RowDefinition(new GridLength(40)));

        _monthHeading = new TextBlock
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            FontWeight = FontWeight.SemiBold
        };
        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(48)));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        header.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(48)));
        _previousMonth = CreateNavigationButton("<");
        AutomationProperties.SetName(_previousMonth, "Previous month");
        _previousMonth.Click += (_, _) => SetCurrentValue(DisplayDateProperty, DisplayDate.AddMonths(-1));

        _nextMonth = CreateNavigationButton(">");
        AutomationProperties.SetName(_nextMonth, "Next month");
        _nextMonth.Click += (_, _) => SetCurrentValue(DisplayDateProperty, DisplayDate.AddMonths(1));

        Grid.SetColumn(_monthHeading, 1);
        Grid.SetColumn(_nextMonth, 2);
        header.Children.Add(_previousMonth);
        header.Children.Add(_monthHeading);
        header.Children.Add(_nextMonth);
        Grid.SetRow(header, 0);
        Grid.SetColumnSpan(header, 7);
        _calendarGrid.Children.Add(header);
        for (var column = 0; column < 7; column++)
        {
            var label = new TextBlock
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(label, 1);
            Grid.SetColumn(label, column);
            _weekdayLabels[column] = label;
            _calendarGrid.Children.Add(label);
        }

        if (selectedDate is not null)
            SelectedDate = selectedDate;
        if (displayDate is { } date && date != DisplayDate)
            DisplayDate = date;
        else
            UpdateMonth();
        UpdateWeekdays();
        Content = _calendarGrid;
    }

    private void UpdateWeekdays()
    {
        var format = CultureInfo.CurrentCulture.DateTimeFormat;
        for (var column = 0; column < _weekdayLabels.Length; column++)
        {
            var day = (DayOfWeek)(((int)FirstDayOfWeek + column) % 7);
            _weekdayLabels[column].Text = format.GetShortestDayName(day);
            AutomationProperties.SetName(_weekdayLabels[column], format.GetDayName(day));
        }
    }

    private void UpdateMonth()
    {
        var displayDate = DisplayDate;
        var firstOfMonth = new DateTime(displayDate.Year, displayDate.Month, 1);
        var offset = ((int)firstOfMonth.DayOfWeek - (int)FirstDayOfWeek + 7) % 7;
        var today = DateTime.Today;
        var culture = CultureInfo.CurrentCulture;
        if (_firstOfMonth == firstOfMonth && _monthOffset == offset && _today == today && _culture == culture)
            return;

        _firstOfMonth = firstOfMonth;
        _monthOffset = offset;
        _today = today;
        _culture = culture;
        _monthHeading.Text = displayDate.ToString("Y", culture);
        _previousMonth.IsEnabled = firstOfMonth != DateTime.MinValue;
        _nextMonth.IsEnabled = displayDate.Year != 9999 || displayDate.Month != 12;
        var daysInMonth = DateTime.DaysInMonth(displayDate.Year, displayDate.Month);
        var selected = SelectedDate?.Date;

        for (var index = 0; index < _dayButtons.Length; index++)
        {
            var day = index - offset;
            var outsideMonth = day < 0 || day >= daysInMonth;
            if ((!_showAdjacentMonthDays && outsideMonth) ||
                (!_previousMonth.IsEnabled && day < 0) || (!_nextMonth.IsEnabled && day >= daysInMonth))
            {
                if (_dayButtons[index] is { } hidden)
                    hidden.IsVisible = false;
                continue;
            }

            var date = firstOfMonth.AddDays(day);
            var button = _dayButtons[index] ??= CreateDayButton(index);
            button.Content = date.Day.ToString(culture);
            AutomationProperties.SetName(button, date.ToString("D", culture));
            button.Classes.Set("outside-month", outsideMonth);
            button.Classes.Set("today", date == today);
            button.Classes.Set("selected-day", selected == date);
            button.IsVisible = true;
        }
    }

    private Button CreateDayButton(int index)
    {
        var button = _showAdjacentMonthDays ? CreateDesktopButton() : new PickerDayButton();
        button.MinWidth = button.MinHeight = 40;
        button.Padding = new Thickness(0);
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.VerticalContentAlignment = VerticalAlignment.Center;
        button.Classes.Add("m3-calendar-day");
        button.Click += OnDayClick;
        Grid.SetRow(button, 2 + index / 7);
        Grid.SetColumn(button, index % 7);

        // A month change can expose an earlier cell. Keep keyboard navigation in grid order.
        var insertAt = 8;
        for (var previous = 0; previous < index; previous++)
            if (_dayButtons[previous] is not null)
                insertAt++;
        _calendarGrid.Children.Insert(insertAt, button);
        return button;
    }

    private Button CreateNavigationButton(string content)
    {
        var button = _showAdjacentMonthDays ? CreateDesktopButton() : new PickerButton();
        button.Content = content;
        button.MinWidth = button.MinHeight = 48;
        button.Classes.Add("text");
        return button;
    }

    private static Button CreateDesktopButton() => new() { Background = Brushes.Transparent, BorderThickness = new Thickness(0) };

    private void OnDayClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { IsVisible: true } button)
            return;
        var index = (Grid.GetRow(button) - 2) * 7 + Grid.GetColumn(button);
        var date = _firstOfMonth.AddDays(index - _monthOffset);
        SetCurrentValue(DisplayDateProperty, date);
        SetCurrentValue(SelectedDateProperty, date);
    }

    private void UpdateSelection(DateTime? date, bool isSelected)
    {
        if (date is not { } value)
            return;
        var index = (value.Date - _firstOfMonth).Days + _monthOffset;
        if ((uint)index < _dayButtons.Length && _dayButtons[index] is { IsVisible: true } button)
            button.Classes.Set("selected-day", isSelected);
    }
}

public sealed class M3CalendarDateChangedEventArgs(DateTime? oldDate, DateTime? newDate) : EventArgs
{
    public DateTime? OldDate { get; } = oldDate;
    public DateTime? NewDate { get; } = newDate;
}
