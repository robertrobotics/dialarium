namespace Dialarium.Avalonia.Controls;

/// <summary>Selects how a <see cref="StatusIndicator"/> is composed.</summary>
public enum StatusIndicatorAppearance
{
    /// <summary>A lamp followed by its label: legends, lamp columns, and status bars.</summary>
    Dot,

    /// <summary>An optional label followed by a tinted pill with the lamp and the state word: tables and headers.</summary>
    Badge,

    /// <summary>A card with a large lamp, the label, an optional detail line, and the state word: dashboards.</summary>
    Tile,
}
