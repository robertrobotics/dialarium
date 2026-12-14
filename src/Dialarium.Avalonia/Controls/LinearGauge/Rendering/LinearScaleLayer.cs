using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Dialarium.Avalonia.Controls;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Rendering;

internal sealed class LinearScaleLayer : Control
{
    private Rect _track;
    private Geometry? _major;
    private Geometry? _minor;
    private IBrush? _trackBrush;
    private Pen? _majorPen;
    private Pen? _minorPen;
    private readonly List<(Point Start, Point End, Pen Pen)> _bands = [];
    private readonly List<(Rect Bounds, IBrush? Brush)> _corridors = [];
    private Geometry? _setpoint;
    private IBrush? _setpointBrush;
    private readonly List<(TextLayout Layout, Rect Bounds)> _labels = [];
    private Rect[] _labelBounds = [];
    private Rect _viewport;
    private LinearGeometry _axis;
    private bool _movingScale;
    private bool _cyclic;
    private bool _hasReading;
    private Vector _offset;

    internal int BuildCount { get; private set; }
    internal IReadOnlyList<Rect> LabelBounds => _labelBounds;
    internal Vector Offset => _offset;

    internal void UpdateReading(double progress, bool hasReading)
    {
        _hasReading = hasReading;
        if (_cyclic)
        {
            progress = GaugeMath.Wrap(progress, 0, 1);
        }

        _offset = _movingScale ? (_axis.End - _axis.Start) * (0.5 - progress) : default;
        InvalidateVisual();
    }

