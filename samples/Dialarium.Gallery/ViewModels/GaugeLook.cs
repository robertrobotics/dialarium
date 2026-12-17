using Avalonia.Layout;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Themes;
using Dialarium.Measurements;

namespace Dialarium.Gallery.ViewModels;

public sealed record GaugeLookRange(double From, double To, ThresholdSeverity Severity, string Label);

public enum GaugeLookCategory
{
    General,
    Automotive,
    Buildings,
    Energy,
    Industrial,
    Laboratory,
    Navigation,
    Robotics,
    Water,
}

/// <summary>An industry-flavored instrument starting point: theme, scale, thresholds, and a typical reading.</summary>
public sealed class GaugeLook
{
    private IReadOnlyList<GaugeRange>? _previewRanges;

    public required string Name { get; init; }
    public required string Industry { get; init; }
    public GaugeLookCategory Category { get; init; } = GaugeLookCategory.General;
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
    public bool IsCyclic { get; init; }
    public double Setpoint { get; init; } = double.NaN;
    public double SetpointTolerance { get; init; }
    public bool SetpointAligned { get; init; }
    public bool ShowHistory { get; init; }
    public Orientation LinearOrientation { get; init; }
    public bool LinearDirectionReversed { get; init; }
    public LinearGaugeMovementMode LinearMovementMode { get; init; }
    public LinearGaugePointerStyle LinearPointerStyle { get; init; }
    public LinearGaugeValueStyle LinearValueStyle { get; init; }
    /// <summary>The value a linear bar grows from, such as zero on a signed scale; NaN for none.</summary>
    public double LinearOrigin { get; init; } = double.NaN;
    /// <summary>Automotive looks keep the Halo but use a transparent face, scale labels, and a large digital reading.</summary>
    public bool AutomotiveFace { get; init; }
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
            Name = "Process plant", Industry = "Oil, gas & chemicals", Category = GaugeLookCategory.Industrial, Palette = DialariumPalette.Industrial,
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
            Name = "Power grid", Industry = "Utilities & energy", Category = GaugeLookCategory.Energy, Palette = DialariumPalette.Classic,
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
            Name = "Motorsport", Industry = "Automotive & test benches", Category = GaugeLookCategory.Automotive, Palette = DialariumPalette.Modern,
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
            Name = "Building climate", Industry = "HVAC & facilities", Category = GaugeLookCategory.Buildings, Palette = DialariumPalette.Modern,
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
            Name = "Laboratory", Industry = "Life sciences", Category = GaugeLookCategory.Laboratory, Palette = DialariumPalette.Classic,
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
            Name = "Robotics", Industry = "Robotics & automation", Category = GaugeLookCategory.Robotics, Palette = DialariumPalette.Industrial,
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
            Name = "Water treatment", Industry = "Water & wastewater", Category = GaugeLookCategory.Water, Palette = DialariumPalette.Industrial,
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

    /// <summary>The initial radial look: the Halo presentation with every insight switched on.</summary>
    internal static GaugeLook Flagship { get; } = new()
    {
        Name = "Halo insight",
        Industry = "Energy storage",
        Category = GaugeLookCategory.Energy,
        Palette = DialariumPalette.Modern,
        Summary = "Halo with every insight: setpoint window, motion trail, 10 s prediction, and a minute of history.",
        Label = "Cell temperature",
        Unit = "°C",
        Minimum = 0,
        Maximum = 80,
        Value = 41,
        MajorTicks = 5,
        Format = "F1",
        Setpoint = 40,
        SetpointTolerance = 4,
        ShowHistory = true,
        Ranges =
        [
            new(0, 50, ThresholdSeverity.Normal, "Normal"),
            new(50, 60, ThresholdSeverity.Warning, "Warm"),
            new(60, 80, ThresholdSeverity.Critical, "Thermal limit"),
        ],
    };

    /// <summary>Radial looks that showcase the Halo presentation's night, deviation, and history modes.</summary>
    private static IReadOnlyList<GaugeLook> InsightLooks { get; } =
    [
        new()
        {
            Name = "Night shift", Industry = "Robotic machining", Category = GaugeLookCategory.Robotics, Palette = DialariumPalette.Night,
            Summary = "Red-shifted spindle speed against the commanded setpoint, safe for dark-adapted eyes in an unlit cell.",
            Label = "Spindle", Unit = "krpm", Minimum = 0, Maximum = 120, Value = 86, MajorTicks = 7, Format = "F0",
            Setpoint = 85, SetpointTolerance = 3,
            Ranges =
            [
                new(0, 95, ThresholdSeverity.Normal, "Service"),
                new(95, 108, ThresholdSeverity.Warning, "Overspeed"),
                new(108, 120, ThresholdSeverity.Critical, "Trip"),
            ],
        },
        new()
        {
            Name = "Setpoint control", Industry = "Process control", Category = GaugeLookCategory.Industrial, Palette = DialariumPalette.Modern,
            Summary = "Deviation dial: the setpoint sits at twelve o'clock and the arc shows the error.",
            Label = "Reactor temperature", Unit = "°C", Minimum = 0, Maximum = 200, Value = 152, MajorTicks = 5, Format = "F1",
            Setpoint = 150, SetpointTolerance = 5, SetpointAligned = true,
            Ranges =
            [
                new(0, 170, ThresholdSeverity.Normal, "Controlled"),
                new(170, 185, ThresholdSeverity.Warning, "High"),
                new(185, 200, ThresholdSeverity.Critical, "Runaway"),
            ],
        },
        Flagship,
    ];

