using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Dialarium.Avalonia.Controls;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Rendering;

/// <summary>
/// Reading-dependent context drawn between the static scale and the pointer: proximity-weighted alarm zones, the
/// alarm halo, the motion trail, the prediction chevron, and recent history.
/// </summary>
internal sealed class RadialInsightLayer : Control
{
    internal const int DwellBins = 60;
    private const int TrailSegments = 16;
    private RadialGauge? _gauge;
    private Size _size;
    private Point _center;
    private double _radius;
    private double _margin;
    private double _progress;
    private bool _visible;

    public RadialInsightLayer() => IsHitTestVisible = false;

    /// <summary>Gets the dwell histogram drawn by the last render, for tests.</summary>
    internal int[] Dwell { get; } = new int[DwellBins];
    /// <summary>Gets the trail's starting progress, or null when no trail is drawn.</summary>
    internal double? TrailStart { get; private set; }
    /// <summary>Gets the prediction's progress, or null when no chevron is drawn.</summary>
    internal double? PredictionProgress { get; private set; }
    /// <summary>Gets the rectangle of the history sparkline, or an empty rectangle when none is drawn.</summary>
    internal Rect SparklineBounds { get; private set; }

    public void Configure(RadialGauge? gauge, Size size)
    {
        _gauge = gauge?.ConfigurationError is null ? gauge : null;
        _size = size;
        (_center, _radius) = RadialScaleLayer.Layout(size, _gauge);
        _margin = RadialScaleLayer.OuterMargin(size);
        InvalidateVisual();
    }

    public void UpdateReading(double progress, bool visible)
    {
        _progress = progress;
        _visible = visible;
        InvalidateVisual();
    }

    /// <summary>Returns the gap under an open dial where the sparkline fits, or an empty rectangle.</summary>
    internal static Rect SparklineArea(RadialGauge gauge, Point center, double radius)
    {
        var sweep = Math.Abs(gauge.SweepAngle);
        if (sweep > 300 || radius <= 0)
        {
            return default;
        }

        var gapCenter = gauge.EffectiveStartAngle + gauge.SweepAngle + (Math.Sign(gauge.SweepAngle) * (360 - sweep) / 2);
        gapCenter = ((gapCenter % 360) + 360) % 360;
        if (Math.Abs(gapCenter - 180) > 20)
        {
            return default;
        }

        var halfGap = (360 - sweep) / 2 * (Math.PI / 180);
        var top = center.Y + (radius * Math.Cos(halfGap)) - (radius * 0.06);
        var width = Math.Min(radius * Math.Sin(halfGap) * 1.3, radius * 1.1);
        var height = Math.Max(0, (center.Y + (radius * 0.98)) - top);
        return height < 12 ? default : new Rect(center.X - (width / 2), top, width, height);
    }

    public override void Render(DrawingContext context)
    {
        TrailStart = null;
        PredictionProgress = null;
        SparklineBounds = default;
        Array.Clear(Dwell);
        if (_gauge is not { } gauge || _radius <= 0)
        {
            return;
        }

        var start = gauge.EffectiveStartAngle;
        var sweep = gauge.SweepAngle;
        var halo = gauge.ValueStyle == RadialGaugeValueStyle.Halo;
        var value = gauge.EffectiveValue;
        var usable = _visible && gauge.HasUsableReading && value.HasValue;
        var thickness = Math.Max(2, gauge.TrackThickness);

        if (halo)
        {
            DrawZones(context, gauge, start, sweep, usable ? value!.Value : (double?)null, thickness);
            if (usable && gauge.HasAlert)
            {
                DrawAlarmHalo(context, gauge.EffectiveValueBrush);
            }
        }

        if (gauge.ShowHistory)
        {
            DrawHistory(context, gauge, start, sweep, thickness);
        }

        if (!usable)
        {
            return;
        }

        var brush = gauge.EffectiveValueBrush;
        var history = gauge.History;
        if (gauge.ShowTrail && gauge.TrailDuration > TimeSpan.Zero && history.Count > 1)
        {
            var from = GaugeMath.Normalize(Math.Clamp(history[history.FirstIndexWithin(gauge.TrailDuration)].Value,
                gauge.Minimum, gauge.Maximum), gauge.Minimum, gauge.Maximum);
            if (Math.Abs(from - _progress) * Math.Abs(sweep) > 0.75)
            {
                TrailStart = from;
                for (var index = 0; index < TrailSegments; index++)
                {
                    var a = from + ((_progress - from) * index / TrailSegments);
                    var b = from + ((_progress - from) * (index + 1) / TrailSegments);
                    using (context.PushOpacity(0.85 * (index + 1) / TrailSegments))
                    {
                        context.DrawGeometry(null, new Pen(brush, thickness + 1, lineCap: PenLineCap.Flat),
                            RadialGeometry.Arc(_center, _radius, start + (sweep * a), sweep * (b - a)));
                    }
                }
            }
        }

        if (gauge.ShowPrediction && gauge.PredictedValue is { } predicted)
        {
            var clamped = Math.Clamp(predicted, gauge.Minimum, gauge.Maximum);
            var target = GaugeMath.Normalize(clamped, gauge.Minimum, gauge.Maximum);
            if (gauge.IsVisiblePredictionMove(gauge.Minimum + (_progress * (gauge.Maximum - gauge.Minimum)), clamped))
            {
                PredictionProgress = target;
                DrawPrediction(context, gauge, brush, start + (sweep * _progress), start + (sweep * target), thickness);
            }
        }
    }

