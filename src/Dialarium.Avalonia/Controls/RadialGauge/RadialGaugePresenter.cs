using Avalonia;
using Avalonia.Controls;
using Avalonia.Metadata;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Rendering;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Primitives;

/// <summary>Square-fitted cached dial layers and a native center slot for replacement RadialGauge templates.</summary>
public sealed class RadialGaugePresenter : Panel
{
    /// <summary>Defines <see cref="Gauge"/>.</summary>
    public static readonly StyledProperty<RadialGauge?> GaugeProperty =
        AvaloniaProperty.Register<RadialGaugePresenter, RadialGauge?>(nameof(Gauge));
    /// <summary>Defines <see cref="Readout"/>.</summary>
    public static readonly StyledProperty<Control?> ReadoutProperty =
        AvaloniaProperty.Register<RadialGaugePresenter, Control?>(nameof(Readout));

    private readonly RadialScaleLayer _scale = new();
    private readonly RadialSectorLayer _sector = new();
    private readonly RadialInsightLayer _insight = new();
    private readonly RadialValueLayer _value = new();
    private RadialGauge? _subscribedGauge;
    private bool _attached;
    private bool _dirty = true;
    private bool _snapAfterRebuild = true;
    private Size _size;
    private TopLevel? _topLevel;

    /// <summary>Creates the independent scale and value drawing layers.</summary>
    public RadialGaugePresenter()
    {
        IsHitTestVisible = false;
        Children.Add(_sector);
        Children.Add(_scale);
        Children.Add(_insight);
        Children.Add(_value);
        _value.PropertyChanged += OnValueChanged;
    }

    /// <summary>Gets or sets the instrument supplying already-resolved styled configuration.</summary>
    public RadialGauge? Gauge { get => GetValue(GaugeProperty); set => SetValue(GaugeProperty, value); }
    /// <summary>Gets or sets native content fitted into the center, normally the number and unit.</summary>
    [Content]
    public Control? Readout { get => GetValue(ReadoutProperty); set => SetValue(ReadoutProperty, value); }

    internal int ScaleBuildCount => _scale.BuildCount;
    internal double VisualProgress => _value.Progress;
    internal IReadOnlyList<Rect> LabelBounds => _scale.LabelBounds;
    internal RadialInsightLayer Insight => _insight;

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var width = Math.Min(240, availableSize.Width);
        var height = Math.Min(240, availableSize.Height);
        Readout?.Measure(new Size(Math.Min(width, height) * 0.52, double.PositiveInfinity));
        return new Size(width, height);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        _sector.Arrange(new Rect(finalSize));
        _scale.Arrange(new Rect(finalSize));
        _insight.Arrange(new Rect(finalSize));
        _value.Arrange(new Rect(finalSize));
        if (_size != finalSize)
        {
            _size = finalSize;
            _dirty = true;
            _snapAfterRebuild = true;
        }

        Rebuild();
        if (Readout is { } readout)
        {
            var width = Math.Min(finalSize.Width, finalSize.Height) * 0.52;
            readout.Measure(new Size(width, double.PositiveInfinity));
            var height = Math.Min(readout.DesiredSize.Height, finalSize.Height);
            var top = (finalSize.Height - height) / 2;
            if (Gauge is { ShowHistory: true } gauge)
            {
                // Keep the readout above the sparkline that occupies the gap under the dial.
                var (center, radius) = RadialScaleLayer.Layout(finalSize, gauge);
                var area = RadialInsightLayer.SparklineArea(gauge, center, radius);
                if (area.Height > 0)
                {
                    top = Math.Max(0, Math.Min(top, area.Top - height - 2));
                }
            }

            readout.Arrange(new Rect((finalSize.Width - width) / 2, top, width, height));
        }

