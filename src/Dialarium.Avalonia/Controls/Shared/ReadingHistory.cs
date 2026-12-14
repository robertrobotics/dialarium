namespace Dialarium.Avalonia.Controls;

/// <summary>A bounded, time-ordered buffer of raw samples used for the trail, rate, prediction, and history.</summary>
internal sealed class ReadingHistory
{
    internal const int Capacity = 4096;
    private readonly (long Ticks, double Value)[] _samples = new (long, double)[Capacity];
    private int _start;
    private int _count;

    public int Count => _count;
    public long LatestTicks => _count == 0 ? 0 : this[_count - 1].Ticks;

    public (long Ticks, double Value) this[int index] => _samples[(_start + index) % Capacity];

    public void Clear()
    {
        _start = 0;
        _count = 0;
    }

    public void Add(DateTimeOffset time, double value, TimeSpan retain)
    {
        var ticks = time.UtcTicks;
        if (_count > 0 && ticks < LatestTicks)
        {
            // A clock that stepped backwards would corrupt every window; restart rather than reorder.
            Clear();
        }

        if (_count == Capacity)
        {
            _start = (_start + 1) % Capacity;
            _count--;
        }

        _samples[(_start + _count) % Capacity] = (ticks, value);
        _count++;
        var oldest = ticks - retain.Ticks;
        while (_count > 1 && this[0].Ticks < oldest && this[1].Ticks <= oldest)
        {
            // Keep one sample at or before the window start so the window has a defined starting value.
            _start = (_start + 1) % Capacity;
            _count--;
        }
    }

    /// <summary>Returns the index of the first sample at or after <paramref name="window"/> before the newest.</summary>
    public int FirstIndexWithin(TimeSpan window)
    {
        if (_count == 0)
        {
            return 0;
        }

        var oldest = LatestTicks - window.Ticks;
        var index = _count - 1;
        while (index > 0 && this[index - 1].Ticks >= oldest)
        {
            index--;
        }

        return index;
    }

    /// <summary>
    /// Least-squares slope in units per second over <paramref name="window"/>, or null unless the samples span at
    /// least a fifth of the window. A positive <paramref name="period"/> marks a cyclic quantity such as a heading:
    /// samples are unwrapped along the shortest path, so 359 followed by 1 is a step of +2, not -358.
    /// </summary>
    public double? Slope(TimeSpan window, double period = 0)
    {
        if (_count < 2)
        {
            return null;
        }

        var first = FirstIndexWithin(window);
        var n = _count - first;
        if (n < 2)
        {
            return null;
        }

        var origin = this[first].Ticks;
        if (LatestTicks - origin < window.Ticks / 5)
        {
            // A burst of edits within a few milliseconds is a step, not a rate; wait for a meaningful time base.
            return null;
        }

        double sumT = 0, sumV = 0, sumTT = 0, sumTV = 0;
        var previous = double.NaN;
        for (var index = first; index < _count; index++)
        {
            var (ticks, value) = this[index];
            if (period > 0 && !double.IsNaN(previous))
            {
                value += Math.Round((previous - value) / period) * period;
            }

            previous = value;
            var t = (ticks - origin) / (double)TimeSpan.TicksPerSecond;
            sumT += t;
            sumV += value;
            sumTT += t * t;
            sumTV += t * value;
        }

        var denominator = (n * sumTT) - (sumT * sumT);
        if (denominator <= 1e-12)
        {
            return null;
        }

        var slope = ((n * sumTV) - (sumT * sumV)) / denominator;
        return double.IsFinite(slope) ? slope : null;
    }

    /// <summary>Returns the minimum and maximum within <paramref name="window"/>, or null when empty.</summary>
    public (double Minimum, double Maximum)? Extremes(TimeSpan window)
    {
        if (_count == 0)
        {
            return null;
        }

        var minimum = double.PositiveInfinity;
        var maximum = double.NegativeInfinity;
        for (var index = FirstIndexWithin(window); index < _count; index++)
        {
            var value = this[index].Value;
            minimum = Math.Min(minimum, value);
            maximum = Math.Max(maximum, value);
        }

        return (minimum, maximum);
    }
}
