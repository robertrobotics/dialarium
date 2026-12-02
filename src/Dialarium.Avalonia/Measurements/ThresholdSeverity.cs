namespace Dialarium.Measurements;

/// <summary>Orders threshold precedence without implementing alarm policy.</summary>
public enum ThresholdSeverity
{
    /// <summary>A normal operating interval.</summary>
    Normal,
    /// <summary>An interval requiring attention.</summary>
    Warning,
    /// <summary>An interval requiring immediate attention.</summary>
    Critical,
}
