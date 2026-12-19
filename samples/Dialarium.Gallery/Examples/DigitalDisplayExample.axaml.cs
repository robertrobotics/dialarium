using Avalonia.Controls;
using Dialarium.Measurements;
using Avalonia.Markup.Xaml;

namespace Dialarium.Gallery.Examples;

public sealed partial class DigitalDisplayExample : UserControl
{
    public DigitalDisplayExample() => AvaloniaXamlLoader.Load(this);

    public static string ReadSource() => ExampleSource.Read(nameof(DigitalDisplayExample));
}

/// <summary>The typed view model the example binds to. The host owns the values and their quality.</summary>
public sealed class EngineReadings
{
    public double Coolant { get; init; } = 92.4;
    public MeasurementQuality CoolantQuality { get; init; }
    public double Pressure { get; init; } = 9.35;
    public double Turbo { get; init; } = 28_420;
    public double EngineSpeed { get; init; } = 3_983;
}
