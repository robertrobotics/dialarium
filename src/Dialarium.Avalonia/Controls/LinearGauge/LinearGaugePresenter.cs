using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Rendering;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Primitives;

/// <summary>Cached linear scale and independently animated value layers for replacement LinearGauge templates.</summary>
public sealed class LinearGaugePresenter : Panel
{
    /// <summary>Defines <see cref="Gauge"/>.</summary>
    public static readonly StyledProperty<LinearGauge?> GaugeProperty =
        AvaloniaProperty.Register<LinearGaugePresenter, LinearGauge?>(nameof(Gauge));

    private readonly LinearScaleLayer _scale = new();
    private readonly LinearValueLayer _value = new();
    private LinearGauge? _subscribedGauge;
    private bool _attached;
    private bool _dirty = true;
    private bool _snapAfterRebuild = true;
    private Size _size;
    private TopLevel? _topLevel;

    /// <summary>Creates independent scale and value drawing layers.</summary>
    public LinearGaugePresenter()
    {
        IsHitTestVisible = false;
        ClipToBounds = true;
        Children.Add(_scale);
        Children.Add(_value);
        _value.PropertyChanged += OnValueChanged;
    }

    /// <summary>Gets or sets the instrument supplying resolved styled configuration.</summary>
    public LinearGauge? Gauge { get => GetValue(GaugeProperty); set => SetValue(GaugeProperty, value); }

    internal int ScaleBuildCount => _scale.BuildCount;
    internal double VisualProgress => _value.Progress;
    internal Point Marker => _value.Marker;
    internal IReadOnlyList<Rect> LabelBounds => _scale.LabelBounds;
    internal Vector ScaleOffset => _scale.Offset;

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize) =>
        Gauge?.Orientation == Orientation.Vertical
            ? new Size(Math.Min(120, availableSize.Width), Math.Min(240, availableSize.Height))
            : new Size(Math.Min(320, availableSize.Width), Math.Min(90, availableSize.Height));

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        _scale.Arrange(new Rect(finalSize));
        _value.Arrange(new Rect(finalSize));
        if (_size != finalSize)
        {
            _size = finalSize;
            _dirty = true;
            _snapAfterRebuild = true;
        }

        Rebuild();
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
            _subscribedGauge = null;
        }
    }

    private void OnGaugeChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        var property = change.Property;
        if (property == LinearGauge.EffectiveValueBrushProperty || property == LinearGauge.NeedleBrushProperty)
        {
            _value.Configure(Gauge, _size);
            _value.InvalidateVisual();
        }
        else if (property == LinearGauge.ShowNeedleProperty)
        {
            _value.InvalidateVisual();
        }
        else if (property == LinearGauge.OrientationProperty)
        {
            InvalidateMeasure();
        }
        else if (property == LinearGauge.TrackBrushProperty || property == LinearGauge.TickBrushProperty
            || property == LinearGauge.NormalRangeBrushProperty || property == LinearGauge.WarningRangeBrushProperty
            || property == LinearGauge.CriticalRangeBrushProperty
            || property == LinearGauge.FontFamilyProperty || property == LinearGauge.FontWeightProperty
            || property == LinearGauge.FontStyleProperty || property == LinearGauge.FontStretchProperty)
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
            _scale.UpdateReading(_value.Progress, Gauge?.HasUsableReading == true);
        }
    }

    private void Rebuild()
    {
        if (!_dirty || !_attached)
        {
            return;
        }

        _dirty = false;
        _scale.Configure(Gauge, _size);
        _value.Configure(Gauge, _size);
        if (_snapAfterRebuild)
        {
            _snapAfterRebuild = false;
            UpdateReading(true);
        }
        else
        {
            _scale.UpdateReading(_value.Progress, Gauge?.HasUsableReading == true);
        }
    }

    private void UpdateReading(bool snap)
    {
        var gauge = Gauge;
        var progress = gauge?.EffectiveValue is { } value
            ? GaugeMath.Normalize(value, gauge.Minimum, gauge.Maximum) : 0;
        var animate = !snap && _attached && gauge?.IsAnimationEnabled == true && !gauge.ReducedMotion;
        if (animate && gauge is { IsCyclic: true, HasUsableReading: true })
        {
            // Choose the equivalent turn nearest the displayed position, including mid-transition retargets.
            progress += Math.Round(_value.Progress - progress);
        }

        _value.UpdateReading(progress, gauge?.HasUsableReading == true,
            animate,
            gauge?.AnimationDuration ?? TimeSpan.Zero, gauge?.AnimationEasing ?? GaugeAnimationEasing.Linear);
        _scale.UpdateReading(_value.Progress, gauge?.HasUsableReading == true);
    }
}
