using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Dialarium.Avalonia.Controls;

namespace Dialarium.Avalonia.Primitives;

/// <summary>
/// The lamp of a <see cref="StatusIndicator"/>. Every state has its own outline, so the state survives grayscale,
/// colour-vision deficiency, and single-hue palettes such as Night: a lit circle with a check (normal), a lit triangle
/// with an exclamation mark (warning), a lit octagon with a cross (error), an unlit ring with a slash (disabled), and an
/// unlit dashed ring with a question mark (unknown). Below 10 DIPs the marks are omitted and the outline alone carries
/// the state.
/// </summary>
/// <remarks>
/// The glyph reserves room for its attention halo, so setting <see cref="ShowHalo"/> never moves surrounding layout.
/// Geometry, pens, and the glow brush are cached and rebuilt only when a drawing input changes.
/// </remarks>
public sealed class StatusGlyph : Control
{
    /// <summary>Defines <see cref="State"/>.</summary>
    public static readonly StyledProperty<StatusState> StateProperty =
        AvaloniaProperty.Register<StatusGlyph, StatusState>(nameof(State));
    /// <summary>Defines <see cref="Brush"/>.</summary>
    public static readonly StyledProperty<IBrush?> BrushProperty =
        AvaloniaProperty.Register<StatusGlyph, IBrush?>(nameof(Brush));
    /// <summary>Defines <see cref="MarkBrush"/>.</summary>
    public static readonly StyledProperty<IBrush?> MarkBrushProperty =
        AvaloniaProperty.Register<StatusGlyph, IBrush?>(nameof(MarkBrush));
    /// <summary>Defines <see cref="Size"/>.</summary>
    public static readonly StyledProperty<double> SizeProperty =
        AvaloniaProperty.Register<StatusGlyph, double>(nameof(Size), 14, validate: StatusIndicator.IsValidIndicatorSize);
    /// <summary>Defines <see cref="ShowHalo"/>.</summary>
    public static readonly StyledProperty<bool> ShowHaloProperty =
        AvaloniaProperty.Register<StatusGlyph, bool>(nameof(ShowHalo));
    /// <summary>Defines <see cref="PulseProgress"/>.</summary>
    public static readonly StyledProperty<double> PulseProgressProperty =
        AvaloniaProperty.Register<StatusGlyph, double>(nameof(PulseProgress), coerce: (_, value) => double.IsFinite(value) ? Math.Clamp(value, 0, 1) : 0);
    /// <summary>Defines <see cref="GlowOpacity"/>.</summary>
    public static readonly StyledProperty<double> GlowOpacityProperty =
        AvaloniaProperty.Register<StatusGlyph, double>(nameof(GlowOpacity), coerce: (_, value) => double.IsFinite(value) ? Math.Clamp(value, 0, 1) : 0);

    /// <summary>The smallest lamp that still draws its check, exclamation, cross, slash, or question mark.</summary>
    internal const double MarkThreshold = 10;

    private Cache? _cache;

    static StatusGlyph()
    {
        AffectsMeasure<StatusGlyph>(SizeProperty);
        AffectsRender<StatusGlyph>(StateProperty, BrushProperty, MarkBrushProperty, SizeProperty, ShowHaloProperty,
            PulseProgressProperty, GlowOpacityProperty);
    }

    /// <summary>Gets or sets the state, which selects the outline and mark.</summary>
    public StatusState State { get => GetValue(StateProperty); set => SetValue(StateProperty, value); }
    /// <summary>Gets or sets the lamp brush, normally the indicator's effective state brush.</summary>
    public IBrush? Brush { get => GetValue(BrushProperty); set => SetValue(BrushProperty, value); }
    /// <summary>
    /// Gets or sets the brush for the marks on lit lamps. When it is unset, translucent, or below 4.5:1 contrast with a
    /// solid <see cref="Brush"/>, the glyph uses near-black or white, whichever reads better on the lamp.
    /// </summary>
    public IBrush? MarkBrush { get => GetValue(MarkBrushProperty); set => SetValue(MarkBrushProperty, value); }
    /// <summary>Gets or sets the lamp diameter in DIPs; the glyph is larger by the room its halo needs.</summary>
    public double Size { get => GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    /// <summary>Gets or sets whether a concentric halo ring marks a state that needs attention.</summary>
    public bool ShowHalo { get => GetValue(ShowHaloProperty); set => SetValue(ShowHaloProperty, value); }
    /// <summary>
    /// Gets or sets the phase, 0 to 1, of the expanding ring drawn outside the halo. Zero draws no ring. Themes animate
    /// it only when the indicator enables animation and reduced motion is off.
    /// </summary>
    public double PulseProgress { get => GetValue(PulseProgressProperty); set => SetValue(PulseProgressProperty, value); }
    /// <summary>Gets or sets the strength, 0 to 1, of the soft glow behind lit lamps. Zero, the default, draws no glow.</summary>
    public double GlowOpacity { get => GetValue(GlowOpacityProperty); set => SetValue(GlowOpacityProperty, value); }

    /// <summary>Gets <see cref="Size"/>, or the default 14 DIPs when a binding supplied a size that cannot be drawn.</summary>
    private double DrawnSize => StatusIndicator.IsValidIndicatorSize(Size) ? Size : 14;

    /// <summary>Gets whether the state is shown as a lit (filled) lamp rather than an unlit ring.</summary>
    internal static bool IsLit(StatusState state) => state is StatusState.Normal or StatusState.Warning or StatusState.Error;

    /// <summary>Gets the radius from the center to the outer edge of the halo, for a lamp of the given diameter.</summary>
    internal static double Extent(double size)
    {
        var radius = size / 2;
        return radius + HaloGap(radius) + HaloThickness(radius);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var side = Math.Ceiling(Extent(DrawnSize) * 2);
        return new Size(side, side);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != PulseProgressProperty && change.Property != ShowHaloProperty)
        {
            _cache = null;
        }
    }

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        var center = new Rect(Bounds.Size).Center;
        if (_cache is not { } cache || cache.Center != center)
        {
            cache = _cache = new Cache(this, center);
        }

