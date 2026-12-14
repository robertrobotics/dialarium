using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Dialarium.Avalonia.Controls;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Rendering;

/// <summary>
/// Reading-dependent context drawn between the static scale and the pointer of a linear instrument: proximity-weighted
/// alarm zones and the alarm glow (Rail), the motion trail, the prediction (a ghost pointer, or a trend vector on a
/// moving scale), and recent history (dwell ribbon, extremes, and a sparkline aligned with the scale).
/// </summary>
internal sealed class LinearInsightLayer : Control
{
    internal const int DwellBins = 60;
    private const int TrailSegments = 16;
    private LinearGauge? _gauge;
    private Size _size;
    private LinearGeometry _axis;
    private double _progress;
    private bool _visible;

    public LinearInsightLayer() => IsHitTestVisible = false;

    /// <summary>Gets the dwell histogram drawn by the last render, for tests.</summary>
    internal int[] Dwell { get; } = new int[DwellBins];
    /// <summary>Gets the trail's starting progress, or null when no trail is drawn.</summary>
    internal double? TrailStart { get; private set; }
    /// <summary>Gets the prediction's progress, or null when no prediction is drawn.</summary>
    internal double? PredictionProgress { get; private set; }
    /// <summary>Gets the rectangle of the history sparkline, or an empty rectangle when none is drawn.</summary>
    internal Rect SparklineBounds { get; private set; }
    /// <summary>Gets whether the alarm glow was drawn by the last render.</summary>
    internal bool DrewAlarmGlow { get; private set; }

    public void Configure(LinearGauge? gauge, Size size)
    {
        _gauge = gauge?.ConfigurationError is null ? gauge : null;
        _size = size;
        if (_gauge is { } valid)
        {
            _axis = LinearGeometry.Layout(valid, size);
        }

        InvalidateVisual();
    }

    public void UpdateReading(double progress, bool visible)
    {
        _progress = progress;
        _visible = visible;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        TrailStart = null;
        PredictionProgress = null;
        SparklineBounds = default;
        DrewAlarmGlow = false;
        Array.Clear(Dwell);
        if (_gauge is not { } gauge || _axis.Length <= 0 || !(gauge.Maximum > gauge.Minimum))
        {
            return;
        }

        var moving = gauge.MovementMode == LinearGaugeMovementMode.MovingScale;
        var usable = _visible && gauge.HasUsableReading && gauge.EffectiveValue.HasValue;
        if (moving && !usable)
        {
            // A moving scale has no meaningful position without a reading.
            return;
        }

        var current = gauge.IsCyclic ? GaugeMath.Wrap(_progress, 0, 1) : _progress;
        // Positions on the track are progress plus a shift: zero for a moving pointer, and the scale's offset for a tape.
        var shift = moving ? 0.5 - current : 0;
        var half = Math.Max(1, gauge.TrackThickness / 2);
        if (usable && gauge.ValueStyle == LinearGaugeValueStyle.Rail && gauge.HasAlert)
        {
            DrawAlarmGlow(context, gauge.AlertBrush, half);
        }

        var viewport = _axis.Span(0, 1, -_size.Width - _size.Height, _size.Width + _size.Height).Intersect(new Rect(_size));
        using (context.PushClip(viewport))
        {
            foreach (var copy in gauge.IsCyclic ? new[] { -1.0, 0, 1 } : [0.0])
            {
                var offset = shift + copy;
                if (gauge.ValueStyle == LinearGaugeValueStyle.Rail)
                {
                    DrawZones(context, gauge, offset, usable ? gauge.EffectiveValue!.Value : null);
                }

                if (gauge.ShowHistory)
                {
                    DrawDwell(context, gauge, offset, half);
                }
            }

            if (!usable)
            {
                return;
            }

            var brush = gauge.EffectiveValueBrush;
            var history = gauge.History;
            if (gauge.ShowTrail && gauge.TrailDuration > TimeSpan.Zero && history.Count > 1)
            {
                var from = Progress(gauge, history[history.FirstIndexWithin(gauge.TrailDuration)].Value);
                if (gauge.IsCyclic)
                {
                    from += Math.Round(current - from);
                }

                if (Math.Abs(from - current) * _axis.Length > 2)
                {
                    TrailStart = from;
                    foreach (var copy in gauge.IsCyclic ? new[] { -1.0, 0, 1 } : [0.0])
                    {
                        for (var index = 0; index < TrailSegments; index++)
                        {
                            var a = from + ((current - from) * index / TrailSegments) + shift + copy;
                            var b = from + ((current - from) * (index + 1) / TrailSegments) + shift + copy;
                            using (context.PushOpacity(0.85 * (index + 1) / TrailSegments))
                            {
                                context.DrawRectangle(brush, null, _axis.Span(a, b, -half - 0.5, half + 0.5));
                            }
                        }
                    }
                }
            }

            if (gauge.ShowPrediction && gauge.PredictedValue is { } predicted && gauge.EffectiveValue is { } value
                && gauge.IsVisiblePredictionMove(value, gauge.ToScaleValue(predicted)))
            {
                var target = Progress(gauge, predicted);
                if (gauge.IsCyclic)
                {
                    target += Math.Round(current - target);
                }

                PredictionProgress = target;
                if (moving)
                {
                    DrawTrendVector(context, gauge, brush, 0.5, target + shift, half);
                }
                else
                {
                    DrawGhost(context, gauge, brush, current, target, half);
                }
            }
        }

        if (gauge.ShowHistory && LinearGeometry.HasSparkline(gauge))
        {
            DrawSparkline(context, gauge, half);
        }
    }