    private static GaugeLook Heading { get; } = new()
    {
        Name = "Navigation heading",
        Industry = "Navigation & avionics",
        Category = GaugeLookCategory.Navigation,
        Palette = DialariumPalette.Modern,
        Summary = "A continuous heading tape: 360 degrees wraps to zero beneath a fixed line.",
        Label = "Heading",
        Unit = "°",
        Minimum = 0,
        Maximum = 360,
        Value = 355,
        MajorTicks = 13,
        Format = "000",
        IsCyclic = true,
        LinearMovementMode = LinearGaugeMovementMode.MovingScale,
        Ranges = [],
    };

    internal static IReadOnlyList<GaugeLook> Linear { get; } =
    [
        .. All,
        Heading,
        new()
        {
            Name = "Vertical level", Industry = "Storage & process", Category = GaugeLookCategory.Industrial, Palette = DialariumPalette.Industrial,
            Summary = "An upright tank-level scale, centered over its numeric readout.",
            Label = "Tank level", Unit = "%", Minimum = 0, Maximum = 100, Value = 64,
            MajorTicks = 6, Format = "F0", LinearOrientation = Orientation.Vertical,
            Ranges =
            [
                new(0, 75, ThresholdSeverity.Normal, "Operating"),
                new(75, 90, ThresholdSeverity.Warning, "High"),
                new(90, 100, ThresholdSeverity.Critical, "Limit"),
            ],
        },
        new()
        {
            Name = "Vertical heading", Industry = "Navigation & avionics", Category = GaugeLookCategory.Navigation, Palette = DialariumPalette.Modern,
            Summary = "A vertical closed-loop heading tape with a fixed line and seamless north crossing.",
            Label = "Heading", Unit = "°", Minimum = 0, Maximum = 360, Value = 355,
            MajorTicks = 13, Format = "000", IsCyclic = true, LinearOrientation = Orientation.Vertical,
            LinearMovementMode = LinearGaugeMovementMode.MovingScale,
            Ranges = Heading.Ranges,
        },
        new()
        {
            Name = "Airspeed tape", Industry = "Aviation & simulation", Category = GaugeLookCategory.Navigation, Palette = DialariumPalette.Modern,
            Summary = "A vertical moving scale with a fixed line and speed bands.",
            Label = "Airspeed", Unit = "kt", Minimum = 0, Maximum = 300, Value = 145, Format = "F0",
            MajorTicks = 7, LinearOrientation = Orientation.Vertical, LinearMovementMode = LinearGaugeMovementMode.MovingScale,
            Ranges =
            [
                new(0, 60, ThresholdSeverity.Warning, "Low speed"),
                new(60, 220, ThresholdSeverity.Normal, "Operating"),
                new(220, 260, ThresholdSeverity.Warning, "Caution"),
                new(260, 300, ThresholdSeverity.Critical, "Limit"),
            ],
        },
        new()
        {
            Name = "Battery charge", Industry = "Energy & mobility", Category = GaugeLookCategory.Energy, Palette = DialariumPalette.Modern,
            Summary = "A filled charge bar (the opt-in Bar style) with low-reserve and critical bands.",
            Label = "State of charge", Unit = "%", Minimum = 0, Maximum = 100, Value = 68, Format = "F0",
            MajorTicks = 6, LinearPointerStyle = LinearGaugePointerStyle.Line, ValueColoring = GaugeValueColoring.Arc,
            LinearValueStyle = LinearGaugeValueStyle.Bar,
            Ranges =
            [
                new(0, 10, ThresholdSeverity.Critical, "Critical reserve"),
                new(10, 25, ThresholdSeverity.Warning, "Low reserve"),
                new(25, 100, ThresholdSeverity.Normal, "Available"),
            ],
        },
        new()
        {
            Name = "Tank depth", Industry = "Water & storage", Category = GaugeLookCategory.Water, Palette = DialariumPalette.Industrial,
            Summary = "A reversed vertical scale: zero is at the top and depth increases downward.",
            Label = "Water depth", Unit = "m", Minimum = 0, Maximum = 20, Value = 7.2,
            MajorTicks = 6, LinearOrientation = Orientation.Vertical, LinearDirectionReversed = true,
            Ranges =
            [
                new(0, 15, ThresholdSeverity.Normal, "Operating"),
                new(15, 18, ThresholdSeverity.Warning, "Deep"),
                new(18, 20, ThresholdSeverity.Critical, "Limit"),
            ],
        },
        new()
        {
            Name = "Servo position", Industry = "Robotics & motion", Category = GaugeLookCategory.Robotics, Palette = DialariumPalette.Industrial,
            Summary = "A signed position tape that moves beneath a fixed center marker.",
            Label = "Axis position", Unit = "mm", Minimum = -100, Maximum = 100, Value = 24.5,
            MajorTicks = 9, LinearMovementMode = LinearGaugeMovementMode.MovingScale,
            Ranges =
            [
                new(-100, -85, ThresholdSeverity.Warning, "Travel limit"),
                new(-85, 85, ThresholdSeverity.Normal, "Travel"),
                new(85, 100, ThresholdSeverity.Warning, "Travel limit"),
            ],
        },
        new()
        {
            Name = "Bow thruster", Industry = "Maritime & offshore", Category = GaugeLookCategory.Navigation, Palette = DialariumPalette.Modern,
            Summary = "Port and starboard thrust grow from zero, with the commanded thrust as a setpoint and deadband.",
            Label = "Bow thruster", Unit = "% stbd", Minimum = -100, Maximum = 100, Value = 42, Format = "+0;-0;0",
            MajorTicks = 5, LinearOrigin = 0, Setpoint = 50, SetpointTolerance = 5,
            Ranges = [],
        },
        new()
        {
            Name = "Drive power", Industry = "Automotive & mobility", Category = GaugeLookCategory.Automotive, Palette = DialariumPalette.Modern,
            Summary = "One bar for regeneration and drive power from zero; the limited ends light up only when approached.",
            Label = "Power", Unit = "kW", Minimum = -100, Maximum = 250, Value = 64, Format = "F0",
            MajorTicks = 8, LinearOrigin = 0,
            Ranges =
            [
                new(-100, -60, ThresholdSeverity.Warning, "Regen limit"),
                new(200, 250, ThresholdSeverity.Warning, "Power limit"),
            ],
        },
        new()
        {
            Name = "Loop deviation", Industry = "Process control", Category = GaugeLookCategory.Industrial, Palette = DialariumPalette.Industrial,
            Summary = "The scale is centered on the setpoint and the bar is the error, so a bank lines up on target.",
            Label = "Line pressure", Unit = "bar", Minimum = 0, Maximum = 100, Value = 58, Format = "F1",
            MajorTicks = 6, Setpoint = 55, SetpointTolerance = 4, SetpointAligned = true,
            Ranges =
            [
                new(10, 20, ThresholdSeverity.Critical, "Low limit"),
                new(20, 30, ThresholdSeverity.Warning, "Low"),
                new(40, 70, ThresholdSeverity.Normal, "Operating"),
                new(80, 90, ThresholdSeverity.Warning, "High"),
                new(90, 100, ThresholdSeverity.Critical, "High limit"),
            ],
        },
        new()
        {
            Name = "Joint with memory", Industry = "Robotics & motion", Category = GaugeLookCategory.Robotics, Palette = DialariumPalette.Modern,
            Summary = "A joint angle with soft limits; the dwell ribbon and sparkline show the range used this cycle.",
            Label = "Joint 5", Unit = "°", Minimum = -360, Maximum = 360, Value = 120, Format = "F0",
            MajorTicks = 9, ShowHistory = true,
            Ranges =
            [
                new(-360, -330, ThresholdSeverity.Critical, "Hard limit"),
                new(-330, -300, ThresholdSeverity.Warning, "Soft limit"),
                new(300, 330, ThresholdSeverity.Warning, "Soft limit"),
                new(330, 360, ThresholdSeverity.Critical, "Hard limit"),
            ],
        },
    ];

