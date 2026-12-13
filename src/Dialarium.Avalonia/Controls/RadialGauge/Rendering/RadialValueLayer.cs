using Avalonia;
using Avalonia.Media;
using Dialarium.Avalonia.Controls;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Rendering;

internal sealed class RadialValueLayer : GaugeValueLayer
{
    private readonly ArcSegment _first = new();
    private readonly ArcSegment _second = new();
    private readonly PathFigure _figure;
    private readonly PathGeometry _arc;
    private RadialGauge? _gauge;
    private Point _center;
    private Point _needleStart;
    private Point _needleEnd;
    private Point _marker;
    private double _radius;
    private Pen? _valuePen;
    private Pen? _needlePen;
    private double _margin;
    private StreamGeometry? _notch;

    public RadialValueLayer()
    {
        _figure = new PathFigure { IsFilled = false, IsClosed = false, Segments = new PathSegments { _first, _second } };
        _arc = new PathGeometry { Figures = new PathFigures { _figure } };
    }

    internal (Point Start, Point End) Needle => (_needleStart, _needleEnd);

    public void Configure(RadialGauge? gauge, Size size)
    {
        if (gauge?.ConfigurationError is not null)
        {
            gauge = null;
        }

        _gauge = gauge;
        (_center, _radius) = RadialScaleLayer.Layout(size, gauge);
        _margin = RadialScaleLayer.OuterMargin(size);
        _valuePen = new Pen(gauge?.EffectiveValueBrush, gauge?.TrackThickness ?? 0,
            lineCap: gauge?.HasUsableSetpoint == true ? PenLineCap.Flat : PenLineCap.Round);
        _needlePen = new Pen(gauge?.NeedleBrush, gauge?.NeedleThickness ?? 0, lineCap: PenLineCap.Round);
        UpdateGeometry();
    }

    protected override void UpdateGeometry()
    {
        if (_gauge is not { } gauge)
        {
            return;
        }

        var scaleStart = gauge.EffectiveStartAngle;
        // Value arcs grow from the setpoint when the dial is aligned to it, so the arc is the error itself.
        var origin = gauge.HasUsableSetpoint && (gauge.IsSetpointAligned || gauge.ValueStyle == RadialGaugeValueStyle.Halo)
            ? GaugeMath.Normalize(gauge.Setpoint, gauge.Minimum, gauge.Maximum) : 0;
        var start = scaleStart + (gauge.SweepAngle * origin);
        var sweep = gauge.SweepAngle * (Progress - origin);
        var direction = sweep >= 0 ? SweepDirection.Clockwise : SweepDirection.CounterClockwise;
        _figure.StartPoint = RadialGeometry.PointAt(_center, _radius, start);
        _first.Point = RadialGeometry.PointAt(_center, _radius, start + (sweep / 2));
        _second.Point = RadialGeometry.PointAt(_center, _radius, start + sweep);
        _first.Size = _second.Size = new Size(_radius, _radius);
        _first.SweepDirection = _second.SweepDirection = direction;
        var needleRadius = Math.Max(0, _radius - gauge.TrackThickness - gauge.RangeThickness - 5);
        // Keep a readable needle on small dials, where heavy tracks leave little room outside the readout.
        var minimumLength = Math.Min(needleRadius, Math.Max(6, gauge.NeedleThickness * 2));
        var innerRadius = Math.Min(Math.Min(_radius * 0.62, needleRadius * 0.72), needleRadius - minimumLength);
        _needleStart = RadialGeometry.PointAt(_center, innerRadius, start + sweep);
        _needleEnd = RadialGeometry.PointAt(_center, needleRadius, start + sweep);
        _marker = RadialGeometry.PointAt(_center, _radius, start + sweep);
        var half = gauge.TrackThickness / 2;
        _notch = RadialGeometry.Wedge(_center, Math.Max(0, _radius - half - Math.Max(8, _margin * 1.1)),
            _radius + half + (_margin * 0.6), start + sweep, Math.Max(4, _margin * 0.6));
        _hasDeviationArc = origin > 0 && Math.Abs(sweep) > 0.01;
    }

    private bool _hasDeviationArc;

    public override void Render(DrawingContext context)
    {
        if (!HasReading || _radius <= 0 || _gauge is not { } gauge)
        {
            return;
        }

        if (gauge.ValueStyle == RadialGaugeValueStyle.Halo)
        {
            if (_hasDeviationArc)
            {
                context.DrawGeometry(null, _valuePen, _arc);
            }

            if (gauge.ShowNeedle && _notch is not null)
            {
                context.DrawGeometry(gauge.EffectiveValueBrush, new Pen(gauge.Background, 1.5), _notch);
            }

            return;
        }

        if (gauge.ValueStyle == RadialGaugeValueStyle.Arc && (Progress > 0 || _hasDeviationArc))
        {
            context.DrawGeometry(null, _valuePen, _arc);
        }

        if (gauge.ShowNeedle)
        {
            context.DrawLine(_needlePen!, _needleStart, _needleEnd);
        }

        if (gauge.ValueStyle == RadialGaugeValueStyle.Arc)
        {
            context.DrawEllipse(gauge.EffectiveValueBrush, null, _marker, Math.Max(2, gauge.TrackThickness * 0.65), Math.Max(2, gauge.TrackThickness * 0.65));
        }
    }
}
