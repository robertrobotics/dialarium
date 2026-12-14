using Avalonia;
using Avalonia.Layout;
using Dialarium.Avalonia.Controls;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Rendering;

/// <summary>
/// The scale axis of a linear instrument. Positive offsets lie on the scale side (below a horizontal track, right of a
/// vertical one), where bands, ticks, and labels go; negative offsets lie on the pointer side.
/// </summary>
internal readonly record struct LinearGeometry(Point Start, Point End, bool Horizontal)
{
    internal double Length => Horizontal ? Math.Abs(End.X - Start.X) : Math.Abs(End.Y - Start.Y);

    internal Point PointAt(double progress, double offset = 0) =>
        new(Start.X + (End.X - Start.X) * progress + (Horizontal ? 0 : offset),
            Start.Y + (End.Y - Start.Y) * progress + (Horizontal ? offset : 0));

    internal Rect TrackBounds(double thickness) => Horizontal
        ? new Rect(Math.Min(Start.X, End.X), Start.Y - thickness / 2, Length, thickness)
        : new Rect(Start.X - thickness / 2, Math.Min(Start.Y, End.Y), thickness, Length);

    /// <summary>Returns the rectangle between two progress positions and two cross offsets.</summary>
    internal Rect Span(double from, double to, double offsetFrom, double offsetTo)
    {
        var a = PointAt(from, offsetFrom);
        var b = PointAt(to, offsetTo);
        return new Rect(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y));
    }

    /// <summary>Space the scale side needs for bands, ticks, and one line of tick labels.</summary>
    internal static double ScaleSide(LinearGauge gauge) =>
        (gauge.TrackThickness / 2) + gauge.RangeThickness + 8 + gauge.MajorTickLength + 4
        + (gauge.ShowTickLabels ? gauge.TickFontSize * (gauge.Orientation == Orientation.Horizontal ? 1.4 : 3.2) : 0);

    /// <summary>Whether the history sparkline is drawn beside the track on the pointer side.</summary>
    internal static bool HasSparkline(LinearGauge gauge) =>
        gauge.ShowHistory && gauge.MovementMode == LinearGaugeMovementMode.MovingPointer;

    internal static LinearGeometry Layout(LinearGauge gauge, Size size)
    {
        var horizontal = gauge.Orientation == Orientation.Horizontal;
        var length = horizontal ? size.Width : size.Height;
        var breadth = horizontal ? size.Height : size.Width;
        var inset = Math.Min(length / 2, Math.Max(horizontal ? 24 : 12, gauge.TrackThickness / 2 + 3));
        var cross = horizontal
            ? Math.Min(breadth / 2, Math.Max(gauge.TrackThickness / 2 + 14, breadth * 0.22))
            : breadth / 2;
        if (HasSparkline(gauge))
        {
            // Give the pointer side to the sparkline while keeping room for the ticks and labels.
            cross = Math.Max(cross, Math.Min(breadth * 0.72, breadth - ScaleSide(gauge)));
        }

        var start = horizontal ? new Point(inset, cross) : new Point(cross, size.Height - inset);
        var end = horizontal ? new Point(size.Width - inset, cross) : new Point(cross, inset);
        var axis = gauge.IsDirectionReversed ? new LinearGeometry(end, start, horizontal) : new LinearGeometry(start, end, horizontal);
        if (gauge.IsSetpointAligned && gauge.HasUsableSetpoint && gauge.Maximum > gauge.Minimum
            && gauge.MovementMode == LinearGaugeMovementMode.MovingPointer)
        {
            // Shift and shorten the scale so the setpoint lies at the track's middle; the longer side fills its half.
            var setpoint = GaugeMath.Normalize(gauge.Setpoint, gauge.Minimum, gauge.Maximum);
            var scale = 0.5 / Math.Max(Math.Max(setpoint, 1 - setpoint), 1e-9);
            axis = new LinearGeometry(axis.PointAt(0.5 - (setpoint * scale)), axis.PointAt(0.5 + ((1 - setpoint) * scale)), horizontal);
        }

        return axis;
    }
}
