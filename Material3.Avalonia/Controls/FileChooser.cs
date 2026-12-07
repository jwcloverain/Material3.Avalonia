using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Avalonia.Interactivity;

namespace Material3.Avalonia.Controls;

public class M3FileChooser : TemplatedControl
{
    public static readonly StyledProperty<string?> TitleProperty = AvaloniaProperty.Register<M3FileChooser, string?>(nameof(Title));
    public static readonly StyledProperty<string?> FileNameProperty = AvaloniaProperty.Register<M3FileChooser, string?>(nameof(FileName));
    public static readonly StyledProperty<string?> SuggestedFileNameProperty = AvaloniaProperty.Register<M3FileChooser, string?>(nameof(SuggestedFileName));
    public static readonly StyledProperty<bool> IsSavePickerProperty = AvaloniaProperty.Register<M3FileChooser, bool>(nameof(IsSavePicker));

    private Button? _browseButton;

    public string? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? FileName { get => GetValue(FileNameProperty); private set => SetValue(FileNameProperty, value); }
    public string? SuggestedFileName { get => GetValue(SuggestedFileNameProperty); set => SetValue(SuggestedFileNameProperty, value); }
    public bool IsSavePicker { get => GetValue(IsSavePickerProperty); set => SetValue(IsSavePickerProperty, value); }
    public event EventHandler? FileSelected;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_browseButton is not null) _browseButton.Click -= OnBrowseClick;
        base.OnApplyTemplate(e);
        _browseButton = e.NameScope.Find<Button>("PART_BrowseButton");
        if (_browseButton is not null) _browseButton.Click += OnBrowseClick;
    }

    /// <summary>Opens the configured file picker. The caller owns and disposes the returned file.</summary>
    public async Task<IStorageFile?> ChooseFileAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var topLevel = TopLevel.GetTopLevel(this);
        var storage = topLevel?.StorageProvider;
        if (storage is null) return null;

        IStorageFile? file;
        if (IsSavePicker)
        {
            file = await storage.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = Title,
                SuggestedFileName = SuggestedFileName
            });
        }
        else
        {
            var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = Title,
                AllowMultiple = false
            });
            file = files.Count > 0 ? files[0] : null;
        }

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (file is not null)
            {
                FileName = file.Name;
                FileSelected?.Invoke(this, EventArgs.Empty);
            }
            return file;
        }
        catch
        {
            file?.Dispose();
            throw;
        }
    }

    private async void OnBrowseClick(object? sender, RoutedEventArgs e)
    {
        using var file = await ChooseFileAsync();
    }
}

public class ManagedFileChooser : M3FileChooser { }