    /// <summary>Normalizes a raw value onto the scale, wrapping on cyclic scales and clamping otherwise.</summary>
    private static double Progress(LinearGauge gauge, double value) =>
        GaugeMath.Normalize(gauge.ToScaleValue(value), gauge.Minimum, gauge.Maximum);

    private void DrawZones(DrawingContext context, LinearGauge gauge, double shift, double? value)
    {
        var span = gauge.Maximum - gauge.Minimum;
        var offset = LinearScaleLayer.BandOffset(gauge);
        var thickness = Math.Max(2, gauge.RangeThickness);
        foreach (var band in gauge.Bands)
        {
            if (band.Range.Severity == ThresholdSeverity.Normal)
            {
                continue;
            }

            // Zones are muted until the reading approaches within 15% of the span, then reach full strength.
            var from = gauge.Minimum + (band.From * span);
            var to = gauge.Minimum + (band.To * span);
            var distance = value is not { } v ? double.PositiveInfinity : v < from ? from - v : v > to ? v - to : 0;
            var proximity = Math.Clamp(1 - (distance / (span * 0.15)), 0, 1);
            var brush = gauge.ResolveRangeBrush(band.Range);
            var bounds = _axis.Span(band.From + shift, band.To + shift, offset - (thickness / 2), offset + (thickness / 2));
            using (context.PushOpacity(0.3 + (0.7 * proximity)))
            {
                if (band.Range.Severity == ThresholdSeverity.Critical)
                {
                    // Critical zones are segmented and thicker as well as colored, so they differ from warnings
                    // without color vision.
                    bounds = _axis.Span(band.From + shift, band.To + shift, offset - (thickness / 2), offset + (thickness / 2) + 2);
                    DrawSegmented(context, brush, bounds);
                }
                else
                {
                    context.DrawRectangle(brush, null, bounds);
                }
            }
        }
    }

    private void DrawSegmented(DrawingContext context, IBrush? brush, Rect bounds)
    {
        var length = _axis.Horizontal ? bounds.Width : bounds.Height;
        const double period = 5;
        for (var at = 0.0; at < length; at += period)
        {
            var piece = Math.Min(period * 0.55, length - at);
            context.DrawRectangle(brush, null, _axis.Horizontal
                ? new Rect(bounds.X + at, bounds.Y, piece, bounds.Height)
                : new Rect(bounds.X, bounds.Y + at, bounds.Width, piece));
        }
    }

