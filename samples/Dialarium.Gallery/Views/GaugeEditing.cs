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
        GaugeStrings.Default with { Good = "[OK] Current sample", MissingValue = "N/A", Missing = "[?] Waiting for sample",
            Normal = "Operating", Warning = "[!] High", Critical = "[X] Limit" },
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

    internal static void ApplyAutomotiveAppearance(RadialGauge gauge, GaugeLook look)
    {
        gauge.ValueStyle = RadialGaugeValueStyle.Sector;
        gauge.ValueBrush = Brush.Parse(look.AutomotiveAccent
            ?? throw new ArgumentException("An automotive accent is required.", nameof(look)));
        if (look.AdaptiveAutomotiveAppearance)
        {
            gauge.Background = Brushes.Transparent;
            gauge.TrackBrush = Brush.Parse("#80856FCA");
        }
        else
        {
            gauge.Background = Brush.Parse("#FF10141B");
            gauge.Foreground = Brush.Parse("#FFF5F7FA");
            gauge.TickBrush = Brush.Parse("#FFE8EDF2");
            gauge.TrackBrush = Brush.Parse("#FF66717B");
            gauge.NeedleBrush = Brush.Parse("#FFFFFFFF");
            gauge.StateBrush = Brush.Parse("#FFB6C2CC");
            gauge.CriticalRangeBrush = Brush.Parse("#FFFF5360");
        }
        gauge.TrackThickness = 2;
        gauge.RangeThickness = 3;
        gauge.MajorTickLength = 12;
        gauge.MinorTickLength = 5;
        gauge.TickThickness = 1.5;
        gauge.NeedleThickness = 2;
        gauge.MinorTickCount = 3;
        gauge.TickFontSize = 14;
        gauge.ValueFontSize = 64;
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
