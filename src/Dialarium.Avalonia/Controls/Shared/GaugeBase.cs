using System.Collections.Specialized;
using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Dialarium.Avalonia.Automation;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Controls;

/// <summary>Shared, non-editable telemetry semantics. Raw values are never coerced into the scale.</summary>
[PseudoClasses(":missing", ":invalid", ":out-of-range", ":uncertain", ":stale", ":bad", ":warning", ":critical")]
public abstract class GaugeBase : TemplatedControl
{
    /// <summary>Defines <see cref="Minimum"/>.</summary>
    public static readonly StyledProperty<double> MinimumProperty =
        AvaloniaProperty.Register<GaugeBase, double>(nameof(Minimum), validate: double.IsFinite, enableDataValidation: true);
    /// <summary>Defines <see cref="Maximum"/>.</summary>
    public static readonly StyledProperty<double> MaximumProperty =
        AvaloniaProperty.Register<GaugeBase, double>(nameof(Maximum), 100, validate: double.IsFinite, enableDataValidation: true);
    /// <summary>Defines <see cref="Value"/>.</summary>
    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<GaugeBase, double>(nameof(Value), double.NaN,
            defaultBindingMode: BindingMode.OneWay, enableDataValidation: true);
    /// <summary>Defines <see cref="Quality"/>.</summary>
    public static readonly StyledProperty<MeasurementQuality> QualityProperty =
        AvaloniaProperty.Register<GaugeBase, MeasurementQuality>(nameof(Quality), validate: Enum.IsDefined, enableDataValidation: true);
    /// <summary>Defines <see cref="Label"/>.</summary>
    public static readonly StyledProperty<string?> LabelProperty = AvaloniaProperty.Register<GaugeBase, string?>(nameof(Label));
    /// <summary>Defines <see cref="Unit"/>.</summary>
    public static readonly StyledProperty<string?> UnitProperty = AvaloniaProperty.Register<GaugeBase, string?>(nameof(Unit));
    /// <summary>Defines <see cref="FormatString"/>.</summary>
    public static readonly StyledProperty<string> FormatStringProperty =
        AvaloniaProperty.Register<GaugeBase, string>(nameof(FormatString), "F1");
    /// <summary>Defines <see cref="Culture"/>.</summary>
    public static readonly StyledProperty<CultureInfo?> CultureProperty =
        AvaloniaProperty.Register<GaugeBase, CultureInfo?>(nameof(Culture));
    /// <summary>Defines <see cref="MajorTickCount"/>.</summary>
    public static readonly StyledProperty<int> MajorTickCountProperty =
        AvaloniaProperty.Register<GaugeBase, int>(nameof(MajorTickCount), 6, validate: value => value is >= 2 and <= 101, enableDataValidation: true);
    /// <summary>Defines <see cref="MinorTickCount"/>.</summary>
    public static readonly StyledProperty<int> MinorTickCountProperty =
        AvaloniaProperty.Register<GaugeBase, int>(nameof(MinorTickCount), 4, validate: value => value is >= 0 and <= 10, enableDataValidation: true);
    /// <summary>Defines <see cref="ShowTickLabels"/>.</summary>
    public static readonly StyledProperty<bool> ShowTickLabelsProperty = AvaloniaProperty.Register<GaugeBase, bool>(nameof(ShowTickLabels), true);
    /// <summary>Defines <see cref="TickLabelFormat"/>.</summary>
    public static readonly StyledProperty<string> TickLabelFormatProperty = AvaloniaProperty.Register<GaugeBase, string>(nameof(TickLabelFormat), "G4");
    /// <summary>Defines <see cref="Ranges"/>.</summary>
    public static readonly StyledProperty<IEnumerable<GaugeRange>?> RangesProperty =
        AvaloniaProperty.Register<GaugeBase, IEnumerable<GaugeRange>?>(nameof(Ranges));
    /// <summary>Defines <see cref="Strings"/>.</summary>
    public static readonly StyledProperty<GaugeStrings> StringsProperty =
        AvaloniaProperty.Register<GaugeBase, GaugeStrings>(nameof(Strings), GaugeStrings.Default, validate: value => value is not null);
    /// <summary>Defines <see cref="IsAnimationEnabled"/>.</summary>
    public static readonly StyledProperty<bool> IsAnimationEnabledProperty = AvaloniaProperty.Register<GaugeBase, bool>(nameof(IsAnimationEnabled));
    /// <summary>Defines <see cref="ReducedMotion"/>.</summary>
    public static readonly StyledProperty<bool> ReducedMotionProperty = AvaloniaProperty.Register<GaugeBase, bool>(nameof(ReducedMotion));
    /// <summary>Defines <see cref="AnimationDuration"/>.</summary>
    public static readonly StyledProperty<TimeSpan> AnimationDurationProperty =
        AvaloniaProperty.Register<GaugeBase, TimeSpan>(nameof(AnimationDuration), TimeSpan.FromMilliseconds(120),
            validate: value => value >= TimeSpan.Zero && value <= TimeSpan.FromSeconds(1), enableDataValidation: true);
    /// <summary>Defines <see cref="EffectiveValue"/>.</summary>
    public static readonly DirectProperty<GaugeBase, double?> EffectiveValueProperty =
        AvaloniaProperty.RegisterDirect<GaugeBase, double?>(nameof(EffectiveValue), gauge => gauge.EffectiveValue);
    /// <summary>Defines <see cref="ReadingState"/>.</summary>
    public static readonly DirectProperty<GaugeBase, ReadingState> ReadingStateProperty =
        AvaloniaProperty.RegisterDirect<GaugeBase, ReadingState>(nameof(ReadingState), gauge => gauge.ReadingState);
    /// <summary>Defines <see cref="ActiveRange"/>.</summary>
    public static readonly DirectProperty<GaugeBase, GaugeRange?> ActiveRangeProperty =
        AvaloniaProperty.RegisterDirect<GaugeBase, GaugeRange?>(nameof(ActiveRange), gauge => gauge.ActiveRange);
    /// <summary>Defines <see cref="ConfigurationError"/>.</summary>
    public static readonly DirectProperty<GaugeBase, string?> ConfigurationErrorProperty =
        AvaloniaProperty.RegisterDirect<GaugeBase, string?>(nameof(ConfigurationError), gauge => gauge.ConfigurationError);
    /// <summary>Defines <see cref="FormattedValue"/>.</summary>
    public static readonly DirectProperty<GaugeBase, string> FormattedValueProperty =
        AvaloniaProperty.RegisterDirect<GaugeBase, string>(nameof(FormattedValue), gauge => gauge.FormattedValue);
    /// <summary>Defines <see cref="StatusText"/>.</summary>
    public static readonly DirectProperty<GaugeBase, string> StatusTextProperty =
        AvaloniaProperty.RegisterDirect<GaugeBase, string>(nameof(StatusText), gauge => gauge.StatusText);
    /// <summary>Defines <see cref="RangeDescription"/>.</summary>
    public static readonly DirectProperty<GaugeBase, string> RangeDescriptionProperty =
        AvaloniaProperty.RegisterDirect<GaugeBase, string>(nameof(RangeDescription), gauge => gauge.RangeDescription);

