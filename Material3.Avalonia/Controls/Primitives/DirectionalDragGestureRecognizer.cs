using Avalonia;
using Avalonia.Input;
using Avalonia.Input.GestureRecognizers;

namespace Material3.Avalonia.Controls.Primitives;

internal sealed class DirectionalDragGestureRecognizer(
    Func<Vector, PointerType, bool> acceptsDirection,
    Action<Vector, PointerType> completed,
    Func<PointerPressedEventArgs, bool>? canStart = null,
    Action<Vector>? moved = null,
    Action? canceled = null) : GestureRecognizer
{
    private const double StartDistance = 8;
    private IPointer? _pointer;
    private Point _origin;
    private bool _dragging;

    protected override void PointerPressed(PointerPressedEventArgs e)
    {
        if (_pointer is not null || !e.GetCurrentPoint(null).Properties.IsLeftButtonPressed ||
            canStart?.Invoke(e) == false)
            return;

        _pointer = e.Pointer;
        _origin = e.GetPosition(null);
    }

    protected override void PointerMoved(PointerEventArgs e)
    {
        if (e.Pointer != _pointer)
            return;

        var delta = e.GetPosition(null) - _origin;
        if (!_dragging)
        {
            if (Math.Max(Math.Abs(delta.X), Math.Abs(delta.Y)) < StartDistance)
                return;
            if (!acceptsDirection(delta, e.Pointer.Type))
            {
                _pointer = null;
                return;
            }

            _dragging = true;
            Capture(e.Pointer);
        }

        moved?.Invoke(delta);
        e.Handled = true;
    }

    protected override void PointerReleased(PointerReleasedEventArgs e)
    {
        if (e.Pointer != _pointer)
            return;

        var wasDragging = _dragging;
        _pointer = null;
        _dragging = false;
        if (!wasDragging)
            return;

        if (e.Pointer.Captured == Target)
            e.Pointer.Capture(null);
        e.Handled = true;
        completed(e.GetPosition(null) - _origin, e.Pointer.Type);
    }

    protected override void PointerCaptureLost(IPointer pointer)
    {
        if (pointer != _pointer)
            return;

        _pointer = null;
        if (!_dragging)
            return;

        _dragging = false;
        canceled?.Invoke();
    }
}
