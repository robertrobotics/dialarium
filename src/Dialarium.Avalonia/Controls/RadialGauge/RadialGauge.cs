using System.Globalization;
using Avalonia;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Controls;

/// <summary>
/// A lookless circular instrument with raw telemetry semantics. The default <see cref="RadialGaugeValueStyle.Halo"/>
/// presentation stays neutral while readings are normal, shows recent motion and a short-term prediction, and makes
/// warning and critical states salient through color, shape, and text together.
/// </summary>
public class RadialGauge : InstrumentGaugeBase
{
    /// <summary>Defines <see cref="StartAngle"/>.</summary>
    public static readonly StyledProperty<double> StartAngleProperty =
        AvaloniaProperty.Register<RadialGauge, double>(nameof(StartAngle), 225, validate: double.IsFinite, enableDataValidation: true);
    /// <summary>Defines <see cref="SweepAngle"/>.</summary>
    public static readonly StyledProperty<double> SweepAngleProperty =
        AvaloniaProperty.Register<RadialGauge, double>(nameof(SweepAngle), 270,
            validate: value => double.IsFinite(value) && value != 0 && Math.Abs(value) <= 360, enableDataValidation: true);
    /// <summary>Defines <see cref="ValueStyle"/>.</summary>
    public static readonly StyledProperty<RadialGaugeValueStyle> ValueStyleProperty =
        AvaloniaProperty.Register<RadialGauge, RadialGaugeValueStyle>(nameof(ValueStyle), RadialGaugeValueStyle.Halo,
            validate: Enum.IsDefined, enableDataValidation: true);
    /// <summary>Defines <see cref="ShowTrail"/>.</summary>
    public static readonly StyledProperty<bool> ShowTrailProperty =
        AvaloniaProperty.Register<RadialGauge, bool>(nameof(ShowTrail), true);
    /// <summary>Defines <see cref="TrailDuration"/>.</summary>
    public static readonly StyledProperty<TimeSpan> TrailDurationProperty =
        AvaloniaProperty.Register<RadialGauge, TimeSpan>(nameof(TrailDuration), TimeSpan.FromSeconds(5),
            validate: value => value >= TimeSpan.Zero && value <= TimeSpan.FromMinutes(1), enableDataValidation: true);
    /// <summary>Defines <see cref="ShowPrediction"/>.</summary>
    public static readonly StyledProperty<bool> ShowPredictionProperty =
        AvaloniaProperty.Register<RadialGauge, bool>(nameof(ShowPrediction), true);
    /// <summary>Defines <see cref="PredictionHorizon"/>.</summary>
    public static readonly StyledProperty<TimeSpan> PredictionHorizonProperty =
        AvaloniaProperty.Register<RadialGauge, TimeSpan>(nameof(PredictionHorizon), TimeSpan.FromSeconds(10),
            validate: value => value >= TimeSpan.Zero && value <= TimeSpan.FromHours(1), enableDataValidation: true);
    /// <summary>Defines <see cref="Setpoint"/>.</summary>
    public static readonly StyledProperty<double> SetpointProperty =
        AvaloniaProperty.Register<RadialGauge, double>(nameof(Setpoint), double.NaN,
            validate: value => !double.IsInfinity(value), enableDataValidation: true);
    /// <summary>Defines <see cref="SetpointTolerance"/>.</summary>
    public static readonly StyledProperty<double> SetpointToleranceProperty =
        AvaloniaProperty.Register<RadialGauge, double>(nameof(SetpointTolerance),
            validate: value => double.IsFinite(value) && value >= 0, enableDataValidation: true);
    /// <summary>Defines <see cref="IsSetpointAligned"/>.</summary>
    public static readonly StyledProperty<bool> IsSetpointAlignedProperty =
        AvaloniaProperty.Register<RadialGauge, bool>(nameof(IsSetpointAligned));
    /// <summary>Defines <see cref="ShowHistory"/>.</summary>
    public static readonly StyledProperty<bool> ShowHistoryProperty =
        AvaloniaProperty.Register<RadialGauge, bool>(nameof(ShowHistory));
    /// <summary>Defines <see cref="HistoryDuration"/>.</summary>
    public static readonly StyledProperty<TimeSpan> HistoryDurationProperty =
        AvaloniaProperty.Register<RadialGauge, TimeSpan>(nameof(HistoryDuration), TimeSpan.FromSeconds(60),
            validate: value => value >= TimeSpan.FromSeconds(1) && value <= TimeSpan.FromHours(24), enableDataValidation: true);
    /// <summary>Defines <see cref="RatePerSecond"/>.</summary>
    public static readonly DirectProperty<RadialGauge, double?> RatePerSecondProperty =
        AvaloniaProperty.RegisterDirect<RadialGauge, double?>(nameof(RatePerSecond), gauge => gauge.RatePerSecond);
    /// <summary>Defines <see cref="PredictedValue"/>.</summary>
    public static readonly DirectProperty<RadialGauge, double?> PredictedValueProperty =
        AvaloniaProperty.RegisterDirect<RadialGauge, double?>(nameof(PredictedValue), gauge => gauge.PredictedValue);
    /// <summary>Defines <see cref="TrendText"/>.</summary>
    public static readonly DirectProperty<RadialGauge, string> TrendTextProperty =
        AvaloniaProperty.RegisterDirect<RadialGauge, string>(nameof(TrendText), gauge => gauge.TrendText);
    /// <summary>Defines <see cref="HasTrend"/>.</summary>
    public static readonly DirectProperty<RadialGauge, bool> HasTrendProperty =
        AvaloniaProperty.RegisterDirect<RadialGauge, bool>(nameof(HasTrend), gauge => gauge.HasTrend);
    /// <summary>Defines <see cref="PredictionText"/>.</summary>
    public static readonly DirectProperty<RadialGauge, string> PredictionTextProperty =
        AvaloniaProperty.RegisterDirect<RadialGauge, string>(nameof(PredictionText), gauge => gauge.PredictionText);
    /// <summary>Defines <see cref="HasPrediction"/>.</summary>
    public static readonly DirectProperty<RadialGauge, bool> HasPredictionProperty =
        AvaloniaProperty.RegisterDirect<RadialGauge, bool>(nameof(HasPrediction), gauge => gauge.HasPrediction);
    /// <summary>Defines <see cref="DeviationText"/>.</summary>
    public static readonly DirectProperty<RadialGauge, string> DeviationTextProperty =
        AvaloniaProperty.RegisterDirect<RadialGauge, string>(nameof(DeviationText), gauge => gauge.DeviationText);
    /// <summary>Defines <see cref="HasSetpoint"/>.</summary>
    public static readonly DirectProperty<RadialGauge, bool> HasSetpointProperty =
        AvaloniaProperty.RegisterDirect<RadialGauge, bool>(nameof(HasSetpoint), gauge => gauge.HasSetpoint);
    /// <summary>Defines <see cref="AlertText"/>.</summary>
    public static readonly DirectProperty<RadialGauge, string> AlertTextProperty =
        AvaloniaProperty.RegisterDirect<RadialGauge, string>(nameof(AlertText), gauge => gauge.AlertText);
    /// <summary>Defines <see cref="AlertSeverity"/>.</summary>
    public static readonly DirectProperty<RadialGauge, ThresholdSeverity> AlertSeverityProperty =
        AvaloniaProperty.RegisterDirect<RadialGauge, ThresholdSeverity>(nameof(AlertSeverity), gauge => gauge.AlertSeverity);
    /// <summary>Defines <see cref="HasAlert"/>.</summary>
    public static readonly DirectProperty<RadialGauge, bool> HasAlertProperty =
        AvaloniaProperty.RegisterDirect<RadialGauge, bool>(nameof(HasAlert), gauge => gauge.HasAlert);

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

