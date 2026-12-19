using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Controls;

/// <summary>
/// A lookless numeric readout with raw telemetry semantics. The number uses tabular figures so digits never jitter,
/// stays neutral while readings are normal, and takes the severity color only in warning or critical ranges, paired
/// with the alert badge's shape and word. Quality is marked beside the number, not only in the status line: stale
/// readings keep their number, bad readings are struck through. A sparkline of recent history, the short-term
/// prediction, and an optional scale strip give the number context.
/// </summary>
/// <remarks>
/// Unlike the gauges, a display has no scale by default: <see cref="GaugeBase.Minimum"/> and
/// <see cref="GaugeBase.Maximum"/> are ignored, the reading is never out of range, and only
/// <see cref="GaugeBase.Ranges"/> classify it. Set <see cref="ShowScale"/> to add a scale strip and out-of-range states.
/// The number never animates or rolls: a readout must show the sample the host supplied.
/// </remarks>
[PseudoClasses(":panel", ":readout", ":compact", ":scale", ":quality-marker")]
public class DigitalDisplay : InstrumentGaugeBase
{
    /// <summary>Defines <see cref="DisplayStyle"/>.</summary>
    public static readonly StyledProperty<DigitalDisplayStyle> DisplayStyleProperty =
        AvaloniaProperty.Register<DigitalDisplay, DigitalDisplayStyle>(nameof(DisplayStyle),
            validate: Enum.IsDefined, enableDataValidation: true);
    /// <summary>Defines <see cref="OverflowBehavior"/>.</summary>
    public static readonly StyledProperty<DigitalDisplayOverflow> OverflowBehaviorProperty =
        AvaloniaProperty.Register<DigitalDisplay, DigitalDisplayOverflow>(nameof(OverflowBehavior),
            validate: Enum.IsDefined, enableDataValidation: true);
    /// <summary>Defines <see cref="ScientificFormat"/>.</summary>
    public static readonly StyledProperty<string> ScientificFormatProperty =
        AvaloniaProperty.Register<DigitalDisplay, string>(nameof(ScientificFormat), "0.###E+0");
    /// <summary>Defines <see cref="ShowScale"/>.</summary>
    public static readonly StyledProperty<bool> ShowScaleProperty =
        AvaloniaProperty.Register<DigitalDisplay, bool>(nameof(ShowScale));
    /// <summary>Defines <see cref="ShowQuality"/>.</summary>
    public static readonly StyledProperty<bool> ShowQualityProperty =
        AvaloniaProperty.Register<DigitalDisplay, bool>(nameof(ShowQuality), true);
    /// <summary>Defines <see cref="QualityText"/>.</summary>
    public static readonly DirectProperty<DigitalDisplay, string> QualityTextProperty =
        AvaloniaProperty.RegisterDirect<DigitalDisplay, string>(nameof(QualityText), display => display.QualityText);
    /// <summary>Defines <see cref="HasQualityMarker"/>.</summary>
    public static readonly DirectProperty<DigitalDisplay, bool> HasQualityMarkerProperty =
        AvaloniaProperty.RegisterDirect<DigitalDisplay, bool>(nameof(HasQualityMarker), display => display.HasQualityMarker);
    /// <summary>Defines <see cref="ScientificValue"/>.</summary>
    public static readonly DirectProperty<DigitalDisplay, string> ScientificValueProperty =
        AvaloniaProperty.RegisterDirect<DigitalDisplay, string>(nameof(ScientificValue), display => display.ScientificValue);

    private string _qualityText = string.Empty;
    private bool _hasQualityMarker;
    private string _scientificValue = string.Empty;
    private (string Format, CultureInfo Culture, double Resolution)? _resolution;

    static DigitalDisplay()
    {
        // The sparkline is the display's context, so recent history is recorded by default.
        ShowHistoryProperty.OverrideDefaultValue<DigitalDisplay>(true);
    }

    /// <summary>Initializes a new display.</summary>
    public DigitalDisplay()
    {
        ReadingChanged += _ => UpdateScientificValue();
        ScaleChanged += UpdateScientificValue;
        UpdatePseudoClasses();
        UpdateQuality();
    }

    /// <summary>Gets or sets the composition; the default is <see cref="DigitalDisplayStyle.Panel"/>.</summary>
    public DigitalDisplayStyle DisplayStyle { get => GetValue(DisplayStyleProperty); set => SetValue(DisplayStyleProperty, value); }
    /// <summary>Gets or sets what is shown when the number cannot fit; the default is the overflow indicator.</summary>
    public DigitalDisplayOverflow OverflowBehavior { get => GetValue(OverflowBehaviorProperty); set => SetValue(OverflowBehaviorProperty, value); }
    /// <summary>Gets or sets the .NET format used for <see cref="ScientificValue"/>; invalid formats invalidate configuration.</summary>
    public string ScientificFormat { get => GetValue(ScientificFormatProperty); set => SetValue(ScientificFormatProperty, value); }
    /// <summary>
    /// Gets or sets whether <see cref="GaugeBase.Minimum"/> and <see cref="GaugeBase.Maximum"/> define a scale. When
    /// true a scale strip with threshold bands, setpoint, and position marker is drawn, readings outside the bounds
    /// report below or above range, and assistive technology receives a range. Defaults to false.
    /// </summary>
    public bool ShowScale { get => GetValue(ShowScaleProperty); set => SetValue(ShowScaleProperty, value); }
    /// <summary>Gets or sets whether a non-good quality is marked beside the number. The status line always reports it.</summary>
    public bool ShowQuality { get => GetValue(ShowQualityProperty); set => SetValue(ShowQualityProperty, value); }
    /// <summary>Gets the short quality word shown beside the number, such as "STALE", or empty for good quality.</summary>
    public string QualityText => _qualityText;
    /// <summary>Gets whether <see cref="ShowQuality"/> is on and the quality is not good.</summary>
    public bool HasQualityMarker => _hasQualityMarker;
    /// <summary>
    /// Gets the reading in <see cref="ScientificFormat"/> while <see cref="OverflowBehavior"/> is
    /// <see cref="DigitalDisplayOverflow.Scientific"/> and the reading is finite; otherwise empty. Templates offer it
    /// to the value presenter as the fallback for a number that cannot fit.
    /// </summary>
    public string ScientificValue => _scientificValue;

