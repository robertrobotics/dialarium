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
    private readonly StreamGeometry _empty = new();
    private Geometry _notch;
    private Pen? _needlePen;
    private Pen? _outlinePen;

    public LinearValueLayer()
    {
        _pointerFigure = new PathFigure
        {
            IsFilled = true,
            IsClosed = true,
            Segments = new PathSegments { _pointerFirst, _pointerSecond },
        };
        _pointer = new PathGeometry { Figures = new PathFigures { _pointerFigure } };
        _notch = _empty;
    }

    internal Point Marker => _marker;
    /// <summary>Gets the drawn value bar, or an empty rectangle when no bar is drawn, for tests.</summary>
    internal Rect FillBounds => _gauge?.BarOrigin is null ? default : _fillClip;

    public void Configure(LinearGauge? gauge, Size size)
    {
        _gauge = gauge?.ConfigurationError is null ? gauge : null;
        if (_gauge is { } valid)
        {
            _axis = LinearGeometry.Layout(valid, size);
            _track = _axis.TrackBounds(valid.TrackThickness);
            _needlePen = new Pen(valid.NeedleBrush, valid.NeedleThickness);
            _outlinePen = new Pen(valid.Background, 1, lineJoin: PenLineJoin.Round);
            UpdateGeometry();
        }
    }

    /// <summary>The pointer's position along the track for a progress value.</summary>
    internal static double Position(LinearGauge gauge, double progress) =>
        gauge.MovementMode == LinearGaugeMovementMode.MovingScale ? 0.5
            : gauge.IsCyclic ? GaugeMath.Wrap(progress, 0, 1) : progress;

    /// <summary>
    /// The Rail pointer: a bar across the track with a head on the pointer side, so it reads as one shape that the
    /// ghost prediction can echo.
    /// </summary>
    internal static Geometry Notch(LinearGeometry axis, LinearGauge gauge, double position)
    {
        var half = gauge.TrackThickness / 2;
        var stem = Math.Max(2.5, gauge.NeedleThickness * 1.25);
        var head = Math.Max(5, Math.Min(8, gauge.TrackThickness + 3));
        var tip = -half - 3;
        var top = tip - (head * 1.4);
        var geometry = new StreamGeometry();
        using (var path = geometry.Open())
        {
            path.BeginFigure(axis.PointAt(position, half + 3) - LinearScaleLayer.Across(axis, stem), true);
            path.LineTo(axis.PointAt(position, half + 3) + LinearScaleLayer.Across(axis, stem));
            path.LineTo(axis.PointAt(position, tip) + LinearScaleLayer.Across(axis, stem));
            path.LineTo(axis.PointAt(position, top) + LinearScaleLayer.Across(axis, head));
            path.LineTo(axis.PointAt(position, top) - LinearScaleLayer.Across(axis, head));
            path.LineTo(axis.PointAt(position, tip) - LinearScaleLayer.Across(axis, stem));
            path.EndFigure(true);
        }

        return geometry;
    }

    protected override void UpdateGeometry()
    {
        if (_gauge is not { } gauge)
        {
            return;
        }

        var position = Position(gauge, Progress);
        _marker = _axis.PointAt(position);
        var origin = _axis.PointAt(gauge.BarOrigin ?? 0);
        _fillClip = _axis.Horizontal
            ? new Rect(Math.Min(origin.X, _marker.X), _track.Y, Math.Abs(_marker.X - origin.X), _track.Height)
            : new Rect(_track.X, Math.Min(origin.Y, _marker.Y), _track.Width, Math.Abs(_marker.Y - origin.Y));
        _needleStart = _axis.PointAt(position, -gauge.TrackThickness / 2
            - (gauge.ResolvedPointerStyle == LinearGaugePointerStyle.Line ? 8 : 2));
        _needleEnd = _axis.PointAt(position, gauge.TrackThickness / 2 + 1);
        var head = _axis.PointAt(position, -gauge.TrackThickness / 2 - 10);
        var halfWidth = _axis.Horizontal ? new Vector(4, 0) : new Vector(0, 4);
        _pointerFigure.StartPoint = _needleStart;
        _pointerFirst.Point = head - halfWidth;
        _pointerSecond.Point = head + halfWidth;
        _notch = gauge.ValueStyle == LinearGaugeValueStyle.Rail
            && gauge.ResolvedPointerStyle == LinearGaugePointerStyle.Triangle
            ? Notch(_axis, gauge, position) : _empty;
    }

    public override void Render(DrawingContext context)
    {
        if (!HasReading || _axis.Length <= 0 || _gauge is not { } gauge)
        {
            return;
        }

        if (gauge.BarOrigin is not null && _fillClip.Width > 0 && _fillClip.Height > 0 && gauge.TrackThickness > 0)
        {
            using (context.PushClip(_fillClip))
            {
                var radius = Math.Min(_track.Width, _track.Height) / 2;
                context.DrawRectangle(gauge.EffectiveValueBrush, null, _track, radius, radius);
            }
        }

        if (!gauge.ShowNeedle)
        {
            var radius = Math.Max(2, gauge.TrackThickness * 0.4);
            context.DrawEllipse(gauge.EffectiveValueBrush, null, _marker, radius, radius);
            return;
        }

        if (gauge.ValueStyle == LinearGaugeValueStyle.Rail)
        {
            if (ReferenceEquals(_notch, _empty))
            {
                context.DrawLine(new Pen(gauge.EffectiveValueBrush, Math.Max(2, gauge.NeedleThickness)), _needleStart, _needleEnd);
            }
            else
            {
                context.DrawGeometry(gauge.EffectiveValueBrush, _outlinePen, _notch);
            }

            return;
        }

        if (gauge.ResolvedPointerStyle == LinearGaugePointerStyle.Triangle)
        {
            context.DrawGeometry(gauge.NeedleBrush, null, _pointer);
        }

        context.DrawLine(_needlePen!, _needleStart, _needleEnd);
    }
}
