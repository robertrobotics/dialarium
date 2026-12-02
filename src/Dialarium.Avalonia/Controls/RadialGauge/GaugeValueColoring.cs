namespace Dialarium.Avalonia.Controls;

/// <summary>Selects which value visuals take the active threshold range's color.</summary>
[Flags]
public enum GaugeValueColoring
{
    /// <summary>Value visuals keep their fixed brushes.</summary>
    None = 0,
    /// <summary>The value arc and its end marker follow the active range.</summary>
    Arc = 1,
    /// <summary>The central numeric readout follows the active range.</summary>
    Readout = 2,
    /// <summary>The arc, marker, and readout follow the active range.</summary>
    All = Arc | Readout,
}
