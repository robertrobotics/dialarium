namespace Dialarium.Avalonia.Controls;

/// <summary>Selects what a <see cref="DigitalDisplay"/> shows when its number cannot fit at the smallest legible size.</summary>
public enum DigitalDisplayOverflow
{
    /// <summary>Show the localized overflow marker. Significant digits are never truncated.</summary>
    Indicator,

    /// <summary>
    /// Show the same reading in scientific notation using <see cref="DigitalDisplay.ScientificFormat"/>; if that
    /// still cannot fit, show the overflow marker.
    /// </summary>
    Scientific,
}
