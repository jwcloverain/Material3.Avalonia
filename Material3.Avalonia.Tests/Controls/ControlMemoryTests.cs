using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FluentAssertions;
using Material3.Avalonia.Controls;
using Material3.Avalonia.Controls.Icons;
using Material3.Avalonia.Controls.Primitives;
using Material3.Avalonia.Theme;

namespace Material3.Avalonia.Tests.Controls;

public sealed class ControlMemoryTests
{
    static ControlMemoryTests() => TestApp.EnsureStarted();

    [Fact]
    public void LongDropDownReusesContainersAndReleasesItsContents()
    {
        var source = new ObservableCollection<string>(Enumerable.Range(0, 2000).Select(i => $"Item {i}"));
        var combo = new M3ComboBox
        {
            ItemsSource = source,
            ItemTemplate = new FuncDataTemplate<string>((item, _) => new TextBlock { Text = item })
        };
        var window = new Window { Content = combo, Width = 400, Height = 600 };
        var theme = new MaterialTheme { MotionScheme = null };
        Application.Current!.Styles.Add(theme);

        try
        {
            theme.TryGetResource(typeof(M3ComboBox), null, out var comboTheme).Should().BeTrue();
            combo.Theme = comboTheme.Should().BeOfType<ControlTheme>().Which;
            window.Show();
            combo.ApplyTemplate();
            window.UpdateLayout();
            var popup = combo.GetVisualDescendants().OfType<Popup>().Single();
            combo.IsDropDownOpen = true;
            LayoutPopup(window, popup);
            var surface = (Border)popup.Child!;
            var items = (ItemsControl)surface.Child!;
            items.GetRealizedContainers().Count().Should().BeInRange(1, 30);

            source.Insert(0, "New first");
            items.ScrollIntoView(1551);
            LayoutPopup(window, popup);
            var selected = (Button)items.ContainerFromIndex(1551)!;
            ((ContentPresenter)selected.Content!).Content.Should().Be("Item 1550");
            selected.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            combo.SelectedItem.Should().Be("Item 1550");
            combo.SelectedIndex.Should().Be(1551);
            combo.IsDropDownOpen.Should().BeFalse();
            popup.Child.Should().BeNull();
            items.ItemsSource.Should().BeNull();

            combo.IsDropDownOpen = true;
            LayoutPopup(window, popup);
            window.Content = null;
            window.UpdateLayout();
            popup.Child.Should().BeNull();
            combo.IsDropDownOpen.Should().BeFalse();
        }
        finally
        {
            window.Close();
            Application.Current.Styles.Remove(theme);
        }
    }

    [Fact]
    public void IndicatorTimersAreSharedAndPauseWithHiddenAncestors()
    {
        var linear = new M3LinearProgress { IsIndeterminate = true };
        var circle = new CircularProgress { IsIndeterminate = true };
        var wave = new WavyProgress { IsIndeterminate = true };
        var loading = new LoadingIndicator();
        var first = new StackPanel { Children = { linear, circle, wave, loading } };
        var second = new M3LinearProgress { IsIndeterminate = true };
        var window = new Window { Content = new StackPanel { Children = { first, second } } };
        var clock = IndicatorAnimationClock.For(window.Dispatcher);
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            var progressTimer = GetTimer("_progressTimer");
            var loadingTimer = GetTimer("_loadingTimer");
            progressTimer.IsEnabled.Should().BeTrue();
            loadingTimer.IsEnabled.Should().BeTrue();

            first.IsVisible = false;
            Dispatcher.UIThread.RunJobs();
            progressTimer.IsEnabled.Should().BeTrue();
            loadingTimer.IsEnabled.Should().BeFalse();
            second.IsIndeterminate = false;
            Dispatcher.UIThread.RunJobs();
            progressTimer.IsEnabled.Should().BeFalse();

            first.IsVisible = true;
            Dispatcher.UIThread.RunJobs();
            GetTimer("_progressTimer").Should().BeSameAs(progressTimer);
            GetTimer("_loadingTimer").Should().BeSameAs(loadingTimer);
            progressTimer.IsEnabled.Should().BeTrue();
            loadingTimer.IsEnabled.Should().BeTrue();

            window.Content = null;
            progressTimer.IsEnabled.Should().BeFalse();
            loadingTimer.IsEnabled.Should().BeFalse();
        }
        finally
        {
            window.Close();
        }

