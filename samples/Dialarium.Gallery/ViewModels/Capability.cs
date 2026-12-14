using Dialarium.Avalonia.Controls;
using Dialarium.Measurements;

namespace Dialarium.Gallery.ViewModels;

/// <summary>
/// One thing RadialGauge does, explained by showing the same signal with and without it, in plain words, and with the
/// XAML that turns it on.
/// </summary>
public sealed class Capability
{
    public required string Name { get; init; }
    public required string Summary { get; init; }
    public required string Headline { get; init; }
    public required string Explanation { get; init; }
    public required string WithoutCaption { get; init; }
    public required string WithCaption { get; init; }
    public required IReadOnlyList<string> Steps { get; init; }
    public required string Snippet { get; init; }
    public required GaugeLook Look { get; init; }
    public DemoMood Mood { get; init; } = DemoMood.Drift;

    /// <summary>When false the gauges hold one reading instead of following the live signal.</summary>
    public bool IsLive { get; init; } = true;

    /// <summary>Turns the capability on for the comparison's right-hand gauge.</summary>
    public required Action<RadialGauge> Enable { get; init; }

    /// <summary>Turns the capability off for the comparison's left-hand gauge, when "off" is not the baseline.</summary>
    public Action<RadialGauge>? Disable { get; init; }

    /// <summary>Switches the Studio's live gauge to show this capability after its look is applied.</summary>
    public Action<GalleryViewModel>? Try { get; init; }

    /// <summary>Describes what the right-hand gauge is showing right now.</summary>
    public required Func<RadialGauge, string> Live { get; init; }

    public int Number => All.Select((capability, index) => (capability, index)).First(item => ReferenceEquals(item.capability, this)).index + 1;
    public string NumberText => Number.ToString("00", System.Globalization.CultureInfo.InvariantCulture);
    public string Position => $"CAPABILITY {Number} OF {All.Count}";

    public override string ToString() => Name;

    private static GaugeLook Find(string name) => GaugeLook.Radial.First(look => look.Name == name);

    public static IReadOnlyList<Capability> All { get; } = Create();