        if (cache.Glow is { } glow)
        {
            context.DrawEllipse(glow, null, center, cache.GlowRadius, cache.GlowRadius);
        }

        if (cache.Body is { } body)
        {
            if (cache.BodyOpacity < 1)
            {
                using (context.PushOpacity(cache.BodyOpacity))
                {
                    context.DrawGeometry(cache.Brush, null, body);
                }
            }
            else
            {
                context.DrawGeometry(cache.Brush, cache.BodyPen, body);
            }
        }

        if (cache.Outline is { } outline)
        {
            context.DrawGeometry(null, cache.OutlinePen, outline);
        }

        if (cache.Mark is { } mark)
        {
            context.DrawGeometry(null, cache.MarkPen, mark);
        }

        if (ShowHalo)
        {
            context.DrawEllipse(null, cache.HaloPen, center, cache.HaloRadius, cache.HaloRadius);
            var pulse = PulseProgress;
            if (pulse > 0 && pulse < 1)
            {
                // The pulse leaves the steady lamp alone: only a ring travels outwards and fades, so nothing blinks.
                var radius = cache.HaloRadius + (pulse * cache.Radius * 0.9);
                using (context.PushOpacity((1 - pulse) * 0.7))
                {
                    context.DrawEllipse(null, cache.HaloPen, center, radius, radius);
                }
            }
        }
    }

    private static double HaloGap(double radius) => Math.Max(1.5, radius * 0.3);

    private static double HaloThickness(double radius) => Math.Max(1.25, radius * 0.13);

    /// <summary>Everything drawn for one combination of state, brushes, size, and position.</summary>
    private sealed class Cache
    {
        public Cache(StatusGlyph glyph, Point center)
        {
            Center = center;
            var state = glyph.State;
            var radius = Radius = glyph.DrawnSize / 2;
            Brush = glyph.Brush ?? Brushes.Gray;
            HaloRadius = radius + HaloGap(radius) + (HaloThickness(radius) / 2);
            HaloPen = new ImmutablePen(Brush.ToImmutable(), HaloThickness(radius));
            var lit = IsLit(state);
            var withMark = glyph.DrawnSize >= MarkThreshold;
            var markInk = lit ? ContrastInk.Resolve(Brush, glyph.MarkBrush) : Brush;
            var markPen = new ImmutablePen(markInk.ToImmutable(), Math.Max(1.2, radius * 0.22), lineCap: PenLineCap.Round,
                lineJoin: PenLineJoin.Round);
            MarkPen = markPen;

            if (lit && glyph.GlowOpacity > 0 && Brush is ISolidColorBrush { Color: var color })
            {
                // The glow stays inside the room reserved for the halo, so it is never clipped into a square.
                GlowRadius = Extent(glyph.DrawnSize);
                var alpha = (byte)Math.Round(color.A * glyph.GlowOpacity);
                ImmutableGradientStop[] stops =
                [
                    new(radius / GlowRadius, Color.FromArgb(alpha, color.R, color.G, color.B)),
                    new(1, Color.FromArgb(0, color.R, color.G, color.B)),
                ];
                Glow = new ImmutableRadialGradientBrush(stops, radius: 0.5);
            }

            switch (state)
            {
                case StatusState.Normal:
                    Body = new EllipseGeometry(new Rect(center.X - radius, center.Y - radius, radius * 2, radius * 2));
                    Mark = withMark ? Lines(center, radius, (-0.42, 0.02), (-0.12, 0.32), (0.44, -0.3)) : null;
                    break;
                case StatusState.Warning:
                    // A thick pen in the lamp's own brush rounds the triangle's corners without leaving its box.
                    Body = Polygon(center, radius, (0, -0.8), (0.88, 0.72), (-0.88, 0.72));
                    BodyPen = new ImmutablePen(Brush.ToImmutable(), radius * 0.22, lineJoin: PenLineJoin.Round);
                    Mark = withMark ? Combine(Lines(center, radius, (0, -0.32), (0, 0.14)), Dot(center, radius, 0, 0.44)) : null;
                    break;
                case StatusState.Error:
                    Body = Octagon(center, radius * 0.98);
                    Mark = withMark ? Combine(Lines(center, radius, (-0.32, -0.32), (0.32, 0.32)), Lines(center, radius, (0.32, -0.32), (-0.32, 0.32))) : null;
                    break;
                case StatusState.Disabled:
                    {
                        var thickness = Math.Max(1.25, radius * 0.16);
                        var ring = radius - (thickness / 2);
                        Body = new EllipseGeometry(new Rect(center.X - ring, center.Y - ring, ring * 2, ring * 2));
                        BodyOpacity = 0.14;
                        OutlinePen = new ImmutablePen(Brush.ToImmutable(), thickness, lineCap: PenLineCap.Round);
                        var slash = Lines(center, radius, (-0.5, 0.5), (0.5, -0.5));
                        Outline = withMark ? Combine(Body, slash) : Body;
                        break;
                    }

                default:
                    {
                        var thickness = Math.Max(1.25, radius * 0.16);
                        var ring = radius - (thickness / 2);
                        // Eight dashes around the ring: an open outline reads as "not known" even without its mark.
                        var dash = Math.PI * 2 * ring / 8 / thickness;
                        OutlinePen = new ImmutablePen(Brush.ToImmutable(), thickness, new ImmutableDashStyle([dash * 0.6, dash * 0.4], 0));
                        Outline = new EllipseGeometry(new Rect(center.X - ring, center.Y - ring, ring * 2, ring * 2));
                        if (withMark)
                        {
                            Mark = Combine(Question(center, radius), Dot(center, radius, 0, 0.46));
                            MarkPen = new ImmutablePen(Brush.ToImmutable(), Math.Max(1.2, radius * 0.18), lineCap: PenLineCap.Round,
                                lineJoin: PenLineJoin.Round);
                        }

                        break;
                    }
            }
        }

        public Point Center { get; }
        public double Radius { get; }
        public IBrush Brush { get; }
        public Geometry? Body { get; }
        public IPen? BodyPen { get; }
        public double BodyOpacity { get; } = 1;
        public Geometry? Outline { get; }
        public IPen? OutlinePen { get; }
        public Geometry? Mark { get; }
        public IPen MarkPen { get; }
        public IBrush? Glow { get; }
        public double GlowRadius { get; }
        public double HaloRadius { get; }
        public IPen HaloPen { get; }

        private static Geometry Lines(Point center, double radius, params ReadOnlySpan<(double X, double Y)> points)
        {
            var geometry = new StreamGeometry();
            using var context = geometry.Open();
            context.BeginFigure(At(center, radius, points[0]), false);
            for (var index = 1; index < points.Length; index++)
            {
                context.LineTo(At(center, radius, points[index]));
            }

            context.EndFigure(false);
            return geometry;
        }

        private static Geometry Polygon(Point center, double radius, params ReadOnlySpan<(double X, double Y)> points)
        {
            var geometry = new StreamGeometry();
            using var context = geometry.Open();
            context.BeginFigure(At(center, radius, points[0]), true);
            for (var index = 1; index < points.Length; index++)
            {
                context.LineTo(At(center, radius, points[index]));
            }

            context.EndFigure(true);
            return geometry;
        }

        private static Geometry Octagon(Point center, double radius)
        {
            var geometry = new StreamGeometry();
            using var context = geometry.Open();
            for (var index = 0; index < 8; index++)
            {
                var angle = (22.5 + (45 * index)) * (Math.PI / 180);
                var point = center + new Vector(radius * Math.Cos(angle), radius * Math.Sin(angle));
                if (index == 0)
                {
                    context.BeginFigure(point, true);
                }
                else
                {
                    context.LineTo(point);
                }
            }

            context.EndFigure(true);
            return geometry;
        }

        private static Geometry Question(Point center, double radius)
        {
            var geometry = new StreamGeometry();
            using var context = geometry.Open();
            var hook = radius * 0.28;
            context.BeginFigure(At(center, radius, (-0.28, -0.22)), false);
            context.ArcTo(At(center, radius, (0.28, -0.22)), new Size(hook, hook), 0, false, SweepDirection.Clockwise);
            context.QuadraticBezierTo(At(center, radius, (0.28, 0.02)), At(center, radius, (0, 0.08)));
            context.LineTo(At(center, radius, (0, 0.2)));
            context.EndFigure(false);
            return geometry;
        }

        /// <summary>A tiny circle; the round mark pen turns it into a dot as wide as the mark's strokes.</summary>
        private static Geometry Dot(Point center, double radius, double x, double y)
        {
            var dot = radius * 0.02;
            var at = At(center, radius, (x, y));
            return new EllipseGeometry(new Rect(at.X - dot, at.Y - dot, dot * 2, dot * 2));
        }

        private static Geometry Combine(Geometry first, Geometry second) =>
            new GeometryGroup { Children = [first, second], FillRule = FillRule.NonZero };

        private static Point At(Point center, double radius, (double X, double Y) point) =>
            new(center.X + (point.X * radius), center.Y + (point.Y * radius));
    }
}