    private void DrawAlarmGlow(DrawingContext context, IBrush? brush, double half)
    {
        DrewAlarmGlow = true;
        var track = _axis.Span(0, 1, -half, half);
        // A soft outward glow plus one crisp outline: salient at the periphery without adding text or clutter.
        for (var index = 0; index < 4; index++)
        {
            var spread = 2.5 + (index * 2);
            using (context.PushOpacity(0.09 - (index * 0.02)))
            {
                context.DrawRectangle(null, new Pen(brush, 2.5), track.Inflate(spread), half + spread, half + spread);
            }
        }

        using (context.PushOpacity(0.55))
        {
            context.DrawRectangle(null, new Pen(brush, 1), track.Inflate(2), half + 2, half + 2);
        }
    }

    /// <summary>
    /// The prediction on a moving pointer is a "ghost pointer": an outline of the pointer where the reading is heading,
    /// joined to it by a dotted path along the track, so it reads as "the pointer, a few seconds from now".
    /// </summary>
    private void DrawGhost(DrawingContext context, LinearGauge gauge, IBrush? brush, double from, double to, double half)
    {
        foreach (var copy in gauge.IsCyclic ? new[] { -1.0, 0, 1 } : [0.0])
        {
            using (context.PushOpacity(0.8))
            {
                context.DrawLine(new Pen(brush, 1.5, new DashStyle([1.5, 2.5], 0), PenLineCap.Round),
                    _axis.PointAt(from + copy), _axis.PointAt(to + copy));
            }

            context.DrawGeometry(RadialScaleLayer.WithOpacity(gauge.Background, 0.85), new Pen(brush, 1.5, lineJoin: PenLineJoin.Round),
                LinearValueLayer.Notch(_axis, gauge, to + copy));
        }
    }

    /// <summary>
    /// On a moving scale the prediction is a flight-deck style trend vector: a bar from the fixed pointer to where
    /// the scale will be under it after the horizon, with an arrowhead.
    /// </summary>
    private void DrawTrendVector(DrawingContext context, LinearGauge gauge, IBrush? brush, double from, double to, double half)
    {
        var offset = -half - 5;
        var width = Math.Max(2.5, gauge.NeedleThickness + 1);
        context.DrawRectangle(brush, null, _axis.Span(from, to, offset - (width / 2), offset + (width / 2)));
        var arrow = Math.Max(5, width * 2);
        var tip = _axis.PointAt(to, offset);
        var heading = _axis.PointAt(to) - _axis.PointAt(from);
        var magnitude = Math.Max(1e-9, Math.Sqrt((heading.X * heading.X) + (heading.Y * heading.Y)));
        var along = heading / magnitude * arrow;
        var side = _axis.Horizontal ? new Vector(0, arrow * 0.7) : new Vector(arrow * 0.7, 0);
        var geometry = new StreamGeometry();
        using (var path = geometry.Open())
        {
            path.BeginFigure(tip + along, true);
            path.LineTo(tip + side);
            path.LineTo(tip - side);
            path.EndFigure(true);
        }

        context.DrawGeometry(brush, null, geometry);
    }

