using Avalonia;
using Avalonia.Controls;
using Avalonia.Automation;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FluentAssertions;
using Material3.Avalonia.Controls;
using Material3.Avalonia.Controls.Primitives;
using Material3.Avalonia.Theme;

namespace Material3.Avalonia.Tests.Controls;

public sealed class PickerDrawerSearchTests
{
    static PickerDrawerSearchTests() => TestApp.EnsureStarted();

    [Fact]
    public void DateSelectionUpdatesTheButtonWithoutReselectingTheCalendar()
    {
        using var window = new ThemedWindow(new M3DatePicker { SelectedDateFormat = "yyyy-MM-dd" });
        var picker = (M3DatePicker)window.Content;
        var changes = 0;
        picker.SelectedDateChanged += (_, _) => changes++;

        picker.SelectedDate = new DateTime(2026, 4, 12);

        var button = picker.GetVisualDescendants().OfType<Button>()
            .Should().ContainSingle(button => button.Name == "PART_DateButton")
            .Which;
        button.Content.Should().Be("2026-04-12");
        var flyout = button.Flyout.Should().BeOfType<Flyout>().Subject;
        flyout.Content.Should().BeOfType<M3Calendar>().Which.SelectedDate.Should().Be(picker.SelectedDate);
        changes.Should().Be(1);
    }

    [Fact]
    public void CalendarReusesDayButtonsWhenSelectingAndChangingMonths()
    {
        var calendar = new M3Calendar(false, new DateTime(2026, 1, 1))
        {
            FirstDayOfWeek = DayOfWeek.Sunday
        };
        using var window = new ThemedWindow(calendar);
        var grid = (Grid)calendar.Content!;
        var day = grid.Children.OfType<Button>().Single(button => Equals(button.Content, "15"));
        day.Should().BeOfType<PickerDayButton>();
        day.GetVisualDescendants().Should().BeEmpty();
        AutomationProperties.GetName(day).Should().Be(new DateTime(2026, 1, 15).ToLongDateString());
        day.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        calendar.SelectedDate.Should().Be(new DateTime(2026, 1, 15));
        day.Classes.Should().Contain("selected-day");

        calendar.DisplayDate = new DateTime(2026, 2, 1);
        day.Content.Should().Be("19");
        day.Classes.Should().NotContain("selected-day");
        day.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        calendar.SelectedDate.Should().Be(new DateTime(2026, 2, 19));
    }

    [Fact]
    public void ClockReusesDialAndCreatesInputFieldsOnDemand()
    {
        var picker = new ClockPicker(new TimeSpan(15, 0, 0), true, 1);
        var dial = (Canvas)((Border)picker.Children.OfType<Viewbox>().Single().Child!).Child!;
        var hour = dial.Children.OfType<Button>().Single(button => Equals(button.Content, "2"));
        var hand = dial.Children[0];
        picker.Children.OfType<StackPanel>().Should().HaveCount(1);

        hour.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        hour.Content.Should().Be("10");
        dial.Children[0].Should().BeSameAs(hand);
        dial.Children.OfType<Button>().Count(button => button.IsVisible).Should().Be(12);
        hour.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        picker.TryGetTime(out var selected).Should().BeTrue();
        selected.Should().Be(new TimeSpan(2, 10, 0));

        var mode = picker.Children.OfType<Button>().Single();
        mode.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var fields = picker.Children.OfType<StackPanel>().SelectMany(panel => panel.Children.OfType<TextBox>()).ToArray();
        fields.Should().HaveCount(2);
        fields[0].Text = "23";
        fields[1].Text = "45";
        picker.TryGetTime(out selected).Should().BeTrue();
        selected.Should().Be(new TimeSpan(23, 45, 0));
    }

    [Fact]
    public void PickerDialogIsRemovedWhenTheOwnerDetaches()
    {
        var anchor = new Button();
        var owner = new Border { Child = anchor };
        using var window = new ThemedWindow(new Grid { Children = { owner } });
        var overlay = OverlayLayer.GetOverlayLayer(owner)!;
        var dialog = new M3Dialog();
        PickerDialog.Show(owner, anchor, dialog).Should().BeTrue();
        overlay.Children.Should().Contain(dialog);

        ((Grid)window.Content).Children.Remove(owner);

        overlay.Children.Should().NotContain(dialog);
        dialog.IsOpen.Should().BeFalse();
    }

    [Fact]
    public void ModalDrawerClosesOnBack()
    {
        var drawer = new M3DrawerPage { IsModal = true, IsDrawerOpen = true };
        using var window = new ThemedWindow(drawer);
        var back = new RoutedEventArgs(TopLevel.BackRequestedEvent);

        window.Window.RaiseEvent(back);

        back.Handled.Should().BeTrue();
        drawer.IsDrawerOpen.Should().BeFalse();
    }

    [Fact]
    public void SearchAdapterNavigatesAndCommitsTheHighlightedSuggestion()
    {
        var adapter = new M3AutoCompleteSelectionAdapter { ItemsSource = new[] { "Calendar", "Camera" } };
        using var window = new ThemedWindow(adapter);
        var committed = false;
        adapter.Commit += (_, _) => committed = true;

        adapter.HandleKeyDown(new KeyEventArgs { Key = Key.Down });
        adapter.HandleKeyDown(new KeyEventArgs { Key = Key.Down });
        adapter.HandleKeyDown(new KeyEventArgs { Key = Key.Enter });

        adapter.SelectedItem.Should().Be("Camera");
        committed.Should().BeTrue();
    }

    private sealed class ThemedWindow : IDisposable
    {
        private readonly MaterialTheme _theme = new() { MotionScheme = null };
        public Window Window { get; }
        public Control Content { get; }

        public ThemedWindow(Control content)
        {
            Content = content;
            Application.Current!.Styles.Add(_theme);
            if (_theme.TryGetResource(content.StyleKey, null, out var resource) && resource is ControlTheme theme)
                content.Theme = theme;
            Window = new Window { Content = content };
            Window.Show();
            content.ApplyStyling();
            (content as TemplatedControl)?.ApplyTemplate();
            Dispatcher.UIThread.RunJobs();
        }

        public void Dispose()
        {
            Window.Close();
            Application.Current!.Styles.Remove(_theme);
        }
    }
}