    /// <summary>Initializes a new radial gauge.</summary>
    public RadialGauge()
    {
        ReadingChanged += _ => UpdateInsight();
        ScaleChanged += UpdateInsight;
    }

    /// <summary>Gets or sets the start in degrees; zero is twelve o'clock and positive is clockwise.</summary>
    public double StartAngle { get => GetValue(StartAngleProperty); set => SetValue(StartAngleProperty, value); }
    /// <summary>Gets or sets a signed, nonzero sweep of at most 360 degrees.</summary>
    public double SweepAngle { get => GetValue(SweepAngleProperty); set => SetValue(SweepAngleProperty, value); }
    /// <summary>Gets or sets the measured-value presentation; the default is <see cref="RadialGaugeValueStyle.Halo"/>.</summary>
    public RadialGaugeValueStyle ValueStyle { get => GetValue(ValueStyleProperty); set => SetValue(ValueStyleProperty, value); }
    /// <summary>Gets or sets whether a fading trail shows where the reading has moved from within <see cref="TrailDuration"/>.</summary>
    public bool ShowTrail { get => GetValue(ShowTrailProperty); set => SetValue(ShowTrailProperty, value); }
    /// <summary>Gets or sets the motion-trail window, measured back from the newest sample. Zero hides the trail.</summary>
    public TimeSpan TrailDuration { get => GetValue(TrailDurationProperty); set => SetValue(TrailDurationProperty, value); }
    /// <summary>Gets or sets whether a hollow chevron marks <see cref="PredictedValue"/> on the scale.</summary>
    public bool ShowPrediction { get => GetValue(ShowPredictionProperty); set => SetValue(ShowPredictionProperty, value); }
    /// <summary>Gets or sets how far ahead the linear prediction looks. Zero disables the prediction.</summary>
    public TimeSpan PredictionHorizon { get => GetValue(PredictionHorizonProperty); set => SetValue(PredictionHorizonProperty, value); }
    /// <summary>Gets or sets the target value in scale units, or NaN for none.</summary>
    public double Setpoint { get => GetValue(SetpointProperty); set => SetValue(SetpointProperty, value); }
    /// <summary>Gets or sets the accepted deviation either side of <see cref="Setpoint"/>, drawn as a window on the scale.</summary>
    public double SetpointTolerance { get => GetValue(SetpointToleranceProperty); set => SetValue(SetpointToleranceProperty, value); }
    /// <summary>
    /// Gets or sets whether the dial rotates so that <see cref="Setpoint"/> sits at twelve o'clock and value arcs grow
    /// from the setpoint. In a bank of aligned gauges every on-target pointer points up, so a deviation stands out.
    /// </summary>
    public bool IsSetpointAligned { get => GetValue(IsSetpointAlignedProperty); set => SetValue(IsSetpointAlignedProperty, value); }
    /// <summary>Gets or sets whether a sparkline, a dwell ribbon, and minimum and maximum markers show recent history.</summary>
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
    /// Gets the text that explains the prediction chevron, such as "→ 83.0 in 10 s". It is empty whenever the chevron
    /// is hidden: prediction off, no rate yet, or a predicted move too small to draw.
    /// </summary>
    public string PredictionText => _predictionText;
    /// <summary>Gets whether the prediction chevron is drawn and <see cref="PredictionText"/> has content.</summary>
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

