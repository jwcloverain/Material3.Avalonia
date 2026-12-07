using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Input.TextInput;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Controls.Shapes;
using Material3.Avalonia.Attached.Controls;

namespace Material3.Avalonia.Controls.Primitives;

internal sealed class ClockPicker : StackPanel
{
    private const double DialSize = 256;
    private readonly bool _use24HourClock;
    private readonly int _minuteIncrement;
    private readonly Canvas _dial = new() { Width = DialSize, Height = DialSize };
    private readonly Viewbox _dialView;
    private readonly Line _hand = new()
    {
        StartPoint = new Point(DialSize / 2, DialSize / 2),
        StrokeThickness = 2,
        IsHitTestVisible = false
    };
    private readonly Button[] _outerButtons = new Button[12];
    private readonly Button[]? _innerButtons;
    private readonly Button _hour = TextButton();
    private readonly Button _minute = TextButton();
    private readonly TextBlock _hourLabel = CreateClockField();
    private readonly TextBlock _minuteLabel = CreateClockField();
    private readonly Button? _am;
    private readonly Button? _pm;
    private readonly Button _mode = TextButton("Enter time");
    private StackPanel? _input;
    private TextBox? _hourInput;
    private TextBox? _minuteInput;
    private TextBlock? _error;
    private int _hourValue;
    private int _minuteValue;
    private bool _isPm;
    private bool _selectMinutes;
    private bool? _dialShowsMinutes;

