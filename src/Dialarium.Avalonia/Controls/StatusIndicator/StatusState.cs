namespace Dialarium.Avalonia.Controls;

/// <summary>The equipment or process state a <see cref="StatusIndicator"/> reports. The host decides the state.</summary>
public enum StatusState
{
    /// <summary>The state is not known, for example before the first update or after communication is lost.</summary>
    Unknown,

    /// <summary>The equipment is in its expected operating state.</summary>
    Normal,

    /// <summary>The equipment needs attention but can continue to operate.</summary>
    Warning,

    /// <summary>The equipment has failed or must not be relied on.</summary>
    Error,

    /// <summary>The equipment is switched off, out of service, or intentionally inactive.</summary>
    Disabled,
}
