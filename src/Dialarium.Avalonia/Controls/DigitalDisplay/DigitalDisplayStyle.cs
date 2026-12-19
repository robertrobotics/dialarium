namespace Dialarium.Avalonia.Controls;

/// <summary>Selects how a <see cref="DigitalDisplay"/> composes its number, context, and status.</summary>
public enum DigitalDisplayStyle
{
    /// <summary>
    /// A self-contained card: label and alert badge, a large number with its unit, quality marker and trend, a
    /// history sparkline with the short-term prediction, the optional scale strip, setpoint deviation, and status.
    /// </summary>
    Panel,

    /// <summary>
    /// A frameless, centred number with its unit, trend, and status for placing inside a cluster or another surface.
    /// </summary>
    Readout,

    /// <summary>
    /// A single row for dense banks and tables: label, a micro sparkline, the right-aligned number and unit, and the
    /// quality marker or alert badge. The full status remains available to assistive technology and the tooltip.
    /// </summary>
    Compact,
}