    public void Configure(LinearGauge? gauge, Size size)
    {
        Clear();
        BuildCount++;
        if (gauge is null || gauge.ConfigurationError is not null || Math.Min(size.Width, size.Height) <= 0)
        {
            InvalidateVisual();
            return;
        }

        var axis = LinearGeometry.Layout(gauge, size);
        _axis = axis;
        _movingScale = gauge.MovementMode == LinearGaugeMovementMode.MovingScale;
        _cyclic = gauge.IsCyclic && _movingScale;
        _viewport = axis.Horizontal
            ? new Rect(Math.Min(axis.Start.X, axis.End.X), 0, axis.Length, size.Height)
            : new Rect(0, Math.Min(axis.Start.Y, axis.End.Y), size.Width, axis.Length);
        _track = axis.TrackBounds(gauge.TrackThickness);
        _trackBrush = gauge.TrackBrush;
        _majorPen = new Pen(gauge.TickBrush, gauge.TickThickness);
        _minorPen = new Pen(gauge.TickBrush, gauge.TickThickness * 0.6);
        var bandOffset = BandOffset(gauge);
        var rail = gauge.ValueStyle == LinearGaugeValueStyle.Rail;
        var half = gauge.TrackThickness / 2;
        foreach (var band in gauge.Bands)
        {
            if (rail)
            {
                // Rail keeps the scale calm: the normal range is a faint operating corridor, and abnormal zones are
                // drawn by the insight layer, whose opacity follows the reading's proximity.
                if (band.Range.Severity == ThresholdSeverity.Normal)
                {
                    _corridors.Add((axis.Span(band.From, band.To, -half - 5, half + 5), RadialScaleLayer.WithOpacity(gauge.TickBrush, 0.14)));
                }

                continue;
            }

            _bands.Add((axis.PointAt(band.From, bandOffset), axis.PointAt(band.To, bandOffset),
                new Pen(gauge.ResolveRangeBrush(band.Range), gauge.RangeThickness)));
        }

        if (gauge.HasUsableSetpoint && gauge.Maximum > gauge.Minimum)
        {
            if (gauge.SetpointTolerance > 0)
            {
                // The tolerance window: a quiet, wide corridor the operator keeps the pointer inside.
                var from = GaugeMath.Normalize(gauge.Setpoint - gauge.SetpointTolerance, gauge.Minimum, gauge.Maximum);
                var to = GaugeMath.Normalize(gauge.Setpoint + gauge.SetpointTolerance, gauge.Minimum, gauge.Maximum);
                _corridors.Add((axis.Span(from, to, -half - 4, half + 4), RadialScaleLayer.WithOpacity(gauge.TickBrush, 0.32)));
            }

            // The setpoint bug: a bracket on the pointer side, a little wider than the pointer head, so on target the
            // pointer sits inside it, as with the speed bug on an airspeed tape.
            var at = GaugeMath.Normalize(gauge.Setpoint, gauge.Minimum, gauge.Maximum);
            var arm = LinearValueLayer.PointerHalfWidth(gauge) + 3;
            var depth = -half - 1 - (LinearValueLayer.PointerHeight(gauge) * 0.8);
            var edge = -half - 1;
            const double stroke = 2;
            var bug = new StreamGeometry();
            using (var path = bug.Open())
            {
                path.BeginFigure(axis.PointAt(at, edge) - Across(axis, arm), true);
                path.LineTo(axis.PointAt(at, depth) - Across(axis, arm));
                path.LineTo(axis.PointAt(at, depth) + Across(axis, arm));
                path.LineTo(axis.PointAt(at, edge) + Across(axis, arm));
                path.LineTo(axis.PointAt(at, edge) + Across(axis, arm - stroke));
                path.LineTo(axis.PointAt(at, depth + stroke) + Across(axis, arm - stroke));
                path.LineTo(axis.PointAt(at, depth + stroke) - Across(axis, arm - stroke));
                path.LineTo(axis.PointAt(at, edge) - Across(axis, arm - stroke));
                path.EndFigure(true);
            }

            _setpoint = bug;
            _setpointBrush = gauge.ValueBrush;
        }

        var compact = axis.Length < 128;
        var tickOffset = bandOffset + gauge.RangeThickness / 2 + 5;
        var major = new StreamGeometry();
        var minor = new StreamGeometry();
        using (var majorContext = major.Open())
        using (var minorContext = minor.Open())
        {
            var divisions = (gauge.MajorTickCount - 1) * (gauge.MinorTickCount + 1);
            for (var index = 0; index <= divisions; index++)
            {
                var isMajor = index % (gauge.MinorTickCount + 1) == 0;
                if ((!isMajor && compact) || (_cyclic && index == divisions))
                {
                    continue;
                }

                var progress = (double)index / divisions;
                var length = isMajor ? gauge.MajorTickLength : gauge.MinorTickLength;
                var context = isMajor ? majorContext : minorContext;
                context.BeginFigure(axis.PointAt(progress, tickOffset), false);
                context.LineTo(axis.PointAt(progress, tickOffset + length));
                context.EndFigure(false);
            }
        }

        _major = major;
        _minor = minor;
        if (gauge.ShowTickLabels && !compact)
        {
            AddLabel(0);
            if (!_cyclic)
            {
                AddLabel(gauge.MajorTickCount - 1);
            }

            for (var index = 1; index < gauge.MajorTickCount - 1; index++)
            {
                AddLabel(index);
            }

            void AddLabel(int index)
            {
                if (index >= gauge.TickLabels.Length)
                {
                    return;
                }

                var text = gauge.IsCyclic && index == gauge.MajorTickCount - 1 ? gauge.TickLabels[0] : gauge.TickLabels[index];
                var layout = new TextLayout(text,
                    new Typeface(gauge.FontFamily, gauge.FontStyle, gauge.FontWeight, gauge.FontStretch),
                    gauge.TickFontSize, gauge.TickBrush);
                var point = axis.PointAt((double)index / (gauge.MajorTickCount - 1),
                    tickOffset + gauge.MajorTickLength + 4);
                var x = axis.Horizontal ? point.X - layout.Width / 2 : point.X;
                var y = axis.Horizontal ? point.Y : point.Y - layout.Height / 2;
                if (!_movingScale)
                {
                    if (axis.Horizontal)
                    {
                        x = Math.Clamp(x, 0, Math.Max(0, size.Width - layout.Width));
                    }
                    else
                    {
                        y = Math.Clamp(y, 0, Math.Max(0, size.Height - layout.Height));
                    }
                }

                var bounds = new Rect(x, y, layout.Width, layout.Height);
                var fits = _movingScale
                    ? (axis.Horizontal
                        ? bounds.Top >= 0 && bounds.Bottom <= size.Height
                        : bounds.Left >= 0 && bounds.Right <= size.Width)
                    : new Rect(size).Contains(bounds);
                foreach (var existing in _labels)
                {
                    fits &= !existing.Bounds.Inflate(3).Intersects(bounds);
                    if (_cyclic)
                    {
                        var period = axis.End - axis.Start;
                        fits &= !existing.Bounds.Translate(period).Inflate(3).Intersects(bounds)
                            && !existing.Bounds.Translate(-period).Inflate(3).Intersects(bounds);
                    }
                }

                if (fits)
                {
                    _labels.Add((layout, bounds));
                }
                else
                {
                    layout.Dispose();
                }
            }
        }

        _labelBounds = _labels.Select(label => label.Bounds).ToArray();
        InvalidateVisual();
    }

