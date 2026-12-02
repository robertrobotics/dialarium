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
    public string Missing { get; init; } = "[?] No sample";
    /// <summary>Gets the below-scale description.</summary>
    public string BelowRange { get; init; } = "[<] Below range";
    /// <summary>Gets the above-scale description.</summary>
    public string AboveRange { get; init; } = "[>] Above range";
    /// <summary>Gets the unusable-scale description.</summary>
    public string InvalidScale { get; init; } = "[X] Finite minimum must be less than maximum";
    /// <summary>Gets the message for unsupported tick, geometry, quality, or animation configuration.</summary>
    public string InvalidConfiguration { get; init; } = "[X] Invalid gauge configuration";
    /// <summary>Gets the invalid-band configuration description.</summary>
    public string InvalidRanges { get; init; } = "[X] Ranges must increase; at most 256 ranges are supported";
    /// <summary>Gets the invalid-format description.</summary>
    public string InvalidFormat { get; init; } = "[X] Invalid numeric format (maximum precision 99)";
    /// <summary>Gets the message shown while a bound property has a validation error.</summary>
    public string InvalidBinding { get; init; } = "[X] Invalid bound configuration";
    /// <summary>Gets the good-quality description.</summary>
    public string Good { get; init; } = "[OK] Good";
    /// <summary>Gets the uncertain-quality description.</summary>
    public string Uncertain { get; init; } = "[?] Uncertain";
    /// <summary>Gets the unusable-quality description.</summary>
    public string Bad { get; init; } = "[X] Bad / do not use";
    /// <summary>Gets the stale-quality description.</summary>
    public string Stale { get; init; } = "[~] Stale";
    /// <summary>Gets the normal-band description.</summary>
    public string Normal { get; init; } = "Normal";
    /// <summary>Gets the warning-band description.</summary>
    public string Warning { get; init; } = "[!] Warning";
    /// <summary>Gets the critical-band description.</summary>
    public string Critical { get; init; } = "[X] Critical";
}
