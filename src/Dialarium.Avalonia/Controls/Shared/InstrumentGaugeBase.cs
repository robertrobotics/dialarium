using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using Dialarium.Avalonia.Automation;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Controls;

/// <summary>Shared styled presentation for read-only radial and linear instruments.</summary>
public abstract partial class InstrumentGaugeBase : GaugeBase
{
    /// <summary>Defines <see cref="ShowNeedle"/>.</summary>
    public static readonly StyledProperty<bool> ShowNeedleProperty = AvaloniaProperty.Register<InstrumentGaugeBase, bool>(nameof(ShowNeedle), true);
    /// <summary>Defines <see cref="ShowValue"/>.</summary>
    public static readonly StyledProperty<bool> ShowValueProperty = AvaloniaProperty.Register<InstrumentGaugeBase, bool>(nameof(ShowValue), true);
    /// <summary>Defines <see cref="ReadoutContent"/>.</summary>
    public static readonly StyledProperty<object?> ReadoutContentProperty =
        AvaloniaProperty.Register<InstrumentGaugeBase, object?>(nameof(ReadoutContent));
    /// <summary>Defines <see cref="ReadoutContentTemplate"/>.</summary>
    public static readonly StyledProperty<IDataTemplate?> ReadoutContentTemplateProperty =
        AvaloniaProperty.Register<InstrumentGaugeBase, IDataTemplate?>(nameof(ReadoutContentTemplate));
    /// <summary>Defines <see cref="HasReadoutContent"/>.</summary>
    public static readonly DirectProperty<InstrumentGaugeBase, bool> HasReadoutContentProperty =
        AvaloniaProperty.RegisterDirect<InstrumentGaugeBase, bool>(nameof(HasReadoutContent), gauge => gauge.HasReadoutContent);
    /// <summary>Defines <see cref="TrackBrush"/>.</summary>
    public static readonly StyledProperty<IBrush?> TrackBrushProperty = AvaloniaProperty.Register<InstrumentGaugeBase, IBrush?>(nameof(TrackBrush));
    /// <summary>Defines <see cref="ValueBrush"/>.</summary>
    public static readonly StyledProperty<IBrush?> ValueBrushProperty = AvaloniaProperty.Register<InstrumentGaugeBase, IBrush?>(nameof(ValueBrush));
    /// <summary>Defines <see cref="NeedleBrush"/>.</summary>
    public static readonly StyledProperty<IBrush?> NeedleBrushProperty = AvaloniaProperty.Register<InstrumentGaugeBase, IBrush?>(nameof(NeedleBrush));
    /// <summary>Defines <see cref="TickBrush"/>.</summary>
    public static readonly StyledProperty<IBrush?> TickBrushProperty = AvaloniaProperty.Register<InstrumentGaugeBase, IBrush?>(nameof(TickBrush));
    /// <summary>Defines <see cref="NormalRangeBrush"/>.</summary>
    public static readonly StyledProperty<IBrush?> NormalRangeBrushProperty = AvaloniaProperty.Register<InstrumentGaugeBase, IBrush?>(nameof(NormalRangeBrush));
    /// <summary>Defines <see cref="WarningRangeBrush"/>.</summary>
    public static readonly StyledProperty<IBrush?> WarningRangeBrushProperty = AvaloniaProperty.Register<InstrumentGaugeBase, IBrush?>(nameof(WarningRangeBrush));
    /// <summary>Defines <see cref="CriticalRangeBrush"/>.</summary>
    public static readonly StyledProperty<IBrush?> CriticalRangeBrushProperty = AvaloniaProperty.Register<InstrumentGaugeBase, IBrush?>(nameof(CriticalRangeBrush));
    /// <summary>Defines <see cref="StateBrush"/>.</summary>
    public static readonly StyledProperty<IBrush?> StateBrushProperty = AvaloniaProperty.Register<InstrumentGaugeBase, IBrush?>(nameof(StateBrush));
    /// <summary>Defines <see cref="ValueColoring"/>.</summary>
    public static readonly StyledProperty<GaugeValueColoring> ValueColoringProperty =
        AvaloniaProperty.Register<InstrumentGaugeBase, GaugeValueColoring>(nameof(ValueColoring),
            validate: value => (value & ~GaugeValueColoring.All) == 0);
    /// <summary>Defines <see cref="AnimationEasing"/>.</summary>
    public static readonly StyledProperty<GaugeAnimationEasing> AnimationEasingProperty =
        AvaloniaProperty.Register<InstrumentGaugeBase, GaugeAnimationEasing>(nameof(AnimationEasing),
            GaugeAnimationEasing.EaseOut, validate: Enum.IsDefined, enableDataValidation: true);
    /// <summary>Defines <see cref="EffectiveValueBrush"/>.</summary>
    public static readonly DirectProperty<InstrumentGaugeBase, IBrush?> EffectiveValueBrushProperty =
        AvaloniaProperty.RegisterDirect<InstrumentGaugeBase, IBrush?>(nameof(EffectiveValueBrush), gauge => gauge.EffectiveValueBrush);
    /// <summary>Defines <see cref="EffectiveReadoutBrush"/>.</summary>
    public static readonly DirectProperty<InstrumentGaugeBase, IBrush?> EffectiveReadoutBrushProperty =
        AvaloniaProperty.RegisterDirect<InstrumentGaugeBase, IBrush?>(nameof(EffectiveReadoutBrush), gauge => gauge.EffectiveReadoutBrush);
    /// <summary>Defines <see cref="AlertBrush"/>.</summary>
    public static readonly DirectProperty<InstrumentGaugeBase, IBrush?> AlertBrushProperty =
        AvaloniaProperty.RegisterDirect<InstrumentGaugeBase, IBrush?>(nameof(AlertBrush), gauge => gauge.AlertBrush);
    /// <summary>Defines <see cref="TrackThickness"/>.</summary>
    public static readonly StyledProperty<double> TrackThicknessProperty =
        AvaloniaProperty.Register<InstrumentGaugeBase, double>(nameof(TrackThickness), 5, validate: Nonnegative);
    /// <summary>Defines <see cref="RangeThickness"/>.</summary>
    public static readonly StyledProperty<double> RangeThicknessProperty =
        AvaloniaProperty.Register<InstrumentGaugeBase, double>(nameof(RangeThickness), 3, validate: Nonnegative);
    /// <summary>Defines <see cref="MajorTickLength"/>.</summary>
    public static readonly StyledProperty<double> MajorTickLengthProperty =
        AvaloniaProperty.Register<InstrumentGaugeBase, double>(nameof(MajorTickLength), 8, validate: Nonnegative);
    /// <summary>Defines <see cref="MinorTickLength"/>.</summary>
    public static readonly StyledProperty<double> MinorTickLengthProperty =
        AvaloniaProperty.Register<InstrumentGaugeBase, double>(nameof(MinorTickLength), 4, validate: Nonnegative);
    /// <summary>Defines <see cref="TickThickness"/>.</summary>
    public static readonly StyledProperty<double> TickThicknessProperty =
        AvaloniaProperty.Register<InstrumentGaugeBase, double>(nameof(TickThickness), 1, validate: Nonnegative);
    /// <summary>Defines <see cref="NeedleThickness"/>.</summary>
    public static readonly StyledProperty<double> NeedleThicknessProperty =
        AvaloniaProperty.Register<InstrumentGaugeBase, double>(nameof(NeedleThickness), 2, validate: Nonnegative);
    /// <summary>Defines <see cref="ValueFontSize"/>.</summary>
    public static readonly StyledProperty<double> ValueFontSizeProperty =
        AvaloniaProperty.Register<InstrumentGaugeBase, double>(nameof(ValueFontSize), 36, validate: Positive);
    /// <summary>Defines <see cref="TickFontSize"/>.</summary>
    public static readonly StyledProperty<double> TickFontSizeProperty =
        AvaloniaProperty.Register<InstrumentGaugeBase, double>(nameof(TickFontSize), 12, validate: Positive);

