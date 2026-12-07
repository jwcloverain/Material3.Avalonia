using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Material3.Avalonia.Controls.Primitives;

internal sealed class ModalDismissal
{
    private static readonly ConditionalWeakTable<TopLevel, ModalStack> Stacks = new();
    private readonly Control _owner;
    private readonly Action _close;
    private TopLevel? _root;

    public ModalDismissal(Control owner, Action close)
    {
        _owner = owner;
        _close = close;
        owner.AttachedToVisualTree += (_, _) => UpdateRegistration();
        owner.DetachedFromVisualTree += (_, _) => Unregister();
    }

    public bool IsActive { get; private set; }

    public void SetActive(bool active)
    {
        IsActive = active;
        UpdateRegistration();
    }

    private void UpdateRegistration()
    {
        if (!IsActive)
        {
            Unregister();
            return;
        }

        var root = TopLevel.GetTopLevel(_owner);
        if (ReferenceEquals(root, _root))
            return;

        Unregister();
        if (root is not null)
        {
            _root = root;
            Stacks.GetValue(root, static root => new ModalStack(root)).Items.Add(this);
        }
    }

    private void Unregister()
    {
        if (_root is not { } root)
            return;

        _root = null;
        if (Stacks.TryGetValue(root, out var stack))
        {
            stack.Items.Remove(this);
            if (stack.Items.Count == 0)
            {
                stack.Dispose();
                Stacks.Remove(root);
            }
        }
    }

    private sealed class ModalStack : IDisposable
    {
        private readonly TopLevel _root;
        public List<ModalDismissal> Items { get; } = [];

        public ModalStack(TopLevel root)
        {
            _root = root;
            root.BackRequested += OnBackRequested;
            root.KeyDown += OnKeyDown;
        }

        public void Dispose()
        {
            _root.BackRequested -= OnBackRequested;
            _root.KeyDown -= OnKeyDown;
        }

        private void OnBackRequested(object? sender, RoutedEventArgs e) => Dismiss(e);

        private void OnKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
                Dismiss(e);
        }

        private void Dismiss(RoutedEventArgs e)
        {
            if (e.Handled || Items.FindLast(static modal => modal._owner.IsEffectivelyVisible) is not { } modal)
                return;

            e.Handled = true;
            modal._close();
        }
    }
}
