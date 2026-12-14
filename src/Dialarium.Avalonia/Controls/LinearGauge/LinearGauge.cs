using Avalonia;
using Avalonia.Layout;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Controls;

/// <summary>
/// A lookless linear instrument with raw telemetry semantics. The default <see cref="LinearGaugeValueStyle.Rail"/>
/// presentation stays neutral while readings are normal, shows recent motion and a short-term prediction, and makes
/// warning and critical states salient through color, shape, and text together. Bars can grow from a signed
/// <see cref="Origin"/> or from the setpoint, and a moving scale turns the gauge into a tape.
/// </summary>
public class LinearGauge : InstrumentGaugeBase
{
    /// <summary>Defines <see cref="Orientation"/>.</summary>
    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<LinearGauge, Orientation>(nameof(Orientation), Orientation.Horizontal,
            validate: Enum.IsDefined, enableDataValidation: true);
    /// <summary>Defines <see cref="IsDirectionReversed"/>.</summary>
    public static readonly StyledProperty<bool> IsDirectionReversedProperty =
        AvaloniaProperty.Register<LinearGauge, bool>(nameof(IsDirectionReversed));
    /// <summary>Defines <see cref="MovementMode"/>.</summary>
    public static readonly StyledProperty<LinearGaugeMovementMode> MovementModeProperty =
        AvaloniaProperty.Register<LinearGauge, LinearGaugeMovementMode>(nameof(MovementMode),
            validate: Enum.IsDefined, enableDataValidation: true);
    /// <summary>Defines <see cref="PointerStyle"/>.</summary>
    public static readonly StyledProperty<LinearGaugePointerStyle> PointerStyleProperty =
        AvaloniaProperty.Register<LinearGauge, LinearGaugePointerStyle>(nameof(PointerStyle),
            validate: Enum.IsDefined, enableDataValidation: true);
    /// <summary>Defines <see cref="ValueStyle"/>.</summary>
    public static readonly StyledProperty<LinearGaugeValueStyle> ValueStyleProperty =
        AvaloniaProperty.Register<LinearGauge, LinearGaugeValueStyle>(nameof(ValueStyle),
            validate: Enum.IsDefined, enableDataValidation: true);
    /// <summary>Defines <see cref="Origin"/>.</summary>
    public static readonly StyledProperty<double> OriginProperty =
        AvaloniaProperty.Register<LinearGauge, double>(nameof(Origin), double.NaN,
            validate: value => !double.IsInfinity(value), enableDataValidation: true);
    /// <summary>Defines <see cref="IsSetpointAligned"/>.</summary>
    public static readonly StyledProperty<bool> IsSetpointAlignedProperty =
        AvaloniaProperty.Register<LinearGauge, bool>(nameof(IsSetpointAligned));
    /// <summary>Defines <see cref="IsCyclic"/>.</summary>
    public static readonly StyledProperty<bool> IsCyclicProperty =
        AvaloniaProperty.Register<LinearGauge, bool>(nameof(IsCyclic));

    /// <summary>Gets or sets the scale orientation. Horizontal increases rightward; vertical increases upward.</summary>
    public Orientation Orientation { get => GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }
    /// <summary>Gets or sets whether the minimum and maximum ends are exchanged.</summary>
    public bool IsDirectionReversed { get => GetValue(IsDirectionReversedProperty); set => SetValue(IsDirectionReversedProperty, value); }
    /// <summary>Gets or sets whether the pointer moves along the scale or the scale moves beneath a centered pointer.</summary>
    public LinearGaugeMovementMode MovementMode { get => GetValue(MovementModeProperty); set => SetValue(MovementModeProperty, value); }
    /// <summary>Gets or sets pointer shape. Auto uses Triangle in MovingPointer mode and Line in MovingScale mode.</summary>
    public LinearGaugePointerStyle PointerStyle { get => GetValue(PointerStyleProperty); set => SetValue(PointerStyleProperty, value); }
    /// <summary>Gets or sets wrapping into [Minimum, Maximum), for example 360 degrees back to zero. Value remains raw.</summary>
    public bool IsCyclic { get => GetValue(IsCyclicProperty); set => SetValue(IsCyclicProperty, value); }