        return finalSize;
    }

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _attached = true;
        _topLevel = TopLevel.GetTopLevel(this);
        if (_topLevel is not null)
        {
            _topLevel.ScalingChanged += OnScalingChanged;
        }

        Subscribe();
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _attached = false;
        if (_topLevel is not null)
        {
            _topLevel.ScalingChanged -= OnScalingChanged;
            _topLevel = null;
        }

        Unsubscribe();
        _scale.Clear();
        _value.Stop();
        _dirty = true;
        base.OnDetachedFromVisualTree(e);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == GaugeProperty)
        {
            Unsubscribe();
            Subscribe();
        }
        else if (change.Property == ReadoutProperty)
        {
            if (change.OldValue is Control previous)
            {
                Children.Remove(previous);
            }

            if (Readout is { } current)
            {
                Children.Insert(3, current);
            }

            InvalidateMeasure();
        }
    }

    private void Subscribe()
    {
        if (_attached && Gauge is { } gauge)
        {
            _subscribedGauge = gauge;
            gauge.ScaleChanged += InvalidateScale;
            gauge.ReadingChanged += UpdateReading;
            gauge.PropertyChanged += OnGaugeChanged;
            gauge.InsightChanged += _insight.InvalidateVisual;
        }

        InvalidateScale();
    }

    private void Unsubscribe()
    {
        if (_subscribedGauge is { } gauge)
        {
            gauge.ScaleChanged -= InvalidateScale;
            gauge.ReadingChanged -= UpdateReading;
            gauge.PropertyChanged -= OnGaugeChanged;
            gauge.InsightChanged -= _insight.InvalidateVisual;
            _subscribedGauge = null;
        }
    }

    private void OnGaugeChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        var property = change.Property;
        if (property == RadialGauge.EffectiveValueBrushProperty || property == RadialGauge.NeedleBrushProperty)
        {
            _value.Configure(Gauge, _size);
            _value.InvalidateVisual();
            _sector.Configure(Gauge, _size);
            _insight.InvalidateVisual();
        }
        else if (property == RadialGauge.ShowNeedleProperty)
        {
            _value.InvalidateVisual();
        }
        else if (property == RadialGauge.TrackBrushProperty || property == RadialGauge.TickBrushProperty
            || property == RadialGauge.NormalRangeBrushProperty || property == RadialGauge.WarningRangeBrushProperty
            || property == RadialGauge.CriticalRangeBrushProperty
            || property == RadialGauge.FontFamilyProperty || property == RadialGauge.FontWeightProperty
            || property == RadialGauge.FontStyleProperty || property == RadialGauge.FontStretchProperty
            || property == RadialGauge.ShowValueProperty || property == RadialGauge.ForegroundProperty
            || property == RadialGauge.BackgroundProperty)
        {
            _dirty = true;
            InvalidateArrange();
        }
    }

    private void InvalidateScale()
    {
        _dirty = true;
        _snapAfterRebuild = true;
        InvalidateArrange();
    }

    private void OnScalingChanged(object? sender, EventArgs e) => InvalidateScale();

    private void OnValueChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == GaugeValueLayer.ProgressProperty)
        {
            _sector.UpdateReading(_value.Progress, Gauge?.HasUsableReading == true);
            _insight.UpdateReading(_value.Progress, Gauge?.HasUsableReading == true);
        }
    }

    private void Rebuild()
    {
        if (!_dirty || !_attached)
        {
            return;
        }

        _dirty = false;
        _sector.Configure(Gauge, _size);
        _scale.Configure(Gauge, _size);
        _insight.Configure(Gauge, _size);
        _value.Configure(Gauge, _size);
        if (_snapAfterRebuild)
        {
            _snapAfterRebuild = false;
            UpdateReading(true);
        }
    }

    private void UpdateReading(bool snap)
    {
        var gauge = Gauge;
        var progress = gauge?.EffectiveValue is { } value
            ? GaugeMath.Normalize(value, gauge.Minimum, gauge.Maximum) : 0;
        _value.UpdateReading(progress, gauge?.HasUsableReading == true,
            !snap && _attached && gauge?.IsAnimationEnabled == true && !gauge.ReducedMotion,
            gauge?.AnimationDuration ?? TimeSpan.Zero, gauge?.AnimationEasing ?? GaugeAnimationEasing.Linear);
        _sector.UpdateReading(_value.Progress, gauge?.HasUsableReading == true);
        _insight.UpdateReading(_value.Progress, gauge?.HasUsableReading == true);
    }
}
