using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Dialarium.Avalonia.Controls;
using Dialarium.Gallery.ViewModels;
using Dialarium.Measurements;

namespace Dialarium.Gallery.Views;

/// <summary>Shared choices and converters for the gauge property inspector.</summary>
public static class GaugeEditing
{
    public static IReadOnlyList<CultureInfo> Cultures { get; } =
        new[] { CultureInfo.InvariantCulture, CultureInfo.CurrentCulture, CultureInfo.GetCultureInfo("en-US"),
            CultureInfo.GetCultureInfo("de-DE"), CultureInfo.GetCultureInfo("pl-PL") }.Distinct().ToArray();
    public static IReadOnlyList<GaugeStrings> Messages { get; } =
    [
        GaugeStrings.Default,
        GaugeStrings.Default with { Good = "\u2713 Current sample", MissingValue = "N/A", Missing = "? Waiting for sample",
            Normal = "Operating", Warning = "\u26A0 High", Critical = "\u00D7 Limit" },
    ];
    public static IReadOnlyList<ThresholdSeverity> Severities { get; } = Enum.GetValues<ThresholdSeverity>();
    public static FuncValueConverter<ThresholdSeverity, IBrush> SeverityBrush { get; } = new(severity => severity switch
    {
        ThresholdSeverity.Critical => new SolidColorBrush(Color.Parse("#E0484D")),
        ThresholdSeverity.Warning => new SolidColorBrush(Color.Parse("#D98A1C")),
        _ => new SolidColorBrush(Color.Parse("#23A06F")),
    });
    public static FuncValueConverter<ThresholdSeverity, IBrush> SeveritySurface { get; } = new(severity => severity switch
    {
        ThresholdSeverity.Critical => new SolidColorBrush(Color.Parse("#2EE5484D")),
        ThresholdSeverity.Warning => new SolidColorBrush(Color.Parse("#2EF0A73A")),
        _ => new SolidColorBrush(Color.Parse("#2E3DBE8B")),
    });
    public static IReadOnlyList<RadialGaugeValueStyle> RadialValueStyles { get; } = Enum.GetValues<RadialGaugeValueStyle>();
    public static IReadOnlyList<LinearGaugeValueStyle> LinearValueStyles { get; } = Enum.GetValues<LinearGaugeValueStyle>();
    public static FuncValueConverter<CultureInfo, string> CultureLabel { get; } =
        new(culture => culture is null ? string.Empty : culture.Name.Length == 0 ? "Invariant" : culture.Name);
    public static FuncValueConverter<GaugeValueColoring, string> ValueColoringLabel { get; } = new(coloring => coloring switch
    {
        GaugeValueColoring.None => "Fixed accent color",
        GaugeValueColoring.Arc => "Fill follows range",
        GaugeValueColoring.Readout => "Readout follows range",
        GaugeValueColoring.All => "Fill and readout follow range",
        _ => coloring.ToString(),
    });
    public static FuncValueConverter<int, bool> CanAddRange { get; } = new(count => count < 256);
    public static IValueConverter BrushText { get; } = new BrushTextConverter();

    internal static IReadOnlyList<AvaloniaProperty> EditedProperties { get; } =
    [
        GaugeBase.MinorTickCountProperty, GaugeBase.ShowTickLabelsProperty,
        GaugeBase.TickLabelFormatProperty, GaugeBase.CultureProperty, GaugeBase.StringsProperty,
        InstrumentGaugeBase.TrackThicknessProperty, InstrumentGaugeBase.RangeThicknessProperty, InstrumentGaugeBase.MajorTickLengthProperty,
        InstrumentGaugeBase.MinorTickLengthProperty, InstrumentGaugeBase.TickThicknessProperty, InstrumentGaugeBase.NeedleThicknessProperty,
        InstrumentGaugeBase.ValueFontSizeProperty, InstrumentGaugeBase.TickFontSizeProperty,
        InstrumentGaugeBase.TrackBrushProperty, InstrumentGaugeBase.ValueBrushProperty, InstrumentGaugeBase.NeedleBrushProperty,
        InstrumentGaugeBase.TickBrushProperty, InstrumentGaugeBase.NormalRangeBrushProperty, InstrumentGaugeBase.WarningRangeBrushProperty,
        InstrumentGaugeBase.CriticalRangeBrushProperty, InstrumentGaugeBase.StateBrushProperty,
    ];

