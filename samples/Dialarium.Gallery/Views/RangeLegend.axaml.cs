using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Dialarium.Avalonia.Controls;
using Dialarium.Measurements;

namespace Dialarium.Gallery.Views;

public sealed partial class RangeLegend : UserControl
{
    public static readonly StyledProperty<InstrumentGaugeBase?> GaugeProperty =
        AvaloniaProperty.Register<RangeLegend, InstrumentGaugeBase?>(nameof(Gauge));

    public static FuncValueConverter<int, bool> HasRanges { get; } = new(count => count > 0);

    public static IMultiValueConverter RangeBrush { get; } = new FuncMultiValueConverter<object?, IBrush?>(values =>
    {
        var items = values.ToArray();
        if (items.Length != 5 || items[1] is not ThresholdSeverity severity)
        {
            return null;
        }

        return items[0] as IBrush ?? severity switch
        {
            ThresholdSeverity.Normal => items[2] as IBrush,
            ThresholdSeverity.Warning => items[3] as IBrush,
            ThresholdSeverity.Critical => items[4] as IBrush,
            _ => throw new InvalidOperationException("Unknown threshold severity."),
        };
    });

    public static IMultiValueConverter RangeName { get; } = new FuncMultiValueConverter<object?, string>(values =>
    {
        var items = values.ToArray();
        if (items.Length != 3 || items[1] is not ThresholdSeverity severity)
        {
            return string.Empty;
        }

        var strings = items[2] as GaugeStrings ?? GaugeStrings.Default;
        var name = severity switch
        {
            ThresholdSeverity.Normal => strings.Normal,
            ThresholdSeverity.Warning => strings.Warning,
            ThresholdSeverity.Critical => strings.Critical,
            _ => throw new InvalidOperationException("Unknown threshold severity."),
        };
        return items[0] is string label && !string.IsNullOrWhiteSpace(label) ? $"{name} · {label}" : name;
    });

    public static IMultiValueConverter RangeBounds { get; } = new FuncMultiValueConverter<object?, string>(values =>
    {
        var items = values.ToArray();
        if (items.Length != 5 || items[0] is not double from || items[1] is not double to
            || items[4] == AvaloniaProperty.UnsetValue)
        {
            return string.Empty;
        }

        var format = items[4] is null ? items[2] as string : null;
        var culture = items[3] as CultureInfo ?? CultureInfo.CurrentCulture;
        return $"{from.ToString(format, culture)} – {to.ToString(format, culture)}";
    });

    public RangeLegend() => AvaloniaXamlLoader.Load(this);

    public InstrumentGaugeBase? Gauge
    {
        get => GetValue(GaugeProperty);
        set => SetValue(GaugeProperty, value);
    }
}
