using Avalonia;

namespace Dialarium.Avalonia.Controls;

/// <summary>A lookless circular instrument with raw telemetry semantics and an optional animated pointer.</summary>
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
        AvaloniaProperty.Register<RadialGauge, RadialGaugeValueStyle>(nameof(ValueStyle),
            validate: Enum.IsDefined, enableDataValidation: true);

    /// <summary>Gets or sets the start in degrees; zero is twelve o'clock and positive is clockwise.</summary>
    public double StartAngle { get => GetValue(StartAngleProperty); set => SetValue(StartAngleProperty, value); }
    /// <summary>Gets or sets a signed, nonzero sweep of at most 360 degrees.</summary>
    public double SweepAngle { get => GetValue(SweepAngleProperty); set => SetValue(SweepAngleProperty, value); }
    /// <summary>Gets or sets the measured-value presentation; the default is an arc.</summary>
    public RadialGaugeValueStyle ValueStyle { get => GetValue(ValueStyleProperty); set => SetValue(ValueStyleProperty, value); }

    /// <inheritdoc />
    protected override bool IsConfigurationValid() =>
        base.IsConfigurationValid() && double.IsFinite(StartAngle) && double.IsFinite(SweepAngle)
        && SweepAngle != 0 && Math.Abs(SweepAngle) <= 360 && Enum.IsDefined(ValueStyle);

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == StartAngleProperty || change.Property == SweepAngleProperty || change.Property == ValueStyleProperty)
        {
            RefreshConfiguration();
        }
    }
}
