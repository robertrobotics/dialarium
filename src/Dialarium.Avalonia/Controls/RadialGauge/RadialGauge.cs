using Avalonia;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Controls;

/// <summary>
/// A lookless circular instrument with raw telemetry semantics. The default <see cref="RadialGaugeValueStyle.Halo"/>
/// presentation stays neutral while readings are normal, shows recent motion and a short-term prediction, and makes
/// warning and critical states salient through color, shape, and text together.
/// </summary>
public class RadialGauge : InstrumentGaugeBase
{
    /// <summary>Defines <see cref="StartAngle"/>.</summary>
    public static readonly StyledProperty<double> StartAngleProperty =
        AvaloniaProperty.Register<RadialGauge, double>(nameof(StartAngle), 225, validate: double.IsFinite, enableDataValidation: true);
    /// <summary>Defines <see cref="SweepAngle"/>.</summary>
    public static readonly StyledProperty<double> SweepAngleProperty =
        AvaloniaProperty.Register<RadialGauge, double>(nameof(SweepAngle), 270,
            validate: value => double.IsFinite(value) && value != 0 && Math.Abs(value) <= 360, enableDataValidation: true);
    /// <summary>Defines <see cref="ValueStyle"/>.</summary>
    public static readonly StyledProperty<RadialGaugeValueStyle> ValueStyleProperty =
        AvaloniaProperty.Register<RadialGauge, RadialGaugeValueStyle>(nameof(ValueStyle), RadialGaugeValueStyle.Halo,
            validate: Enum.IsDefined, enableDataValidation: true);
    /// <summary>Defines <see cref="IsSetpointAligned"/>.</summary>
    public static readonly StyledProperty<bool> IsSetpointAlignedProperty =
        AvaloniaProperty.Register<RadialGauge, bool>(nameof(IsSetpointAligned));

    /// <summary>Gets or sets the start in degrees; zero is twelve o'clock and positive is clockwise.</summary>
    public double StartAngle { get => GetValue(StartAngleProperty); set => SetValue(StartAngleProperty, value); }
    /// <summary>Gets or sets a signed, nonzero sweep of at most 360 degrees.</summary>
    public double SweepAngle { get => GetValue(SweepAngleProperty); set => SetValue(SweepAngleProperty, value); }
    /// <summary>Gets or sets the measured-value presentation; the default is <see cref="RadialGaugeValueStyle.Halo"/>.</summary>
    public RadialGaugeValueStyle ValueStyle { get => GetValue(ValueStyleProperty); set => SetValue(ValueStyleProperty, value); }
    /// <summary>
    /// Gets or sets whether the dial rotates so that <see cref="InstrumentGaugeBase.Setpoint"/> sits at twelve o'clock
    /// and value arcs grow from the setpoint. In a bank of aligned gauges every on-target pointer points up, so a
    /// deviation stands out.
    /// </summary>
    public bool IsSetpointAligned { get => GetValue(IsSetpointAlignedProperty); set => SetValue(IsSetpointAlignedProperty, value); }

    /// <summary>Gets the start angle after optional setpoint alignment.</summary>
    internal double EffectiveStartAngle =>
        IsSetpointAligned && HasUsableSetpoint && Maximum > Minimum
            ? -SweepAngle * GaugeMath.Normalize(Setpoint, Minimum, Maximum)
            : StartAngle % 360;

    /// <inheritdoc />
    protected override bool UsesCalmColoring => ValueStyle == RadialGaugeValueStyle.Halo;

    /// <inheritdoc />
    protected override bool IsConfigurationValid() =>
        base.IsConfigurationValid() && double.IsFinite(StartAngle) && double.IsFinite(SweepAngle)
        && SweepAngle != 0 && Math.Abs(SweepAngle) <= 360 && Enum.IsDefined(ValueStyle);

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var property = change.Property;
        if (property == StartAngleProperty || property == SweepAngleProperty || property == ValueStyleProperty
            || property == IsSetpointAlignedProperty)
        {
            RefreshConfiguration();
        }
    }

    /// <summary>Whether a predicted move is large enough (1.5 degrees of arc) for the chevron to be drawn.</summary>
    internal override bool IsVisiblePredictionMove(double from, double to) =>
        Math.Abs(GaugeMath.Normalize(to, Minimum, Maximum) - GaugeMath.Normalize(from, Minimum, Maximum)) * Math.Abs(SweepAngle) > 1.5;
}
