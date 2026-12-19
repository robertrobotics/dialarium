using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Dialarium.Avalonia.Controls;

namespace Dialarium.Gallery.Examples;

public sealed partial class StatusIndicatorExample : UserControl
{
    public StatusIndicatorExample() => AvaloniaXamlLoader.Load(this);

    public static string ReadSource() => ExampleSource.Read(nameof(StatusIndicatorExample));
}

/// <summary>The typed view model the example binds to. The host decides states and when an alarm is acknowledged.</summary>
public sealed class VesselStatus
{
    public StatusState SteeringState { get; init; } = StatusState.Warning;
    public string SteeringDetail { get; init; } = "Hydraulic oil temperature high";
    public bool SteeringUnacknowledged { get; init; } = true;
    public bool? IsBilgePumpRunning { get; init; } = true;
}
