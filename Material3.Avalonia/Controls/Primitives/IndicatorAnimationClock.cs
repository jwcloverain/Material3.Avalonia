using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Threading;

namespace Material3.Avalonia.Controls.Primitives;

internal sealed class IndicatorAnimationClock
{
    private static readonly ConditionalWeakTable<Dispatcher, IndicatorAnimationClock> Clocks = new();

    private readonly Dispatcher _dispatcher;
    private readonly Action _refreshVisibility;
    private DispatcherTimer? _progressTimer;
    private DispatcherTimer? _loadingTimer;
    private EventHandler? _progressTick;
    private EventHandler? _loadingTick;
    private bool _refreshQueued;

    static IndicatorAnimationClock()
    {
        Visual.IsVisibleProperty.Changed.AddClassHandler<Visual>(static (visual, _) =>
        {
            if (Clocks.TryGetValue(visual.Dispatcher, out var clock))
                clock.QueueVisibilityRefresh();
        });
    }

    private IndicatorAnimationClock(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
        _refreshVisibility = RefreshVisibility;
    }

    public static IndicatorAnimationClock For(Dispatcher dispatcher) =>
        Clocks.GetValue(dispatcher, static owner => new IndicatorAnimationClock(owner));

    public void Subscribe(EventHandler tick, bool loading = false)
    {
        if (loading)
            _loadingTick += tick;
        else
            _progressTick += tick;
        QueueVisibilityRefresh();
    }

    public void Unsubscribe(EventHandler tick, bool loading = false)
    {
        if (loading)
        {
            _loadingTick -= tick;
            if (_loadingTick is null)
                _loadingTimer?.Stop();
        }
        else
        {
            _progressTick -= tick;
            if (_progressTick is null)
                _progressTimer?.Stop();
        }
        QueueVisibilityRefresh();
    }

    private void QueueVisibilityRefresh()
    {
        if (_refreshQueued || (_progressTick is null && _loadingTick is null))
            return;
        _refreshQueued = true;
        // The class handler can run before Avalonia propagates effective visibility to descendants.
        _dispatcher.Post(_refreshVisibility, DispatcherPriority.Render);
    }

    private void RefreshVisibility()
    {
        _refreshQueued = false;
        RefreshTimer(ref _progressTimer, _progressTick, loading: false);
        RefreshTimer(ref _loadingTimer, _loadingTick, loading: true);
    }

    private void RefreshTimer(ref DispatcherTimer? timer, EventHandler? handlers, bool loading)
    {
        if (!HasVisibleControl(handlers))
        {
            timer?.Stop();
            return;
        }
        if (timer is null)
        {
            timer = new DispatcherTimer(TimeSpan.FromMilliseconds(loading ? 80 : 16),
                DispatcherPriority.Background, _dispatcher);
            timer.Tick += loading ? OnLoadingTick : OnProgressTick;
        }
        timer.Start();
    }

    private static bool HasVisibleControl(EventHandler? handlers)
    {
        foreach (var handler in Delegate.EnumerateInvocationList(handlers))
            if (handler.Target is Visual { IsEffectivelyVisible: true })
                return true;
        return false;
    }

    private void OnProgressTick(object? sender, EventArgs e) => _progressTick?.Invoke(sender, e);
    private void OnLoadingTick(object? sender, EventArgs e) => _loadingTick?.Invoke(sender, e);
}