    /// <summary>
    /// The prediction is a "ghost pointer": an outline of the value notch where the reading is heading, joined to the
    /// notch by a dotted path and captioned with its horizon, so it reads as "the pointer, a few seconds from now".
    /// </summary>
    private void DrawPrediction(DrawingContext context, RadialGauge gauge, IBrush? brush, double from, double to, double thickness)
    {
        using (context.PushOpacity(0.8))
        {
            context.DrawGeometry(null, new Pen(brush, 1.5, new DashStyle([1.5, 2.5], 0), PenLineCap.Round),
                RadialGeometry.Arc(_center, _radius, from, to - from));
        }

        var half = thickness / 2;
        var ghost = RadialGeometry.Wedge(_center, Math.Max(0, _radius - half - Math.Max(8, _margin * 1.1)),
            _radius + half + (_margin * 0.6), to, Math.Max(4, _margin * 0.6));
        context.DrawGeometry(RadialScaleLayer.WithOpacity(gauge.Background, 0.85),
            new Pen(brush, 1.5, lineJoin: PenLineJoin.Round), ghost);

        var diameter = Math.Min(_size.Width, _size.Height);
        if (diameter < 200)
        {
            return;
        }

        var strings = gauge.Strings ?? GaugeStrings.Default;
        var caption = string.Format(gauge.Culture ?? System.Globalization.CultureInfo.CurrentCulture,
            strings.PredictionCaption, gauge.PredictionHorizon.TotalSeconds);
        using var layout = new TextLayout(caption, new Typeface(gauge.FontFamily, FontStyle.Normal, FontWeight.SemiBold),
            Math.Max(9, gauge.TickFontSize * 0.85), brush);
        var radius = _radius + half + (_margin * 0.6) + (Math.Max(layout.Width, layout.Height) * 0.6) + 2;
        var point = RadialGeometry.PointAt(_center, radius, to);
        var bounds = new Rect(point.X - (layout.Width / 2), point.Y - (layout.Height / 2), layout.Width, layout.Height);
        if (new Rect(_size).Contains(bounds))
        {
            layout.Draw(context, bounds.TopLeft);
        }
    }

