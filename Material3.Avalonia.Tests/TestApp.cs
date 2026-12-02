using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Material3.Avalonia.Fonts.Roboto;

namespace Material3.Avalonia.Tests;

internal static class TestApp
{
    private static readonly object SyncRoot = new();

    public static void EnsureStarted()
    {
        if (Application.Current is not null)
            return;

        lock (SyncRoot)
        {
            if (Application.Current is not null)
                return;

            AppBuilder.Configure<Application>()
                .UseHeadless(new AvaloniaHeadlessPlatformOptions())
                .WithRobotoFont()
                .SetupWithoutStarting();
            var app = Application.Current!;
            // The standalone styles resolve static tokens before individual tests attach a theme.
            var resources = (IResourceDictionary)AvaloniaXamlLoader.Load(
                new Uri("avares://Material3.Avalonia/Theme/MaterialThemeResources.axaml"));
            app.Resources.MergedDictionaries.Add(resources);
            try
            {
                app.Styles.Add((Styles)AvaloniaXamlLoader.Load(
                    new Uri("avares://Material3.Avalonia/Theme/MaterialThemeStyles.axaml")));
            }
            finally
            {
                app.Resources.MergedDictionaries.Remove(resources);
            }
        }
    }
}