    private static List<Capability> Create() =>
    [
        new()
        {
            Name = "Calm by default",
            Try = vm => vm.GaugeScenario = GaugeScenario.Normal,
            Summary = "Grey while normal, so an alarm is never lost in decoration.",
            Headline = "Quiet until something needs you",
            Explanation = "Halo draws a normal reading in neutral greys. Colour is reserved for warning and critical zones, so the eye goes straight to the one instrument that matters on a busy console.",
            WithoutCaption = "A coloured arc on every reading",
            WithCaption = "Halo: neutral while normal",
            Steps = ["Normal readings use the neutral track colour", "Warning and critical zones keep their colour", "Nothing competes with a real alarm"],
            Snippet = "ValueStyle=\"Halo\"  <!-- the default -->",
            Look = Find("Essential"),
            Mood = DemoMood.Steady,
            Disable = gauge =>
            {
                gauge.ValueStyle = RadialGaugeValueStyle.Arc;
                gauge.ValueColoring = GaugeValueColoring.All;
            },
            Enable = gauge => gauge.ValueStyle = RadialGaugeValueStyle.Halo,
            Live = gauge => gauge.HasAlert ? gauge.AlertText : "Neutral grey: nothing needs you right now",
        },
        new()
        {
            Name = "Alarms that speak",
            Try = vm => vm.GaugeScenario = GaugeScenario.Critical,
            Summary = "Colour, a shape and a word, never colour alone.",
            Headline = "An alarm you can read, not just see",
            Explanation = "When a reading enters a warning or critical range, Halo adds a badge shape and the range's own words to the colour. Colour-blind operators, glare and greyscale screenshots all still carry the alarm.",
            WithoutCaption = "Colour is the only signal",
            WithCaption = "Colour, shape and the range's name",
            Steps = ["Each range has a severity and a label", "Entering a range adds its badge and words", "Screen readers announce the same text"],
            Snippet = "<dial:GaugeRange From=\"13\" To=\"16\" Severity=\"Critical\" Label=\"Trip\" />",
            Look = Find("Process plant"),
            Mood = DemoMood.Alarm,
            Disable = gauge =>
            {
                gauge.ValueStyle = RadialGaugeValueStyle.Arc;
                gauge.ValueColoring = GaugeValueColoring.Arc;
            },
            Enable = gauge => gauge.ValueStyle = RadialGaugeValueStyle.Halo,
            Live = gauge => gauge.HasAlert ? gauge.AlertText : "No alarm right now. Wait for the reading to climb.",
        },
        new()
        {
            Name = "Motion trail",
            Try = vm => vm.IsGaugePlaying = true,
            Summary = "A fading arc that shows how fast the reading moves.",
            Headline = "See the speed, not just the value",
            Explanation = "The trail is the path of the last five seconds, fading with age. A long trail means a fast change and a short one means a steady reading. You can tell this without comparing two numbers in your head.",
            WithoutCaption = "Only where it is now",
            WithCaption = "Where it has been, last 5 s",
            Steps = ["Samples from the last 5 s are kept", "They are drawn behind the pointer, fading with age", "Length reads as rate of change"],
            Snippet = "ShowTrail=\"True\" TrailDuration=\"0:0:5\"",
            Look = Find("Halo insight"),
            Enable = gauge => gauge.ShowTrail = true,
            Live = gauge => gauge.HasTrend ? $"Changing at {gauge.TrendText}" : "Steady: the trail is short",
        },
        new()
        {
            Name = "Prediction",
            Try = vm => vm.IsGaugePlaying = true,
            Summary = "A hollow marker where the reading will be in 10 s.",
            Headline = "See where the reading is heading",
            Explanation = "The hollow marker with the small \"10s\" label is the predicted value ten seconds from now, at the current rate of change. When it points into a zone, you know before the alarm does. When the signal is steady, it hides.",
            WithoutCaption = "You find out when you get there",
            WithCaption = "Hollow marker: the value in 10 s",
            Steps = ["Rate is measured over the last 5 s", "Value + rate × horizon gives the marker", "Hidden while the signal is steady"],
            Snippet = "ShowPrediction=\"True\" PredictionHorizon=\"0:0:10\"",
            Look = Find("Halo insight"),
            Enable = gauge => gauge.ShowPrediction = true,
            Live = gauge => gauge.HasPrediction ? $"Predicted {gauge.PredictionText}" : "Steady: no prediction shown",
        },
        new()
        {
            Name = "Deviation from setpoint",
            Try = vm => vm.IsGaugePlaying = true,
            Summary = "Put the target at twelve o'clock and read the error.",
            Headline = "Read the error, not the number",
            Explanation = "Give the gauge a setpoint and a tolerance. The window is drawn on the scale, the readout states the deviation, and with alignment on the setpoint sits at twelve o'clock, so any tilt of the pointer means you are off target.",
            WithoutCaption = "You subtract the target yourself",
            WithCaption = "Setpoint at the top, error in words",
            Steps = ["Setpoint and tolerance draw a window", "The readout states the signed deviation", "Alignment rotates the scale to put the target on top"],
            Snippet = "Setpoint=\"150\" SetpointTolerance=\"5\" IsSetpointAligned=\"True\"",
            Look = Find("Setpoint control"),
            Disable = gauge => gauge.Setpoint = double.NaN,
            Enable = gauge =>
            {
                gauge.Setpoint = 150;
                gauge.SetpointTolerance = 5;
                gauge.IsSetpointAligned = true;
            },
            Live = gauge => gauge.HasSetpoint ? gauge.DeviationText : string.Empty,
        },
        new()
        {
            Name = "A minute of history",
            Try = vm => vm.GaugeShowHistory = true,
            Summary = "Sparkline, time in each zone, and min and max.",
            Headline = "Context without a separate chart",
            Explanation = "History adds a sparkline of the last minute inside the dial, a ribbon showing how long the reading spent in each zone, and minimum and maximum ticks on the scale. It answers \"is this normal for today?\" without opening a trend window.",
            WithoutCaption = "Only this instant",
            WithCaption = "The last minute, inside the dial",
            Steps = ["The gauge keeps a minute of samples", "Sparkline and dwell ribbon are drawn inside", "Min and max marks sit on the scale"],
            Snippet = "ShowHistory=\"True\" HistoryDuration=\"0:1:0\"",
            Look = Find("Halo insight"),
            Enable = gauge => gauge.ShowHistory = true,
            Live = gauge => "Sparkline and min / max update with every sample",
        },
        new()
        {
            Name = "Honest signal quality",
            Try = vm => vm.GaugeScenario = GaugeScenario.Stale,
            Summary = "Never show an old number as if it were live.",
            Headline = "Stale data looks stale",
            Explanation = "Quality is separate from the value. Uncertain and Stale keep the reading but say so in words and dim the pointer; Bad hides the pointer entirely. A frozen sensor can no longer pass for a calm one.",
            WithoutCaption = "Frozen sensor, looks perfectly fine",
            WithCaption = "Quality = Stale, said plainly",
            Steps = ["The host reports quality with each sample", "Uncertain and Stale dim and label the reading", "Bad suppresses the pointer and fill"],
            Snippet = "Quality=\"{Binding SensorQuality}\"",
            Look = Find("Building climate"),
            Mood = DemoMood.Steady,
            IsLive = false,
            Enable = gauge => gauge.Quality = MeasurementQuality.Stale,
            Live = gauge => gauge.StatusText,
        },
    ];
}
