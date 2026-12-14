using Dialarium.Measurements;

namespace Dialarium.Gallery.ViewModels;

/// <summary>How a demonstration signal behaves relative to a look's thresholds.</summary>
public enum DemoMood
{
    /// <summary>Hovers around the look's typical reading.</summary>
    Steady,

    /// <summary>Climbs slowly from the typical reading toward the warning zone and back.</summary>
    Drift,

    /// <summary>Swings between the warning zone and deep into the critical zone.</summary>
    Alarm,
}

/// <summary>
/// A deterministic, repeatable signal for one look. Samples are a pure function of the sample index, so the showroom
/// and capability tour look the same on every run and tests can step them precisely.
/// </summary>
public sealed class DemoSignal
{
    public const double SampleRate = 20;

    private readonly double _nominal;
    private readonly double _warning;
    private readonly double _critical;
    private readonly double _span;
    private readonly double _phase;

    public DemoSignal(GaugeLook look, double phase = 0)
    {
        ArgumentNullException.ThrowIfNull(look);
        Look = look;
        _phase = phase;
        _span = look.Maximum - look.Minimum;
        _nominal = look.Value;
        // Alarms are demonstrated on the side of the scale where the look's next warning lies.
        _warning = Threshold(look, ThresholdSeverity.Warning) ?? look.Minimum + _span * 0.8;
        _critical = Threshold(look, ThresholdSeverity.Critical) ?? look.Minimum + _span * 0.92;
        if (_critical <= _warning)
        {
            _critical = Math.Min(look.Maximum, _warning + _span * 0.08);
        }
    }

    public GaugeLook Look { get; }

    public double Sample(long index, DemoMood mood)
    {
        var seconds = index / SampleRate + _phase;
        var wobble = _span * 0.012 * Math.Sin(seconds * 1.7) + _span * 0.006 * Math.Sin(seconds * 4.3 + 1);
        var value = mood switch
        {
            DemoMood.Steady => _nominal + _span * 0.02 * Math.Sin(seconds * 0.45) + wobble,
            DemoMood.Drift => Lerp(_nominal, Midpoint(_warning), Triangle(seconds / 24)) + wobble,
            DemoMood.Alarm => Lerp(Midpoint(_warning), _critical + (_critical - _warning) * 0.6, Triangle(seconds / 14)) + wobble,
            _ => throw new ArgumentOutOfRangeException(nameof(mood)),
        };

        if (Look.IsCyclic)
        {
            var range = Look.Maximum - Look.Minimum;
            return Look.Minimum + ((value - Look.Minimum) % range + range) % range;
        }

        return Math.Clamp(value, Look.Minimum - _span * 0.02, Look.Maximum + _span * 0.02);
    }

    private double Midpoint(double threshold) => threshold + (_critical - threshold) * 0.35;

    private static double Lerp(double from, double to, double amount) => from + (to - from) * amount;

    /// <summary>0 → 1 → 0 over one period, eased so turning points linger like a real process.</summary>
    private static double Triangle(double cycles)
    {
        var position = cycles - Math.Floor(cycles);
        var linear = position < 0.5 ? position * 2 : (1 - position) * 2;
        return linear * linear * (3 - 2 * linear);
    }

    private static double? Threshold(GaugeLook look, ThresholdSeverity severity)
    {
        double? best = null;
        foreach (var range in look.Ranges)
        {
            if (range.Severity != severity)
            {
                continue;
            }

            if (range.From >= look.Value && (best is null || range.From < best))
            {
                best = range.From;
            }
        }

        return best;
    }
}
