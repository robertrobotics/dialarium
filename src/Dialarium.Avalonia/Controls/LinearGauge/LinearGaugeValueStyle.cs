namespace Dialarium.Avalonia.Controls;

/// <summary>Presentation of the measured value on a linear scale.</summary>
public enum LinearGaugeValueStyle
{
    /// <summary>
    /// Calm by default: a neutral pointer rides a quiet rail while readings are normal, with a motion trail and a
    /// ghost pointer for the prediction. Warning and critical zones brighten as the reading approaches them, and the
    /// pointer, readout, and a glow around the rail take the active severity's color once inside. A bar is drawn only
    /// from an explicit <see cref="LinearGauge.Origin"/> or a setpoint, so it shows a signed quantity or the error.
    /// </summary>
    Rail,
    /// <summary>A filled bar grows from the minimum, or from <see cref="LinearGauge.Origin"/> when it is set.</summary>
    Bar,
}