    /// <summary>Gets the start angle after optional setpoint alignment.</summary>
    internal double EffectiveStartAngle =>
        IsSetpointAligned && HasUsableSetpoint && Maximum > Minimum
            ? -SweepAngle * GaugeMath.Normalize(Setpoint, Minimum, Maximum)
            : StartAngle % 360;

    /// <summary>Removes recorded samples; the trail, rate, prediction, and history restart from the next reading.</summary>
    public void ClearHistory()
    {
        _history.Clear();
        UpdateInsight();
    }

    /// <inheritdoc />
    protected override bool UsesCalmColoring => ValueStyle == RadialGaugeValueStyle.Halo;

    /// <inheritdoc />
    protected override bool IsConfigurationValid() =>
        base.IsConfigurationValid() && double.IsFinite(StartAngle) && double.IsFinite(SweepAngle)
        && SweepAngle != 0 && Math.Abs(SweepAngle) <= 360 && Enum.IsDefined(ValueStyle)
        && !double.IsInfinity(Setpoint) && double.IsFinite(SetpointTolerance) && SetpointTolerance >= 0
        && TrailDuration >= TimeSpan.Zero && TrailDuration <= TimeSpan.FromMinutes(1)
        && PredictionHorizon >= TimeSpan.Zero && PredictionHorizon <= TimeSpan.FromHours(1)
        && HistoryDuration >= TimeSpan.FromSeconds(1) && HistoryDuration <= TimeSpan.FromHours(24);

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        var property = change.Property;
        if (property == ValueProperty || property == QualityProperty)
        {
            // Record before the base class publishes the reading, so listeners see consistent history.
            RecordSample();
        }

        if (property == MinimumProperty || property == MaximumProperty)
        {
            // Samples drawn against another scale would place the trail and history at the wrong angles.
            _history.Clear();
        }

        base.OnPropertyChanged(change);
        if (property == StartAngleProperty || property == SweepAngleProperty || property == ValueStyleProperty
            || property == SetpointProperty || property == SetpointToleranceProperty || property == IsSetpointAlignedProperty
            || property == TrailDurationProperty || property == PredictionHorizonProperty || property == HistoryDurationProperty
            || property == ShowHistoryProperty)
        {
            RefreshConfiguration();
        }
        else if (property == ShowTrailProperty || property == ShowPredictionProperty)
        {
            UpdateInsight();
        }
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
        var rate = usable ? _history.Slope(RateWindow) : null;
        SetAndRaise(RatePerSecondProperty, ref _ratePerSecond, rate);
        SetAndRaise(PredictedValueProperty, ref _predictedValue,
            rate is { } r && PredictionHorizon > TimeSpan.Zero && double.IsFinite(Value)
                ? Value + (r * PredictionHorizon.TotalSeconds) : null);

        var trend = string.Empty;
        if (rate is { } slope && double.IsFinite(slope))
        {
            var span = Maximum - Minimum;
            var steady = Math.Abs(slope) < span * 0.002;
            var arrow = steady ? strings.TrendSteady : slope > 0 ? strings.TrendRising : strings.TrendFalling;
            trend = string.Format(culture, strings.TrendFormat, arrow, slope);
        }

        SetAndRaise(TrendTextProperty, ref _trendText, trend);

        var prediction = string.Empty;
        if (ShowPrediction && _predictedValue is { } predicted && EffectiveValue is { } current && Maximum > Minimum)
        {
            var clamped = Math.Clamp(predicted, Minimum, Maximum);
            if (IsVisiblePredictionMove(current, clamped))
            {
                prediction = string.Format(culture, strings.PredictionFormat,
                    clamped.ToString(FormatString, culture), PredictionHorizon.TotalSeconds);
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

    internal event Action? InsightChanged;

    /// <summary>Whether a predicted move is large enough (1.5 degrees of arc) for the chevron to be drawn.</summary>
    internal bool IsVisiblePredictionMove(double from, double to) =>
        Math.Abs(GaugeMath.Normalize(to, Minimum, Maximum) - GaugeMath.Normalize(from, Minimum, Maximum)) * Math.Abs(SweepAngle) > 1.5;
}
