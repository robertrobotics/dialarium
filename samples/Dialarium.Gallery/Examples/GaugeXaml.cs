using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Data;
using Avalonia.Diagnostics;
using Avalonia.Media;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Themes;
using Dialarium.Measurements;

namespace Dialarium.Gallery.Examples;

/// <summary>Writes copyable XAML for a configured gauge: only values set on the gauge itself, never theme styling.</summary>
internal static class GaugeXaml
{
    private const string Indent = "    ";

    // Each inner array becomes one line of attributes.
    private static readonly AvaloniaProperty[][] AttributeLines =
    [
        [GaugeBase.LabelProperty],
        [GaugeBase.MinimumProperty, GaugeBase.MaximumProperty, GaugeBase.ValueProperty, GaugeBase.QualityProperty],
        [GaugeBase.UnitProperty, GaugeBase.FormatStringProperty],
        [InstrumentGaugeBase.ReadoutContentProperty],
        [RadialGauge.StartAngleProperty, RadialGauge.SweepAngleProperty],
        [RadialGauge.ValueStyleProperty, LinearGauge.ValueStyleProperty, LinearGauge.OriginProperty],
        [InstrumentGaugeBase.ShowTrailProperty, InstrumentGaugeBase.ShowPredictionProperty, InstrumentGaugeBase.ShowHistoryProperty],
        [InstrumentGaugeBase.SetpointProperty, InstrumentGaugeBase.SetpointToleranceProperty, RadialGauge.IsSetpointAlignedProperty,
            LinearGauge.IsSetpointAlignedProperty],
        [LinearGauge.OrientationProperty, LinearGauge.IsDirectionReversedProperty],
        [LinearGauge.MovementModeProperty, LinearGauge.PointerStyleProperty],
        [LinearGauge.IsCyclicProperty],
        [GaugeBase.MajorTickCountProperty, GaugeBase.MinorTickCountProperty],
        [GaugeBase.ShowTickLabelsProperty, GaugeBase.TickLabelFormatProperty],
        [InstrumentGaugeBase.ShowNeedleProperty, InstrumentGaugeBase.ShowValueProperty, InstrumentGaugeBase.ValueColoringProperty],
        [GaugeBase.IsAnimationEnabledProperty, GaugeBase.AnimationDurationProperty, InstrumentGaugeBase.AnimationEasingProperty],
        [InstrumentGaugeBase.TrackThicknessProperty, InstrumentGaugeBase.RangeThicknessProperty],
        [InstrumentGaugeBase.MajorTickLengthProperty, InstrumentGaugeBase.MinorTickLengthProperty, InstrumentGaugeBase.TickThicknessProperty],
        [InstrumentGaugeBase.NeedleThicknessProperty, InstrumentGaugeBase.ValueFontSizeProperty, InstrumentGaugeBase.TickFontSizeProperty],
        [InstrumentGaugeBase.TrackBrushProperty, InstrumentGaugeBase.ValueBrushProperty],
        [InstrumentGaugeBase.NeedleBrushProperty, InstrumentGaugeBase.TickBrushProperty, InstrumentGaugeBase.StateBrushProperty],
        [InstrumentGaugeBase.NormalRangeBrushProperty, InstrumentGaugeBase.WarningRangeBrushProperty, InstrumentGaugeBase.CriticalRangeBrushProperty],
        [RadialGauge.BackgroundProperty, RadialGauge.ForegroundProperty],
    ];

    private static readonly HashSet<AvaloniaProperty> Triggers = CreateTriggers();

    /// <summary>Gets whether a change to the property can change the written XAML.</summary>
    public static bool Affects(AvaloniaProperty property) => Triggers.Contains(property);

