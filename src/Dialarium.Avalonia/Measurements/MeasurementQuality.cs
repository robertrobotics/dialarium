namespace Dialarium.Measurements;

/// <summary>Describes the trustworthiness of a measurement supplied by an application.</summary>
public enum MeasurementQuality
{
    /// <summary>The measurement is valid and current.</summary>
    Good,

    /// <summary>The measurement is available, but its accuracy is uncertain.</summary>
    Uncertain,

    /// <summary>The measurement must not be treated as valid.</summary>
    Bad,

    /// <summary>The application considers the measurement out of date.</summary>
    Stale,
}
