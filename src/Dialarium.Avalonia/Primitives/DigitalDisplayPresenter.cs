using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Media.TextFormatting;
using Dialarium.Avalonia.Controls;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Primitives;

/// <summary>
/// Draws a <see cref="DigitalDisplay"/>'s context for replacement templates: a sparkline of recent history that ends
/// at "now" and continues as a dashed projection into a gutter on the right, with warning and critical limits and the
/// setpoint as horizontal references, and, while <see cref="DigitalDisplay.ShowScale"/> is on, a scale strip with threshold bands,
/// the setpoint, the motion trail, and a position marker. The sparkline zooms to the recorded values so small moves
/// stay visible; the strip shows where the reading sits on the whole scale.
/// </summary>
public sealed class DigitalDisplayPresenter : Control
{
    /// <summary>Defines <see cref="Display"/>.</summary>
    public static readonly StyledProperty<DigitalDisplay?> DisplayProperty =
        AvaloniaProperty.Register<DigitalDisplayPresenter, DigitalDisplay?>(nameof(Display));
    /// <summary>Defines <see cref="ShowSparkline"/>.</summary>
    public static readonly StyledProperty<bool> ShowSparklineProperty =
        AvaloniaProperty.Register<DigitalDisplayPresenter, bool>(nameof(ShowSparkline), true);
    /// <summary>Defines <see cref="ShowScaleStrip"/>.</summary>
    public static readonly StyledProperty<bool> ShowScaleStripProperty =
        AvaloniaProperty.Register<DigitalDisplayPresenter, bool>(nameof(ShowScaleStrip), true);
    /// <summary>Defines <see cref="ShowDetails"/>.</summary>
    public static readonly StyledProperty<bool> ShowDetailsProperty =
        AvaloniaProperty.Register<DigitalDisplayPresenter, bool>(nameof(ShowDetails), true);
    /// <summary>Defines <see cref="SparklineHeight"/>.</summary>
    public static readonly StyledProperty<double> SparklineHeightProperty =
        AvaloniaProperty.Register<DigitalDisplayPresenter, double>(nameof(SparklineHeight), 44,
            validate: value => double.IsFinite(value) && value is >= 8 and <= 512);

    private const double StripHeight = 16;
    private const double Gap = 8;
    private const double MarkerWidth = 3;
    private DigitalDisplay? _subscribed;
    private bool _attached;

    static DigitalDisplayPresenter()
    {
        AffectsMeasure<DigitalDisplayPresenter>(ShowSparklineProperty, ShowScaleStripProperty, SparklineHeightProperty);
        AffectsRender<DigitalDisplayPresenter>(ShowDetailsProperty);
    }

    /// <summary>Creates a noninteractive presenter.</summary>
    public DigitalDisplayPresenter()
    {
        IsHitTestVisible = false;
        ClipToBounds = true;
    }

    /// <summary>Gets or sets the display supplying the reading, history, and resolved styled configuration.</summary>
    public DigitalDisplay? Display { get => GetValue(DisplayProperty); set => SetValue(DisplayProperty, value); }
    /// <summary>Gets or sets whether the sparkline is drawn while the display records history.</summary>
    public bool ShowSparkline { get => GetValue(ShowSparklineProperty); set => SetValue(ShowSparklineProperty, value); }
    /// <summary>Gets or sets whether the scale strip is drawn while the display shows a scale.</summary>
    public bool ShowScaleStrip { get => GetValue(ShowScaleStripProperty); set => SetValue(ShowScaleStripProperty, value); }
    /// <summary>
    /// Gets or sets whether the sparkline labels its extremes and extends into the prediction, and the scale strip
    /// labels its ends. Compact rows turn the details off and keep the trace, limits, and setpoint.
    /// </summary>
    public bool ShowDetails { get => GetValue(ShowDetailsProperty); set => SetValue(ShowDetailsProperty, value); }
    /// <summary>Gets or sets the sparkline's preferred height in DIPs, from 8 to 512.</summary>
    public double SparklineHeight { get => GetValue(SparklineHeightProperty); set => SetValue(SparklineHeightProperty, value); }