    internal static GaugeLook RoadSpeed { get; } = new()
    {
        Name = "Touring speed",
        Industry = "Automotive & mobility",
        Category = GaugeLookCategory.Automotive,
        Palette = DialariumPalette.Modern,
        AutomotiveFace = true,
        Summary = "A calm speed halo aligned to the posted limit: the deviation, trend, and arrival speed read at a glance.",
        Label = "Road speed",
        Unit = "mph",
        Minimum = 0,
        Maximum = 160,
        Value = 55,
        StartAngle = 225,
        SweepAngle = 270,
        MajorTicks = 9,
        Format = "F0",
        Setpoint = 70,
        SetpointTolerance = 5,
        Ranges =
        [
            new(80, 95, ThresholdSeverity.Warning, "Over limit"),
            new(95, 160, ThresholdSeverity.Critical, "Excess speed"),
        ],
    };

    internal static IReadOnlyList<GaugeLook> Radial { get; } =
    [
        .. All,
        .. InsightLooks,
        RoadSpeed,
        new()
        {
            Name = "Sport tachometer", Industry = "Automotive & motorsport", Category = GaugeLookCategory.Automotive,
            Palette = DialariumPalette.Modern, AutomotiveFace = true,
            Summary = "A performance halo: a shift zone, a redline that grows louder as revs approach it, and a predicted rpm.",
            Label = "Engine speed", Unit = "rpm", Minimum = 0, Maximum = 8000, Value = 4250,
            StartAngle = 225, SweepAngle = 270, MajorTicks = 9, Format = "F0",
            Ranges =
            [
                new(6000, 6500, ThresholdSeverity.Warning, "Shift"),
                new(6500, 8000, ThresholdSeverity.Critical, "Redline"),
            ],
        },
    ];
}
