namespace Dialarium.Avalonia.Controls;

/// <summary>Controls how the animated gauge pointer and value indicator approach a new reading.</summary>
public enum GaugeAnimationEasing
{
    /// <summary>Moves at a constant speed.</summary>
    Linear,
    /// <summary>Moves quickly at first and slows toward the target.</summary>
    EaseOut,
}