    /// <summary>Gets the sparkline rectangle drawn by the last render, or an empty rectangle.</summary>
    internal Rect SparklineBounds { get; private set; }
    /// <summary>Gets the scale strip's track drawn by the last render, or an empty rectangle.</summary>
    internal Rect StripBounds { get; private set; }
    /// <summary>Gets the number of vertices in the last sparkline trace.</summary>
    internal int TraceVertexCount { get; private set; }
    /// <summary>Gets the newest plotted sample's position, or null.</summary>
    internal Point? LatestPoint { get; private set; }
    /// <summary>Gets the end of the drawn prediction, or null.</summary>
    internal Point? PredictionPoint { get; private set; }
    /// <summary>Gets whether the last prediction left the view and was drawn to its edge with a chevron.</summary>
    internal bool PredictionIsClipped { get; private set; }
    /// <summary>Gets the number of warning or critical limits drawn across the sparkline.</summary>
    internal int LimitCount { get; private set; }
    /// <summary>Gets the horizontal position of "now", left of the prediction gutter, or null when no gutter is drawn.</summary>
    internal double? NowX { get; private set; }
    /// <summary>Gets the number of extreme labels drawn on the sparkline.</summary>
    internal int LabelCount { get; private set; }
    /// <summary>Gets the strip marker's horizontal center, or null when no marker is drawn.</summary>
    internal double? MarkerX { get; private set; }
    /// <summary>Gets whether the strip marker was hollow because the reading is outside the scale.</summary>
    internal bool MarkerIsHollow { get; private set; }

