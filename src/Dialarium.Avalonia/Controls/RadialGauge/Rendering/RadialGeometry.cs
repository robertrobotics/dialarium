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

    /// <summary>A closed annular sector between two radii; the sweep must be less than 360 degrees.</summary>
    public static StreamGeometry Band(Point center, double inner, double outer, double start, double sweep)
    {
        var geometry = new StreamGeometry();
        using var context = geometry.Open();
        var forward = sweep >= 0 ? SweepDirection.Clockwise : SweepDirection.CounterClockwise;
        var backward = sweep >= 0 ? SweepDirection.CounterClockwise : SweepDirection.Clockwise;
        var large = Math.Abs(sweep) > 180;
        context.BeginFigure(PointAt(center, outer, start), true);
        context.ArcTo(PointAt(center, outer, start + sweep), new Size(outer, outer), 0, large, forward);
        context.LineTo(PointAt(center, inner, start + sweep));
        context.ArcTo(PointAt(center, inner, start), new Size(inner, inner), 0, large, backward);
        context.EndFigure(true);
        return geometry;
    }

    /// <summary>A filled triangle with its tip at <paramref name="tip"/> and its base centered on <paramref name="baseRadius"/>.</summary>
    public static StreamGeometry Wedge(Point center, double tip, double baseRadius, double angle, double halfWidth)
    {
        var geometry = new StreamGeometry();
        using var context = geometry.Open();
        var radians = angle * (Math.PI / 180);
        var tangent = new Vector(Math.Cos(radians), Math.Sin(radians)) * halfWidth;
        var basePoint = PointAt(center, baseRadius, angle);
        context.BeginFigure(PointAt(center, tip, angle), true);
        context.LineTo(basePoint + tangent);
        context.LineTo(basePoint - tangent);
        context.EndFigure(true);
        return geometry;
    }
}
