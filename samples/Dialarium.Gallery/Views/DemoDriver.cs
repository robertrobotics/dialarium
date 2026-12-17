using Avalonia.Controls;
using Avalonia.Threading;
using Dialarium.Avalonia.Controls;
using Dialarium.Gallery.ViewModels;

namespace Dialarium.Gallery.Views;

/// <summary>The system clock, shifted into the past while a warm-up period is replayed.</summary>
internal sealed class ShiftedClock : TimeProvider
{
    public TimeSpan Shift { get; set; }

    public override DateTimeOffset GetUtcNow() => TimeProvider.System.GetUtcNow() + Shift;
}

/// <summary>
/// Feeds deterministic demonstration signals into a set of gauges at 20 Hz while its host is visible. Before the first
/// live sample it replays a few seconds of the same signal, so trails, predictions, and history show immediately.
/// </summary>
internal sealed class DemoDriver : IDisposable
{
    private static readonly TimeSpan Step = TimeSpan.FromSeconds(1 / DemoSignal.SampleRate);
    private readonly List<(InstrumentGaugeBase Gauge, DemoSignal Signal)> _feeds = [];
    private readonly ShiftedClock _clock = new();
    private readonly DispatcherTimer _timer;
    private readonly Control _host;
    private DemoMood _mood;
    private bool _isPlaying = true;
    private bool _isActive;

    public DemoDriver(Control host)
    {
        _host = host;
        _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = Step };
        _timer.Tick += OnTick;
    }

    public long Sample { get; private set; }

    /// <summary>Raised after each live sample, for views that show derived text.</summary>
    public event EventHandler? Advanced;

    public DemoMood Mood
    {
        get => _mood;
        set
        {
            if (_mood != value)
            {
                _mood = value;
                Warmup();
            }
        }
    }

    public bool IsPlaying
    {
        get => _isPlaying;
        set
        {
            _isPlaying = value;
            UpdateTimer();
        }
    }

    /// <summary>Whether the host is on screen. Only an active, playing driver consumes timer ticks.</summary>
    public bool IsActive
    {
        get => _isActive;
        set
        {
            _isActive = value;
            UpdateTimer();
        }
    }

    internal bool IsTimerRunning => _timer.IsEnabled;

    internal TimeSpan Interval
    {
        get => _timer.Interval;
        set => _timer.Interval = value;
    }

    public void Clear() => _feeds.Clear();

    /// <summary>Stops writing samples to <paramref name="gauge"/>; its value and history stay as they are.</summary>
    public void Remove(InstrumentGaugeBase gauge) => _feeds.RemoveAll(feed => ReferenceEquals(feed.Gauge, gauge));

    public void Add(InstrumentGaugeBase gauge, DemoSignal signal)
    {
        gauge.IsAnimationEnabled = false;
        gauge.TimeProvider = _clock;

        _feeds.Add((gauge, signal));
    }

    /// <summary>Starts the signal again and replays its last eight seconds into every gauge.</summary>
    public void Warmup()
    {
        const int samples = 160;
        foreach (var (gauge, _) in _feeds)
        {
            gauge.ClearHistory();
        }

        Sample = 0;
        _clock.Shift = -(Step * samples);
        for (var index = 0; index < samples; index++)
        {
            _clock.Shift += Step;
            Write();
            Sample++;
        }

        _clock.Shift = TimeSpan.Zero;
        Advanced?.Invoke(this, EventArgs.Empty);
    }

    public void Advance()
    {
        Write();
        Sample++;
        Advanced?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Tick -= OnTick;
    }

    private void Write()
    {
        foreach (var (gauge, signal) in _feeds)
        {
            gauge.Value = signal.Sample(Sample, _mood);
        }
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (!_host.IsEffectivelyVisible)
        {
            return;
        }

        Advance();
    }

    private void UpdateTimer() => _timer.IsEnabled = _isActive && _isPlaying;
}