    /// <summary>The distance over which moving-tape labels fade in from either end of the window.</summary>
    private const double LabelFade = 28;

    /// <summary>The distance along the axis from a point to the nearer end of the moving-tape window.</summary>
    private double EdgeDistance(Point point) => _axis.Horizontal
        ? Math.Min(point.X - _viewport.Left, _viewport.Right - point.X)
        : Math.Min(point.Y - _viewport.Top, _viewport.Bottom - point.Y);

    /// <summary>The cross offset of the threshold bands on the scale side.</summary>
    internal static double BandOffset(LinearGauge gauge) => gauge.TrackThickness / 2 + gauge.RangeThickness / 2 + 3;

    /// <summary>A vector along the axis direction, used to widen markers.</summary>
    internal static Vector Across(LinearGeometry axis, double amount) => axis.Horizontal ? new Vector(amount, 0) : new Vector(0, amount);

    public void Clear()
    {
        foreach (var (layout, _) in _labels)
        {
            layout.Dispose();
        }

        _labels.Clear();
        _bands.Clear();
        _corridors.Clear();
        _setpoint = null;
        _labelBounds = [];
        _track = default;
        _major = _minor = null;
        _offset = default;
        _movingScale = false;
        _cyclic = false;
    }

    public override void Render(DrawingContext context)
    {
        if (_movingScale)
        {
            if (!_hasReading)
            {
                return;
            }

            using (context.PushClip(_viewport))
            using (context.PushTransform(Matrix.CreateTranslation(_offset)))
            {
                DrawScale(context, _offset);
                if (_cyclic)
                {
                    var period = _axis.End - _axis.Start;
                    using (context.PushTransform(Matrix.CreateTranslation(period)))
                    {
                        DrawScale(context, _offset + period);
                    }

                    using (context.PushTransform(Matrix.CreateTranslation(-period)))
                    {
                        DrawScale(context, _offset - period);
                    }
                }
            }
        }
        else
        {
            DrawScale(context, default);
        }
    }

    private void DrawScale(DrawingContext context, Vector translation)
    {
        if (_track.Width > 0 && _track.Height > 0)
        {
            var radius = _cyclic ? 0 : Math.Min(_track.Width, _track.Height) / 2;
            context.DrawRectangle(_trackBrush, null, _track, radius, radius);
        }

        foreach (var (bounds, brush) in _corridors)
        {
            context.DrawRectangle(brush, null, bounds, 3, 3);
        }

        foreach (var (start, end, pen) in _bands)
        {
            context.DrawLine(pen, start, end);
        }

        if (_setpoint is not null)
        {
            context.DrawGeometry(_setpointBrush, null, _setpoint);
        }

        if (_major is not null)
        {
            context.DrawGeometry(null, _majorPen, _major);
            context.DrawGeometry(null, _minorPen, _minor!);
        }

        foreach (var (layout, bounds) in _labels)
        {
            if (!_movingScale)
            {
                layout.Draw(context, bounds.TopLeft);
                continue;
            }

            // On a moving tape the numbers slide with the scale and fade out as they approach either end of the
            // window, like a mechanical drum, instead of popping in and out.
            var shown = bounds.Translate(translation);
            if (!shown.Intersects(_viewport))
            {
                continue;
            }

            var opacity = Math.Clamp(EdgeDistance(shown.Center) / LabelFade, 0, 1);
            if (opacity <= 0.01)
            {
                continue;
            }

            using (context.PushOpacity(opacity))
            {
                layout.Draw(context, bounds.TopLeft);
            }
        }
    }
}
