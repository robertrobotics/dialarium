using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Dialarium.Avalonia.Controls;

namespace Dialarium.Avalonia.Rendering;

internal sealed class RadialSectorLayer : Control
{
    private readonly ArcSegment _outerFirst = new();
    private readonly ArcSegment _outerSecond = new();
    private readonly LineSegment _inward = new();
    private readonly ArcSegment _innerFirst = new();
    private readonly ArcSegment _innerSecond = new();
    private readonly PathFigure _figure;
    private readonly PathGeometry _sector;
    private RadialGauge? _gauge;
    private Point _center;
    private double _radius;
    private bool _visible;
    private double _progress;

    public RadialSectorLayer()
    {
        _figure = new PathFigure
        {
            IsFilled = true,
            IsClosed = true,
            Segments = new PathSegments { _outerFirst, _outerSecond, _inward, _innerFirst, _innerSecond },
        };
        _sector = new PathGeometry { Figures = new PathFigures { _figure } };
        IsHitTestVisible = false;
    }

    public void Configure(RadialGauge? gauge, Size size)
    {
        _gauge = gauge?.ConfigurationError is null ? gauge : null;
        (_center, _radius) = RadialScaleLayer.Layout(size, _gauge?.TrackThickness ?? 0);
        UpdateReading(_progress, _visible);
    }

    public void UpdateReading(double progress, bool visible)
    {
        _progress = progress;
        _visible = visible;
        if (_gauge is { ValueStyle: RadialGaugeValueStyle.Sector } gauge && _radius > 0)
        {
            var outer = Math.Max(0, _radius - gauge.TrackThickness / 2);
            var inner = outer * 0.62;
            var start = gauge.StartAngle % 360;
            var sweep = gauge.SweepAngle * progress;
            var forward = sweep >= 0 ? SweepDirection.Clockwise : SweepDirection.CounterClockwise;
            var backward = sweep >= 0 ? SweepDirection.CounterClockwise : SweepDirection.Clockwise;
            _figure.StartPoint = RadialGeometry.PointAt(_center, outer, start);
            _outerFirst.Point = RadialGeometry.PointAt(_center, outer, start + sweep / 2);
            _outerSecond.Point = RadialGeometry.PointAt(_center, outer, start + sweep);
            _outerFirst.Size = _outerSecond.Size = new Size(outer, outer);
            _outerFirst.SweepDirection = _outerSecond.SweepDirection = forward;
            _inward.Point = RadialGeometry.PointAt(_center, inner, start + sweep);
            _innerFirst.Point = RadialGeometry.PointAt(_center, inner, start + sweep / 2);
            _innerSecond.Point = RadialGeometry.PointAt(_center, inner, start);
            _innerFirst.Size = _innerSecond.Size = new Size(inner, inner);
            _innerFirst.SweepDirection = _innerSecond.SweepDirection = backward;
        }

        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        if (_visible && _progress > 0 && _radius > 0 && _gauge is { ValueStyle: RadialGaugeValueStyle.Sector } gauge)
        {
            context.DrawGeometry(gauge.EffectiveValueBrush, null, _sector);
        }
    }
}
