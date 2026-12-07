using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FluentAssertions;
using Material3.Avalonia.Controls;
using Material3.Avalonia.Theme;

namespace Material3.Avalonia.Tests.Controls;

public sealed class ChipAndComboBoxThemeTests
{
    static ChipAndComboBoxThemeTests() => TestApp.EnsureStarted();

    [Fact]
    public void LongLivedItemsSourceDoesNotKeepControlsAlive()
    {
        var items = new ObservableCollection<string> { "One", "Two" };
        var controls = BindToItems(items);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        controls.Should().OnlyContain(control => !control.IsAlive);
        GC.KeepAlive(items);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] BindToItems(ObservableCollection<string> items)
    {
        var combo = new M3ComboBox { ItemsSource = items, SelectedItem = "Two" };
        var grid = new M3DataGrid { ItemsSource = items };
        grid.Columns.Add(new M3DataGridColumn { Header = "Name" });
        items.Move(1, 0);
        combo.SelectedIndex.Should().Be(0);
        return [new WeakReference(combo), new WeakReference(grid)];
    }

    [Fact]
    public void ChipAndComboBoxApplyTheirOutlineTokens()
    {
        var chip = new FilterChip { Content = "Filter" };
        var comboBox = new M3ComboBox { PlaceholderText = "Choose" };
        var window = new Window { Content = new StackPanel { Children = { chip, comboBox } } };
        var styles = Application.Current!.Styles;
        var theme = new MaterialTheme { MotionScheme = null };
        styles.Add(theme);

        try
        {
            theme.TryGetResource(typeof(FilterChip), null, out var chipTheme).Should().BeTrue();
            chip.Theme = chipTheme.Should().BeOfType<ControlTheme>().Subject;
            theme.TryGetResource(typeof(M3ComboBox), null, out var comboBoxTheme).Should().BeTrue();
            comboBox.Theme = comboBoxTheme.Should().BeOfType<ControlTheme>().Subject;
            window.Show();
            chip.ApplyTemplate();
            comboBox.ApplyTemplate();
            Dispatcher.UIThread.RunJobs();
            chip.GetVisualDescendants().OfType<Border>().Should()
                .ContainSingle(border => border.Name == "PART_Container")
                .Which.BorderThickness.Should().Be(new Thickness(1));
            comboBox.BorderThickness.Should().Be(new Thickness(1));

            chip.IsSelected = true;
            Dispatcher.UIThread.RunJobs();
            chip.Background.Should().Be(chip.SelectedBackground);
        }
        finally
        {
            window.Close();
            styles.Remove(theme);
        }
    }
}
