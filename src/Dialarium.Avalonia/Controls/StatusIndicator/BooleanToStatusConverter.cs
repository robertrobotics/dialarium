using System.Globalization;
using Avalonia.Data.Converters;

namespace Dialarium.Avalonia.Controls;

/// <summary>
/// Converts a <see cref="bool"/> or nullable <see cref="bool"/> to a <see cref="StatusState"/> so a flag such as
/// <c>IsPumpRunning</c> can drive <see cref="StatusIndicator.State"/> without a second, competing input. Every mapping
/// is explicit: <see langword="true"/> is <see cref="TrueState"/>, <see langword="false"/> is <see cref="FalseState"/>,
/// and <see langword="null"/> or any other value is <see cref="NullState"/>, because a missing flag must never read
/// as a healthy one.
/// </summary>
public sealed class BooleanToStatusConverter : IValueConverter
{
    private StatusState _trueState = StatusState.Normal;
    private StatusState _falseState = StatusState.Disabled;
    private StatusState _nullState = StatusState.Unknown;

    /// <summary>Gets a shared converter with the default mappings.</summary>
    public static BooleanToStatusConverter Default { get; } = new();

    /// <summary>Gets or sets the state for <see langword="true"/>; the default is <see cref="StatusState.Normal"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The state is not defined.</exception>
    public StatusState TrueState { get => _trueState; set => _trueState = Validate(value); }

    /// <summary>Gets or sets the state for <see langword="false"/>; the default is <see cref="StatusState.Disabled"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The state is not defined.</exception>
    public StatusState FalseState { get => _falseState; set => _falseState = Validate(value); }

    /// <summary>
    /// Gets or sets the state for <see langword="null"/> and for any value that is not a <see cref="bool"/>; the
    /// default is <see cref="StatusState.Unknown"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The state is not defined.</exception>
    public StatusState NullState { get => _nullState; set => _nullState = Validate(value); }

    /// <inheritdoc />
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        true => TrueState,
        false => FalseState,
        _ => NullState,
    };

    /// <summary>Maps <see cref="TrueState"/> and <see cref="FalseState"/> back to a flag; any other state is <see langword="null"/>.</summary>
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not StatusState state)
        {
            return null;
        }

        // When both flags map to the same state the flag cannot be recovered.
        if (TrueState == FalseState)
        {
            return null;
        }

        return state == TrueState ? true : state == FalseState ? false : null;
    }

    private static StatusState Validate(StatusState value) =>
        Enum.IsDefined(value) ? value : throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown status state.");
}
