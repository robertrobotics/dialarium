using Avalonia;
using Avalonia.Media;

namespace Dialarium.Avalonia.Rendering;

internal static class RadialGeometry
{
    public static Point PointAt(Point center, double radius, double angle)
    {
        var radians = (angle % 360) * (Math.PI / 180);
        return new Point(center.X + (radius * Math.Sin(radians)), center.Y - (radius * Math.Cos(radians)));
    }

    public static StreamGeometry Arc(Point center, double radius, double start, double sweep)
    {
        var geometry = new StreamGeometry();
        using var context = geometry.Open();
        context.BeginFigure(PointAt(center, radius, start), false);
        var direction = sweep >= 0 ? SweepDirection.Clockwise : SweepDirection.CounterClockwise;
        var size = new Size(radius, radius);
        // Two arcs also represent a full circle, whose start and endpoint coincide.
        context.ArcTo(PointAt(center, radius, start + (sweep / 2)), size, 0, false, direction);
        context.ArcTo(PointAt(center, radius, start + sweep), size, 0, false, direction);
        context.EndFigure(false);
        return geometry;
    }
}