    private IBrush? _effectiveValueBrush;
    private IBrush? _effectiveReadoutBrush;
    private bool _hasReadoutContent;
    private IBrush? _alertBrush;

    /// <summary>Initializes a new gauge.</summary>
    protected InstrumentGaugeBase()
    {
        ScaleChanged += UpdateValueBrushes;
        ReadingChanged += _ => UpdateValueBrushes();
        ReadingChanged += _ => UpdateInsight();
        ScaleChanged += UpdateInsight;
    }

    /// <summary>Gets or sets pointer visibility; the value arc or bar remains visible for usable readings.</summary>
    public bool ShowNeedle { get => GetValue(ShowNeedleProperty); set => SetValue(ShowNeedleProperty, value); }
    /// <summary>Gets or sets visibility of the number and unit; status remains visible.</summary>
    public bool ShowValue { get => GetValue(ShowValueProperty); set => SetValue(ShowValueProperty, value); }
    /// <summary>Gets or sets optional, noninteractive content shown below the value and unit.</summary>
    public object? ReadoutContent { get => GetValue(ReadoutContentProperty); set => SetValue(ReadoutContentProperty, value); }
    /// <summary>Gets or sets the data template used to display <see cref="ReadoutContent"/>.</summary>
    public IDataTemplate? ReadoutContentTemplate { get => GetValue(ReadoutContentTemplateProperty); set => SetValue(ReadoutContentTemplateProperty, value); }
    /// <summary>Gets whether readout content is present.</summary>
    public bool HasReadoutContent => _hasReadoutContent;
    /// <summary>Gets or sets the unfilled scale brush.</summary>
    public IBrush? TrackBrush { get => GetValue(TrackBrushProperty); set => SetValue(TrackBrushProperty, value); }
    /// <summary>Gets or sets the current-value arc or bar brush.</summary>
    public IBrush? ValueBrush { get => GetValue(ValueBrushProperty); set => SetValue(ValueBrushProperty, value); }
    /// <summary>Gets or sets the pointer brush.</summary>
    public IBrush? NeedleBrush { get => GetValue(NeedleBrushProperty); set => SetValue(NeedleBrushProperty, value); }
    /// <summary>Gets or sets scale-line and tick-label color.</summary>
    public IBrush? TickBrush { get => GetValue(TickBrushProperty); set => SetValue(TickBrushProperty, value); }
    /// <summary>Gets or sets the default normal-band brush.</summary>
    public IBrush? NormalRangeBrush { get => GetValue(NormalRangeBrushProperty); set => SetValue(NormalRangeBrushProperty, value); }
    /// <summary>Gets or sets the default warning-band brush.</summary>
    public IBrush? WarningRangeBrush { get => GetValue(WarningRangeBrushProperty); set => SetValue(WarningRangeBrushProperty, value); }
    /// <summary>Gets or sets the default critical-band brush.</summary>
    public IBrush? CriticalRangeBrush { get => GetValue(CriticalRangeBrushProperty); set => SetValue(CriticalRangeBrushProperty, value); }
    /// <summary>Gets or sets the color-independent status text's brush.</summary>
    public IBrush? StateBrush { get => GetValue(StateBrushProperty); set => SetValue(StateBrushProperty, value); }
    /// <summary>
    /// Gets or sets which value visuals take the active range's color: its <see cref="GaugeRange.Brush"/>,
    /// otherwise the matching severity brush. Readings outside every range, or unusable readings, keep the fixed brushes.
    /// </summary>
    public GaugeValueColoring ValueColoring { get => GetValue(ValueColoringProperty); set => SetValue(ValueColoringProperty, value); }
    /// <summary>Gets or sets the easing used for subsequent pointer and value transitions. Defaults to EaseOut.</summary>
    public GaugeAnimationEasing AnimationEasing { get => GetValue(AnimationEasingProperty); set => SetValue(AnimationEasingProperty, value); }
    /// <summary>Gets the resolved brush for the value arc or bar and marker.</summary>
    public IBrush? EffectiveValueBrush => _effectiveValueBrush;
    /// <summary>Gets the resolved brush for the readout; templates bind the number's foreground to it.</summary>
    public IBrush? EffectiveReadoutBrush => _effectiveReadoutBrush;
    /// <summary>
    /// Gets the active warning or critical range's brush, or null when there is no alert. Alert badges use it, so an
    /// alarm keeps its severity color whatever <see cref="ValueColoring"/> does to the value.
    /// </summary>
    public IBrush? AlertBrush => _alertBrush;
    /// <summary>Gets or sets the track stroke in DIPs; zero hides it.</summary>
    public double TrackThickness { get => GetValue(TrackThicknessProperty); set => SetValue(TrackThicknessProperty, value); }
    /// <summary>Gets or sets threshold-band thickness in DIPs.</summary>
    public double RangeThickness { get => GetValue(RangeThicknessProperty); set => SetValue(RangeThicknessProperty, value); }
    /// <summary>Gets or sets major tick length in DIPs.</summary>
    public double MajorTickLength { get => GetValue(MajorTickLengthProperty); set => SetValue(MajorTickLengthProperty, value); }
    /// <summary>Gets or sets minor tick length in DIPs.</summary>
    public double MinorTickLength { get => GetValue(MinorTickLengthProperty); set => SetValue(MinorTickLengthProperty, value); }
    /// <summary>Gets or sets major tick thickness in DIPs.</summary>
    public double TickThickness { get => GetValue(TickThicknessProperty); set => SetValue(TickThicknessProperty, value); }
    /// <summary>Gets or sets pointer thickness in DIPs.</summary>
    public double NeedleThickness { get => GetValue(NeedleThicknessProperty); set => SetValue(NeedleThicknessProperty, value); }
    /// <summary>Gets or sets maximum readout size; compact readouts shrink no lower than 14 DIPs.</summary>
    public double ValueFontSize { get => GetValue(ValueFontSizeProperty); set => SetValue(ValueFontSizeProperty, value); }
    /// <summary>Gets or sets tick-label size. Crowded labels are omitted rather than shrunk.</summary>
    public double TickFontSize { get => GetValue(TickFontSizeProperty); set => SetValue(TickFontSizeProperty, value); }

