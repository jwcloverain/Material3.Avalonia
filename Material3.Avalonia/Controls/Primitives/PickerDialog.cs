using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia;

namespace Material3.Avalonia.Controls.Primitives;

internal static class PickerDialog
{
    public static bool Show(Control owner, Button anchor, M3Dialog dialog)
    {
        if (OverlayLayer.GetOverlayLayer(owner) is not { } overlay)
            return false;

        dialog.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        dialog.VerticalContentAlignment = VerticalAlignment.Stretch;
        dialog.Focusable = true;
        dialog.Classes.Add("picker");
        dialog.ZIndex = 1000;
        UpdateBounds(overlay.Bounds.Size);
        overlay.SizeChanged += OnOverlaySizeChanged;
        dialog.PropertyChanged += OnDialogPropertyChanged;

        owner.DetachedFromVisualTree += OnOwnerDetached;
        overlay.Children.Add(dialog);
        dialog.IsOpen = true;
        Dispatcher.UIThread.Post(() =>
        {
            if (dialog.IsOpen)
                dialog.Focus();
        }, DispatcherPriority.Loaded);
        return true;

        void UpdateBounds(Size size)
        {
            dialog.Width = size.Width;
            dialog.Height = size.Height;
        }

        void OnOverlaySizeChanged(object? sender, SizeChangedEventArgs e) => UpdateBounds(e.NewSize);
        void OnOwnerDetached(object? sender, VisualTreeAttachmentEventArgs e) => dialog.IsOpen = false;
        void OnDialogPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property != M3Dialog.IsOpenProperty || dialog.IsOpen)
                return;

            dialog.PropertyChanged -= OnDialogPropertyChanged;
            owner.DetachedFromVisualTree -= OnOwnerDetached;
            overlay.SizeChanged -= OnOverlaySizeChanged;
            overlay.Children.Remove(dialog);
            if (anchor.IsAttachedToVisualTree())
                anchor.Focus();
        }
    }
}
