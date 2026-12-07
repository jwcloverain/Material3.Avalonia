using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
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

    public static readonly StyledProperty<bool> ShowDismissButtonProperty =
        AvaloniaProperty.Register<NotificationCard, bool>(nameof(ShowDismissButton), !OperatingSystem.IsAndroid());

    private Button? _actionButton;
    private Button? _dismissButton;

    public event EventHandler? DismissRequested;

    public string? Message { get => GetValue(MessageProperty); set => SetValue(MessageProperty, value); }
    public string? ActionText { get => GetValue(ActionTextProperty); set => SetValue(ActionTextProperty, value); }
    public ICommand? ActionCommand { get => GetValue(ActionCommandProperty); set => SetValue(ActionCommandProperty, value); }
    /// <summary>Gets or sets whether the snackbar includes a close button.</summary>
    public bool ShowDismissButton { get => GetValue(ShowDismissButtonProperty); set => SetValue(ShowDismissButtonProperty, value); }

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
    private readonly Grid _overlay = new();
    private readonly Control? _content;
    private readonly SnackbarManager _manager;
    private bool _disposed;

    public WindowNotificationManager(Window window)
    {
        _window = window ?? throw new ArgumentNullException(nameof(window));
        _originalContent = window.Content;
        _content = _originalContent as Control;
        if (_content is null && _originalContent is not null)
            _content = new ContentPresenter { Content = _originalContent, ContentTemplate = window.ContentTemplate };

        window.Content = null;
        if (_content is not null)
            _overlay.Children.Add(_content);
        _manager = new SnackbarManager(_overlay, HorizontalAlignment.Right);
        window.Content = _overlay;
    }

    public TimeSpan DefaultDuration { get => _manager.DefaultDuration; set => _manager.DefaultDuration = value; }

    public NotificationCard Show(string message, string? actionText = null, ICommand? actionCommand = null,
        TimeSpan? duration = null) => _manager.Show(message, actionText, actionCommand, duration);

    public void Show(NotificationCard card, TimeSpan? duration = null) => _manager.Show(card, duration);

    public void Dismiss(NotificationCard card) => _manager.Dismiss(card);

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        _manager.Dispose();
        if (ReferenceEquals(_window.Content, _overlay))
        {
            if (_content is not null)
                _overlay.Children.Remove(_content);
            _window.Content = _originalContent;
        }
    }
}

/// <summary>Displays Material snackbar notifications over a page or window's root grid.</summary>
public sealed class SnackbarManager : IDisposable
{
    private readonly Grid _host;
    private readonly StackPanel _notifications;
    private readonly Dictionary<NotificationCard, DispatcherTimer> _timers = new();
    private readonly List<(NotificationCard Card, TimeSpan? Duration)> _pending = [];
    private bool _disposed;

    /// <summary>Places snackbars at the bottom of the supplied grid.</summary>
    public SnackbarManager(Grid host) : this(host, HorizontalAlignment.Center)
    {
    }

    internal SnackbarManager(Grid host, HorizontalAlignment alignment)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _notifications = new StackPanel
        {
            HorizontalAlignment = OperatingSystem.IsAndroid() ? HorizontalAlignment.Stretch : alignment,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(OperatingSystem.IsAndroid() ? 12 : 24),
            Spacing = 8,
            ZIndex = 1000
        };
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
        _pending.RemoveAll(item => item.Card == card);
        RemoveVisibleCard(card);
        if (OperatingSystem.IsAndroid() && (_notifications.Children.Count != 0 || _pending.Count != 0))
        {
            _pending.Add((card, duration));
            ShowNext();
            return;
        }

        ShowCard(card, duration);
    }

    private void ShowCard(NotificationCard card, TimeSpan? duration)
    {
        if (_notifications.Parent is null)
        {
            Grid.SetRowSpan(_notifications, Math.Max(1, _host.RowDefinitions.Count));
            Grid.SetColumnSpan(_notifications, Math.Max(1, _host.ColumnDefinitions.Count));
            _host.Children.Add(_notifications);
            _host.DetachedFromVisualTree += OnHostDetached;
        }
        card.DismissRequested += OnDismissRequested;
        _notifications.Children.Add(card);

        var timeout = duration ?? (OperatingSystem.IsAndroid() && !string.IsNullOrWhiteSpace(card.ActionText)
            ? TimeSpan.Zero
            : DefaultDuration);
        if (timeout <= TimeSpan.Zero)
            return;

        var timer = new DispatcherTimer { Interval = timeout };
        timer.Tick += OnTimerTick;
        _timers.Add(card, timer);
        timer.Start();
    }

    public void Dismiss(NotificationCard card)
    {
        _pending.RemoveAll(item => item.Card == card);
        RemoveVisibleCard(card);
        ShowNext();
    }

    private void ShowNext()
    {
        if (_notifications.Children.Count != 0 || _pending.Count == 0)
            return;

        var next = _pending[0];
        _pending.RemoveAt(0);
        ShowCard(next.Card, next.Duration);
    }

    private void RemoveVisibleCard(NotificationCard card)
    {
        card.DismissRequested -= OnDismissRequested;
        _notifications.Children.Remove(card);
        if (_notifications.Children.Count == 0)
        {
            _host.DetachedFromVisualTree -= OnHostDetached;
            _host.Children.Remove(_notifications);
        }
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
        ClearNotifications();
    }

    private void OnHostDetached(object? sender, VisualTreeAttachmentEventArgs e) => ClearNotifications();

    private void ClearNotifications()
    {
        _pending.Clear();
        foreach (var card in _notifications.Children.OfType<NotificationCard>().ToArray())
            RemoveVisibleCard(card);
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
