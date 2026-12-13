using System.Globalization;
using Avalonia;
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
    public static IReadOnlyList<RadialGaugeValueStyle> RadialValueStyles { get; } = Enum.GetValues<RadialGaugeValueStyle>();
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
