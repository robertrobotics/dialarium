using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Media;
using Dialarium.Avalonia.Controls;

namespace Dialarium.Avalonia.Rendering;

internal sealed class RadialValueLayer : Control
{
    internal static readonly StyledProperty<double> ProgressProperty =
        AvaloniaProperty.Register<RadialValueLayer, double>(nameof(Progress));
    private readonly ArcSegment _first = new();
    private readonly ArcSegment _second = new();
    private readonly PathFigure _figure;
    private readonly PathGeometry _arc;
    private RadialGauge? _gauge;
    private Point _center;
    private Point _needleStart;
    private Point _needleEnd;
    private Point _marker;
    private double _radius;
    private Pen? _valuePen;
    private Pen? _needlePen;
    private bool _visible;
    private DoubleTransition? _transition;
    private GaugeAnimationEasing? _transitionEasing;

    public RadialValueLayer()
    {
        _figure = new PathFigure { IsFilled = false, IsClosed = false, Segments = new PathSegments { _first, _second } };
        _arc = new PathGeometry { Figures = new PathFigures { _figure } };
    }

    internal double Progress => GetValue(ProgressProperty);
    internal (Point Start, Point End) Needle => (_needleStart, _needleEnd);

    public void Configure(RadialGauge? gauge, Size size)
    {
        if (gauge?.ConfigurationError is not null)
        {
            gauge = null;
        }

        _gauge = gauge;
        (_center, _radius) = RadialScaleLayer.Layout(size, gauge?.TrackThickness ?? 0);
        _valuePen = new Pen(gauge?.EffectiveValueBrush, gauge?.TrackThickness ?? 0, lineCap: PenLineCap.Round);
        _needlePen = new Pen(gauge?.NeedleBrush, gauge?.NeedleThickness ?? 0, lineCap: PenLineCap.Round);
        UpdateGeometry();
    }

    public void UpdateReading(double progress, bool visible, bool animate, TimeSpan duration, GaugeAnimationEasing easing)
    {
        if (!animate || !_visible || !visible || duration == TimeSpan.Zero)
        {
            Stop();
        }
        else
        {
            if (_transition is null || _transition.Duration != duration)
            {
                _transition = new DoubleTransition { Property = ProgressProperty, Duration = duration };
                _transitionEasing = null;
                Transitions = new Transitions { _transition };
            }

            if (_transitionEasing != easing)
            {
                _transition.Easing = easing switch
                {
                    GaugeAnimationEasing.Linear => new LinearEasing(),
                    GaugeAnimationEasing.EaseOut => new CubicEaseOut(),
                    _ => throw new ArgumentOutOfRangeException(nameof(easing), easing, "Unknown gauge animation easing."),
                };
                _transitionEasing = easing;
            }
        }

        _visible = visible;
        // Retarget the base value, not the current animation-priority value.
        SetValue(ProgressProperty, progress);
        InvalidateVisual();
    }

    public void Stop()
    {
        Transitions = null;
        _transition = null;
        _transitionEasing = null;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ProgressProperty)
        {
            UpdateGeometry();
            InvalidateVisual();
        }
    }

    private void UpdateGeometry()
    {
        if (_gauge is not { } gauge)
        {
            return;
        }

        var start = gauge.StartAngle % 360;
        var sweep = gauge.SweepAngle * Progress;
        var direction = sweep >= 0 ? SweepDirection.Clockwise : SweepDirection.CounterClockwise;
        _figure.StartPoint = RadialGeometry.PointAt(_center, _radius, start);
        _first.Point = RadialGeometry.PointAt(_center, _radius, start + (sweep / 2));
        _second.Point = RadialGeometry.PointAt(_center, _radius, start + sweep);
        _first.Size = _second.Size = new Size(_radius, _radius);
        _first.SweepDirection = _second.SweepDirection = direction;
        var needleRadius = Math.Max(0, _radius - gauge.TrackThickness - gauge.RangeThickness - 5);
        var innerRadius = Math.Min(_radius * 0.62, needleRadius * 0.72);
        _needleStart = RadialGeometry.PointAt(_center, innerRadius, start + sweep);
        _needleEnd = RadialGeometry.PointAt(_center, needleRadius, start + sweep);
        _marker = RadialGeometry.PointAt(_center, _radius, start + sweep);
    }

    public override void Render(DrawingContext context)
    {
        if (!_visible || _radius <= 0 || _gauge is not { } gauge)
        {
            return;
        }

        if (Progress > 0)
        {
            context.DrawGeometry(null, _valuePen, _arc);
        }

        if (gauge.ShowNeedle)
        {
            context.DrawLine(_needlePen!, _needleStart, _needleEnd);
        }

        context.DrawEllipse(gauge.EffectiveValueBrush, null, _marker, Math.Max(2, gauge.TrackThickness * 0.65), Math.Max(2, gauge.TrackThickness * 0.65));
    }
}