    public ClockPicker(TimeSpan time, bool use24HourClock, int minuteIncrement)
    {
        _use24HourClock = use24HourClock;
        _minuteIncrement = Math.Clamp(minuteIncrement, 1, 59);
        _hourValue = use24HourClock ? time.Hours : (time.Hours + 11) % 12 + 1;
        _minuteValue = time.Minutes;
        _isPm = time.Hours >= 12;
        _dial.Bind(BackgroundProperty, new global::Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("MdSysSurfaceContainerHighestBrush"));
        _dialView = new Viewbox
        {
            MaxWidth = DialSize,
            StretchDirection = StretchDirection.DownOnly,
            Child = new Border { CornerRadius = new CornerRadius(DialSize / 2), ClipToBounds = true, Child = _dial }
        };
        Spacing = 12;
        _hour.Content = _hourLabel;
        _minute.Content = _minuteLabel;
        _hour.MinWidth = _minute.MinWidth = 72;
        _hour.Height = _minute.Height = 72;
        _hour.FontSize = _minute.FontSize = 36;
        AutomationProperties.SetName(_hour, "Select hour");
        AutomationProperties.SetName(_minute, "Select minute");
        var fields = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Spacing = 4,
            Children = { _hour, new TextBlock { Text = ":", FontSize = 32, VerticalAlignment = VerticalAlignment.Center }, _minute }
        };
        Children.Add(fields);
        if (!use24HourClock)
        {
            _am = TextButton("AM");
            _pm = TextButton("PM");
            _am.Click += (_, _) => { _isPm = false; UpdatePeriod(); };
            _pm.Click += (_, _) => { _isPm = true; UpdatePeriod(); };
            Children.Add(new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Children = { _am, _pm }
            });
        }
        Children.Add(_dialView);
        Children.Add(_mode);

        _hand.Bind(Line.StrokeProperty, new global::Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("MdSysPrimaryBrush"));
        _dial.Children.Add(_hand);
        if (use24HourClock)
            _innerButtons = new Button[12];
        for (var index = 0; index < _outerButtons.Length; index++)
        {
            _outerButtons[index] = CreateDialButton(index, inner: false);
            if (_innerButtons is not null)
                _innerButtons[index] = CreateDialButton(index, inner: true);
        }

        _hour.Click += (_, _) => { _selectMinutes = false; UpdateDial(); };
        _minute.Click += (_, _) => { _selectMinutes = true; UpdateDial(); };
        _mode.Click += (_, _) =>
        {
            if (_input is { IsVisible: true })
            {
                if (!ReadInput())
                    return;
                _input.IsVisible = false;
                _dialView.IsVisible = fields.IsVisible = true;
                _mode.Content = "Enter time";
                UpdateDial();
                return;
            }

            if (_input is null)
            {
                _hourInput = TimeField("Hour");
                _minuteInput = TimeField("Minute");
                _error = new TextBlock { Text = "Enter a valid time", IsVisible = false };
                _input = new StackPanel { Spacing = 8, Children = { _hourInput, _minuteInput, _error } };
                Children.Insert(Children.Count - 1, _input);
            }
            _hourInput!.Text = _hourLabel.Text;
            _minuteInput!.Text = _minuteLabel.Text;
            _input.IsVisible = true;
            _dialView.IsVisible = fields.IsVisible = false;
            _mode.Content = "Clock";
            _hourInput.Focus();
        };
        UpdatePeriod();
        UpdateDial();
    }

    public bool TryGetTime(out TimeSpan time)
    {
        var valid = _input is not { IsVisible: true } || ReadInput();
        var hour = _use24HourClock ? _hourValue : (_hourValue % 12) + (_isPm ? 12 : 0);
        time = new TimeSpan(hour, _minuteValue, 0);
        return valid;
    }

    private bool ReadInput()
    {
        var validHour = int.TryParse(_hourInput!.Text, out var hour) &&
                        (_use24HourClock ? hour is >= 0 and <= 23 : hour is >= 1 and <= 12);
        var validMinute = int.TryParse(_minuteInput!.Text, out var minute) && minute is >= 0 and <= 59;
        _error!.IsVisible = !validHour || !validMinute;
        if (!validHour || !validMinute)
            return false;
        _hourValue = hour;
        _minuteValue = minute;
        return true;
    }

    private void UpdateDial()
    {
        var culture = CultureInfo.CurrentCulture;
        _hourLabel.Text = _hourValue.ToString("00", culture);
        _minuteLabel.Text = _minuteValue.ToString("00", culture);
        SetSelected(_hour, !_selectMinutes);
        SetSelected(_minute, _selectMinutes);

        var innerHour = !_selectMinutes && _use24HourClock && (_hourValue == 0 || _hourValue > 12);
        var angle = _selectMinutes ? _minuteValue * Math.PI / 30 : _hourValue * Math.PI / 6;
        var radius = innerHour ? 62 : 100;
        _hand.EndPoint = new Point(DialSize / 2 + Math.Sin(angle) * radius, DialSize / 2 - Math.Cos(angle) * radius);

        for (var index = 0; index < _outerButtons.Length; index++)
        {
            var value = DialValue(index, inner: false);
            var outer = _outerButtons[index];
            if (_dialShowsMinutes != _selectMinutes)
                outer.Content = value.ToString(_selectMinutes ? "00" : "0", culture);
            SetSelected(outer, value == (_selectMinutes ? _minuteValue : _hourValue));
            if (_innerButtons is not null)
            {
                var inner = _innerButtons[index];
                inner.IsVisible = !_selectMinutes;
                SetSelected(inner, !_selectMinutes && DialValue(index, inner: true) == _hourValue);
            }
        }
        _dialShowsMinutes = _selectMinutes;
    }

    private void UpdatePeriod()
    {
        if (_am is not null && _pm is not null)
        {
            SetSelected(_am, !_isPm);
            SetSelected(_pm, _isPm);
        }
    }

    private static TextBlock CreateClockField() => new()
    {
        FontSize = 36,
        LineHeight = 48
    };

    private Button CreateDialButton(int index, bool inner)
    {
        var button = TextButton(inner ? DialValue(index, inner).ToString("00", CultureInfo.CurrentCulture) : null);
        var radius = inner ? 62 : 100;
        var size = inner ? 34 : 40;
        button.Width = button.Height = size;
        button.Padding = new Thickness(0);
        button.Tag = inner ? index + _outerButtons.Length : index;
        var angle = index * Math.PI / 6;
        Canvas.SetLeft(button, DialSize / 2 + Math.Sin(angle) * radius - size / 2);
        Canvas.SetTop(button, DialSize / 2 - Math.Cos(angle) * radius - size / 2);
        button.Click += OnDialClick;
        _dial.Children.Add(button);
        return button;
    }

    private void OnDialClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { IsVisible: true, Tag: int index })
            return;
        var value = DialValue(index % _outerButtons.Length, index >= _outerButtons.Length);
        if (_selectMinutes)
            _minuteValue = Math.Min(59, (int)Math.Round(value / (double)_minuteIncrement) * _minuteIncrement);
        else
        {
            _hourValue = value;
            _selectMinutes = true;
        }
        UpdateDial();
    }

    private int DialValue(int index, bool inner)
    {
        if (inner)
            return index == 0 ? 0 : index + 12;
        if (_selectMinutes)
            return index * 5;
        return index == 0 ? 12 : index;
    }

    private static TextBox TimeField(string label)
    {
        var field = new TextBox { MaxLength = 2 };
        field.Classes.Add("outlined");
        TextFieldAssist.SetLabel(field, label);
        TextInputOptions.SetContentType(field, TextInputContentType.Digits);
        return field;
    }

    private static Button TextButton(string? content = null) => new PickerButton { Content = content, Classes = { "text" } };

    private static void SetSelected(Button button, bool selected)
    {
        button.Classes.Set("text", !selected);
        button.Classes.Set("tonal", selected);
    }
}
