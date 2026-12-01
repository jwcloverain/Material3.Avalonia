using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace Material3.Avalonia.Controls;

/// <summary>A Material button that opens its assigned flyout when activated.</summary>
public sealed class DropDownButton : Button
{
    public DropDownButton()
    {
        Classes.Add("m3-dropdown-button");
    }
}

/// <summary>A Material text button that navigates to a URI when activated.</summary>
public sealed class HyperlinkButton : Button
{
    public static readonly StyledProperty<Uri?> NavigateUriProperty =
        AvaloniaProperty.Register<HyperlinkButton, Uri?>(nameof(NavigateUri));

    public static readonly StyledProperty<bool> IsVisitedProperty =
        AvaloniaProperty.Register<HyperlinkButton, bool>(nameof(IsVisited));

    public Uri? NavigateUri
    {
        get => GetValue(NavigateUriProperty);
        set => SetValue(NavigateUriProperty, value);
    }

    public bool IsVisited
    {
        get => GetValue(IsVisitedProperty);
        set => SetValue(IsVisitedProperty, value);
    }

    public HyperlinkButton()
    {
        Classes.Add("m3-hyperlink-button");
    }

    protected override async void OnClick()
    {
        base.OnClick();

        if (NavigateUri is not { IsAbsoluteUri: true } uri)
            return;

        var launcher = AvaloniaLocator.Current.GetService<ILauncher>();
        if (launcher is null)
            return;

        IsVisited = await launcher.LaunchUriAsync(uri);
    }

    static HyperlinkButton()
    {
        IsVisitedProperty.Changed.AddClassHandler<HyperlinkButton>((button, args) =>
            button.Classes.Set("visited", args.GetNewValue<bool>()));
    }
}
