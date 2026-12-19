namespace Dialarium.Avalonia.Controls;

/// <summary>Replaceable, immutable gauge messages. Override the Dialarium.Gauge.Strings resource to localize.</summary>
public sealed record GaugeStrings
{
    /// <summary>Gets the default English messages.</summary>
    public static GaugeStrings Default { get; } = new();
    /// <summary>Gets the missing-number marker.</summary>
    public string MissingValue { get; init; } = "--";
    /// <summary>Gets the invalid-number marker.</summary>
    public string InvalidValue { get; init; } = "Invalid";
    /// <summary>Gets the text used when a number cannot fit legibly.</summary>
    public string Overflow { get; init; } = "Overflow";
    /// <summary>Gets the missing-sample description.</summary>
    public string Missing { get; init; } = "? No sample";
    /// <summary>Gets the below-scale description.</summary>
    public string BelowRange { get; init; } = "\u25BC Below range";
    /// <summary>Gets the above-scale description.</summary>
    public string AboveRange { get; init; } = "\u25B2 Above range";
    /// <summary>Gets the unusable-scale description.</summary>
    public string InvalidScale { get; init; } = "\u00D7 Finite minimum must be less than maximum";
    /// <summary>Gets the message for unsupported tick, geometry, quality, or animation configuration.</summary>
    public string InvalidConfiguration { get; init; } = "\u00D7 Invalid gauge configuration";
    /// <summary>Gets the invalid-band configuration description.</summary>
    public string InvalidRanges { get; init; } = "\u00D7 Ranges must increase; at most 256 ranges are supported";
    /// <summary>Gets the invalid-format description.</summary>
    public string InvalidFormat { get; init; } = "\u00D7 Invalid numeric format (maximum precision 99)";
    /// <summary>Gets the message shown while a bound property has a validation error.</summary>
    public string InvalidBinding { get; init; } = "\u00D7 Invalid bound configuration";
    /// <summary>Gets the good-quality description.</summary>
    public string Good { get; init; } = "\u2713 Good";
    /// <summary>Gets the uncertain-quality description.</summary>
    public string Uncertain { get; init; } = "? Uncertain";
    /// <summary>Gets the unusable-quality description.</summary>
    public string Bad { get; init; } = "\u00D7 Bad, do not use";
    /// <summary>Gets the stale-quality description.</summary>
    public string Stale { get; init; } = "~ Stale";
    /// <summary>Gets the short marker word shown beside an uncertain reading.</summary>
    public string UncertainBadge { get; init; } = "Uncertain";
    /// <summary>Gets the short marker word shown beside a stale reading.</summary>
    public string StaleBadge { get; init; } = "Stale";
    /// <summary>Gets the short marker word shown beside a bad, unusable reading.</summary>
    public string BadBadge { get; init; } = "Bad";
    /// <summary>Gets the normal-band description.</summary>
    public string Normal { get; init; } = "Normal";
    /// <summary>Gets the warning-band description.</summary>
    public string Warning { get; init; } = "\u26A0 Warning";
    /// <summary>Gets the critical-band description.</summary>
    public string Critical { get; init; } = "\u00D7 Critical";
    /// <summary>Gets the short badge word for a warning range without its own label.</summary>
    public string WarningBadge { get; init; } = "Warning";
    /// <summary>Gets the short badge word for a critical range without its own label.</summary>
    public string CriticalBadge { get; init; } = "Critical";
    /// <summary>Gets the rising-trend marker.</summary>
    public string TrendRising { get; init; } = "\u25B2";
    /// <summary>Gets the falling-trend marker.</summary>
    public string TrendFalling { get; init; } = "\u25BC";
    /// <summary>Gets the steady-trend marker.</summary>
    public string TrendSteady { get; init; } = "\u25A0";
    /// <summary>Gets the trend format: {0} is the marker and {1} the rate in units per second.</summary>
    public string TrendFormat { get; init; } = "{0} {1:+0.0;-0.0;0.0}/s";
    /// <summary>Gets the prediction format: {0} is the formatted predicted value and {1} the horizon in seconds.</summary>
    public string PredictionFormat { get; init; } = "\u2192 {0} in {1:0.#} s";
    /// <summary>Gets the short caption drawn beside the prediction chevron: {0} is the horizon in seconds.</summary>
    public string PredictionCaption { get; init; } = "{0:0.#}s";
    /// <summary>Gets the deviation format: {0} is the signed deviation, {1} the setpoint, and {2} the unit.</summary>
    public string DeviationFormat { get; init; } = "{0:+0.0;-0.0;0.0} {2} vs SP {1}";
}
