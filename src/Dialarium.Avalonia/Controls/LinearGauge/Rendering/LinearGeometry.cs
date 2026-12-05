using Avalonia;
using Avalonia.Layout;
using Dialarium.Avalonia.Controls;

namespace Dialarium.Avalonia.Rendering;

internal readonly record struct LinearGeometry(Point Start, Point End, bool Horizontal)
{
    internal double Length => Horizontal ? Math.Abs(End.X - Start.X) : Math.Abs(End.Y - Start.Y);

    internal Point PointAt(double progress, double offset = 0) =>
        new(Start.X + (End.X - Start.X) * progress + (Horizontal ? 0 : offset),
            Start.Y + (End.Y - Start.Y) * progress + (Horizontal ? offset : 0));

    internal Rect TrackBounds(double thickness) => Horizontal
        ? new Rect(Math.Min(Start.X, End.X), Start.Y - thickness / 2, Length, thickness)
        : new Rect(Start.X - thickness / 2, Math.Min(Start.Y, End.Y), thickness, Length);

    internal static LinearGeometry Layout(LinearGauge gauge, Size size)
    {
        var horizontal = gauge.Orientation == Orientation.Horizontal;
        var length = horizontal ? size.Width : size.Height;
        var breadth = horizontal ? size.Height : size.Width;
        var inset = Math.Min(length / 2, Math.Max(horizontal ? 24 : 12, gauge.TrackThickness / 2 + 3));
        var cross = horizontal
            ? Math.Min(breadth / 2, Math.Max(gauge.TrackThickness / 2 + 12, breadth * 0.22))
            : breadth / 2;
        var start = horizontal ? new Point(inset, cross) : new Point(cross, size.Height - inset);
        var end = horizontal ? new Point(size.Width - inset, cross) : new Point(cross, inset);
        return gauge.IsDirectionReversed ? new(end, start, horizontal) : new(start, end, horizontal);
    }
}
