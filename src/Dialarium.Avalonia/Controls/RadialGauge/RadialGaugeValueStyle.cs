namespace Dialarium.Avalonia.Controls;

/// <summary>Presentation of the measured portion of a radial scale.</summary>
public enum RadialGaugeValueStyle
{
    /// <summary>
    /// Calm by default: a neutral notch rides the track while readings are normal, with a motion trail and
    /// prediction chevron. Warning and critical zones brighten as the reading approaches them, and the pointer,
    /// readout, and an outer halo take the active severity's color once inside.
    /// </summary>
    Halo = 2,
    /// <summary>A narrow arc follows the track.</summary>
    Arc,
    /// <summary>A broad annular sector lies beneath the scale and leaves the center readout clear.</summary>
    Sector,
}
