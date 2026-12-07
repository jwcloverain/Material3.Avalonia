using Avalonia.Controls;
using Avalonia.Media;
using Material3.Avalonia.Theme;

namespace Material3.Avalonia.Tests.Markup;

public sealed class MaterialThemeOptionsTests
{
    static MaterialThemeOptionsTests() => TestApp.EnsureStarted();

    [Fact]
    public void UpdatingPaletteOptionsPublishesOneResourceChange()
    {
        var window = new Window();
        var theme = new MaterialTheme { Mode = ThemeMode.Light };
        window.Styles.Add(theme);
        try
        {
            var changes = 0;
            window.ResourcesChanged += (_, _) => changes++;

            theme.Options = theme.Options with { SourceColor = Colors.CornflowerBlue, Mode = ThemeMode.Dark };

            Assert.Equal(1, changes);
            Assert.Equal(Colors.CornflowerBlue, theme.Resources["Material.SourceColor"]);
            Assert.Equal(true, theme.Resources["Material.IsDark"]);

            theme.Options = theme.Options;
            Assert.Equal(1, changes);

            theme.SourceColor = Colors.MediumPurple;
            Assert.Equal(2, changes);
            Assert.Equal(Colors.MediumPurple, theme.Resources["Material.SourceColor"]);
        }
        finally
        {
            window.Close();
        }
    }
}
