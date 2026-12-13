using Avalonia;
using Avalonia.Media;
using Dialarium.Avalonia.Controls;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Rendering;

internal sealed class LinearValueLayer : GaugeValueLayer
{
    private LinearGauge? _gauge;
    private LinearGeometry _axis;
    private Point _marker;
    private Point _needleStart;
    private Point _needleEnd;
    private Rect _track;
    private Rect _fillClip;
    private readonly LineSegment _pointerFirst = new();
    private readonly LineSegment _pointerSecond = new();
    private readonly PathFigure _pointerFigure;
    private readonly PathGeometry _pointer;
    private Pen? _needlePen;

    public LinearValueLayer()
    {
        _pointerFigure = new PathFigure
        {
            IsFilled = true,
            IsClosed = true,
            Segments = new PathSegments { _pointerFirst, _pointerSecond },
        };
        _pointer = new PathGeometry { Figures = new PathFigures { _pointerFigure } };
    }

    internal Point Marker => _marker;

    public void Configure(LinearGauge? gauge, Size size)
    {
        _gauge = gauge?.ConfigurationError is null ? gauge : null;
        if (_gauge is { } valid)
        {
            _axis = LinearGeometry.Layout(valid, size);
            _track = _axis.TrackBounds(valid.TrackThickness);
            _needlePen = new Pen(valid.NeedleBrush, valid.NeedleThickness);
            UpdateGeometry();
        }
    }

    protected override void UpdateGeometry()
    {
        if (_gauge is not { } gauge)
        {
            return;
        }

        var position = gauge.MovementMode == LinearGaugeMovementMode.MovingScale ? 0.5
            : gauge.IsCyclic ? GaugeMath.Wrap(Progress, 0, 1) : Progress;
        _marker = _axis.PointAt(position);
        _fillClip = _axis.Horizontal
            ? new Rect(Math.Min(_axis.Start.X, _marker.X), _track.Y, Math.Abs(_marker.X - _axis.Start.X), _track.Height)
            : new Rect(_track.X, Math.Min(_axis.Start.Y, _marker.Y), _track.Width, Math.Abs(_marker.Y - _axis.Start.Y));
        _needleStart = _axis.PointAt(position, -gauge.TrackThickness / 2
            - (gauge.ResolvedPointerStyle == LinearGaugePointerStyle.Line ? 8 : 2));
        _needleEnd = _axis.PointAt(position, gauge.TrackThickness / 2 + 1);
        var head = _axis.PointAt(position, -gauge.TrackThickness / 2 - 10);
        var halfWidth = _axis.Horizontal ? new Vector(4, 0) : new Vector(0, 4);
        _pointerFigure.StartPoint = _needleStart;
        _pointerFirst.Point = head - halfWidth;
        _pointerSecond.Point = head + halfWidth;
    }

    public override void Render(DrawingContext context)
    {
        if (!HasReading || _axis.Length <= 0 || _gauge is not { } gauge)
        {
            return;
        }

        if (gauge.MovementMode == LinearGaugeMovementMode.MovingPointer
            && _fillClip.Width > 0 && _fillClip.Height > 0 && gauge.TrackThickness > 0)
        {
            using (context.PushClip(_fillClip))
            {
                var radius = Math.Min(_track.Width, _track.Height) / 2;
                context.DrawRectangle(gauge.EffectiveValueBrush, null, _track, radius, radius);
            }
        }

        if (gauge.ShowNeedle)
        {
            if (gauge.ResolvedPointerStyle == LinearGaugePointerStyle.Triangle)
            {
                context.DrawGeometry(gauge.NeedleBrush, null, _pointer);
            }

            context.DrawLine(_needlePen!, _needleStart, _needleEnd);
        }
        else
        {
            var radius = Math.Max(2, gauge.TrackThickness * 0.4);
            context.DrawEllipse(gauge.EffectiveValueBrush, null, _marker, radius, radius);
        }
    }
}
