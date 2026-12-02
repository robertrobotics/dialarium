namespace Dialarium.Measurements;

/// <summary>Describes a raw reading independently of its supplied quality.</summary>
public enum ReadingState
{
    /// <summary>A finite reading within the scale.</summary>
    Normal,
    /// <summary>No sample was supplied (NaN).</summary>
    Missing,
    /// <summary>The raw reading is below the scale.</summary>
    BelowRange,
    /// <summary>The raw reading is above the scale.</summary>
    AboveRange,
    /// <summary>The reading is infinite.</summary>
    InvalidValue,
    /// <summary>The scale does not have increasing finite bounds.</summary>
    InvalidRange,
}
