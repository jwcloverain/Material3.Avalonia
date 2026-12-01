using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace Material3.Avalonia.Controls;

/// <summary>A Material snackbar message with an optional action and dismiss command.</summary>
[TemplatePart("PART_ActionButton", typeof(Button))]
[TemplatePart("PART_DismissButton", typeof(Button))]
public sealed class NotificationCard : ContentControl
{
    public static readonly StyledProperty<string?> MessageProperty =
        AvaloniaProperty.Register<NotificationCard, string?>(nameof(Message));

    public static readonly StyledProperty<string?> ActionTextProperty =
        AvaloniaProperty.Register<NotificationCard, string?>(nameof(ActionText));

    public static readonly StyledProperty<ICommand?> ActionCommandProperty =
        AvaloniaProperty.Register<NotificationCard, ICommand?>(nameof(ActionCommand));

    private Button? _actionButton;
    private Button? _dismissButton;

    public event EventHandler? DismissRequested;

    public string? Message { get => GetValue(MessageProperty); set => SetValue(MessageProperty, value); }
    public string? ActionText { get => GetValue(ActionTextProperty); set => SetValue(ActionTextProperty, value); }
    public ICommand? ActionCommand { get => GetValue(ActionCommandProperty); set => SetValue(ActionCommandProperty, value); }

    static NotificationCard()
    {
        ActionTextProperty.Changed.AddClassHandler<NotificationCard>((card, args) =>
            card.Classes.Set("has-action", !string.IsNullOrWhiteSpace(args.GetNewValue<string?>())));
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        DetachTemplateHandlers();
        base.OnApplyTemplate(e);
        _actionButton = e.NameScope.Find<Button>("PART_ActionButton");
        _dismissButton = e.NameScope.Find<Button>("PART_DismissButton");
        if (_actionButton is not null) _actionButton.Click += OnActionClick;
        if (_dismissButton is not null) _dismissButton.Click += OnDismissClick;
    }

    private void OnActionClick(object? sender, RoutedEventArgs e) => DismissRequested?.Invoke(this, EventArgs.Empty);
    private void OnDismissClick(object? sender, RoutedEventArgs e) => DismissRequested?.Invoke(this, EventArgs.Empty);

    private void DetachTemplateHandlers()
    {
        if (_actionButton is not null) _actionButton.Click -= OnActionClick;
        if (_dismissButton is not null) _dismissButton.Click -= OnDismissClick;
        _actionButton = null;
        _dismissButton = null;
    }
}

/// <summary>Displays and dismisses Material snackbar notifications in a window.</summary>
public sealed class WindowNotificationManager : IDisposable
{
    private readonly Window _window;
    private readonly object? _originalContent;
    private readonly Grid _overlay;
    private readonly StackPanel _notifications;
    private readonly Dictionary<NotificationCard, DispatcherTimer> _timers = new();
    private bool _disposed;

    public WindowNotificationManager(Window window)
    {
        _window = window ?? throw new ArgumentNullException(nameof(window));
        _originalContent = window.Content;

        _overlay = new Grid();
        if (window.Content is Control content)
            _overlay.Children.Add(content);
        else if (window.Content is { } nonControlContent)
            _overlay.Children.Add(new ContentPresenter { Content = nonControlContent });

        _notifications = new StackPanel
        {
            HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Right,
            VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Bottom,
            Margin = new Thickness(24),
            Spacing = 8,
            IsHitTestVisible = true
        };
        _notifications.ZIndex = 1000;
        _overlay.Children.Add(_notifications);
        window.Content = _overlay;
    }

    public TimeSpan DefaultDuration { get; set; } = TimeSpan.FromSeconds(4);

    public NotificationCard Show(string message, string? actionText = null, ICommand? actionCommand = null,
        TimeSpan? duration = null)
    {
        var card = new NotificationCard
        {
            Message = message,
            ActionText = actionText,
            ActionCommand = actionCommand
        };
        Show(card, duration);
        return card;
    }

    public void Show(NotificationCard card, TimeSpan? duration = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(card);
        Dismiss(card);
        card.DismissRequested += OnDismissRequested;
        _notifications.Children.Add(card);

        var timeout = duration ?? DefaultDuration;
        if (timeout <= TimeSpan.Zero)
            return;

        var timer = new DispatcherTimer { Interval = timeout };
        timer.Tick += OnTimerTick;
        _timers.Add(card, timer);
        timer.Start();
    }

    public void Dismiss(NotificationCard card)
    {
        card.DismissRequested -= OnDismissRequested;
        _notifications.Children.Remove(card);
        if (!_timers.Remove(card, out var timer))
            return;

        timer.Stop();
        timer.Tick -= OnTimerTick;
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        foreach (var card in _notifications.Children.OfType<NotificationCard>().ToArray())
            Dismiss(card);

        if (ReferenceEquals(_window.Content, _overlay))
            _window.Content = _originalContent;
    }

    private void OnDismissRequested(object? sender, EventArgs e)
    {
        if (sender is NotificationCard card)
            Dismiss(card);
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (sender is not DispatcherTimer timer)
            return;

        var card = _timers.FirstOrDefault(pair => ReferenceEquals(pair.Value, timer)).Key;
        if (card is not null)
            Dismiss(card);
    }
}
