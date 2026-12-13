using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Media.TextFormatting;
using Dialarium.Avalonia.Controls;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Rendering;

internal sealed class RadialScaleLayer : Control
{
    private Geometry? _track;
    private Geometry? _major;
    private Geometry? _minor;
    private Pen? _trackPen;
    private Pen? _majorPen;
    private Pen? _minorPen;
    private Geometry? _setpoint;
    private IBrush? _setpointBrush;
    private readonly List<(Geometry Geometry, Pen Pen)> _bands = [];
    private readonly List<(TextLayout Layout, Rect Bounds)> _labels = [];
    private Rect[] _labelBounds = [];

    internal int BuildCount { get; private set; }
    internal IReadOnlyList<Rect> LabelBounds => _labelBounds;

    internal static (Point Center, double Radius) Layout(Size size, double trackThickness) =>
        (new Point(size.Width / 2, size.Height / 2),
            Math.Max(0, (Math.Min(size.Width, size.Height) - trackThickness) / 2 - 2));

    /// <summary>Halo and setpoint presentations reserve an outer margin for the halo ring, chevron, and setpoint index.</summary>
    internal static (Point Center, double Radius) Layout(Size size, RadialGauge? gauge)
    {
        var (center, radius) = Layout(size, gauge?.TrackThickness ?? 0);
        return gauge is not null && (gauge.ValueStyle == RadialGaugeValueStyle.Halo || gauge.HasUsableSetpoint)
            ? (center, Math.Max(0, radius - OuterMargin(size)))
            : (center, radius);
    }

    internal static double OuterMargin(Size size) => Math.Clamp(Math.Min(size.Width, size.Height) * 0.045, 6, 14);

