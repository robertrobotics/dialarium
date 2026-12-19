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
public sealed class PlantStatus
{
    public StatusState DosingState { get; init; } = StatusState.Warning;
    public string DosingDetail { get; init; } = "Residual low · 0.3 mg/L";
    public bool DosingUnacknowledged { get; init; } = true;
    public bool? IsIntakePumpRunning { get; init; } = true;
}