    /// <summary>Gets or sets the measured-value presentation; the default is <see cref="LinearGaugeValueStyle.Rail"/>.</summary>
    public LinearGaugeValueStyle ValueStyle { get => GetValue(ValueStyleProperty); set => SetValue(ValueStyleProperty, value); }
    /// <summary>
    /// Gets or sets the value a bar grows from, such as zero on a port/starboard or charge/drive scale, or NaN to
    /// grow from the minimum (Bar) or to draw no bar (Rail). Values outside the scale are clamped for drawing.
    /// </summary>
    public double Origin { get => GetValue(OriginProperty); set => SetValue(OriginProperty, value); }
    /// <summary>
    /// Gets or sets whether the scale is shifted so that <see cref="InstrumentGaugeBase.Setpoint"/> sits at the middle
    /// of the track and the bar grows from the setpoint. In a bank of aligned gauges every on-target pointer lines up
    /// at the center, so a deviation stands out without reading numbers.
    /// </summary>
    public bool IsSetpointAligned { get => GetValue(IsSetpointAlignedProperty); set => SetValue(IsSetpointAlignedProperty, value); }

    /// <summary>Gets the scale progress a bar grows from, or null when no bar is drawn.</summary>
    internal double? BarOrigin
    {
        get
        {
            if (MovementMode == LinearGaugeMovementMode.MovingScale || !(Maximum > Minimum))
            {
                return null;
            }

            if (IsSetpointAligned && HasUsableSetpoint)
            {
                return GaugeMath.Normalize(Setpoint, Minimum, Maximum);
            }

            if (double.IsFinite(Origin))
            {
                return GaugeMath.Normalize(Math.Clamp(Origin, Minimum, Maximum), Minimum, Maximum);
            }

            if (ValueStyle == LinearGaugeValueStyle.Bar)
            {
                return 0;
            }

            // Rail draws the error from the setpoint, like the Halo dial, so the bar's length is the deviation.
            return HasUsableSetpoint ? GaugeMath.Normalize(Setpoint, Minimum, Maximum) : null;
        }
    }

    internal LinearGaugePointerStyle ResolvedPointerStyle => PointerStyle == LinearGaugePointerStyle.Auto
        ? MovementMode == LinearGaugeMovementMode.MovingScale ? LinearGaugePointerStyle.Line : LinearGaugePointerStyle.Triangle
        : PointerStyle;

    /// <inheritdoc />
    protected override bool UsesCalmColoring => ValueStyle == LinearGaugeValueStyle.Rail;

    /// <inheritdoc />
    protected override bool IsConfigurationValid() => base.IsConfigurationValid() && Enum.IsDefined(Orientation)
        && Enum.IsDefined(MovementMode) && Enum.IsDefined(PointerStyle) && Enum.IsDefined(ValueStyle)
        && !double.IsInfinity(Origin)
        && (!IsCyclic || double.IsFinite(Maximum - Minimum));

    /// <inheritdoc />
    protected override double GetPresentationValue(double value) =>
        IsCyclic ? GaugeMath.Wrap(value, Minimum, Maximum) : value;

    /// <inheritdoc />
    internal override double CyclePeriod => IsCyclic ? Maximum - Minimum : 0;

    internal override double ToScaleValue(double value) =>
        IsCyclic ? GaugeMath.Wrap(value, Minimum, Maximum) : base.ToScaleValue(value);

    /// <summary>Whether a predicted move spans at least 2% of the scale (clear of the pointer), measured the short way round on cyclic scales.</summary>
    internal override bool IsVisiblePredictionMove(double from, double to)
    {
        var delta = GaugeMath.Normalize(to, Minimum, Maximum) - GaugeMath.Normalize(from, Minimum, Maximum);
        if (IsCyclic)
        {
            delta = GaugeMath.Wrap(delta + 0.5, 0, 1) - 0.5;
        }

        return Math.Abs(delta) > 0.02;
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == OrientationProperty || change.Property == IsDirectionReversedProperty
            || change.Property == MovementModeProperty || change.Property == PointerStyleProperty || change.Property == IsCyclicProperty
            || change.Property == ValueStyleProperty || change.Property == OriginProperty || change.Property == IsSetpointAlignedProperty)
        {
            RefreshConfiguration();
        }
    }
}
