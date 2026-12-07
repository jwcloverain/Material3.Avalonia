using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using FluentAssertions;
using Material3.Avalonia.Controls;
using Material3.Avalonia.Theme;

namespace Material3.Avalonia.Tests.Controls;

public sealed class ModalAndSnackbarTests
{
    static ModalAndSnackbarTests() => TestApp.EnsureStarted();

    [Fact]
    public void BackRequestClosesOneVisibleModalAtATime()
    {
        var sheet = new M3BottomSheet();
        var dialog = new M3Dialog();
        var host = new Grid { Children = { sheet, dialog } };
        var window = new Window { Content = host };
        window.Styles.Add(new MaterialTheme { MotionScheme = null });
        window.Show();

        try
        {
            dialog.IsVisible.Should().BeFalse();
            sheet.IsOpen = true;
            dialog.IsOpen = true;
            Dispatcher.UIThread.RunJobs();

            var back = new RoutedEventArgs(TopLevel.BackRequestedEvent);
            window.RaiseEvent(back);
            back.Handled.Should().BeTrue();
            dialog.IsOpen.Should().BeFalse();
            sheet.IsOpen.Should().BeTrue();

            var escape = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape };
            window.RaiseEvent(escape);
            escape.Handled.Should().BeTrue();
            sheet.IsOpen.Should().BeFalse();

            sheet.IsOpen = true;
            sheet.IsModal = false;
            back = new RoutedEventArgs(TopLevel.BackRequestedEvent);
            window.RaiseEvent(back);
            back.Handled.Should().BeFalse();
            sheet.IsOpen.Should().BeTrue();
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void PageSnackbarSpansTheHostAndRemovesItsPanelWhenDismissed()
    {
        var host = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        var content = new Border();
        host.Children.Add(content);
        using var manager = new SnackbarManager(host);

        var snackbar = manager.Show("Message", duration: TimeSpan.Zero);
        var panel = snackbar.Parent.Should().BeOfType<StackPanel>().Subject;
        Grid.GetRowSpan(panel).Should().Be(2);

        manager.Dismiss(snackbar);
        host.Children.Should().ContainSingle().Which.Should().BeSameAs(content);
    }

    [Fact]
    public void DetachingSnackbarHostClearsTimedCardsAndSupportsReattaching()
    {
        var host = new Grid();
        var root = new Border { Child = host };
        var window = new Window { Content = root };
        window.Styles.Add(new MaterialTheme { MotionScheme = null });
        window.Show();
        using var manager = new SnackbarManager(host);

        try
        {
            manager.Show("Old page", duration: TimeSpan.FromHours(1));
            host.Children.Should().ContainSingle();
            root.Child = null;
            host.Children.Should().BeEmpty();

            root.Child = host;
            manager.Show("New page", duration: TimeSpan.Zero);
            host.Children.Should().ContainSingle();
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void WindowSnackbarRestoresTheOriginalControlAfterDisposal()
    {
        var original = new Border();
        var window = new Window { Content = original };
        window.Styles.Add(new MaterialTheme { MotionScheme = null });
        window.Show();

        try
        {
            using (var manager = new WindowNotificationManager(window))
            {
                manager.Show("Message", duration: TimeSpan.Zero);
                Dispatcher.UIThread.RunJobs();
            }

            Dispatcher.UIThread.RunJobs();
            window.Content.Should().BeSameAs(original);
        }
        finally
        {
            window.Close();
        }
    }
}
