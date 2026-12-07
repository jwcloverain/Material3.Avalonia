using Avalonia;
using Avalonia.Media;

namespace Material3.Avalonia.Controls.Primitives;

internal static class AndroidSliderTrack
{
    private const double TrackThickness = 16;
    private const double ThumbHeight = 44;
    public const double ThumbGap = 6;

    public static void DrawSegment(DrawingContext context, IBrush brush, double start, double end,
        double cross, bool horizontal, bool roundedStart, bool roundedEnd)
    {
        var length = end - start;
        if (length <= 0)
            return;

        var rect = horizontal
            ? new Rect(start, cross - TrackThickness / 2, length, TrackThickness)
            : new Rect(cross - TrackThickness / 2, start, TrackThickness, length);
        var startRadius = Math.Min(length / 2, roundedStart ? TrackThickness / 2 : 2);
        var endRadius = Math.Min(length / 2, roundedEnd ? TrackThickness / 2 : 2);
        var radii = horizontal
            ? new CornerRadius(startRadius, endRadius, endRadius, startRadius)
            : new CornerRadius(startRadius, startRadius, endRadius, endRadius);
        context.DrawRectangle(brush, null, new RoundedRect(rect, radii));
    }

    public static void DrawThumb(DrawingContext context, IBrush brush, double position, double cross,
        bool horizontal, bool pressed)
    {
        var width = pressed ? 2 : 4;
        var rect = horizontal
            ? new Rect(position - width / 2, cross - ThumbHeight / 2, width, ThumbHeight)
            : new Rect(cross - ThumbHeight / 2, position - width / 2, ThumbHeight, width);
        context.DrawRectangle(brush, null, rect, width / 2, width / 2);
    }
}
