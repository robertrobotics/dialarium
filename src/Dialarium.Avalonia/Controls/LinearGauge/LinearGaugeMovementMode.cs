namespace Dialarium.Avalonia.Controls;

/// <summary>Selects which part of a linear instrument moves with the reading.</summary>
public enum LinearGaugeMovementMode
{
    /// <summary>A pointer and filled bar move along a stationary scale.</summary>
    MovingPointer,
    /// <summary>The finite scale moves beneath a pointer fixed at the viewport center; no value bar is drawn.</summary>
    MovingScale,
}
