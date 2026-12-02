using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Themes;
using Dialarium.Measurements;

namespace Dialarium.Gallery.ViewModels;

public sealed record GaugeLookRange(double From, double To, ThresholdSeverity Severity, string Label);

/// <summary>A complete, industry-flavored RadialGauge starting point: theme, scale, thresholds, and a typical reading.</summary>
public sealed class GaugeLook
{
    private IReadOnlyList<GaugeRange>? _previewRanges;

    public required string Name { get; init; }
    public required string Industry { get; init; }
    public required string Summary { get; init; }
    public required DialariumPalette Palette { get; init; }
    public required string Label { get; init; }
    public required string Unit { get; init; }
    public required double Minimum { get; init; }
    public required double Maximum { get; init; }
    public required double Value { get; init; }
    public double StartAngle { get; init; } = 225;
    public double SweepAngle { get; init; } = 270;
    public int MajorTicks { get; init; } = 6;
    public string Format { get; init; } = "F1";
    public bool ShowNeedle { get; init; } = true;
    public GaugeValueColoring ValueColoring { get; init; }
    public required IReadOnlyList<GaugeLookRange> Ranges { get; init; }

    /// <summary>Shared, read-only ranges for the look's thumbnail.</summary>
    public IReadOnlyList<GaugeRange> PreviewRanges => _previewRanges ??= CreateRanges();

    public GaugeRange[] CreateRanges()
    {
        var ranges = new GaugeRange[Ranges.Count];
        for (var index = 0; index < ranges.Length; index++)
        {
            var range = Ranges[index];
            ranges[index] = new GaugeRange { From = range.From, To = range.To, Severity = range.Severity, Label = range.Label };
        }

        return ranges;
    }

    public override string ToString() => Name;

    internal static IReadOnlyList<GaugeLook> All { get; } =
    [
        new()
        {
            Name = "Essential", Industry = "General purpose", Palette = DialariumPalette.Modern,
            Summary = "Balanced defaults for everyday process values.",
            Label = "Line pressure", Unit = "kPa", Minimum = 0, Maximum = 100, Value = 62.5,
            Ranges =
            [
                new(0, 70, ThresholdSeverity.Normal, "Operating"),
                new(70, 90, ThresholdSeverity.Warning, "High"),
                new(90, 100, ThresholdSeverity.Critical, "Limit"),
            ],
        },
        new()
        {
            Name = "Process plant", Industry = "Oil, gas & chemicals", Palette = DialariumPalette.Industrial,
            Summary = "High-contrast vessel pressure with a hard trip zone.",
            Label = "Separator pressure", Unit = "bar", Minimum = 0, Maximum = 16, Value = 8.4, MajorTicks = 9,
            ValueColoring = GaugeValueColoring.All,
            Ranges =
            [
                new(0, 10, ThresholdSeverity.Normal, "Operating"),
                new(10, 13, ThresholdSeverity.Warning, "High"),
                new(13, 16, ThresholdSeverity.Critical, "Trip"),
            ],
        },
        new()
        {
            Name = "Power grid", Industry = "Utilities & energy", Palette = DialariumPalette.Classic,
            Summary = "Half-dial frequency band centered on nominal.",
            Label = "Grid frequency", Unit = "Hz", Minimum = 47.5, Maximum = 52.5, Value = 50.02,
            StartAngle = 270, SweepAngle = 180, MajorTicks = 6, Format = "F2",
            Ranges =
            [
                new(47.5, 49, ThresholdSeverity.Critical, "Under-frequency"),
                new(49, 49.8, ThresholdSeverity.Warning, "Low"),
                new(49.8, 50.2, ThresholdSeverity.Normal, "Nominal"),
                new(50.2, 51, ThresholdSeverity.Warning, "High"),
                new(51, 52.5, ThresholdSeverity.Critical, "Over-frequency"),
            ],
        },
        new()
        {
            Name = "Motorsport", Industry = "Automotive & test benches", Palette = DialariumPalette.Modern,
            Summary = "Tachometer with a shift light band and redline.",
            Label = "Engine speed", Unit = "rpm", Minimum = 0, Maximum = 9000, Value = 4200, MajorTicks = 10, Format = "F0",
            ValueColoring = GaugeValueColoring.Readout,
            Ranges =
            [
                new(0, 6500, ThresholdSeverity.Normal, "Power band"),
                new(6500, 7500, ThresholdSeverity.Warning, "Shift"),
                new(7500, 9000, ThresholdSeverity.Critical, "Redline"),
            ],
        },
        new()
        {
            Name = "Building climate", Industry = "HVAC & facilities", Palette = DialariumPalette.Modern,
            Summary = "Comfort band with gentle warnings on both sides.",
            Label = "Supply air", Unit = "°C", Minimum = 10, Maximum = 30, Value = 21.5, MajorTicks = 5,
            Ranges =
            [
                new(10, 16, ThresholdSeverity.Warning, "Cool"),
                new(16, 26, ThresholdSeverity.Normal, "Comfort"),
                new(26, 30, ThresholdSeverity.Warning, "Warm"),
            ],
        },
        new()
        {
            Name = "Laboratory", Industry = "Life sciences", Palette = DialariumPalette.Classic,
            Summary = "Symmetric pH scale for precise bench readings.",
            Label = "Sample acidity", Unit = "pH", Minimum = 0, Maximum = 14, Value = 7.21,
            StartAngle = 270, SweepAngle = 180, MajorTicks = 8, Format = "F2",
            Ranges =
            [
                new(0, 4, ThresholdSeverity.Critical, "Acidic"),
                new(4, 6.5, ThresholdSeverity.Warning, "Low"),
                new(6.5, 8.5, ThresholdSeverity.Normal, "Neutral"),
                new(8.5, 10, ThresholdSeverity.Warning, "High"),
                new(10, 14, ThresholdSeverity.Critical, "Alkaline"),
            ],
        },
        new()
        {
            Name = "Robotics", Industry = "Robotics & automation", Palette = DialariumPalette.Industrial,
            Summary = "Bidirectional joint load with symmetric limits.",
            Label = "Joint torque", Unit = "N·m", Minimum = -60, Maximum = 60, Value = 12.5,
            StartAngle = 210, SweepAngle = 300, MajorTicks = 7,
            ValueColoring = GaugeValueColoring.Arc,
            Ranges =
            [
                new(-60, -45, ThresholdSeverity.Critical, "Limit"),
                new(-45, -30, ThresholdSeverity.Warning, "High load"),
                new(-30, 30, ThresholdSeverity.Normal, "Nominal"),
                new(30, 45, ThresholdSeverity.Warning, "High load"),
                new(45, 60, ThresholdSeverity.Critical, "Limit"),
            ],
        },
        new()
        {
            Name = "Water treatment", Industry = "Water & wastewater", Palette = DialariumPalette.Industrial,
            Summary = "Needle-free tank level ring with alarm bands.",
            Label = "Tank level", Unit = "%", Minimum = 0, Maximum = 100, Value = 64,
            StartAngle = 200, SweepAngle = 320, MajorTicks = 11, Format = "F0", ShowNeedle = false,
            ValueColoring = GaugeValueColoring.All,
            Ranges =
            [
                new(0, 10, ThresholdSeverity.Critical, "Low-low"),
                new(10, 25, ThresholdSeverity.Warning, "Low"),
                new(25, 80, ThresholdSeverity.Normal, "Normal"),
                new(80, 92, ThresholdSeverity.Warning, "High"),
                new(92, 100, ThresholdSeverity.Critical, "High-high"),
            ],
        },
    ];
}