    /// <inheritdoc />
    protected override bool HasScale => ShowScale;

    /// <inheritdoc />
    protected override bool UsesCalmColoring => ValueColoring == GaugeValueColoring.None;

    /// <summary>
    /// Gets the smallest step the current format can show, such as 0.1 for F1, used to judge whether a rate or a
    /// predicted move is visible in the number.
    /// </summary>
    internal double DisplayResolution
    {
        get
        {
            var culture = Culture ?? CultureInfo.CurrentCulture;
            if (_resolution is { } cached && cached.Format == FormatString && ReferenceEquals(cached.Culture, culture))
            {
                return cached.Resolution;
            }

            var resolution = MeasureResolution(FormatString, culture);
            _resolution = (FormatString, culture, resolution);
            return resolution;
        }
    }

    /// <inheritdoc />
    internal override double SteadyRate => IsBounded ? base.SteadyRate : DisplayResolution / 2;

    /// <summary>A stale sample is the last one the host trusted; projecting it forward would invent data.</summary>
    internal override bool CanPredict => Quality != MeasurementQuality.Stale;

    /// <inheritdoc />
    internal override double ToScaleValue(double value) => IsBounded ? base.ToScaleValue(value) : value;

    /// <summary>On a scale the move must show on the strip; otherwise it must change the displayed number.</summary>
    internal override bool IsVisiblePredictionMove(double from, double to) =>
        IsBounded ? base.IsVisiblePredictionMove(from, to) : Math.Abs(to - from) >= DisplayResolution;

    /// <inheritdoc />
    protected override bool IsConfigurationValid() =>
        base.IsConfigurationValid() && Enum.IsDefined(DisplayStyle) && Enum.IsDefined(OverflowBehavior)
        && GaugeMath.IsValidFormat(ScientificFormat, Culture ?? CultureInfo.CurrentCulture);

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var property = change.Property;
        if (property == DisplayStyleProperty || property == ShowScaleProperty || property == OverflowBehaviorProperty
            || property == ScientificFormatProperty)
        {
            UpdatePseudoClasses();
            RefreshConfiguration();
        }
        else if (property == QualityProperty || property == StringsProperty || property == ShowQualityProperty
            || property == CultureProperty)
        {
            UpdateQuality();
        }
    }

    /// <summary>
    /// Finds the smallest power-of-ten step that changes the formatted text. The probe, 0.2, sits clear of every
    /// decimal rounding boundary, so each added step either shows or vanishes cleanly.
    /// </summary>
    private static double MeasureResolution(string? format, CultureInfo culture)
    {
        if (!GaugeMath.IsValidFormat(format, culture))
        {
            return 1;
        }

        const double Probe = 0.2;
        var baseline = Probe.ToString(format, culture);
        var resolution = 1.0;
        for (var exponent = 0; exponent >= -15; exponent--)
        {
            var step = Math.Pow(10, exponent);
            if ((Probe + step).ToString(format, culture) == baseline)
            {
                break;
            }

            resolution = step;
        }

        return resolution;
    }

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":panel", DisplayStyle == DigitalDisplayStyle.Panel);
        PseudoClasses.Set(":readout", DisplayStyle == DigitalDisplayStyle.Readout);
        PseudoClasses.Set(":compact", DisplayStyle == DigitalDisplayStyle.Compact);
        PseudoClasses.Set(":scale", ShowScale);
    }

    private void UpdateQuality()
    {
        var strings = Strings ?? GaugeStrings.Default;
        var culture = Culture ?? CultureInfo.CurrentCulture;
        var word = Quality switch
        {
            MeasurementQuality.Uncertain => strings.UncertainBadge,
            MeasurementQuality.Stale => strings.StaleBadge,
            MeasurementQuality.Bad => strings.BadBadge,
            _ => string.Empty,
        };
        var text = ShowQuality ? word.ToUpper(culture) : string.Empty;
        SetAndRaise(QualityTextProperty, ref _qualityText, text);
        SetAndRaise(HasQualityMarkerProperty, ref _hasQualityMarker, text.Length > 0);
        PseudoClasses.Set(":quality-marker", text.Length > 0);
    }

    private void UpdateScientificValue()
    {
        var culture = Culture ?? CultureInfo.CurrentCulture;
        var value = OverflowBehavior == DigitalDisplayOverflow.Scientific && ConfigurationError is null
            && double.IsFinite(Value) && GaugeMath.IsValidFormat(ScientificFormat, culture)
            ? Value.ToString(ScientificFormat, culture)
            : string.Empty;
        SetAndRaise(ScientificValueProperty, ref _scientificValue, value);
    }
}