    /// <inheritdoc />
    protected override bool IsConfigurationValid() =>
        base.IsConfigurationValid() && Nonnegative(TrackThickness) && Nonnegative(RangeThickness)
        && Nonnegative(MajorTickLength) && Nonnegative(MinorTickLength)
        && Nonnegative(TickThickness) && Nonnegative(NeedleThickness)
        && Positive(ValueFontSize) && Positive(TickFontSize) && Enum.IsDefined(AnimationEasing)
        && IsInsightConfigurationValid();

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        OnInsightPropertyChanging(change);
        base.OnPropertyChanged(change);
        var property = change.Property;
        if (OnInsightPropertyChanged(change))
        {
            return;
        }

        if (property == ReadoutContentProperty)
        {
            SetAndRaise(HasReadoutContentProperty, ref _hasReadoutContent, ReadoutContent is not null and not "");
            (ControlAutomationPeer.FromElement(this) as GaugeAutomationPeer)?.NotifyReadingChanged();
        }
        else if (property == TrackThicknessProperty
            || property == RangeThicknessProperty || property == MajorTickLengthProperty || property == MinorTickLengthProperty
            || property == TickThicknessProperty || property == NeedleThicknessProperty || property == ValueFontSizeProperty
            || property == TickFontSizeProperty)
        {
            RefreshConfiguration();
        }
        else if (property == ValueColoringProperty || property == ValueBrushProperty || property == ForegroundProperty
            || property == NormalRangeBrushProperty || property == WarningRangeBrushProperty
            || property == CriticalRangeBrushProperty || property == NeedleBrushProperty)
        {
            UpdateValueBrushes();
        }
        else if (property == AnimationEasingProperty
            && (!Enum.IsDefined(AnimationEasing) || change.OldValue is GaugeAnimationEasing previous && !Enum.IsDefined(previous)))
        {
            RefreshConfiguration();
        }
    }

    /// <summary>Resolves a range's band brush: its own brush, otherwise the severity brush.</summary>
    internal IBrush? ResolveRangeBrush(GaugeRange range) => range.Brush ?? range.Severity switch
    {
        ThresholdSeverity.Warning => WarningRangeBrush,
        ThresholdSeverity.Critical => CriticalRangeBrush,
        _ => NormalRangeBrush,
    };

    /// <summary>
    /// Gets whether value visuals stay neutral for normal readings and take the severity color only in warning or
    /// critical ranges, regardless of <see cref="ValueColoring"/>.
    /// </summary>
    protected virtual bool UsesCalmColoring => false;

    /// <summary>Re-resolves <see cref="EffectiveValueBrush"/> and <see cref="EffectiveReadoutBrush"/>.</summary>
    protected void RefreshValueBrushes() => UpdateValueBrushes();

    private void UpdateValueBrushes()
    {
        SetAndRaise(AlertBrushProperty, ref _alertBrush,
            HasUsableReading && ConfigurationError is null && ActiveRange is { Severity: > ThresholdSeverity.Normal } alerting
                ? ResolveRangeBrush(alerting) : null);
        if (UsesCalmColoring)
        {
            var alarm = HasUsableReading && ActiveRange is { Severity: > ThresholdSeverity.Normal } active
                ? ResolveRangeBrush(active) : null;
            SetAndRaise(EffectiveValueBrushProperty, ref _effectiveValueBrush, alarm ?? NeedleBrush);
            SetAndRaise(EffectiveReadoutBrushProperty, ref _effectiveReadoutBrush, alarm ?? Foreground);
            return;
        }

        var coloring = ValueColoring;
        var rangeBrush = coloring != GaugeValueColoring.None && HasUsableReading && ActiveRange is { } range
            ? ResolveRangeBrush(range) : null;
        SetAndRaise(EffectiveValueBrushProperty, ref _effectiveValueBrush,
            (coloring & GaugeValueColoring.Arc) != 0 && rangeBrush is not null ? rangeBrush : ValueBrush);
        SetAndRaise(EffectiveReadoutBrushProperty, ref _effectiveReadoutBrush,
            (coloring & GaugeValueColoring.Readout) != 0 && rangeBrush is not null ? rangeBrush : Foreground);
    }

    private static bool Nonnegative(double value) => double.IsFinite(value) && value is >= 0 and <= 1024;
    private static bool Positive(double value) => double.IsFinite(value) && value is > 0 and <= 512;
}