    private double? _effectiveValue;
    private ReadingState _readingState = ReadingState.Missing;
    private GaugeRange? _activeRange;
    private string? _configurationError;
    private string _formattedValue = GaugeStrings.Default.MissingValue;
    private string _statusText = GaugeStrings.Default.Missing;
    private string _rangeDescription = string.Empty;
    private GaugeRange[] _ranges = [];
    private readonly HashSet<GaugeRange> _subscribedRanges = [];
    private INotifyCollectionChanged? _collection;
    private bool _attached;
    private bool _invalidRanges;
    private bool _validFormats = true;

    /// <summary>Gets or sets the finite lower scale bound; does not change the reading.</summary>
    public double Minimum { get => GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    /// <summary>Gets or sets the finite upper scale bound; does not change the reading.</summary>
    public double Maximum { get => GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    /// <summary>Gets or sets the raw sample. NaN means missing; infinity is invalid.</summary>
    public double Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    /// <summary>Gets or sets host-supplied quality. The control never runs freshness timers.</summary>
    public MeasurementQuality Quality { get => GetValue(QualityProperty); set => SetValue(QualityProperty, value); }
    /// <summary>Gets or sets the measurement name and default accessible name.</summary>
    public string? Label { get => GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    /// <summary>Gets or sets display-only unit text.</summary>
    public string? Unit { get => GetValue(UnitProperty); set => SetValue(UnitProperty, value); }
    /// <summary>Gets or sets the .NET numeric readout format; invalid formats visibly invalidate configuration.</summary>
    public string FormatString { get => GetValue(FormatStringProperty); set => SetValue(FormatStringProperty, value); }
    /// <summary>Gets or sets display culture, or null for the current culture.</summary>
    public CultureInfo? Culture { get => GetValue(CultureProperty); set => SetValue(CultureProperty, value); }
    /// <summary>Gets or sets 2-101 major ticks, including both endpoints.</summary>
    public int MajorTickCount { get => GetValue(MajorTickCountProperty); set => SetValue(MajorTickCountProperty, value); }
    /// <summary>Gets or sets 0-10 minor ticks per major interval.</summary>
    public int MinorTickCount { get => GetValue(MinorTickCountProperty); set => SetValue(MinorTickCountProperty, value); }
    /// <summary>Gets or sets whether non-colliding scale labels are displayed.</summary>
    public bool ShowTickLabels { get => GetValue(ShowTickLabelsProperty); set => SetValue(ShowTickLabelsProperty, value); }
    /// <summary>Gets or sets the independent scale-label numeric format.</summary>
    public string TickLabelFormat { get => GetValue(TickLabelFormatProperty); set => SetValue(TickLabelFormatProperty, value); }
    /// <summary>Gets or sets up to 256 finite threshold intervals. Observable edits are tracked while attached.</summary>
    public IEnumerable<GaugeRange>? Ranges { get => GetValue(RangesProperty); set => SetValue(RangesProperty, value); }
    /// <summary>Gets or sets immutable localized messages.</summary>
    public GaugeStrings Strings { get => GetValue(StringsProperty); set => SetValue(StringsProperty, value); }
    /// <summary>Gets or sets optional visual interpolation; raw data and state never animate.</summary>
    public bool IsAnimationEnabled { get => GetValue(IsAnimationEnabledProperty); set => SetValue(IsAnimationEnabledProperty, value); }
    /// <summary>Gets or sets a motion opt-out, normally supplied by Dialarium.Motion.Reduced.</summary>
    public bool ReducedMotion { get => GetValue(ReducedMotionProperty); set => SetValue(ReducedMotionProperty, value); }
    /// <summary>Gets or sets a transition duration from zero to one second.</summary>
    public TimeSpan AnimationDuration { get => GetValue(AnimationDurationProperty); set => SetValue(AnimationDurationProperty, value); }
    /// <summary>
    /// Gets the clamped or cyclically wrapped finite drawing value, or null for unusable data/configuration. An
    /// instrument without a scale, such as a <see cref="DigitalDisplay"/> whose scale is hidden, reports the reading unclamped.
    /// </summary>
    public double? EffectiveValue => _effectiveValue;
    /// <summary>Gets the scale-related state of the raw or cyclically wrapped reading, independently of quality.</summary>
    public ReadingState ReadingState => _readingState;
    /// <summary>Gets the winning interval evaluated against the raw or cyclically wrapped reading, or null.</summary>
    public GaugeRange? ActiveRange => _activeRange;
    /// <summary>Gets a visible configuration error, or null when configuration is usable.</summary>
    public string? ConfigurationError => _configurationError;
    /// <summary>Gets the formatted reading, preserving raw out-of-range values unless a cyclic instrument wraps them.</summary>
    public string FormattedValue => _formattedValue;
    /// <summary>Gets color-independent quality, range, and configuration descriptions.</summary>
    public string StatusText => _statusText;
    /// <summary>Gets the complete text legend for configured bands, including intervals outside the visible scale.</summary>
    public string RangeDescription => _rangeDescription;

    internal event Action? ScaleChanged;
    internal event Action<bool>? ReadingChanged;
    internal GaugeBand[] Bands { get; private set; } = [];
    /// <summary>Gets the configured threshold intervals, captured when <see cref="Ranges"/> last changed.</summary>
    internal IReadOnlyList<GaugeRange> ConfiguredRanges => _ranges;
    internal string[] TickLabels { get; private set; } = [];
    internal bool HasUsableReading => EffectiveValue.HasValue && Quality != MeasurementQuality.Bad;
    internal string AccessibleValue => $"{FormattedValue} {Unit}; {StatusText}".Trim();
    /// <summary>Gets whether <see cref="Minimum"/> and <see cref="Maximum"/> bound the reading; see <see cref="HasScale"/>.</summary>
    internal bool IsBounded => HasScale;
    private GaugeStrings Messages => Strings ?? GaugeStrings.Default;
    private bool HasValidBounds => !HasScale || (double.IsFinite(Minimum) && double.IsFinite(Maximum) && Minimum < Maximum);

    /// <summary>
    /// Gets whether the instrument presents a scale. Without one, <see cref="Minimum"/> and <see cref="Maximum"/> are
    /// ignored: the reading is never below or above range, <see cref="EffectiveValue"/> is not clamped, and only
    /// <see cref="Ranges"/> classify it. Call <see cref="RefreshConfiguration"/> when the answer changes.
    /// </summary>
    protected virtual bool HasScale => true;

    /// <summary>Validates values arriving through bindings as well as direct property assignment.</summary>
    protected virtual bool IsConfigurationValid() =>
        Strings is not null && Enum.IsDefined(Quality)
        && MajorTickCount is >= 2 and <= 101 && MinorTickCount is >= 0 and <= 10
        && AnimationDuration >= TimeSpan.Zero && AnimationDuration <= TimeSpan.FromSeconds(1);

    /// <summary>Revalidates shape-specific configuration without modifying the supplied values.</summary>
    protected void RefreshConfiguration() => RebuildScale();

    /// <summary>Resolves a finite reading for presentation without modifying Value. Called only with usable configuration.</summary>
    protected virtual double GetPresentationValue(double value) => value;

    /// <inheritdoc />
    protected override AutomationPeer OnCreateAutomationPeer() => new GaugeAutomationPeer(this);

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _attached = true;
        RefreshRanges();
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _attached = false;
        UnsubscribeRanges();
        ReadingChanged?.Invoke(true);
        base.OnDetachedFromVisualTree(e);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var property = change.Property;
        if (property == RangesProperty)
        {
            RefreshRanges();
        }
        else if (property == MinimumProperty || property == MaximumProperty || property == FormatStringProperty
            || property == CultureProperty || property == TickLabelFormatProperty || property == MajorTickCountProperty
            || property == MinorTickCountProperty || property == ShowTickLabelsProperty || property == StringsProperty
            || property == DataValidationErrors.HasErrorsProperty)
        {
            RebuildScale();
        }
        else if (property == QualityProperty)
        {
            if (change.OldValue is MeasurementQuality previous && Enum.IsDefined(previous) && Enum.IsDefined(Quality))
            {
                UpdateReading(true);
            }
            else
            {
                RebuildScale();
            }
        }
        else if (property == ValueProperty || property == LabelProperty || property == UnitProperty)
        {
            UpdateReading(property != ValueProperty);
        }
        else if (property == AnimationDurationProperty)
        {
            RebuildScale();
        }
        else if (property == IsAnimationEnabledProperty || property == ReducedMotionProperty)
        {
            ReadingChanged?.Invoke(true);
        }
    }

    private void RefreshRanges()
    {
        VerifyAccess();
        UnsubscribeRanges();
        var ranges = new List<GaugeRange>();
        _invalidRanges = false;
        if (Ranges is { } source)
        {
            foreach (var range in source)
            {
                if (range is null || ranges.Count == 256)
                {
                    _invalidRanges = true;
                    break;
                }

                ranges.Add(range);
            }
        }

        _ranges = ranges.ToArray();
        if (_attached)
        {
            _collection = Ranges as INotifyCollectionChanged;
            if (_collection is not null)
            {
                _collection.CollectionChanged += OnRangesChanged;
            }

            foreach (var range in _ranges)
            {
                if (_subscribedRanges.Add(range))
                {
                    range.PropertyChanged += OnRangeChanged;
                }
            }
        }

        RebuildScale();
    }

    private void UnsubscribeRanges()
    {
        if (_collection is not null)
        {
            _collection.CollectionChanged -= OnRangesChanged;
            _collection = null;
        }

        foreach (var range in _subscribedRanges)
        {
            range.PropertyChanged -= OnRangeChanged;
        }

        _subscribedRanges.Clear();
    }

    private void OnRangesChanged(object? sender, NotifyCollectionChangedEventArgs e) => RefreshRanges();
    private void OnRangeChanged(object? sender, AvaloniaPropertyChangedEventArgs e) => RebuildScale();

    private void RebuildScale()
    {
        VerifyAccess();
        var culture = Culture ?? CultureInfo.CurrentCulture;
        _validFormats = GaugeMath.IsValidFormat(FormatString, culture) && GaugeMath.IsValidFormat(TickLabelFormat, culture);
        var invalidRanges = _invalidRanges;
        foreach (var range in _ranges)
        {
            invalidRanges |= !double.IsFinite(range.From) || !double.IsFinite(range.To)
                || range.From >= range.To || !Enum.IsDefined(range.Severity);
        }

        SetAndRaise(ConfigurationErrorProperty, ref _configurationError,
            DataValidationErrors.GetHasErrors(this) ? Messages.InvalidBinding
            : !HasValidBounds ? Messages.InvalidScale : !IsConfigurationValid() ? Messages.InvalidConfiguration
            : invalidRanges ? Messages.InvalidRanges : !_validFormats ? Messages.InvalidFormat : null);
        Bands = [];
        TickLabels = [];
        var legend = new StringBuilder();
        if (ConfigurationError is null)
        {
            foreach (var range in _ranges)
            {
                if (legend.Length > 0)
                {
                    legend.Append("; ");
                }

                legend.Append(DescribeSeverity(range.Severity)).Append(": ")
                    .Append(range.From.ToString(TickLabelFormat, culture)).Append(" - ")
                    .Append(range.To.ToString(TickLabelFormat, culture));
                if (!string.IsNullOrWhiteSpace(range.Label))
                {
                    legend.Append(" (").Append(range.Label).Append(')');
                }
            }
        }

        if (ConfigurationError is null && HasScale)
        {
            TickLabels = new string[MajorTickCount];
            for (var index = 0; index < TickLabels.Length; index++)
            {
                TickLabels[index] = GaugeMath.Interpolate(Minimum, Maximum, (double)index / (MajorTickCount - 1))
                    .ToString(TickLabelFormat, culture);
            }

            var endpoints = new SortedSet<double> { Minimum, Maximum };
            foreach (var range in _ranges)
            {
                endpoints.Add(Math.Clamp(range.From, Minimum, Maximum));
                endpoints.Add(Math.Clamp(range.To, Minimum, Maximum));
            }

            var bands = new List<GaugeBand>();
            var from = Minimum;
            foreach (var to in endpoints)
            {
                if (to > from && SelectRange(from) is { } range)
                {
                    bands.Add(new GaugeBand(GaugeMath.Normalize(from, Minimum, Maximum),
                        GaugeMath.Normalize(to, Minimum, Maximum), range));
                }

                from = to;
            }

            Bands = bands.ToArray();
        }

        SetAndRaise(RangeDescriptionProperty, ref _rangeDescription, legend.ToString());
        UpdateReading(true);
        ScaleChanged?.Invoke();
    }

    private GaugeRange? SelectRange(double value)
    {
        GaugeRange? winner = null;
        foreach (var range in _ranges)
        {
            if (value >= range.From && (value < range.To || (HasScale && value == Maximum && range.To == Maximum))
                && (winner is null || range.Severity >= winner.Severity))
            {
                winner = range;
            }
        }

        return winner;
    }

    private void UpdateReading(bool snap)
    {
        var previousState = ReadingState;
        var previousRange = ActiveRange;
        var finite = double.IsFinite(Value);
        var reading = finite && ConfigurationError is null ? GetPresentationValue(Value) : Value;
        var state = !HasValidBounds ? ReadingState.InvalidRange
            : double.IsNaN(Value) ? ReadingState.Missing
            : !finite ? ReadingState.InvalidValue
            : HasScale && reading < Minimum ? ReadingState.BelowRange
            : HasScale && reading > Maximum ? ReadingState.AboveRange : ReadingState.Normal;
        SetAndRaise(ReadingStateProperty, ref _readingState, state);
        SetAndRaise(EffectiveValueProperty, ref _effectiveValue,
            ConfigurationError is null && finite ? HasScale ? Math.Clamp(reading, Minimum, Maximum) : reading : null);
        SetAndRaise(ActiveRangeProperty, ref _activeRange,
            ConfigurationError is null && finite ? SelectRange(reading) : null);
        var formatted = double.IsNaN(Value) ? Messages.MissingValue
            : !finite || !_validFormats ? Messages.InvalidValue
            : reading.ToString(FormatString, Culture ?? CultureInfo.CurrentCulture);
        SetAndRaise(FormattedValueProperty, ref _formattedValue, formatted);

        if (snap || state != previousState || !ReferenceEquals(previousRange, ActiveRange))
        {
            UpdateStatus(state);
        }

        ReadingChanged?.Invoke(snap || !HasUsableReading);
        (ControlAutomationPeer.FromElement(this) as GaugeAutomationPeer)?.NotifyReadingChanged();
    }

    private void UpdateStatus(ReadingState state)
    {
        var quality = Quality switch
        {
            MeasurementQuality.Good => Messages.Good,
            MeasurementQuality.Uncertain => Messages.Uncertain,
            MeasurementQuality.Bad => Messages.Bad,
            MeasurementQuality.Stale => Messages.Stale,
            _ => Messages.InvalidConfiguration,
        };
        var reading = state switch
        {
            ReadingState.Missing => Messages.Missing,
            ReadingState.InvalidValue => Messages.InvalidValue,
            ReadingState.AboveRange => Messages.AboveRange,
            ReadingState.BelowRange => Messages.BelowRange,
            _ => null,
        };
        var status = reading is null ? quality : $"{reading} \u00B7 {quality}";
        if (ActiveRange is { } active)
        {
            status = $"{DescribeSeverity(active.Severity)} \u00B7 {status}";
            if (!string.IsNullOrWhiteSpace(active.Label))
            {
                status += $" \u00B7 {active.Label}";
            }
        }

        if (ConfigurationError is { } error)
        {
            status = $"{error} \u00B7 {status}";
        }

        SetAndRaise(StatusTextProperty, ref _statusText, status);
        PseudoClasses.Set(":missing", state == ReadingState.Missing);
        PseudoClasses.Set(":invalid", ConfigurationError is not null || state == ReadingState.InvalidValue);
        PseudoClasses.Set(":out-of-range", state is ReadingState.AboveRange or ReadingState.BelowRange);
        PseudoClasses.Set(":uncertain", Quality == MeasurementQuality.Uncertain);
        PseudoClasses.Set(":stale", Quality == MeasurementQuality.Stale);
        PseudoClasses.Set(":bad", Quality == MeasurementQuality.Bad);
        PseudoClasses.Set(":warning", ActiveRange?.Severity == ThresholdSeverity.Warning);
        PseudoClasses.Set(":critical", ActiveRange?.Severity == ThresholdSeverity.Critical);
    }

    private string DescribeSeverity(ThresholdSeverity severity) => severity switch
    {
        ThresholdSeverity.Normal => Messages.Normal,
        ThresholdSeverity.Warning => Messages.Warning,
        ThresholdSeverity.Critical => Messages.Critical,
        _ => throw new InvalidOperationException("Unknown threshold severity."),
    };
}

internal readonly record struct GaugeBand(double From, double To, GaugeRange Range);