    private void DrawDwell(DrawingContext context, LinearGauge gauge, double shift, double half)
    {
        var history = gauge.History;
        if (history.Count == 0)
        {
            return;
        }

        Array.Clear(Dwell);
        var first = history.FirstIndexWithin(gauge.HistoryDuration);
        var peak = 0;
        for (var index = first; index < history.Count; index++)
        {
            var bin = Math.Min(DwellBins - 1, (int)(Progress(gauge, history[index].Value) * DwellBins));
            peak = Math.Max(peak, ++Dwell[bin]);
        }

        // Dwell ribbon: where the reading has spent its time, growing away from the track on the pointer side.
        var depth = Math.Max(4, gauge.TrackThickness * 1.2);
        var ribbon = RadialScaleLayer.WithOpacity(gauge.TickBrush, 0.55);
        for (var bin = 0; bin < DwellBins; bin++)
        {
            if (Dwell[bin] > 0)
            {
                var height = depth * Dwell[bin] / peak;
                context.DrawRectangle(ribbon, null, _axis.Span(((double)bin / DwellBins) + shift, ((bin + 1.0) / DwellBins) + shift,
                    -half - 1 - height, -half - 1));
            }
        }

        if (history.Extremes(gauge.HistoryDuration) is { } extremes && !gauge.IsCyclic)
        {
            var pen = new Pen(gauge.Foreground, 1.5, new DashStyle([1.5, 1.5], 0));
            foreach (var extreme in new[] { extremes.Minimum, extremes.Maximum })
            {
                var at = Progress(gauge, extreme) + shift;
                context.DrawLine(pen, _axis.PointAt(at, -half - 1 - depth), _axis.PointAt(at, half + 2));
            }
        }
    }

    /// <summary>
    /// The sparkline shares the scale: a value is drawn at the same position as on the track, and time runs away from
    /// the track, newest nearest. So the trace lines up with the ticks and limits without a second axis.
    /// </summary>
    private void DrawSparkline(DrawingContext context, LinearGauge gauge, double half)
    {
        var history = gauge.History;
        var first = history.FirstIndexWithin(gauge.HistoryDuration);
        var near = half + Math.Max(16, gauge.TrackThickness + 12);
        var far = (_axis.Horizontal ? _axis.Start.Y : _axis.Start.X) - 4;
        if (history.Count - first < 2 || far - near < 12)
        {
            return;
        }

        SparklineBounds = _axis.Span(0, 1, -far, -near);
        var t0 = history.LatestTicks - gauge.HistoryDuration.Ticks;
        Point Map(long ticks, double value) => _axis.PointAt(Progress(gauge, value),
            -near - ((far - near) * (1 - Math.Clamp((ticks - t0) / (double)gauge.HistoryDuration.Ticks, 0, 1))));

        foreach (var band in gauge.Bands)
        {
            if (band.Range.Severity == ThresholdSeverity.Normal)
            {
                continue;
            }

            using (context.PushOpacity(0.7))
            {
                var pen = new Pen(gauge.ResolveRangeBrush(band.Range), 1, new DashStyle([3, 3], 0));
                foreach (var limit in new[] { band.From, band.To })
                {
                    if (limit is > 0 and < 1)
                    {
                        context.DrawLine(pen, _axis.PointAt(limit, -near), _axis.PointAt(limit, -far));
                    }
                }
            }
        }

        var line = new StreamGeometry();
        using (var path = line.Open())
        {
            var previous = Map(history[first].Ticks, history[first].Value);
            path.BeginFigure(previous, false);
            for (var index = first + 1; index < history.Count; index++)
            {
                var point = Map(history[index].Ticks, history[index].Value);
                var jump = _axis.Horizontal ? Math.Abs(point.X - previous.X) : Math.Abs(point.Y - previous.Y);
                if (gauge.IsCyclic && jump > _axis.Length / 2)
                {
                    // A wrap from the end of a cyclic scale to its start is not a stroke across the whole scale.
                    path.EndFigure(false);
                    path.BeginFigure(point, false);
                }
                else
                {
                    path.LineTo(point);
                }

                previous = point;
            }

            path.EndFigure(false);
        }

        context.DrawGeometry(null, new Pen(gauge.Foreground, 1.5, lineJoin: PenLineJoin.Round), line);
        var last = Map(history[history.Count - 1].Ticks, history[history.Count - 1].Value);
        context.DrawEllipse(gauge.HasUsableReading ? gauge.EffectiveValueBrush : gauge.TickBrush, null, last, 3, 3);
    }
}
