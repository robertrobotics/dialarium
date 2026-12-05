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
        var bandOffset = gauge.TrackThickness / 2 + gauge.RangeThickness / 2 + 3;
        foreach (var band in gauge.Bands)
        {
            _bands.Add((axis.PointAt(band.From, bandOffset), axis.PointAt(band.To, bandOffset),
                new Pen(gauge.ResolveRangeBrush(band.Range), gauge.RangeThickness)));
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

    public void Clear()
    {
        foreach (var (layout, _) in _labels)
        {
            layout.Dispose();
        }

        _labels.Clear();
        _bands.Clear();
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

        foreach (var (start, end, pen) in _bands)
        {
            context.DrawLine(pen, start, end);
        }

        if (_major is not null)
        {
            context.DrawGeometry(null, _majorPen, _major);
            context.DrawGeometry(null, _minorPen, _minor!);
        }

        foreach (var (layout, bounds) in _labels)
        {
            if (!_movingScale || _viewport.Contains(bounds.Translate(translation)))
            {
                layout.Draw(context, bounds.TopLeft);
            }
        }
    }
}
