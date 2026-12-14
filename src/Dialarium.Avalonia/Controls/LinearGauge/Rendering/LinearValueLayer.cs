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
    private Geometry _head;
    private Rect _index;
    private Pen? _needlePen;
    private Pen? _haloPen;

    public LinearValueLayer()
    {
        _pointerFigure = new PathFigure
        {
            IsFilled = true,
            IsClosed = true,
            Segments = new PathSegments { _pointerFirst, _pointerSecond },
        };
        _pointer = new PathGeometry { Figures = new PathFigures { _pointerFigure } };
        _head = _empty;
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
            _haloPen = new Pen(valid.Background, 4, lineJoin: PenLineJoin.Round);
            UpdateGeometry();
        }
    }

    /// <summary>The pointer's position along the track for a progress value.</summary>
    internal static double Position(LinearGauge gauge, double progress) =>
        gauge.MovementMode == LinearGaugeMovementMode.MovingScale ? 0.5
            : gauge.IsCyclic ? GaugeMath.Wrap(progress, 0, 1) : progress;

    /// <summary>
    /// The Rail pointer head: a solid wedge on the pointer side whose tip touches the track, as on aircraft engine
    /// gauges and ship consoles. Its tip marks the reading; an index line continues it through the track.
    /// </summary>
    internal static Geometry Pointer(LinearGeometry axis, LinearGauge gauge, double position)
    {
        var half = gauge.TrackThickness / 2;
        var width = PointerHalfWidth(gauge);
        var tip = -half - 1;
        var top = tip - PointerHeight(gauge);
        var geometry = new StreamGeometry();
        using (var path = geometry.Open())
        {
            path.BeginFigure(axis.PointAt(position, tip), true);
            path.LineTo(axis.PointAt(position, top) + LinearScaleLayer.Across(axis, width));
            path.LineTo(axis.PointAt(position, top) - LinearScaleLayer.Across(axis, width));
            path.EndFigure(true);
        }

        return geometry;
    }

    /// <summary>Half the pointer head's width along the scale.</summary>
    internal static double PointerHalfWidth(LinearGauge gauge) => Math.Clamp(gauge.TrackThickness + 1.5, 5.5, 8);

    /// <summary>The pointer head's height away from the track.</summary>
    internal static double PointerHeight(LinearGauge gauge) => PointerHalfWidth(gauge) * 1.55;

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
        var indexWidth = Math.Max(2, gauge.NeedleThickness);
        _index = _axis.Span(position, position, -gauge.TrackThickness / 2 - 2, gauge.TrackThickness / 2 + 2);
        _index = _axis.Horizontal
            ? new Rect(_index.X - (indexWidth / 2), _index.Y, indexWidth, _index.Height)
            : new Rect(_index.X, _index.Y - (indexWidth / 2), _index.Width, indexWidth);
        _head = gauge.ValueStyle == LinearGaugeValueStyle.Rail
            && gauge.ResolvedPointerStyle == LinearGaugePointerStyle.Triangle
            ? Pointer(_axis, gauge, position) : _empty;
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
            if (ReferenceEquals(_head, _empty))
            {
                context.DrawLine(new Pen(gauge.EffectiveValueBrush, Math.Max(2, gauge.NeedleThickness)), _needleStart, _needleEnd);
            }
            else
            {
                // A background halo separates the pointer from the trail, corridor, and setpoint bracket beneath it; the
                // same-brush stroke rounds its corners. The index line carries the tip through the track.
                var brush = gauge.EffectiveValueBrush;
                context.DrawGeometry(null, _haloPen, _head);
                context.DrawRectangle(null, _haloPen, _index, 1, 1);
                context.DrawRectangle(brush, null, _index, 1, 1);
                context.DrawGeometry(brush, new Pen(brush, 1.5, lineJoin: PenLineJoin.Round), _head);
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