        DispatcherTimer GetTimer(string field) => (DispatcherTimer)typeof(IndicatorAnimationClock)
            .GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .GetValue(clock)!;
    }

    [Fact]
    public void LargeBadgeReusesItsClipsWhileTheWipeChanges()
    {
        var child = new Border();
        var reveal = new BadgeReveal { IsLarge = true, Child = child, Width = 32, Height = 16 };
        reveal.Measure(new Size(32, 16));
        reveal.Arrange(new Rect(0, 0, 32, 16));
        var wipe = reveal.Clip;
        var content = child.Clip;

        reveal.Progress = 0.5;

        reveal.Clip.Should().BeSameAs(wipe);
        reveal.Clip!.Bounds.Width.Should().Be(16);
        child.Clip.Should().BeSameAs(content);
        child.Clip!.Bounds.Width.Should().Be(32);
        reveal.Child = null;
        child.Clip.Should().BeNull();
    }

    [Fact]
    public void ShapeUpdatesItsGeometryWhenInsetMovesWithoutChangingSize()
    {
        var shape = new MaterialShape
        {
            Kind = MaterialShapeKind.Square,
            Fill = Brushes.White,
            Stroke = Brushes.Black,
            StrokeThickness = 2,
            Inset = new Thickness(0, 0, 10, 0)
        };
        shape.Measure(new Size(80, 40));
        shape.Arrange(new Rect(0, 0, 80, 40));
        var first = DrawShape(shape);
        shape.Inset = new Thickness(10, 0, 0, 0);
        var moved = DrawShape(shape);
        moved.Geometry!.Bounds.X.Should().BeApproximately(first.Geometry!.Bounds.X + 10, 0.01);
        moved.Pen!.Thickness.Should().Be(2);
    }

    private static GeometryDrawing DrawShape(MaterialShape shape)
    {
        var drawing = new DrawingGroup();
        using (var context = drawing.Open())
            shape.Render(context);
        return (GeometryDrawing)drawing.Children.Single();
    }

    [Fact]
    public void ListBoxVirtualizesRowsAndScrollsToTheKeyboardSelection()
    {
        var source = Enumerable.Range(0, 2000).Select(index => $"Item {index}").ToArray();
        var list = new M3ListBox { ItemsSource = source, SelectedIndex = 0 };
        var window = new Window { Content = list, Width = 400, Height = 300 };
        var theme = new MaterialTheme { MotionScheme = null };
        Application.Current!.Styles.Add(theme);
        try
        {
            theme.TryGetResource(typeof(M3ListBox), null, out var listTheme).Should().BeTrue();
            list.Theme = listTheme.Should().BeOfType<ControlTheme>().Which;
            window.Show();
            list.ApplyTemplate();
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            list.GetRealizedContainers().Count().Should().BeInRange(1, 30);

            var first = (M3ListBoxItem)list.ContainerFromIndex(0)!;
            first.Classes.Should().Contain("selected");
            first.Focus().Should().BeTrue();
            var end = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.End };
            first.RaiseEvent(end);
            end.Handled.Should().BeTrue();
            list.SelectedIndex.Should().Be(1999);
            window.UpdateLayout();

            list.SelectedItem.Should().Be("Item 1999");
            list.ContainerFromIndex(1999).Should().BeOfType<M3ListBoxItem>().Which.Classes.Should().Contain("selected");
            list.GetRealizedContainers().Count().Should().BeInRange(1, 30);
        }
        finally
        {
            window.Close();
            Application.Current.Styles.Remove(theme);
        }
    }

    [Fact]
    public void DataGridVirtualizesRowsAndReleasesThemOnDetach()
    {
        var source = new ObservableCollection<string>(Enumerable.Range(0, 2000).Select(index => $"Row {index}"));
        var table = new M3DataGrid { ItemsSource = source };
        for (var column = 0; column < 3; column++)
            table.Columns.Add(new M3DataGridColumn { Header = $"Column {column}" });
        var scroll = (ScrollViewer)table.Content!;
        var cells = (Grid)scroll.Content!;
        cells.Children.Should().BeEmpty();

        var window = new Window { Content = table, Width = 400, Height = 300 };
        var theme = new MaterialTheme { MotionScheme = null };
        Application.Current!.Styles.Add(theme);
        window.Resources.MergedDictionaries.Add((IResourceDictionary)global::Avalonia.Markup.Xaml.AvaloniaXamlLoader.Load(
            new Uri("avares://Material3.Avalonia/Theme/MaterialThemeResources.axaml")));
        try
        {
            window.Show();
            table.ApplyTemplate();
            LayoutWindow(window);
            scroll.Viewport.Height.Should().BeGreaterThan(0,
                $"bounds are {scroll.Bounds}, theme is {scroll.Theme}, template is {scroll.Template}, children are " +
                string.Join(", ", scroll.GetVisualDescendants().Select(child => child.GetType().Name)));
            cells.Children.Count.Should().BeInRange(6, 42);
            var existing = cells.Children.ToArray();
            source.Add("Appended");

            cells.Children.Should().Equal(existing);
            source.Insert(0, "Inserted");
            cells.Children.Should().Equal(existing);
            ((ContentPresenter)((Border)cells.Children[3]).Child!).Content.Should().Be("Inserted");
            source.Move(0, 1);
            ((ContentPresenter)((Border)cells.Children[3]).Child!).Content.Should().Be("Row 0");
            scroll.Offset = new Vector(0, scroll.Extent.Height - scroll.Viewport.Height);
            LayoutWindow(window);
            scroll.Offset.Y.Should().BeGreaterThan(1000, $"scroll extent is {scroll.Extent}, viewport is {scroll.Viewport}");
            cells.Children.Count.Should().BeInRange(6, 42);
            cells.Children[3].Should().BeSameAs(existing[3]);
            var appended = (Border)cells.Children[^1];
            ((ContentPresenter)appended.Child!).Content.Should().Be("Appended");
            table.SelectedItem = "Appended";
            appended.Classes.Should().Contain("selected");

            window.Content = null;
            cells.Children.Should().BeEmpty();
            source.RemoveAt(0);
            source.Add("While detached");
            cells.Children.Should().BeEmpty();

            window.Content = table;
            LayoutWindow(window);
            scroll.Offset = new Vector(0, scroll.Extent.Height);
            LayoutWindow(window);
            cells.Children.Count.Should().BeInRange(6, 42);
            ((ContentPresenter)((Border)cells.Children[^1]).Child!).Content.Should().Be("While detached");
        }
        finally
        {
            window.Close();
            Application.Current.Styles.Remove(theme);
        }
    }

    [Fact]
    public void TreeUpdatesOneBranchAndVirtualizesItsRows()
    {
        var branch = new Node(Enumerable.Range(0, 2000).Select(_ => new Node([])).ToArray());
        var sibling = new Node([]);
        var tree = new M3TreeView { ItemsSource = new[] { sibling, branch } };
        var window = new Window { Content = tree, Width = 400, Height = 300 };
        var theme = new MaterialTheme { MotionScheme = null };
        Application.Current!.Styles.Add(theme);
        try
        {
            theme.TryGetResource(typeof(M3TreeView), null, out var treeTheme).Should().BeTrue();
            tree.Theme = treeTheme.Should().BeOfType<ControlTheme>().Which;
            window.Show();
            tree.ApplyTemplate();
            LayoutWindow(window);
            var items = TreeItems(tree);
            var first = items.ContainerFromIndex(0);
            var second = (Grid)items.ContainerFromIndex(1)!;
            ((Button)second.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            LayoutWindow(window);

            items.ItemCount.Should().Be(2002);
            items.GetRealizedContainers().Count().Should().BeInRange(2, 30);
            items.ContainerFromIndex(0).Should().BeSameAs(first);
            items.ContainerFromIndex(1).Should().BeSameAs(second);
            ((Button)((Grid)items.ContainerFromIndex(2)!).Children[1])
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            tree.SelectedItem.Should().BeSameAs(branch.Children[0]);
            ((Button)second.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            LayoutWindow(window);
            items.ItemCount.Should().Be(2);
            items.ContainerFromIndex(0).Should().BeSameAs(first);
            window.Content = null;
            items.ItemsSource.Should().BeNull();
        }
        finally
        {
            window.Close();
            Application.Current.Styles.Remove(theme);
        }
    }

    [Fact]
    public void NavigationHistoryCanBeReleasedWithoutChangingCurrentPage()
    {
        var navigation = new M3NavigationPage();
        var released = AddPageToHistory(navigation);
        var current = navigation.Content;
        navigation.CanGoBack.Should().BeTrue();
        navigation.ClearBackStack();
        navigation.Content.Should().BeSameAs(current);
        navigation.CanGoBack.Should().BeFalse();
        navigation.GoBack().Should().BeFalse();
        Collect();
        released.IsAlive.Should().BeFalse();
        GC.KeepAlive(navigation);
    }

    [Fact]
    public void RippleSharesBuiltInSamplesAndReadsChangesToCustomEasings()
    {
        var duration = TimeSpan.FromMilliseconds(300);
        var defaultSamples = InkRipple.GetGrowSamples(new InkRipple().GrowEasing, duration);
        InkRipple.GetGrowSamples(new SplineEasing(), duration).Should().BeSameAs(defaultSamples);
        var cubicSamples = InkRipple.GetGrowSamples(null, duration);
        InkRipple.GetGrowSamples(new CubicEaseOut(), duration).Should().BeSameAs(cubicSamples);
        InkRipple.GetGrowSamples(null, TimeSpan.Zero).Should().Equal(1, 1);
        var custom = new SplineEasing { X1 = 0.3, Y1 = 0.9 };
        var before = InkRipple.GetGrowSamples(custom, duration);
        custom.Y1 = 0.1;
        InkRipple.GetGrowSamples(custom, duration)[512].Should().NotBe(before[512]);
    }

    [Fact]
    public void AnimatedWaveReusesItsPathOnTheNextFrame()
    {
        var wave = new WavyProgress { IsIndeterminate = true, TrackBrush = Brushes.Black, IndicatorBrush = Brushes.Blue };
        wave.Measure(new Size(200, 16));
        wave.Arrange(new Rect(0, 0, 200, 16));
        var geometry = typeof(WavyProgress).GetField("_animatedWave",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var phase = typeof(WavyProgress).GetField("_phase",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        using var context = new DrawingGroup().Open();
        wave.Render(context);
        var first = geometry.GetValue(wave);
        first.Should().NotBeNull();
        phase.SetValue(wave, 0.12);
        wave.Render(context);
        geometry.GetValue(wave).Should().BeSameAs(first);
    }

    private static void LayoutWindow(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private static ItemsControl TreeItems(M3TreeView tree) =>
        (ItemsControl)tree.GetVisualDescendants().OfType<ContentControl>()
            .Single(control => control.Name == "PART_VirtualItemsHost").Content!;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AddPageToHistory(M3NavigationPage navigation)
    {
        var page = new M3ContentPage();
        navigation.Push(page);
        navigation.Push(new M3ContentPage());
        return new WeakReference(page);
    }

    [Fact]
    public void ChangingTabsReusesHeadersAndReleasesOldPageContent()
    {
        var firstPage = new Border();
        var nextPage = new Border();
        var source = new ObservableCollection<M3TabItem>
        {
            new() { Header = "First", Content = firstPage },
            new() { Header = "Next", Content = nextPage }
        };
        var tabs = new M3TabControl { ItemsSource = source };
        var window = new Window { Content = tabs, Width = 400, Height = 300 };
        var theme = new MaterialTheme { MotionScheme = null };
        Application.Current!.Styles.Add(theme);
        try
        {
            theme.TryGetResource(typeof(M3TabControl), null, out var tabTheme).Should().BeTrue();
            tabs.Theme = tabTheme.Should().BeOfType<ControlTheme>().Which;
            window.Show();
            tabs.ApplyTemplate();
            window.UpdateLayout();
            var host = tabs.GetVisualDescendants().OfType<StackPanel>().Single(panel => panel.Name == "PART_TabHost");
            var content = tabs.GetVisualDescendants().OfType<ContentPresenter>()
                .Single(presenter => presenter.Name == "PART_SelectedContent");
            var firstHeader = (Button)host.Children[0];
            var nextHeader = (Button)host.Children[1];
            nextHeader.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            window.UpdateLayout();

            tabs.SelectedIndex.Should().Be(1);
            host.Children[0].Should().BeSameAs(firstHeader);
            host.Children[1].Should().BeSameAs(nextHeader);
            firstHeader.Classes.Should().NotContain("selected");
            nextHeader.Classes.Should().Contain("selected");
            content.Content.Should().BeSameAs(nextPage);
            firstPage.GetVisualParent().Should().BeNull();

            source.RemoveAt(1);
            tabs.SelectedIndex.Should().Be(0);
            content.Content.Should().BeSameAs(firstPage);
            host.Children.Should().ContainSingle();
        }
        finally
        {
            window.Close();
            Application.Current.Styles.Remove(theme);
        }
    }

    [Fact]
    public void ExpandedNodeCanBeCollectedAfterRemoval()
    {
        var source = new ObservableCollection<Node>();
        var tree = new M3TreeView { ItemsSource = source };
        var window = new Window { Content = tree };
        var theme = new MaterialTheme { MotionScheme = null };
        Application.Current!.Styles.Add(theme);
        try
        {
            theme.TryGetResource(typeof(M3TreeView), null, out var treeTheme).Should().BeTrue();
            tree.Theme = treeTheme.Should().BeOfType<ControlTheme>().Which;
            window.Show();
            tree.ApplyTemplate();
            window.UpdateLayout();
            var removed = ExpandAndRemoveNode(tree, source);
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            Collect();
            removed.IsAlive.Should().BeFalse();
            GC.KeepAlive(tree);
        }
        finally
        {
            window.Close();
            Application.Current.Styles.Remove(theme);
        }
    }

    [Fact]
    public void SharedGeometrySourceDoesNotRetainAnUnattachedIcon()
    {
        var source = new GeometryIconSource();
        var icon = CreateUnattachedIcon(source);

        Collect();
        icon.IsAlive.Should().BeFalse();
        GC.KeepAlive(source);
    }

    private static void LayoutPopup(Window window, Popup popup)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        popup.Child?.UpdateLayout();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference ExpandAndRemoveNode(M3TreeView tree, ObservableCollection<Node> source)
    {
        var node = new Node([new Node([])]);
        source.Add(node);
        tree.UpdateLayout();
        var host = TreeItems(tree);
        var parentRow = (Grid)host.ContainerFromIndex(0)!;
        ((Button)parentRow.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        tree.UpdateLayout();
        host.ItemCount.Should().Be(2);
        var selectedRow = (Grid)host.ContainerFromIndex(1)!;
        ((Button)selectedRow.Children[1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        host.ContainerFromIndex(1).Should().BeSameAs(selectedRow);
        tree.SelectedItem = null;
        source.Remove(node);
        host.ItemCount.Should().Be(0);
        return new WeakReference(node);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateUnattachedIcon(GeometryIconSource source) =>
        new(new IconPresenter { Value = source });

    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    private sealed record Node(IReadOnlyList<Node> Children);
}
