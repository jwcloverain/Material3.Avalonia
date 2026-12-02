using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FluentAssertions;
using Material3.Avalonia.Controls.Primitives;
using Material3.Avalonia.Theme;

namespace Material3.Avalonia.Tests.Controls;

public sealed class NumericUpDownTests
{
    [Fact]
    public void NativeStepperUsesOneOutlineAtSettingsWidthAndRetainsSpinBehavior()
    {
        TestApp.EnsureStarted();
        var theme = new MaterialTheme { MotionScheme = null };
        Application.Current!.Styles.Add(theme);
        var input = new NumericUpDown { Width = 125, Minimum = 1, Maximum = 3600, Value = 3599, FormatString = "0" };
        var window = new Window { Width = 260, Height = 150, Content = new StackPanel { Children = { input } } };

        try
        {
            window.Show();
            Layout();
            var outline = Part<Border>("PART_Outline");
            var editor = Part<TextBox>("PART_TextBox");
            var increase = Part<RepeatButton>("PART_IncreaseButton");
            var decrease = Part<RepeatButton>("PART_DecreaseButton");
            outline.Bounds.Size.Should().Be(new Size(125, 56));
            Part<NotchedOutline>("PART_OutlinedOutline").IsVisible.Should().BeFalse();
            editor.Text.Should().Be("3599");
            editor.Bounds.Width.Should().Be(85);
            increase.Bounds.Size.Should().Be(new Size(40, 28));
            decrease.TranslatePoint(default, input)!.Value.Y.Should().Be(28);

            Click(increase);
            input.Value.Should().Be(3600);
            editor.Text.Should().Be("3600");
            increase.IsEnabled.Should().BeFalse();
            editor.Focus(NavigationMethod.Tab).Should().BeTrue();
            outline.BorderThickness.Should().Be(new Thickness(3));
            Click(decrease);
            input.Value.Should().Be(3599);

            input.ButtonSpinnerLocation = Location.Left;
            Layout();
            increase.TranslatePoint(default, input)!.Value.X.Should().Be(0);
            input.ShowButtonSpinner = false;
            Layout();
            increase.IsEffectivelyVisible.Should().BeFalse();
            editor.Bounds.Width.Should().Be(125);
            input.ShowButtonSpinner = true;
            input.IsReadOnly = true;
            increase.IsEnabled.Should().BeFalse();
            decrease.IsEnabled.Should().BeFalse();
        }
        finally
        {
            window.Close();
            Application.Current.Styles.Remove(theme);
        }

        T Part<T>(string name) where T : Control =>
            input.GetVisualDescendants().OfType<T>().Single(control => control.Name == name);

        void Layout()
        {
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
        }

        void Click(Control button)
        {
            var point = button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), window)!.Value;
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
        }
    }
}
