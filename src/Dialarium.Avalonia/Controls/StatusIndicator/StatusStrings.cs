namespace Dialarium.Avalonia.Controls;

/// <summary>
/// Replaceable, immutable status words. Override the <c>Dialarium.Status.Strings</c> resource to localize, or set
/// <see cref="StatusIndicator.StateText"/> for a domain word such as "Running".
/// </summary>
public sealed record StatusStrings
{
    /// <summary>Gets the default English words.</summary>
    public static StatusStrings Default { get; } = new();
    /// <summary>Gets the word for <see cref="StatusState.Unknown"/>.</summary>
    public string Unknown { get; init; } = "Unknown";
    /// <summary>Gets the word for <see cref="StatusState.Normal"/>.</summary>
    public string Normal { get; init; } = "Normal";
    /// <summary>Gets the word for <see cref="StatusState.Warning"/>.</summary>
    public string Warning { get; init; } = "Warning";
    /// <summary>Gets the word for <see cref="StatusState.Error"/>.</summary>
    public string Error { get; init; } = "Error";
    /// <summary>Gets the word for <see cref="StatusState.Disabled"/>.</summary>
    public string Disabled { get; init; } = "Disabled";
    /// <summary>
    /// Gets the word shown, with the unknown lamp, while a bound property such as <see cref="StatusIndicator.State"/>
    /// has an invalid value. A rejected state must never leave a state on display.
    /// </summary>
    public string InvalidConfiguration { get; init; } = "Invalid configuration";
    /// <summary>Gets the phrase added to the description while <see cref="StatusIndicator.RequiresAttention"/> is set.</summary>
    public string Attention { get; init; } = "Needs attention";

    /// <summary>Returns the word for a state.</summary>
    /// <param name="state">The state to describe.</param>
    /// <returns>The localized word, or <see cref="Unknown"/> for an undefined state.</returns>
    public string For(StatusState state) => state switch
    {
        StatusState.Normal => Normal,
        StatusState.Warning => Warning,
        StatusState.Error => Error,
        StatusState.Disabled => Disabled,
        _ => Unknown,
    };
}