    private void DrawZones(DrawingContext context, RadialGauge gauge, double start, double sweep, double? value, double thickness)
    {
        var span = gauge.Maximum - gauge.Minimum;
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
            var critical = band.Range.Severity == ThresholdSeverity.Critical;
            // Critical zones are segmented as well as colored, so they differ from warnings without color vision.
            var pen = critical
                ? new Pen(gauge.ResolveRangeBrush(band.Range), thickness + 4, new DashStyle([0.35, 0.35], 0))
                : new Pen(gauge.ResolveRangeBrush(band.Range), thickness);
            using (context.PushOpacity(0.3 + (0.7 * proximity)))
            {
                context.DrawGeometry(null, pen, RadialGeometry.Arc(_center, _radius, start + (sweep * band.From),
                    sweep * (band.To - band.From)));
            }
        }
    }

    private void DrawAlarmHalo(DrawingContext context, IBrush? brush)
    {
        var ring = _radius + (_margin * 2.4);
        var limit = (Math.Min(_size.Width, _size.Height) / 2) - 1;
        ring = Math.Min(ring, limit - 1);
        // A soft inward glow plus one crisp ring: salient at the periphery without adding text or clutter.
        for (var index = 0; index < 6; index++)
        {
            using (context.PushOpacity(0.05 + (index * 0.012)))
            {
                context.DrawEllipse(null, new Pen(brush, 3), _center, ring - 3 - ((5 - index) * 3), ring - 3 - ((5 - index) * 3));
            }
        }

        using (context.PushOpacity(0.75))
        {
            context.DrawEllipse(null, new Pen(brush, 1.5), _center, ring, ring);
        }
    }

    private void DrawHistory(DrawingContext context, RadialGauge gauge, double start, double sweep, double thickness)
    {
        var history = gauge.History;
        if (history.Count == 0)
        {
            return;
        }

        var first = history.FirstIndexWithin(gauge.HistoryDuration);
        var span = gauge.Maximum - gauge.Minimum;
        var peak = 0;
        for (var index = first; index < history.Count; index++)
        {
            var progress = GaugeMath.Normalize(Math.Clamp(history[index].Value, gauge.Minimum, gauge.Maximum), gauge.Minimum, gauge.Maximum);
            var bin = Math.Min(DwellBins - 1, (int)(progress * DwellBins));
            peak = Math.Max(peak, ++Dwell[bin]);
        }

        // Dwell ribbon: where the reading has spent its time, growing inward from the track.
        var inner = _radius - (thickness / 2) - 1;
        var depth = Math.Max(4, thickness * 1.4);
        var ribbon = RadialScaleLayer.WithOpacity(gauge.TickBrush, 0.5);
        for (var bin = 0; bin < DwellBins; bin++)
        {
            if (Dwell[bin] > 0)
            {
                var height = depth * Dwell[bin] / peak;
                context.DrawGeometry(ribbon, null, RadialGeometry.Band(_center, inner - height, inner,
                    start + (sweep * bin / DwellBins), sweep / DwellBins));
            }
        }

        if (history.Extremes(gauge.HistoryDuration) is { } extremes)
        {
            var pen = new Pen(gauge.Foreground, 1.5, new DashStyle([1.5, 1.5], 0));
            foreach (var extreme in new[] { extremes.Minimum, extremes.Maximum })
            {
                var angle = start + (sweep * GaugeMath.Normalize(Math.Clamp(extreme, gauge.Minimum, gauge.Maximum), gauge.Minimum, gauge.Maximum));
                context.DrawLine(pen, RadialGeometry.PointAt(_center, inner - depth, angle),
                    RadialGeometry.PointAt(_center, _radius + (thickness / 2) + 2, angle));
            }
        }

        var area = SparklineArea(gauge, _center, _radius);
        if (area.Width <= 0 || history.Count - first < 2)
        {
            return;
        }

        SparklineBounds = area;
        var t0 = history.LatestTicks - gauge.HistoryDuration.Ticks;
        var low = double.PositiveInfinity;
        var high = double.NegativeInfinity;
        for (var index = first; index < history.Count; index++)
        {
            low = Math.Min(low, history[index].Value);
            high = Math.Max(high, history[index].Value);
        }

        // Autoscale around the recent data, but never tighter than 5% of the scale so noise is not magnified.
        var minimumSpan = span * 0.05;
        if (high - low < minimumSpan)
        {
            var mid = (high + low) / 2;
            low = mid - (minimumSpan / 2);
            high = mid + (minimumSpan / 2);
        }

        var pad = (high - low) * 0.1;
        low -= pad;
        high += pad;
        Point Map(long ticks, double v) => new(
            area.X + (area.Width * Math.Clamp((ticks - t0) / (double)gauge.HistoryDuration.Ticks, 0, 1)),
            area.Bottom - (area.Height * (v - low) / (high - low)));

        foreach (var band in gauge.Bands)
        {
            if (band.Range.Severity == ThresholdSeverity.Normal)
            {
                continue;
            }

            foreach (var limit in new[] { gauge.Minimum + (band.From * span), gauge.Minimum + (band.To * span) })
            {
                if (limit > low && limit < high)
                {
                    var y = Map(t0, limit).Y;
                    using (context.PushOpacity(0.8))
                    {
                        context.DrawLine(new Pen(gauge.ResolveRangeBrush(band.Range), 1, new DashStyle([3, 3], 0)),
                            new Point(area.X, y), new Point(area.Right, y));
                    }
                }
            }
        }

        var line = new StreamGeometry();
        using (var path = line.Open())
        {
            path.BeginFigure(Map(history[first].Ticks, history[first].Value), false);
            for (var index = first + 1; index < history.Count; index++)
            {
                path.LineTo(Map(history[index].Ticks, history[index].Value));
            }

            path.EndFigure(false);
        }

        context.DrawGeometry(null, new Pen(gauge.Foreground, 1.5, lineJoin: PenLineJoin.Round), line);
        var last = Map(history[history.Count - 1].Ticks, history[history.Count - 1].Value);
        context.DrawEllipse(gauge.HasUsableReading ? gauge.EffectiveValueBrush : gauge.TickBrush, null, last, 3, 3);
    }
}
