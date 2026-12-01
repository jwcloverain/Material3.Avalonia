using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;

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
    private readonly TextBlock _monthHeading = new()
    {
        HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Center,
        VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Center,
        FontWeight = FontWeight.SemiBold
    };

    public event EventHandler<M3CalendarDateChangedEventArgs>? SelectedDateChanged;

    public DateTime? SelectedDate { get => GetValue(SelectedDateProperty); set => SetValue(SelectedDateProperty, value); }
    public DateTime DisplayDate { get => GetValue(DisplayDateProperty); set => SetValue(DisplayDateProperty, value); }
    public DayOfWeek FirstDayOfWeek { get => GetValue(FirstDayOfWeekProperty); set => SetValue(FirstDayOfWeekProperty, value); }

    static M3Calendar()
    {
        SelectedDateProperty.Changed.AddClassHandler<M3Calendar>((calendar, args) =>
        {
            calendar.BuildCalendar();
            calendar.SelectedDateChanged?.Invoke(calendar,
                new M3CalendarDateChangedEventArgs(args.GetOldValue<DateTime?>(), args.GetNewValue<DateTime?>()));
        });
        DisplayDateProperty.Changed.AddClassHandler<M3Calendar>((calendar, _) => calendar.BuildCalendar());
        FirstDayOfWeekProperty.Changed.AddClassHandler<M3Calendar>((calendar, _) => calendar.BuildCalendar());
    }

    public M3Calendar()
    {
        Content = _calendarGrid;
        BuildCalendar();
    }

    private void BuildCalendar()
    {
        _calendarGrid.Children.Clear();
        _calendarGrid.ColumnDefinitions.Clear();
        _calendarGrid.RowDefinitions.Clear();

        for (var column = 0; column < 7; column++)
            _calendarGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        _calendarGrid.RowDefinitions.Add(new RowDefinition(new GridLength(48)));
        _calendarGrid.RowDefinitions.Add(new RowDefinition(new GridLength(40)));
        for (var row = 0; row < 6; row++)
            _calendarGrid.RowDefinitions.Add(new RowDefinition(new GridLength(40)));

        AddHeader();
        AddWeekdayNames();
        AddMonthDays();
    }

    private void AddHeader()
    {
        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(48)));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        header.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(48)));
        var previous = new Button
        {
            Content = "<",
            MinWidth = 48,
            MinHeight = 48,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0)
        };
        AutomationProperties.SetName(previous, "Previous month");
        previous.Click += (_, _) => DisplayDate = DisplayDate.AddMonths(-1);

        var next = new Button
        {
            Content = ">",
            MinWidth = 48,
            MinHeight = 48,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0)
        };
        AutomationProperties.SetName(next, "Next month");
        next.Click += (_, _) => DisplayDate = DisplayDate.AddMonths(1);

        _monthHeading.Text = DisplayDate.ToString("Y", CultureInfo.CurrentCulture);
        Grid.SetColumn(_monthHeading, 1);
        Grid.SetColumn(next, 2);
        header.Children.Add(previous);
        header.Children.Add(_monthHeading);
        header.Children.Add(next);
        Grid.SetRow(header, 0);
        Grid.SetColumnSpan(header, 7);
        _calendarGrid.Children.Add(header);
    }

    private void AddWeekdayNames()
    {
        var culture = CultureInfo.CurrentCulture;
        for (var column = 0; column < 7; column++)
        {
            var day = (DayOfWeek)(((int)FirstDayOfWeek + column) % 7);
            var label = new TextBlock
            {
                Text = culture.DateTimeFormat.GetShortestDayName(day),
                Foreground = Foreground,
                HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Center
            };
            AutomationProperties.SetName(label, culture.DateTimeFormat.GetDayName(day));
            Grid.SetRow(label, 1);
            Grid.SetColumn(label, column);
            _calendarGrid.Children.Add(label);
        }
    }

    private void AddMonthDays()
    {
        var firstOfMonth = new DateTime(DisplayDate.Year, DisplayDate.Month, 1);
        var offset = ((int)firstOfMonth.DayOfWeek - (int)FirstDayOfWeek + 7) % 7;
        var startDate = firstOfMonth.AddDays(-offset);

        for (var index = 0; index < 42; index++)
        {
            var date = startDate.AddDays(index);
            var button = new Button
            {
                Content = date.Day.ToString(CultureInfo.CurrentCulture),
                MinWidth = 40,
                MinHeight = 40,
                Padding = new Thickness(0),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                HorizontalContentAlignment = global::Avalonia.Layout.HorizontalAlignment.Center,
                VerticalContentAlignment = global::Avalonia.Layout.VerticalAlignment.Center
            };
            AutomationProperties.SetName(button, date.ToString("D", CultureInfo.CurrentCulture));
            button.Classes.Add("m3-calendar-day");
            button.Classes.Set("outside-month", date.Month != DisplayDate.Month);
            button.Classes.Set("today", date.Date == DateTime.Today);
            button.Classes.Set("selected-day", SelectedDate?.Date == date.Date);
            button.Click += (_, _) =>
            {
                SelectedDate = date;
                DisplayDate = date;
            };

            Grid.SetRow(button, 2 + index / 7);
            Grid.SetColumn(button, index % 7);
            _calendarGrid.Children.Add(button);
        }
    }
}

public sealed class M3CalendarDateChangedEventArgs(DateTime? oldDate, DateTime? newDate) : EventArgs
{
    public DateTime? OldDate { get; } = oldDate;
    public DateTime? NewDate { get; } = newDate;
}