    public void Configure(RadialGauge? gauge, Size size)
    {
        Clear();
        BuildCount++;
        if (gauge is null || gauge.ConfigurationError is not null || Math.Min(size.Width, size.Height) <= 0)
        {
            InvalidateVisual();
            return;
        }

        var (center, radius) = Layout(size, gauge);
        var start = gauge.EffectiveStartAngle;
        var halo = gauge.ValueStyle == RadialGaugeValueStyle.Halo;
        _track = RadialGeometry.Arc(center, radius, start, gauge.SweepAngle);
        _trackPen = new Pen(gauge.TrackBrush, gauge.TrackThickness, lineCap: PenLineCap.Round);
        _majorPen = new Pen(gauge.TickBrush, gauge.TickThickness);
        _minorPen = new Pen(gauge.TickBrush, gauge.TickThickness * 0.6);
        var bandRadius = Math.Max(0, radius - (gauge.TrackThickness / 2) - (gauge.RangeThickness / 2) - 3);
        if (gauge.HasUsableSetpoint && gauge.SetpointTolerance > 0)
        {
            // The tolerance window: a quiet, wide corridor the operator keeps the pointer inside.
            var from = GaugeMath.Normalize(Math.Max(gauge.Minimum, gauge.Setpoint - gauge.SetpointTolerance), gauge.Minimum, gauge.Maximum);
            var to = GaugeMath.Normalize(Math.Min(gauge.Maximum, gauge.Setpoint + gauge.SetpointTolerance), gauge.Minimum, gauge.Maximum);
            _bands.Add((RadialGeometry.Arc(center, radius, start + (gauge.SweepAngle * from), gauge.SweepAngle * (to - from)),
                new Pen(WithOpacity(gauge.TickBrush, 0.32), gauge.TrackThickness + 8)));
        }

        foreach (var band in gauge.Bands)
        {
            var brush = gauge.ResolveRangeBrush(band.Range);
            if (halo)
            {
                // Halo keeps the scale calm: the normal range is a faint operating corridor, and abnormal zones are
                // drawn by the insight layer, whose opacity follows the reading's proximity.
                if (band.Range.Severity == ThresholdSeverity.Normal)
                {
                    _bands.Add((RadialGeometry.Arc(center, radius, start + (gauge.SweepAngle * band.From),
                        gauge.SweepAngle * (band.To - band.From)), new Pen(WithOpacity(gauge.TickBrush, 0.14), gauge.TrackThickness + 10)));
                }

                continue;
            }

            _bands.Add((RadialGeometry.Arc(center, bandRadius, start + (gauge.SweepAngle * band.From),
                gauge.SweepAngle * (band.To - band.From)), new Pen(brush, gauge.RangeThickness)));
        }

        if (gauge.HasUsableSetpoint)
        {
            var angle = start + (gauge.SweepAngle * GaugeMath.Normalize(gauge.Setpoint, gauge.Minimum, gauge.Maximum));
            var outer = radius + (gauge.TrackThickness / 2) + OuterMargin(size);
            _setpoint = RadialGeometry.Wedge(center, radius + (gauge.TrackThickness / 2) + 1, outer, angle, OuterMargin(size) * 0.55);
            _setpointBrush = gauge.ValueBrush;
        }

        var compact = Math.Min(size.Width, size.Height) < 128;
        var tickRadius = halo ? Math.Max(0, radius - (gauge.TrackThickness / 2) - 7)
            : Math.Max(0, bandRadius - (gauge.RangeThickness / 2) - 5);
        var major = new StreamGeometry();
        var minor = new StreamGeometry();
        using (var majorContext = major.Open())
        using (var minorContext = minor.Open())
        {
            var divisions = (gauge.MajorTickCount - 1) * (gauge.MinorTickCount + 1);
            for (var index = 0; index <= divisions; index++)
            {
                var isMajor = index % (gauge.MinorTickCount + 1) == 0;
                if ((!isMajor && compact) || (index == divisions && Math.Abs(gauge.SweepAngle) == 360))
                {
                    continue;
                }

                var angle = start + (gauge.SweepAngle * index / divisions);
                var length = isMajor ? gauge.MajorTickLength : gauge.MinorTickLength;
                var context = isMajor ? majorContext : minorContext;
                context.BeginFigure(RadialGeometry.PointAt(center, tickRadius, angle), false);
                context.LineTo(RadialGeometry.PointAt(center, Math.Max(0, tickRadius - length), angle));
                context.EndFigure(false);
            }
        }

        _major = major;
        _minor = minor;
        if (gauge.ShowTickLabels && !compact)
        {
            var labelRadius = Math.Max(0, tickRadius - gauge.MajorTickLength - gauge.TickFontSize - 3);
            // Endpoints get first choice; colliding intermediate labels are omitted.
            AddLabel(0);
            if (Math.Abs(gauge.SweepAngle) < 360)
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

                var layout = new TextLayout(gauge.TickLabels[index],
                    new Typeface(gauge.FontFamily, gauge.FontStyle, gauge.FontWeight, gauge.FontStretch),
                    gauge.TickFontSize, gauge.TickBrush);
                var point = RadialGeometry.PointAt(center, labelRadius,
                    start + (gauge.SweepAngle * index / (gauge.MajorTickCount - 1)));
                var bounds = new Rect(point.X - (layout.Width / 2), point.Y - (layout.Height / 2), layout.Width, layout.Height);
                var fits = new Rect(size).Contains(bounds);
                var diameter = Math.Min(size.Width, size.Height);
                var readout = new Rect(center.X - (diameter * 0.28), center.Y - (diameter * 0.19),
                    diameter * 0.56, diameter * 0.38);
                fits &= !gauge.ShowValue || !readout.Intersects(bounds);
                foreach (var existing in _labels)
                {
                    fits &= !existing.Bounds.Inflate(3).Intersects(bounds);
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

        _labelBounds = new Rect[_labels.Count];
        for (var index = 0; index < _labels.Count; index++)
        {
            _labelBounds[index] = _labels[index].Bounds;
        }

        InvalidateVisual();
    }

    internal static IBrush? WithOpacity(IBrush? brush, double opacity) => brush switch
    {
        null => null,
        ISolidColorBrush solid => new ImmutableSolidColorBrush(solid.Color, solid.Opacity * opacity),
        _ => brush,
    };

    public void Clear()
    {
        foreach (var (layout, _) in _labels)
        {
            layout.Dispose();
        }

        _labels.Clear();
        _bands.Clear();
        _labelBounds = [];
        _track = _major = _minor = _setpoint = null;
    }

    public override void Render(DrawingContext context)
    {
        foreach (var (geometry, pen) in _bands)
        {
            context.DrawGeometry(null, pen, geometry);
        }

        if (_track is not null)
        {
            context.DrawGeometry(null, _trackPen, _track);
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
            layout.Draw(context, bounds.TopLeft);
        }
    }
}
