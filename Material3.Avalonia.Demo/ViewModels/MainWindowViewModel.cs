using ReactiveUI;
using Material3.Avalonia.Controls;
using Avalonia.Media;

namespace Material3.Avalonia.Demo.ViewModels;

public sealed class MainWindowViewModel : ReactiveObject
{
    private Color _selectedColor = Colors.Blue;

    public Color SelectedColor
    {
        get => _selectedColor;
        set => this.RaiseAndSetIfChanged(ref _selectedColor, value);
    }

    public IReadOnlyList<string> CarouselItems { get; } = ["First page", "Second page", "Third page"];
    public IReadOnlyList<M3TabItem> Tabs { get; } =
    [
        new() { Header = "Overview", Content = "Overview content" },
        new() { Header = "Details", Content = "Details content" },
        new() { Header = "Activity", Content = "Activity content" }
    ];
}
