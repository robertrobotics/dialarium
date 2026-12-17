using System.Globalization;
using Avalonia;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Controls;

/// <summary>
/// Operator insight shared by radial and linear instruments: a sample history that drives the motion trail, rate,
/// short-term prediction, and recent-history display, plus setpoint deviation and alert text.
/// </summary>
public abstract partial class InstrumentGaugeBase
{
    /// <summary>Defines <see cref="ShowTrail"/>.</summary>
    public static readonly StyledProperty<bool> ShowTrailProperty =
        AvaloniaProperty.Register<InstrumentGaugeBase, bool>(nameof(ShowTrail), true);
    /// <summary>Defines <see cref="TrailDuration"/>.</summary>
    public static readonly StyledProperty<TimeSpan> TrailDurationProperty =
        AvaloniaProperty.Register<InstrumentGaugeBase, TimeSpan>(nameof(TrailDuration), TimeSpan.FromSeconds(5),
            validate: value => value >= TimeSpan.Zero && value <= TimeSpan.FromMinutes(1), enableDataValidation: true);
    /// <summary>Defines <see cref="ShowPrediction"/>.</summary>
    public static readonly StyledProperty<bool> ShowPredictionProperty =
        AvaloniaProperty.Register<InstrumentGaugeBase, bool>(nameof(ShowPrediction), true);
    /// <summary>Defines <see cref="PredictionHorizon"/>.</summary>
    public static readonly StyledProperty<TimeSpan> PredictionHorizonProperty =
        AvaloniaProperty.Register<InstrumentGaugeBase, TimeSpan>(nameof(PredictionHorizon), TimeSpan.FromSeconds(10),
            validate: value => value >= TimeSpan.Zero && value <= TimeSpan.FromHours(1), enableDataValidation: true);
    /// <summary>Defines <see cref="Setpoint"/>.</summary>
    public static readonly StyledProperty<double> SetpointProperty =
        AvaloniaProperty.Register<InstrumentGaugeBase, double>(nameof(Setpoint), double.NaN,
            validate: value => !double.IsInfinity(value), enableDataValidation: true);
    /// <summary>Defines <see cref="SetpointTolerance"/>.</summary>
    public static readonly StyledProperty<double> SetpointToleranceProperty =
        AvaloniaProperty.Register<InstrumentGaugeBase, double>(nameof(SetpointTolerance),
            validate: value => double.IsFinite(value) && value >= 0, enableDataValidation: true);
    /// <summary>Defines <see cref="ShowHistory"/>.</summary>
    public static readonly StyledProperty<bool> ShowHistoryProperty =
        AvaloniaProperty.Register<InstrumentGaugeBase, bool>(nameof(ShowHistory));
    /// <summary>Defines <see cref="HistoryDuration"/>.</summary>
    public static readonly StyledProperty<TimeSpan> HistoryDurationProperty =
        AvaloniaProperty.Register<InstrumentGaugeBase, TimeSpan>(nameof(HistoryDuration), TimeSpan.FromSeconds(60),
            validate: value => value >= TimeSpan.FromSeconds(1) && value <= TimeSpan.FromHours(24), enableDataValidation: true);
    /// <summary>Defines <see cref="RatePerSecond"/>.</summary>
    public static readonly DirectProperty<InstrumentGaugeBase, double?> RatePerSecondProperty =
        AvaloniaProperty.RegisterDirect<InstrumentGaugeBase, double?>(nameof(RatePerSecond), gauge => gauge.RatePerSecond);
    /// <summary>Defines <see cref="PredictedValue"/>.</summary>
    public static readonly DirectProperty<InstrumentGaugeBase, double?> PredictedValueProperty =
        AvaloniaProperty.RegisterDirect<InstrumentGaugeBase, double?>(nameof(PredictedValue), gauge => gauge.PredictedValue);
    /// <summary>Defines <see cref="TrendText"/>.</summary>
    public static readonly DirectProperty<InstrumentGaugeBase, string> TrendTextProperty =
        AvaloniaProperty.RegisterDirect<InstrumentGaugeBase, string>(nameof(TrendText), gauge => gauge.TrendText);
    /// <summary>Defines <see cref="HasTrend"/>.</summary>
    public static readonly DirectProperty<InstrumentGaugeBase, bool> HasTrendProperty =
        AvaloniaProperty.RegisterDirect<InstrumentGaugeBase, bool>(nameof(HasTrend), gauge => gauge.HasTrend);
    /// <summary>Defines <see cref="PredictionText"/>.</summary>
    public static readonly DirectProperty<InstrumentGaugeBase, string> PredictionTextProperty =
        AvaloniaProperty.RegisterDirect<InstrumentGaugeBase, string>(nameof(PredictionText), gauge => gauge.PredictionText);
    /// <summary>Defines <see cref="HasPrediction"/>.</summary>
    public static readonly DirectProperty<InstrumentGaugeBase, bool> HasPredictionProperty =
        AvaloniaProperty.RegisterDirect<InstrumentGaugeBase, bool>(nameof(HasPrediction), gauge => gauge.HasPrediction);
    /// <summary>Defines <see cref="DeviationText"/>.</summary>
    public static readonly DirectProperty<InstrumentGaugeBase, string> DeviationTextProperty =
        AvaloniaProperty.RegisterDirect<InstrumentGaugeBase, string>(nameof(DeviationText), gauge => gauge.DeviationText);
    /// <summary>Defines <see cref="HasSetpoint"/>.</summary>
    public static readonly DirectProperty<InstrumentGaugeBase, bool> HasSetpointProperty =
        AvaloniaProperty.RegisterDirect<InstrumentGaugeBase, bool>(nameof(HasSetpoint), gauge => gauge.HasSetpoint);
    /// <summary>Defines <see cref="AlertText"/>.</summary>
    public static readonly DirectProperty<InstrumentGaugeBase, string> AlertTextProperty =
        AvaloniaProperty.RegisterDirect<InstrumentGaugeBase, string>(nameof(AlertText), gauge => gauge.AlertText);
    /// <summary>Defines <see cref="AlertSeverity"/>.</summary>
    public static readonly DirectProperty<InstrumentGaugeBase, ThresholdSeverity> AlertSeverityProperty =
        AvaloniaProperty.RegisterDirect<InstrumentGaugeBase, ThresholdSeverity>(nameof(AlertSeverity), gauge => gauge.AlertSeverity);
    /// <summary>Defines <see cref="HasAlert"/>.</summary>
    public static readonly DirectProperty<InstrumentGaugeBase, bool> HasAlertProperty =
        AvaloniaProperty.RegisterDirect<InstrumentGaugeBase, bool>(nameof(HasAlert), gauge => gauge.HasAlert);

