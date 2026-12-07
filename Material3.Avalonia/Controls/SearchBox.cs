using Avalonia.Controls;
using Avalonia.Controls.Utils;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Input.TextInput;
using Avalonia.VisualTree;
using Material3.Avalonia.Controls.Primitives;

namespace Material3.Avalonia.Controls;

/// <summary>Material-styled autocomplete search box.</summary>
public class M3SearchBox : AutoCompleteBox
{
    private Border? _suggestionSurface;
    private readonly ModalDismissal? _dismissal;

    public M3SearchBox()
    {
        if (!OperatingSystem.IsAndroid())
            return;

        Classes.Add("android");
        _dismissal = new ModalDismissal(this, () => SetCurrentValue(IsDropDownOpenProperty, false));
        DropDownOpened += (_, _) =>
        {
            UpdateSuggestionBounds();
            _dismissal.SetActive(true);
        };
        DropDownClosed += (_, _) => _dismissal.SetActive(false);
        SizeChanged += (_, _) => UpdateSuggestionBounds();
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_dismissal is null)
            return;

        _suggestionSurface = e.NameScope.Find<Border>("PART_SuggestionSurface");
        if (e.NameScope.Find<TextBox>("PART_TextBox") is { } input)
            TextInputOptions.SetReturnKeyType(input, TextInputReturnKeyType.Search);
        UpdateSuggestionBounds();
    }

    private void UpdateSuggestionBounds()
    {
        if (_suggestionSurface is not { } surface || TopLevel.GetTopLevel(this) is not { } root)
            return;

        surface.Width = Bounds.Width;
        surface.MaxHeight = Math.Min(MaxDropDownHeight, root.ClientSize.Height * 2 / 3);
    }
}

public sealed class M3AutoCompleteSelectionAdapter : M3ListBox, ISelectionAdapter
{
    public new event EventHandler? SelectionChanged;
    public event EventHandler<RoutedEventArgs>? Commit;
    public event EventHandler<RoutedEventArgs>? Cancel;

    static M3AutoCompleteSelectionAdapter()
    {
        SelectedItemProperty.Changed.AddClassHandler<M3AutoCompleteSelectionAdapter>((adapter, _) =>
            adapter.SelectionChanged?.Invoke(adapter, EventArgs.Empty));
    }

    public M3AutoCompleteSelectionAdapter()
    {
        AddHandler(InputElement.TappedEvent, OnSuggestionTapped, RoutingStrategies.Bubble, handledEventsToo: true);
    }

    public void HandleKeyDown(KeyEventArgs e)
    {
        if (e.Handled)
            return;
        if (e.Key == Key.Enter && SelectedItem is not null)
        {
            Commit?.Invoke(this, new RoutedEventArgs());
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            Cancel?.Invoke(this, new RoutedEventArgs());
            e.Handled = true;
        }
        else if (ItemCount > 0 && e.Key is Key.Down or Key.Up)
        {
            var nextIndex = SelectedIndex + (e.Key == Key.Down ? 1 : -1);
            SetCurrentValue(SelectedIndexProperty, Math.Clamp(nextIndex, 0, ItemCount - 1));
            ContainerFromIndex(SelectedIndex)?.BringIntoView();
            e.Handled = true;
        }
    }

    private void OnSuggestionTapped(object? sender, TappedEventArgs e)
    {
        for (var control = e.Source as Control; control is not null && control != this;
             control = control.GetVisualParent() as Control)
        {
            var index = IndexFromContainer(control);
            if (index < 0)
                continue;
            SetCurrentValue(SelectedIndexProperty, index);
            Commit?.Invoke(this, new RoutedEventArgs());
            e.Handled = true;
            return;
        }
    }
}
