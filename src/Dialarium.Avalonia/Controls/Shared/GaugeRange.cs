using Avalonia;
using Avalonia.Media;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Controls;

/// <summary>A UI-thread-owned, lower-inclusive threshold interval.</summary>
public sealed class GaugeRange : AvaloniaObject
{
    /// <summary>Defines <see cref="From"/>.</summary>
    public static readonly StyledProperty<double> FromProperty =
        AvaloniaProperty.Register<GaugeRange, double>(nameof(From), validate: double.IsFinite);
    /// <summary>Defines <see cref="To"/>.</summary>
    public static readonly StyledProperty<double> ToProperty =
        AvaloniaProperty.Register<GaugeRange, double>(nameof(To), 100, validate: double.IsFinite);
    /// <summary>Defines <see cref="Severity"/>.</summary>
    public static readonly StyledProperty<ThresholdSeverity> SeverityProperty =
        AvaloniaProperty.Register<GaugeRange, ThresholdSeverity>(nameof(Severity), validate: Enum.IsDefined);
    /// <summary>Defines <see cref="Label"/>.</summary>
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<GaugeRange, string?>(nameof(Label));
    /// <summary>Defines <see cref="Brush"/>.</summary>
    public static readonly StyledProperty<IBrush?> BrushProperty =
        AvaloniaProperty.Register<GaugeRange, IBrush?>(nameof(Brush));

    /// <summary>Gets or sets the inclusive, finite lower endpoint.</summary>
    public double From { get => GetValue(FromProperty); set => SetValue(FromProperty, value); }
    /// <summary>Gets or sets the finite upper endpoint, exclusive except at the gauge maximum.</summary>
    public double To { get => GetValue(ToProperty); set => SetValue(ToProperty, value); }
    /// <summary>Gets or sets overlap priority. Later ranges win equal priorities.</summary>
    public ThresholdSeverity Severity { get => GetValue(SeverityProperty); set => SetValue(SeverityProperty, value); }
    /// <summary>Gets or sets the human-readable interval name.</summary>
    public string? Label { get => GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    /// <summary>Gets or sets a band brush, or null to use the severity's semantic brush.</summary>
    public IBrush? Brush { get => GetValue(BrushProperty); set => SetValue(BrushProperty, value); }
}
