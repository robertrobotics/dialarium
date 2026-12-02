using System.Globalization;
using Avalonia;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Dialarium.Avalonia.Controls;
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
        GaugeStrings.Default with { Good = "[OK] Current sample", MissingValue = "N/A", Missing = "[?] Waiting for sample",
            Normal = "Operating", Warning = "[!] High", Critical = "[X] Limit" },
    ];
    public static IReadOnlyList<ThresholdSeverity> Severities { get; } = Enum.GetValues<ThresholdSeverity>();
    public static FuncValueConverter<CultureInfo, string> CultureLabel { get; } =
        new(culture => culture is null ? string.Empty : culture.Name.Length == 0 ? "Invariant" : culture.Name);
    public static FuncValueConverter<GaugeValueColoring, string> ValueColoringLabel { get; } = new(coloring => coloring switch
    {
        GaugeValueColoring.None => "Fixed accent color",
        GaugeValueColoring.Arc => "Arc follows range",
        GaugeValueColoring.Readout => "Readout follows range",
        GaugeValueColoring.All => "Arc and readout follow range",
        _ => coloring.ToString(),
    });
    public static FuncValueConverter<int, bool> CanAddRange { get; } = new(count => count < 256);
    public static IValueConverter BrushText { get; } = new BrushTextConverter();

    internal static IReadOnlyList<AvaloniaProperty> EditedProperties { get; } =
    [
        GaugeBase.MinorTickCountProperty, GaugeBase.ShowTickLabelsProperty,
        GaugeBase.TickLabelFormatProperty, GaugeBase.CultureProperty, GaugeBase.StringsProperty,
        RadialGauge.TrackThicknessProperty, RadialGauge.RangeThicknessProperty, RadialGauge.MajorTickLengthProperty,
        RadialGauge.MinorTickLengthProperty, RadialGauge.TickThicknessProperty, RadialGauge.NeedleThicknessProperty,
        RadialGauge.ValueFontSizeProperty, RadialGauge.TickFontSizeProperty,
        RadialGauge.TrackBrushProperty, RadialGauge.ValueBrushProperty, RadialGauge.NeedleBrushProperty,
        RadialGauge.TickBrushProperty, RadialGauge.NormalRangeBrushProperty, RadialGauge.WarningRangeBrushProperty,
        RadialGauge.CriticalRangeBrushProperty, RadialGauge.StateBrushProperty,
    ];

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