    /// <summary>Configures a gauge exactly like a look's thumbnail: scale, geometry, thresholds, and the look's face.</summary>
    internal static void ApplyLook(InstrumentGaugeBase gauge, GaugeLook look)
    {
        gauge.Minimum = look.Minimum;
        gauge.Maximum = look.Maximum;
        gauge.Value = look.Value;
        gauge.Unit = look.Unit;
        gauge.Label = look.Label;
        gauge.FormatString = look.Format;
        foreach (var property in EditedProperties)
        {
            gauge.ClearValue(property);
        }

        if (gauge is RadialGauge radial)
        {
            radial.ClearValue(RadialGauge.ValueStyleProperty);
            radial.ClearValue(RadialGauge.BackgroundProperty);
            radial.ClearValue(RadialGauge.ForegroundProperty);
            radial.StartAngle = look.StartAngle;
            radial.SweepAngle = look.SweepAngle;
            radial.IsSetpointAligned = look.SetpointAligned;
            if (look.AutomotiveFace)
            {
                ApplyAutomotiveAppearance(radial);
            }

            radial.ShowTickLabels = look.AutomotiveFace;
        }
        else if (gauge is LinearGauge linear)
        {
            linear.MinorTickCount = 0;
            linear.IsCyclic = look.IsCyclic;
            linear.Orientation = look.LinearOrientation;
            linear.IsDirectionReversed = look.LinearDirectionReversed;
            linear.MovementMode = look.LinearMovementMode;
            linear.PointerStyle = look.LinearPointerStyle;
            linear.ValueStyle = look.LinearValueStyle;
            linear.Origin = look.LinearOrigin;
            linear.IsSetpointAligned = look.SetpointAligned;
            linear.ShowTickLabels = look.IsCyclic || look.LinearMovementMode == LinearGaugeMovementMode.MovingScale;
            if (look.IsCyclic)
            {
                ApplyHeadingAppearance(linear);
            }
        }

        gauge.Setpoint = look.Setpoint;
        gauge.SetpointTolerance = look.SetpointTolerance;
        gauge.ShowHistory = look.ShowHistory;
        gauge.MajorTickCount = look.MajorTicks;
        gauge.ShowNeedle = look.ShowNeedle;
        gauge.ValueColoring = look.ValueColoring;
        gauge.Ranges = look.PreviewRanges;
    }

    /// <summary>
    /// Replays a recorded minute ending on the look's reading, so the trail, prediction, and history are visible the
    /// moment a look opens, not only after Play.
    /// </summary>
    internal static void SeedHistory(InstrumentGaugeBase gauge, GaugeLook look, WarmupClock clock)
    {
        const int samples = 600;
        var step = TimeSpan.FromMilliseconds(100);
        var span = look.Maximum - look.Minimum;
        clock.Shift = -(step * samples);
        for (var index = 1; index <= samples; index++)
        {
            // A slow approach from below with a gentle swell: it ends exactly on the look's reading while still
            // rising, so the trail and the prediction have something to show.
            var x = (double)index / samples;
            var value = look.Value - (span * 0.15 * (1 - x)) + (span * 0.02 * (Math.Sin(x * 6.5) - Math.Sin(6.5)));
            if (look.IsCyclic)
            {
                value = look.Minimum + ((((value - look.Minimum) % span) + span) % span);
            }

            clock.Shift += step;
            gauge.SetCurrentValue(GaugeBase.ValueProperty, index == samples ? look.Value : value);
        }

        clock.Shift = TimeSpan.Zero;
        BindingOperations.GetBindingExpressionBase(gauge, GaugeBase.ValueProperty)?.UpdateTarget();
    }

    /// <summary>The system clock, shifted into the past while a warm-up minute is replayed.</summary>
    internal sealed class WarmupClock : TimeProvider
    {
        public TimeSpan Shift { get; set; }

        public override DateTimeOffset GetUtcNow() => TimeProvider.System.GetUtcNow() + Shift;
    }

    internal static void ApplyHeadingAppearance(LinearGauge gauge)
    {
        gauge.MinorTickCount = 2;
        gauge.TickLabelFormat = "000";
        gauge.TrackThickness = 1;
        gauge.RangeThickness = 0;
        gauge.MajorTickLength = 12;
        gauge.MinorTickLength = 5;
        gauge.NeedleThickness = 2;
        gauge.ValueFontSize = 44;
        gauge.Bind(InstrumentGaugeBase.NeedleBrushProperty, gauge.GetObservable(InstrumentGaugeBase.ValueBrushProperty));
    }

    internal static void ApplyAutomotiveAppearance(RadialGauge gauge)
    {
        // Automotive looks use the same calm Halo as every other preset: neutral while normal, coloured only by the
        // shift/limit zones. They differ only in face: no dial plate, readable scale labels, and a large reading.
        gauge.ValueStyle = RadialGaugeValueStyle.Halo;
        gauge.Background = Brushes.Transparent;
        gauge.Bind(InstrumentGaugeBase.TickBrushProperty, gauge.GetObservable(RadialGauge.ForegroundProperty));
        gauge.MajorTickLength = 8;
        gauge.MinorTickLength = 4;
        gauge.MinorTickCount = 3;
        gauge.TickFontSize = 13;
        gauge.ValueFontSize = 56;
    }

    private sealed class BrushTextConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value?.ToString();

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not string text || string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            try
            {
                return Brush.Parse(text.Trim());
            }
            catch (FormatException error)
            {
                return new BindingNotification(new FormatException("Enter a named color or #AARRGGBB.", error),
                    BindingErrorType.DataValidationError);
            }
        }
    }
}

/// <summary>Switches a Studio inspector between the short Quick setup and the complete property tabs.</summary>
internal static class InspectorModes
{
    public static void Apply(Control page, object? sender)
    {
        if (sender is not ListBox modes)
        {
            return;
        }

        var all = modes.SelectedIndex == 1;
        if (page.FindControl<Control>("QuickSetup") is { } quick)
        {
            quick.IsVisible = !all;
        }

        if (page.FindControl<Control>("AllProperties") is { } properties)
        {
            properties.IsVisible = all;
        }
    }
}
