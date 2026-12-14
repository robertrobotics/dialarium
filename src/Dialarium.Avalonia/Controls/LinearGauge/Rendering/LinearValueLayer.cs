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
    private Geometry _thumb;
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
        _thumb = _empty;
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
            _outlinePen = new Pen(valid.Background, 1.5, lineJoin: PenLineJoin.Round);
            UpdateGeometry();
        }
    }

    /// <summary>The pointer's position along the track for a progress value.</summary>
    internal static double Position(LinearGauge gauge, double progress) =>
        gauge.MovementMode == LinearGaugeMovementMode.MovingScale ? 0.5
            : gauge.IsCyclic ? GaugeMath.Wrap(progress, 0, 1) : progress;

    /// <summary>
    /// The Rail pointer: a rounded thumb across the track, reaching further on the pointer side, like a slider thumb.
    /// It is symmetric along the scale, so its centre line marks the reading exactly, and the ghost prediction can
    /// echo it as an outline.
    /// </summary>
    internal static Geometry Thumb(LinearGeometry axis, LinearGauge gauge, double position)
    {
        var half = gauge.TrackThickness / 2;
        var width = ThumbWidth(gauge);
        var bounds = axis.Span(position, position, -half - ThumbReach(gauge), half + 2);
        bounds = axis.Horizontal
            ? new Rect(bounds.X - (width / 2), bounds.Y, width, bounds.Height)
            : new Rect(bounds.X, bounds.Y - (width / 2), bounds.Width, width);
        return new RectangleGeometry(bounds, width / 2, width / 2);
    }

    /// <summary>The thumb's width along the scale.</summary>
    internal static double ThumbWidth(LinearGauge gauge) => Math.Clamp(gauge.NeedleThickness * 3, 6, 10);

    /// <summary>How far the thumb reaches beyond the track on the pointer side.</summary>
    internal static double ThumbReach(LinearGauge gauge) => Math.Clamp(gauge.TrackThickness + 6, 9, 13);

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
        _thumb = gauge.ValueStyle == LinearGaugeValueStyle.Rail
            && gauge.ResolvedPointerStyle == LinearGaugePointerStyle.Triangle
            ? Thumb(_axis, gauge, position) : _empty;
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
            if (ReferenceEquals(_thumb, _empty))
            {
                context.DrawLine(new Pen(gauge.EffectiveValueBrush, Math.Max(2, gauge.NeedleThickness)), _needleStart, _needleEnd);
            }
            else
            {
                // A soft contact shadow lifts the thumb off the track without another colour.
                using (context.PushOpacity(0.18))
                {
                    context.DrawGeometry(null, new Pen(Brushes.Black, 3, lineJoin: PenLineJoin.Round), _thumb);
                }

                context.DrawGeometry(gauge.EffectiveValueBrush, _outlinePen, _thumb);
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