    /// <summary>The window over which <see cref="RatePerSecond"/> is fitted.</summary>
    internal static readonly TimeSpan RateWindow = TimeSpan.FromSeconds(2);

    private readonly ReadingHistory _history = new();
    private TimeProvider _timeProvider = TimeProvider.System;
    private double? _ratePerSecond;
    private double? _predictedValue;
    private string _trendText = string.Empty;
    private bool _hasTrend;
    private string _predictionText = string.Empty;
    private bool _hasPrediction;
    private string _deviationText = string.Empty;
    private bool _hasSetpoint;
    private string _alertText = string.Empty;
    private ThresholdSeverity _alertSeverity;
    private bool _hasAlert;

    /// <summary>Gets or sets whether a fading trail shows where the reading has moved from within <see cref="TrailDuration"/>.</summary>
    public bool ShowTrail { get => GetValue(ShowTrailProperty); set => SetValue(ShowTrailProperty, value); }
    /// <summary>Gets or sets the motion-trail window, measured back from the newest sample. Zero hides the trail.</summary>
    public TimeSpan TrailDuration { get => GetValue(TrailDurationProperty); set => SetValue(TrailDurationProperty, value); }
    /// <summary>Gets or sets whether a hollow ghost pointer, or a trend vector on a moving scale, marks <see cref="PredictedValue"/>.</summary>
    public bool ShowPrediction { get => GetValue(ShowPredictionProperty); set => SetValue(ShowPredictionProperty, value); }
    /// <summary>Gets or sets how far ahead the linear prediction looks. Zero disables the prediction.</summary>
    public TimeSpan PredictionHorizon { get => GetValue(PredictionHorizonProperty); set => SetValue(PredictionHorizonProperty, value); }
    /// <summary>Gets or sets the target value in scale units, or NaN for none.</summary>
    public double Setpoint { get => GetValue(SetpointProperty); set => SetValue(SetpointProperty, value); }
    /// <summary>Gets or sets the accepted deviation either side of <see cref="Setpoint"/>, drawn as a window on the scale.</summary>
    public double SetpointTolerance { get => GetValue(SetpointToleranceProperty); set => SetValue(SetpointToleranceProperty, value); }
    /// <summary>Gets or sets whether a dwell ribbon, minimum and maximum markers, and a sparkline show recent history.</summary>
    public bool ShowHistory { get => GetValue(ShowHistoryProperty); set => SetValue(ShowHistoryProperty, value); }
    /// <summary>Gets or sets the history window, measured back from the newest sample.</summary>
    public TimeSpan HistoryDuration { get => GetValue(HistoryDurationProperty); set => SetValue(HistoryDurationProperty, value); }