    private bool HasSparkline => ShowSparkline && Display is { ShowHistory: true };
    private bool HasStrip => ShowScaleStrip && Display is { ShowScale: true };

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var height = (HasSparkline ? SparklineHeight : 0) + (HasStrip ? StripHeight : 0)
            + (HasSparkline && HasStrip ? Gap : 0);
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : 200;
        return new Size(height > 0 ? Math.Min(width, 200) : 0, Math.Min(height, availableSize.Height));
    }

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _attached = true;
        Subscribe();
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _attached = false;
        Unsubscribe();
        base.OnDetachedFromVisualTree(e);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == DisplayProperty)
        {
            Unsubscribe();
            Subscribe();
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    private void Subscribe()
    {
        if (_attached && Display is { } display)
        {
            _subscribed = display;
            display.ScaleChanged += InvalidateVisual;
            display.InsightChanged += InvalidateVisual;
            display.PropertyChanged += OnDisplayChanged;
        }
    }

    private void Unsubscribe()
    {
        if (_subscribed is { } display)
        {
            display.ScaleChanged -= InvalidateVisual;
            display.InsightChanged -= InvalidateVisual;
            display.PropertyChanged -= OnDisplayChanged;
            _subscribed = null;
        }
    }

    private void OnDisplayChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        var property = change.Property;
        if (property == DigitalDisplay.ShowHistoryProperty || property == DigitalDisplay.ShowScaleProperty)
        {
            InvalidateMeasure();
            InvalidateVisual();
        }
        else if (property == DigitalDisplay.EffectiveValueBrushProperty || property == DigitalDisplay.AlertBrushProperty
            || property == DigitalDisplay.ValueBrushProperty || property == DigitalDisplay.TrackBrushProperty
            || property == DigitalDisplay.TickBrushProperty || property == DigitalDisplay.NeedleBrushProperty
            || property == DigitalDisplay.BackgroundProperty || property == DigitalDisplay.NormalRangeBrushProperty
            || property == DigitalDisplay.WarningRangeBrushProperty || property == DigitalDisplay.CriticalRangeBrushProperty
            || property == DigitalDisplay.FontFamilyProperty || property == DigitalDisplay.TickFontSizeProperty
            || property == DigitalDisplay.ShowNeedleProperty || property == DigitalDisplay.ShowTickLabelsProperty)
        {
            InvalidateVisual();
        }
    }

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        SparklineBounds = default;
        StripBounds = default;
        TraceVertexCount = 0;
        LatestPoint = null;
        PredictionPoint = null;
        PredictionIsClipped = false;
        LimitCount = 0;
        LabelCount = 0;
        NowX = null;
        MarkerX = null;
        MarkerIsHollow = false;
        if (Display is not { ConfigurationError: null } display || Bounds.Width <= 0 || Bounds.Height <= 0)
        {
            return;
        }

        var size = Bounds.Size;
        var stripTop = size.Height;
        if (HasStrip)
        {
            stripTop = size.Height - StripHeight;
            DrawStrip(context, display, new Rect(0, stripTop, size.Width, StripHeight));
        }

        if (HasSparkline)
        {
            var bottom = HasStrip ? Math.Max(0, stripTop - Gap) : size.Height;
            if (bottom >= 8)
            {
                DrawSparkline(context, display, new Rect(0, 0, size.Width, bottom));
            }
        }
    }

    private void DrawSparkline(DrawingContext context, DigitalDisplay display, Rect area)
    {
        SparklineBounds = area;
        var history = display.History;
        if (history.Count == 0)
        {
            return;
        }

        var first = history.FirstIndexWithin(display.HistoryDuration);
        var latestTicks = history.LatestTicks;
        var usable = display.HasUsableReading;
        // A stale trace is history the host no longer vouches for, so it is drawn as context, not as the reading.
        var current = usable && display.Quality != MeasurementQuality.Stale;
        var predicted = current && ShowDetails && display.HasPrediction && display.PredictedValue is { } p ? p : (double?)null;
        // Until the buffer covers the whole window, the trace spans the samples recorded so far.
        var startTicks = Math.Max(history[first].Ticks, latestTicks - display.HistoryDuration.Ticks);

        var low = double.PositiveInfinity;
        var high = double.NegativeInfinity;
        for (var index = first; index < history.Count; index++)
        {
            var value = history[index].Value;
            low = Math.Min(low, value);
            high = Math.Max(high, value);
        }

        var sampleLow = low;
        var sampleHigh = high;
        // A flat history still needs a visible band around it; use a few display steps or a sliver of the magnitude.
        var minimumSpan = Math.Max(display.DisplayResolution * 4, Math.Max(Math.Abs(high), Math.Abs(low)) * 1e-6);
        if (high - low < minimumSpan)
        {
            var middle = (high + low) / 2;
            low = middle - (minimumSpan / 2);
            high = middle + (minimumSpan / 2);
        }

        // The prediction and setpoint may widen the view by at most one history span each way, so a fast projection
        // or a distant setpoint cannot flatten the trace; beyond that the projection is clipped with a chevron.
        var reach = high - low;
        var hasSetpoint = display.HasSetpoint && double.IsFinite(display.Setpoint)
            && display.Setpoint >= low - reach && display.Setpoint <= high + reach;
        var viewLow = low - reach;
        var viewHigh = high + reach;
        if (predicted is { } ahead)
        {
            low = Math.Max(viewLow, Math.Min(low, ahead));
            high = Math.Min(viewHigh, Math.Max(high, ahead));
        }

        if (hasSetpoint)
        {
            low = Math.Min(low, display.Setpoint);
            high = Math.Max(high, display.Setpoint);
        }

        var pad = (high - low) * 0.14;
        low -= pad;
        high += pad;
        // Keep the newest sample's dot and the prediction ring inside the presenter.
        var inset = ShowDetails ? 5 : 4;
        var plot = new Rect(area.X, area.Y + inset, Math.Max(1, area.Width - inset), Math.Max(1, area.Height - (2 * inset)));
        // The prediction gets a fixed gutter right of "now", reserved while prediction is on so the trace never jumps.
        var gutter = ShowDetails && display.ShowPrediction && display.PredictionHorizon > TimeSpan.Zero
            ? Math.Min(plot.Width * 0.16, 44) : 0;
        var now = plot.Right - gutter;
        double X(long ticks) => latestTicks > startTicks
            ? plot.X + ((now - plot.X) * (ticks - startTicks) / (latestTicks - startTicks))
            : now;
        double Y(double value) => plot.Bottom - (plot.Height * (value - low) / (high - low));

        var accent = display.AlertBrush ?? display.ValueBrush ?? display.Foreground;
        var neutral = display.TickBrush ?? display.Foreground;
        DrawLimits(context, display, plot, low, high, Y);
        if (gutter > 0)
        {
            NowX = now;
            using (context.PushOpacity(0.35))
            {
                context.DrawLine(new Pen(neutral, 1, new ImmutableDashStyle([1, 3], 0)), new Point(now, plot.Y), new Point(now, plot.Bottom));
            }
        }

        if (hasSetpoint)
        {
            var y = Y(display.Setpoint);
            if (display.SetpointTolerance > 0)
            {
                var band = new Rect(plot.X, Y(display.Setpoint + display.SetpointTolerance), plot.Width,
                    Math.Max(0, Y(display.Setpoint - display.SetpointTolerance) - Y(display.Setpoint + display.SetpointTolerance)));
                using (context.PushOpacity(0.08))
                {
                    context.DrawRectangle(neutral, null, band.Intersect(plot));
                }
            }

            var setpointPen = new Pen(neutral, 1, new ImmutableDashStyle([3, 3], 0));
            using (context.PushOpacity(0.7))
            {
                context.DrawLine(setpointPen, new Point(plot.X, y), new Point(plot.Right, y));
            }
        }

        var trace = BuildTrace(display, first, plot, X, Y, out var latest);
        LatestPoint = latest;
        var traceBrush = current ? accent : neutral;
        if (trace is not null && TraceVertexCount > 1)
        {
            var area2 = BuildArea(display, first, plot, X, Y);
            if (area2 is not null && traceBrush is ISolidColorBrush { Color: var color })
            {
                var fill = new LinearGradientBrush
                {
                    StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                    EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
                    GradientStops =
                    {
                        new GradientStop(Color.FromArgb((byte)(color.A * 0.26), color.R, color.G, color.B), 0),
                        new GradientStop(Color.FromArgb(0, color.R, color.G, color.B), 1),
                    },
                };
                context.DrawGeometry(fill, null, area2);
            }

            using (context.PushOpacity(current ? 1 : 0.5))
            {
                context.DrawGeometry(null, new Pen(traceBrush, 1.5, lineJoin: PenLineJoin.Round, lineCap: PenLineCap.Round), trace);
            }
        }

        if (predicted is { } target && latest is { } from)
        {
            var clipped = target < low || target > high;
            var to = new Point(plot.Right, Y(Math.Clamp(target, low, high)));
            PredictionPoint = to;
            PredictionIsClipped = clipped;
            using (context.PushOpacity(0.75))
            {
                context.DrawLine(new Pen(accent, 1.5, new ImmutableDashStyle([2, 2.5], 0), PenLineCap.Round), from, to);
                if (clipped)
                {
                    // The projection leaves the view: point the way instead of marking a value it does not reach.
                    var direction = target > high ? -1 : 1;
                    var chevron = new StreamGeometry();
                    using (var path = chevron.Open())
                    {
                        path.BeginFigure(to + new Vector(-4, 4 * -direction), false);
                        path.LineTo(to);
                        path.LineTo(to + new Vector(4, 4 * -direction));
                        path.EndFigure(false);
                    }

                    context.DrawGeometry(null, new Pen(accent, 1.5, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), chevron);
                }
                else
                {
                    context.DrawEllipse(display.Background, new Pen(accent, 1.25), to, 3, 3);
                }
            }
        }

        if (latest is { } point)
        {
            context.DrawEllipse(display.Background, null, point, 4.5, 4.5);
            using (context.PushOpacity(current ? 1 : 0.5))
            {
                context.DrawEllipse(traceBrush, null, point, 3, 3);
            }
        }

        if (ShowDetails && sampleHigh > sampleLow && area.Height >= 32)
        {
            var culture = display.Culture ?? System.Globalization.CultureInfo.CurrentCulture;
            var top = DrawLabel(context, display, sampleHigh.ToString(display.FormatString, culture), Y(sampleHigh), above: true, null);
            DrawLabel(context, display, sampleLow.ToString(display.FormatString, culture), Y(sampleLow), above: false, top);
        }
    }

    private void DrawLimits(DrawingContext context, DigitalDisplay display, Rect plot, double low, double high, Func<double, double> y)
    {
        // Adjacent warning and critical ranges share an edge; draw each edge once, in its most severe range's brush.
        var edges = new SortedDictionary<double, GaugeRange>();
        foreach (var range in display.ConfiguredRanges)
        {
            if (range.Severity == ThresholdSeverity.Normal || !(range.To > range.From) || range.To <= low || range.From >= high)
            {
                continue;
            }

            var top = y(Math.Min(high, range.To));
            var bottom = y(Math.Max(low, range.From));
            using (context.PushOpacity(range.Severity == ThresholdSeverity.Critical ? 0.14 : 0.10))
            {
                context.DrawRectangle(display.ResolveRangeBrush(range), null, new Rect(plot.X, top, plot.Width, Math.Max(0, bottom - top)));
            }

            foreach (var edge in new[] { range.From, range.To })
            {
                if (edge > low && edge < high && (!edges.TryGetValue(edge, out var existing) || range.Severity > existing.Severity))
                {
                    edges[edge] = range;
                }
            }
        }

        using (context.PushOpacity(0.8))
        {
            foreach (var (edge, range) in edges)
            {
                var level = y(edge);
                context.DrawLine(new Pen(display.ResolveRangeBrush(range), 1, new ImmutableDashStyle([5, 3], 0)),
                    new Point(plot.X, level), new Point(plot.Right, level));
            }
        }

        LimitCount = edges.Count;
    }

    /// <summary>
    /// Builds the trace, reducing it to the first, lowest, highest, and last sample of each pixel column so a full
    /// buffer costs a few vertices per pixel and no spike is lost.
    /// </summary>
    private StreamGeometry? BuildTrace(DigitalDisplay display, int first, Rect plot, Func<long, double> x,
        Func<double, double> y, out Point? latest)
    {
        latest = null;
        var history = display.History;
        if (history.Count - first < 1)
        {
            return null;
        }

        var geometry = new StreamGeometry();
        var count = 0;
        using (var path = geometry.Open())
        {
            foreach (var vertex in Reduce(display, first, x))
            {
                var point = new Point(Math.Max(plot.X, vertex.X), y(vertex.Value));
                if (count == 0)
                {
                    path.BeginFigure(point, false);
                }
                else
                {
                    path.LineTo(point);
                }

                latest = point;
                count++;
            }

            if (count > 0)
            {
                path.EndFigure(false);
            }
        }

        TraceVertexCount = count;
        return count > 0 ? geometry : null;
    }

    private static StreamGeometry? BuildArea(DigitalDisplay display, int first, Rect plot, Func<long, double> x, Func<double, double> y)
    {
        var geometry = new StreamGeometry();
        var started = false;
        var lastX = plot.X;
        using (var path = geometry.Open())
        {
            foreach (var vertex in Reduce(display, first, x))
            {
                var vx = Math.Max(plot.X, vertex.X);
                if (!started)
                {
                    path.BeginFigure(new Point(vx, plot.Bottom), true);
                    started = true;
                }

                path.LineTo(new Point(vx, y(vertex.Value)));
                lastX = vx;
            }

            if (started)
            {
                path.LineTo(new Point(lastX, plot.Bottom));
                path.EndFigure(true);
            }
        }

        return started ? geometry : null;
    }

    private static IEnumerable<(double X, double Value)> Reduce(DigitalDisplay display, int first, Func<long, double> x)
    {
        var history = display.History;
        var column = int.MinValue;
        double firstValue = 0, lowValue = 0, highValue = 0, lastValue = 0;
        int lowOrder = 0, highOrder = 0, order = 0;
        double columnX = 0;
        for (var index = first; index < history.Count; index++)
        {
            var (ticks, value) = history[index];
            var px = x(ticks);
            var bucket = (int)Math.Floor(px);
            if (bucket != column)
            {
                if (column != int.MinValue)
                {
                    foreach (var vertex in Emit(columnX, firstValue, lowValue, lowOrder, highValue, highOrder, lastValue, order))
                    {
                        yield return vertex;
                    }
                }

                column = bucket;
                columnX = px;
                firstValue = lowValue = highValue = lastValue = value;
                lowOrder = highOrder = order = 0;
                continue;
            }

            order++;
            lastValue = value;
            if (value < lowValue)
            {
                lowValue = value;
                lowOrder = order;
            }

            if (value > highValue)
            {
                highValue = value;
                highOrder = order;
            }

            columnX = px;
        }

        if (column != int.MinValue)
        {
            foreach (var vertex in Emit(columnX, firstValue, lowValue, lowOrder, highValue, highOrder, lastValue, order))
            {
                yield return vertex;
            }
        }
    }

    private static IEnumerable<(double X, double Value)> Emit(double x, double first, double low, int lowOrder,
        double high, int highOrder, double last, int count)
    {
        yield return (x, first);
        if (count == 0)
        {
            yield break;
        }

        // Keep the extremes in time order so the trace does not draw a spike backwards.
        if (lowOrder <= highOrder)
        {
            if (lowOrder > 0)
            {
                yield return (x, low);
            }

            if (highOrder > 0 && highOrder < count)
            {
                yield return (x, high);
            }
        }
        else
        {
            if (highOrder > 0)
            {
                yield return (x, high);
            }

            if (lowOrder > 0 && lowOrder < count)
            {
                yield return (x, low);
            }
        }

        yield return (x, last);
    }

    private void DrawStrip(DrawingContext context, DigitalDisplay display, Rect row)
    {
        var labels = ShowDetails && display.ShowTickLabels && display.TickLabels.Length > 1;
        TextLayout? minimum = null;
        TextLayout? maximum = null;
        try
        {
            var left = row.X;
            var right = row.Right;
            if (labels)
            {
                minimum = CreateText(display, display.TickLabels[0]);
                maximum = CreateText(display, display.TickLabels[^1]);
                left += minimum.Width + 6;
                right -= maximum.Width + 6;
            }

            if (right - left < 24)
            {
                return;
            }

            var thickness = Math.Clamp(display.TrackThickness, 2, 8);
            var center = row.Center.Y;
            var track = new Rect(left, center - (thickness / 2), right - left, thickness);
            StripBounds = track;
            context.DrawRectangle(display.TrackBrush, null, track, thickness / 2, thickness / 2);
            double X(double progress) => track.X + (track.Width * progress);

            var bandThickness = Math.Clamp(display.RangeThickness, 1, thickness);
            foreach (var band in display.Bands)
            {
                if (band.Range.Severity == ThresholdSeverity.Normal)
                {
                    continue;
                }

                var rect = new Rect(X(band.From), track.Bottom - bandThickness, Math.Max(1, X(band.To) - X(band.From)), bandThickness);
                context.DrawRectangle(display.ResolveRangeBrush(band.Range), null, rect);
            }

            if (display.HasUsableSetpoint)
            {
                var x = X(GaugeMath.Normalize(display.Setpoint, display.Minimum, display.Maximum));
                var tick = new StreamGeometry();
                using (var path = tick.Open())
                {
                    path.BeginFigure(new Point(x - 3.5, track.Y - 6), true);
                    path.LineTo(new Point(x + 3.5, track.Y - 6));
                    path.LineTo(new Point(x, track.Y - 1.5));
                    path.EndFigure(true);
                }

                context.DrawGeometry(display.TickBrush, null, tick);
            }

            if (display.HasUsableReading && display.EffectiveValue is { } value)
            {
                var progress = GaugeMath.Normalize(value, display.Minimum, display.Maximum);
                var markerBrush = display.EffectiveValueBrush ?? display.Foreground;
                var history = display.History;
                if (display.ShowTrail && display.TrailDuration > TimeSpan.Zero && history.Count > 1)
                {
                    var start = GaugeMath.Normalize(history[history.FirstIndexWithin(display.TrailDuration)].Value,
                        display.Minimum, display.Maximum);
                    if (Math.Abs(start - progress) * track.Width > 2)
                    {
                        var trail = new Rect(Math.Min(X(start), X(progress)), track.Y, Math.Abs(X(progress) - X(start)), thickness);
                        using (context.PushOpacity(0.45))
                        {
                            context.DrawRectangle(display.ValueBrush, null, trail, thickness / 2, thickness / 2);
                        }
                    }
                }

                if (display.ShowNeedle)
                {
                    var x = X(progress);
                    MarkerX = x;
                    var marker = new Rect(x - (MarkerWidth / 2), center - (thickness / 2) - 4, MarkerWidth, thickness + 8);
                    var hollow = display.ReadingState is ReadingState.AboveRange or ReadingState.BelowRange;
                    MarkerIsHollow = hollow;
                    context.DrawRectangle(display.Background, null, marker.Inflate(1.5), 2.5, 2.5);
                    context.DrawRectangle(hollow ? display.Background : markerBrush, hollow ? new Pen(markerBrush, 1.25) : null,
                        marker, 1.5, 1.5);
                }
            }

            if (minimum is not null && maximum is not null)
            {
                minimum.Draw(context, new Point(row.X, center - (minimum.Height / 2)));
                maximum.Draw(context, new Point(row.Right - maximum.Width, center - (maximum.Height / 2)));
            }
        }
        finally
        {
            minimum?.Dispose();
            maximum?.Dispose();
        }
    }

    /// <summary>Draws an extreme's value at the left edge beside its level; skips it when it would collide with <paramref name="avoid"/>.</summary>
    private Rect DrawLabel(DrawingContext context, DigitalDisplay display, string text, double level, bool above, Rect? avoid)
    {
        using var layout = CreateText(display, text);
        var y = Math.Clamp(above ? level - layout.Height + 1 : level - 1, 0, Math.Max(0, Bounds.Height - layout.Height));
        var box = new Rect(0, y, layout.Width + 4, layout.Height);
        if (avoid is { } other && other.Intersects(box))
        {
            return default;
        }

        using (context.PushOpacity(0.85))
        {
            context.DrawRectangle(display.Background, null, box, 2, 2);
        }

        layout.Draw(context, new Point(2, y));
        LabelCount++;
        return box;
    }

    private static TextLayout CreateText(DigitalDisplay display, string text) =>
        new(text, new Typeface(display.FontFamily), Math.Max(9, display.TickFontSize - 2), display.TickBrush ?? display.Foreground,
            fontFeatures: TabularFigures);

    internal static FontFeatureCollection TabularFigures { get; } = [new FontFeature { Tag = "tnum", Value = 1 }];
}