    public static string Write(InstrumentGaugeBase gauge, DialariumPalette palette)
    {
        ArgumentNullException.ThrowIfNull(gauge);
        var builder = new StringBuilder(1024);
        builder.Append("<!-- Theme, once in App.axaml: <themes:DialariumTheme Palette=\"")
            .Append(palette).Append("\" /> -->\n");

        var culture = IsLocal(gauge, GaugeBase.CultureProperty) ? gauge.Culture : null;
        if (culture is not null)
        {
            builder.Append("<!-- Culture: set gauge.Culture = CultureInfo.GetCultureInfo(\"")
                .Append(culture.Name).Append("\") in code; omit it to follow CurrentCulture. -->\n");
        }

        if (IsLocal(gauge, GaugeBase.StringsProperty) && gauge.Strings != GaugeStrings.Default)
        {
            builder.Append("<!-- Custom status messages: assign a GaugeStrings record to Strings, ")
                .Append("or override the Dialarium.Gauge.Strings resource. -->\n");
        }

        var ranges = gauge.Ranges?.ToArray() ?? [];
        // Avalonia XAML accepts xmlns declarations only on the document root, so they are listed for the host element.
        builder.Append("<!-- On the root element:\n     xmlns:controls=\"using:Dialarium.Avalonia.Controls\"");
        if (ranges.Length > 0)
        {
            builder.Append("\n     xmlns:collections=\"using:Avalonia.Collections\"");
        }

        builder.Append(" -->\n");
        var element = gauge switch
        {
            RadialGauge => "controls:RadialGauge",
            LinearGauge => "controls:LinearGauge",
            _ => throw new ArgumentException("Unsupported instrument type.", nameof(gauge)),
        };
        var continuation = new string(' ', element.Length + 2);
        builder.Append('<').Append(element);
        var firstAttribute = true;
        foreach (var line in AttributeLines)
        {
            var first = true;
            foreach (var property in line)
            {
                if (Format(gauge, property) is not { } value)
                {
                    continue;
                }

                builder.Append(firstAttribute ? " " : first ? "\n" + continuation : " ").Append(property.Name).Append("=\"").Append(value).Append('"');
                first = false;
                firstAttribute = false;
            }
        }

        if (ranges.Length == 0)
        {
            return builder.Append(" />\n").ToString();
        }

        builder.Append(">\n")
            .Append(Indent).Append('<').Append(element).Append(".Ranges>\n")
            .Append(Indent).Append(Indent).Append("<collections:AvaloniaList x:TypeArguments=\"controls:GaugeRange\">\n");
        foreach (var range in ranges)
        {
            builder.Append(Indent).Append(Indent).Append(Indent).Append("<controls:GaugeRange From=\"")
                .Append(Number(range.From)).Append("\" To=\"").Append(Number(range.To)).Append('"');
            if (range.Severity != ThresholdSeverity.Normal)
            {
                builder.Append(" Severity=\"").Append(range.Severity).Append('"');
            }

            if (!string.IsNullOrEmpty(range.Label))
            {
                builder.Append(" Label=\"").Append(Escape(range.Label)).Append('"');
            }

            if (BrushText(range.Brush) is { } brush)
            {
                builder.Append(" Brush=\"").Append(brush).Append('"');
            }

            builder.Append(" />\n");
        }

        return builder.Append(Indent).Append(Indent).Append("</collections:AvaloniaList>\n")
            .Append(Indent).Append("</").Append(element).Append(".Ranges>\n")
            .Append("</").Append(element).Append(">\n").ToString();
    }

    private static string? Format(InstrumentGaugeBase gauge, AvaloniaProperty property)
    {
        if ((property == RadialGauge.StartAngleProperty || property == RadialGauge.SweepAngleProperty
                || property == RadialGauge.ValueStyleProperty || property == RadialGauge.BackgroundProperty
                || property == RadialGauge.ForegroundProperty) && gauge is not RadialGauge
            || (property == LinearGauge.OrientationProperty || property == LinearGauge.IsDirectionReversedProperty
                || property == LinearGauge.MovementModeProperty || property == LinearGauge.PointerStyleProperty
                || property == LinearGauge.IsCyclicProperty) && gauge is not LinearGauge)
        {
            return null;
        }

        if (!IsLocal(gauge, property))
        {
            return null;
        }

        var value = gauge.GetValue(property);
        if (property == InstrumentGaugeBase.ReadoutContentProperty && value is not string)
        {
            return null;
        }
        // The reading is always worth showing; other values only when they differ from the control default.
        if (property != GaugeBase.ValueProperty && Equals(value, (property.GetMetadata(gauge.GetType()) as IStyledPropertyMetadata)?.DefaultValue))
        {
            return null;
        }

        return value switch
        {
            null => null,
            string text => text.Length == 0 ? null : Escape(text),
            double number => Number(number),
            bool flag => flag ? "True" : "False",
            TimeSpan time => time.ToString(@"hh\:mm\:ss\.FFFFFFF", CultureInfo.InvariantCulture).TrimEnd('.'),
            IBrush brush => BrushText(brush),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => Escape(value.ToString() ?? string.Empty),
        };
    }

    // Bindings and inspector edits are local values; theme setters and template values are not.
    private static bool IsLocal(AvaloniaObject target, AvaloniaProperty property) =>
        target.GetDiagnostic(property).Priority == BindingPriority.LocalValue;

    private static string Number(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    private static string? BrushText(IBrush? brush) =>
        brush is ISolidColorBrush { Opacity: 1 } solid
            ? "#" + solid.Color.ToUInt32().ToString("X8", CultureInfo.InvariantCulture) : null;

    private static string Escape(string text)
    {
        var escaped = text
            .Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("\"", "&quot;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal);
        // A leading brace would otherwise start a markup extension.
        return escaped.StartsWith('{') ? "{}" + escaped : escaped;
    }

    private static HashSet<AvaloniaProperty> CreateTriggers()
    {
        var triggers = new HashSet<AvaloniaProperty>
        {
            GaugeBase.CultureProperty, GaugeBase.StringsProperty, GaugeBase.RangesProperty, GaugeBase.RangeDescriptionProperty,
        };
        foreach (var line in AttributeLines)
        {
            triggers.UnionWith(line);
        }

        return triggers;
    }
}
