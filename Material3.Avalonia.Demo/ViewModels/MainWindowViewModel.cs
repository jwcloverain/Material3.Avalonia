using ReactiveUI;
using Material3.Avalonia.Controls;

namespace Material3.Avalonia.Demo.ViewModels;

public sealed class MainWindowViewModel : ReactiveObject
{
    public IReadOnlyList<string> CarouselItems { get; } = ["First page", "Second page", "Third page"];
    public IReadOnlyList<M3TabItem> Tabs { get; } =
    [
        new() { Header = "Overview", Content = "Overview content" },
        new() { Header = "Details", Content = "Details content" },
        new() { Header = "Activity", Content = "Activity content" }
    ];
}
