namespace Dialarium.Avalonia.Controls;

/// <summary>Selects the shape of the linear instrument's pointer.</summary>
public enum LinearGaugePointerStyle
{
    /// <summary>Uses Triangle for a moving pointer and Line for a moving scale.</summary>
    Auto,
    /// <summary>A triangular head with a short hairline through the track.</summary>
    Triangle,
    /// <summary>A plain perpendicular line through the track.</summary>
    Line,
}