    /// <summary>
    /// Gets or sets the clock that timestamps samples for the trail, rate, prediction, and history. History is
    /// sample-driven: the control never runs timers, so it changes only when a new reading arrives.
    /// </summary>
    public TimeProvider TimeProvider
    {
        get => _timeProvider;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _timeProvider = value;
            ClearHistory();
        }
    }

    /// <summary>Gets the least-squares rate of change over the last two seconds of samples, in units per second.</summary>
    public double? RatePerSecond => _ratePerSecond;
    /// <summary>Gets the reading extrapolated by <see cref="PredictionHorizon"/>, or null without a rate.</summary>
    public double? PredictedValue => _predictedValue;
    /// <summary>Gets the color-independent trend description, such as "▲ +0.9/s".</summary>
    public string TrendText => _trendText;
    /// <summary>Gets whether <see cref="TrendText"/> has content.</summary>
    public bool HasTrend => _hasTrend;
    /// <summary>
    /// Gets the text that explains the prediction marker, such as "→ 83.0 in 10 s". It is empty whenever the marker
    /// is hidden: prediction off, no rate yet, or a predicted move too small to draw.
    /// </summary>
    public string PredictionText => _predictionText;
    /// <summary>Gets whether the prediction marker is drawn and <see cref="PredictionText"/> has content.</summary>
    public bool HasPrediction => _hasPrediction;
    /// <summary>Gets the signed deviation from <see cref="Setpoint"/>, such as "+12.0 vs SP 55".</summary>
    public string DeviationText => _deviationText;
    /// <summary>Gets whether a finite setpoint is configured.</summary>
    public bool HasSetpoint => _hasSetpoint;
    /// <summary>Gets the short alert word: the active range's label, otherwise the localized severity badge.</summary>
    public string AlertText => _alertText;
    /// <summary>Gets the active warning or critical severity, or Normal.</summary>
    public ThresholdSeverity AlertSeverity => _alertSeverity;
    /// <summary>Gets whether a usable reading is in a warning or critical range.</summary>
    public bool HasAlert => _hasAlert;

    internal ReadingHistory History => _history;
    internal bool HasUsableSetpoint => double.IsFinite(Setpoint) && Setpoint >= Minimum && Setpoint <= Maximum;
    internal event Action? InsightChanged;

    /// <summary>Removes recorded samples; the trail, rate, prediction, and history restart from the next reading.</summary>
    public void ClearHistory()
    {
        _history.Clear();
        UpdateInsight();
    }

    /// <summary>Whether a predicted move is large enough (half a percent of the scale) for the prediction marker to be drawn.</summary>
    internal virtual bool IsVisiblePredictionMove(double from, double to) =>
        Math.Abs(GaugeMath.Normalize(to, Minimum, Maximum) - GaugeMath.Normalize(from, Minimum, Maximum)) > 0.005;

    /// <summary>Whether the current sample may be projected forward by <see cref="PredictionHorizon"/>.</summary>
    internal virtual bool CanPredict => true;

    /// <summary>The rate, in units per second, below which the trend reads as steady: 0.2% of the scale per second.</summary>
    internal virtual double SteadyRate => (Maximum - Minimum) * 0.002;

    /// <summary>The length of one turn on a cyclic scale, or zero when the scale does not wrap.</summary>
    internal virtual double CyclePeriod => 0;

    /// <summary>Maps a predicted value onto the scale; finite scales clamp, cyclic scales may wrap.</summary>
    internal virtual double ToScaleValue(double value) => Math.Clamp(value, Minimum, Maximum);

    private bool IsInsightConfigurationValid() =>
        !double.IsInfinity(Setpoint) && double.IsFinite(SetpointTolerance) && SetpointTolerance >= 0
        && TrailDuration >= TimeSpan.Zero && TrailDuration <= TimeSpan.FromMinutes(1)
        && PredictionHorizon >= TimeSpan.Zero && PredictionHorizon <= TimeSpan.FromHours(1)
        && HistoryDuration >= TimeSpan.FromSeconds(1) && HistoryDuration <= TimeSpan.FromHours(24);

    private void OnInsightPropertyChanging(AvaloniaPropertyChangedEventArgs change)
    {
        var property = change.Property;
        if (property == ValueProperty || property == QualityProperty)
        {
            // Record before the base class publishes the reading, so listeners see consistent history.
            RecordSample();
        }

        if (property == MinimumProperty || property == MaximumProperty)
        {
            // Samples drawn against another scale would place the trail and history at the wrong positions.
            _history.Clear();
        }
    }

    /// <summary>Handles insight properties after the base class; returns whether the change was one of them.</summary>
    private bool OnInsightPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        var property = change.Property;
        if (property == SetpointProperty || property == SetpointToleranceProperty || property == TrailDurationProperty
            || property == PredictionHorizonProperty || property == HistoryDurationProperty || property == ShowHistoryProperty)
        {
            RefreshConfiguration();
            return true;
        }

        if (property == ShowTrailProperty || property == ShowPredictionProperty)
        {
            UpdateInsight();
            return true;
        }

        return false;
    }

    private void RecordSample()
    {
        var value = Value;
        if (!double.IsFinite(value) || Quality == MeasurementQuality.Bad)
        {
            return;
        }

        var retain = TimeSpan.FromTicks(Math.Max(Math.Max(TrailDuration.Ticks, RateWindow.Ticks),
            ShowHistory ? HistoryDuration.Ticks : 0));
        _history.Add(_timeProvider.GetUtcNow(), value, retain);
    }

    private void UpdateInsight()
    {
        var culture = Culture ?? CultureInfo.CurrentCulture;
        var strings = Strings ?? GaugeStrings.Default;
        var usable = HasUsableReading && ConfigurationError is null;
        var rate = usable ? _history.Slope(RateWindow, CyclePeriod) : null;
        SetAndRaise(RatePerSecondProperty, ref _ratePerSecond, rate);
        SetAndRaise(PredictedValueProperty, ref _predictedValue,
            rate is { } r && PredictionHorizon > TimeSpan.Zero && double.IsFinite(Value) && CanPredict
                ? Value + (r * PredictionHorizon.TotalSeconds) : null);

        var trend = string.Empty;
        if (rate is { } slope && double.IsFinite(slope))
        {
            var steady = Math.Abs(slope) < SteadyRate;
            var arrow = steady ? strings.TrendSteady : slope > 0 ? strings.TrendRising : strings.TrendFalling;
            trend = string.Format(culture, strings.TrendFormat, arrow, slope);
        }

        SetAndRaise(TrendTextProperty, ref _trendText, trend);

        var prediction = string.Empty;
        if (ShowPrediction && _predictedValue is { } predicted && EffectiveValue is { } current && (!IsBounded || Maximum > Minimum))
        {
            var mapped = ToScaleValue(predicted);
            if (IsVisiblePredictionMove(current, mapped))
            {
                prediction = string.Format(culture, strings.PredictionFormat,
                    mapped.ToString(FormatString, culture), PredictionHorizon.TotalSeconds);
            }
        }

        SetAndRaise(PredictionTextProperty, ref _predictionText, prediction);
        SetAndRaise(HasPredictionProperty, ref _hasPrediction, prediction.Length > 0);
        SetAndRaise(HasTrendProperty, ref _hasTrend, trend.Length > 0);

        var hasSetpoint = double.IsFinite(Setpoint) && ConfigurationError is null;
        SetAndRaise(HasSetpointProperty, ref _hasSetpoint, hasSetpoint);
        var deviation = hasSetpoint && usable
            ? string.Format(culture, strings.DeviationFormat, Value - Setpoint,
                Setpoint.ToString(TickLabelFormat, culture), Unit ?? string.Empty)
            : string.Empty;
        // An empty unit must not leave a double space behind.
        deviation = string.Join(' ', deviation.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        SetAndRaise(DeviationTextProperty, ref _deviationText, deviation);

        var severity = usable && ActiveRange is { Severity: > ThresholdSeverity.Normal } active
            ? active.Severity : ThresholdSeverity.Normal;
        SetAndRaise(AlertSeverityProperty, ref _alertSeverity, severity);
        SetAndRaise(HasAlertProperty, ref _hasAlert, severity != ThresholdSeverity.Normal);
        var alert = severity == ThresholdSeverity.Normal ? string.Empty
            : (string.IsNullOrWhiteSpace(ActiveRange!.Label)
                ? severity == ThresholdSeverity.Critical ? strings.CriticalBadge : strings.WarningBadge
                : ActiveRange.Label).ToUpper(culture);
        SetAndRaise(AlertTextProperty, ref _alertText, alert);
        InsightChanged?.Invoke();
    }
}
