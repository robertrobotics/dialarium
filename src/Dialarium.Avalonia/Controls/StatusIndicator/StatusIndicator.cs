using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using Dialarium.Avalonia.Automation;

namespace Dialarium.Avalonia.Controls;

/// <summary>
/// A lookless status lamp for equipment and process states. Every state has its own lamp outline and mark as well as
/// its colour and word, so the state reads in grayscale, with colour-vision deficiency, and in the single-hue Night
/// palette: a lit circle with a check (normal), a lit triangle with an exclamation mark (warning), a lit octagon with a
/// cross (error), an unlit ring with a slash (disabled), and an unlit dashed ring with a question mark (unknown).
/// </summary>
/// <remarks>
/// <para>
/// The host owns the state and any acknowledgement. <see cref="RequiresAttention"/> adds a halo ring around the lamp,
/// for example while an alarm is unacknowledged; the lamp itself never blinks. With
/// <see cref="IsAnimationEnabled"/> set and <see cref="ReducedMotion"/> off, a soft ring travels outwards from the halo.
/// </para>
/// <para>
/// <see cref="InputElement.IsEnabled"/> is interaction state, not equipment state: a disabled control keeps reporting
/// <see cref="State"/>. Use <see cref="StatusState.Disabled"/> for equipment that is switched off.
/// </para>
/// </remarks>
[PseudoClasses(":dot", ":badge", ":tile", ":status-unknown", ":status-normal", ":status-warning", ":status-error",
    ":status-disabled", ":attention", ":animated", ":has-detail")]
public class StatusIndicator : TemplatedControl
{
    /// <summary>Defines <see cref="State"/>.</summary>
    public static readonly StyledProperty<StatusState> StateProperty =
        AvaloniaProperty.Register<StatusIndicator, StatusState>(nameof(State), validate: Enum.IsDefined, enableDataValidation: true);
    /// <summary>Defines <see cref="Appearance"/>.</summary>
    public static readonly StyledProperty<StatusIndicatorAppearance> AppearanceProperty =
        AvaloniaProperty.Register<StatusIndicator, StatusIndicatorAppearance>(nameof(Appearance), validate: Enum.IsDefined,
            enableDataValidation: true);
    /// <summary>Defines <see cref="Label"/>.</summary>
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<StatusIndicator, string?>(nameof(Label));
    /// <summary>Defines <see cref="ShowLabel"/>.</summary>
    public static readonly StyledProperty<bool> ShowLabelProperty =
        AvaloniaProperty.Register<StatusIndicator, bool>(nameof(ShowLabel), true);
    /// <summary>Defines <see cref="StateText"/>.</summary>
    public static readonly StyledProperty<string?> StateTextProperty =
        AvaloniaProperty.Register<StatusIndicator, string?>(nameof(StateText));
    /// <summary>Defines <see cref="Detail"/>.</summary>
    public static readonly StyledProperty<string?> DetailProperty =
        AvaloniaProperty.Register<StatusIndicator, string?>(nameof(Detail));
    /// <summary>Defines <see cref="RequiresAttention"/>.</summary>
    public static readonly StyledProperty<bool> RequiresAttentionProperty =
        AvaloniaProperty.Register<StatusIndicator, bool>(nameof(RequiresAttention));
    /// <summary>Defines <see cref="IndicatorSize"/>.</summary>
    public static readonly StyledProperty<double> IndicatorSizeProperty =
        AvaloniaProperty.Register<StatusIndicator, double>(nameof(IndicatorSize), 14, validate: IsValidIndicatorSize,
            enableDataValidation: true);
    /// <summary>Defines <see cref="NormalBrush"/>.</summary>
    public static readonly StyledProperty<IBrush?> NormalBrushProperty =
        AvaloniaProperty.Register<StatusIndicator, IBrush?>(nameof(NormalBrush));
    /// <summary>Defines <see cref="WarningBrush"/>.</summary>
    public static readonly StyledProperty<IBrush?> WarningBrushProperty =
        AvaloniaProperty.Register<StatusIndicator, IBrush?>(nameof(WarningBrush));
    /// <summary>Defines <see cref="ErrorBrush"/>.</summary>
    public static readonly StyledProperty<IBrush?> ErrorBrushProperty =
        AvaloniaProperty.Register<StatusIndicator, IBrush?>(nameof(ErrorBrush));
    /// <summary>Defines <see cref="DisabledBrush"/>.</summary>
    public static readonly StyledProperty<IBrush?> DisabledBrushProperty =
        AvaloniaProperty.Register<StatusIndicator, IBrush?>(nameof(DisabledBrush));
    /// <summary>Defines <see cref="UnknownBrush"/>.</summary>
    public static readonly StyledProperty<IBrush?> UnknownBrushProperty =
        AvaloniaProperty.Register<StatusIndicator, IBrush?>(nameof(UnknownBrush));
    /// <summary>Defines <see cref="Strings"/>.</summary>
    public static readonly StyledProperty<StatusStrings?> StringsProperty =
        AvaloniaProperty.Register<StatusIndicator, StatusStrings?>(nameof(Strings));
    /// <summary>Defines <see cref="IsAnimationEnabled"/>.</summary>
    public static readonly StyledProperty<bool> IsAnimationEnabledProperty =
        AvaloniaProperty.Register<StatusIndicator, bool>(nameof(IsAnimationEnabled));
    /// <summary>Defines <see cref="ReducedMotion"/>.</summary>
    public static readonly StyledProperty<bool> ReducedMotionProperty =
        AvaloniaProperty.Register<StatusIndicator, bool>(nameof(ReducedMotion));
    /// <summary>Defines <see cref="EffectiveState"/>.</summary>
    public static readonly DirectProperty<StatusIndicator, StatusState> EffectiveStateProperty =
        AvaloniaProperty.RegisterDirect<StatusIndicator, StatusState>(nameof(EffectiveState), indicator => indicator.EffectiveState);
    /// <summary>Defines <see cref="EffectiveBrush"/>.</summary>
    public static readonly DirectProperty<StatusIndicator, IBrush?> EffectiveBrushProperty =
        AvaloniaProperty.RegisterDirect<StatusIndicator, IBrush?>(nameof(EffectiveBrush), indicator => indicator.EffectiveBrush);
    /// <summary>Defines <see cref="EffectiveStateText"/>.</summary>
    public static readonly DirectProperty<StatusIndicator, string> EffectiveStateTextProperty =
        AvaloniaProperty.RegisterDirect<StatusIndicator, string>(nameof(EffectiveStateText), indicator => indicator.EffectiveStateText);
    /// <summary>Defines <see cref="Caption"/>.</summary>
    public static readonly DirectProperty<StatusIndicator, string> CaptionProperty =
        AvaloniaProperty.RegisterDirect<StatusIndicator, string>(nameof(Caption), indicator => indicator.Caption);
    /// <summary>Defines <see cref="HasLabel"/>.</summary>
    public static readonly DirectProperty<StatusIndicator, bool> HasLabelProperty =
        AvaloniaProperty.RegisterDirect<StatusIndicator, bool>(nameof(HasLabel), indicator => indicator.HasLabel);
    /// <summary>Defines <see cref="HasDetail"/>.</summary>
    public static readonly DirectProperty<StatusIndicator, bool> HasDetailProperty =
        AvaloniaProperty.RegisterDirect<StatusIndicator, bool>(nameof(HasDetail), indicator => indicator.HasDetail);
    /// <summary>Defines <see cref="Description"/>.</summary>
    public static readonly DirectProperty<StatusIndicator, string> DescriptionProperty =
        AvaloniaProperty.RegisterDirect<StatusIndicator, string>(nameof(Description), indicator => indicator.Description);

    private StatusState _effectiveState;
    private IBrush? _effectiveBrush;
    private string _effectiveStateText = string.Empty;
    private string _caption = string.Empty;
    private bool _hasLabel;
    private bool _hasDetail;
    private string _description = string.Empty;

    static StatusIndicator()
    {
        // A passive indicator is not a tab stop; its state is available to assistive technology on query.
        FocusableProperty.OverrideDefaultValue<StatusIndicator>(false);
    }

    /// <summary>Initializes a new indicator in the <see cref="StatusState.Unknown"/> state.</summary>
    public StatusIndicator()
    {
        UpdateState();
    }

    /// <summary>Gets or sets the reported state; the default is <see cref="StatusState.Unknown"/>.</summary>
    public StatusState State { get => GetValue(StateProperty); set => SetValue(StateProperty, value); }
    /// <summary>Gets or sets the composition; the default is <see cref="StatusIndicatorAppearance.Dot"/>.</summary>
    public StatusIndicatorAppearance Appearance { get => GetValue(AppearanceProperty); set => SetValue(AppearanceProperty, value); }
    /// <summary>Gets or sets what the indicator describes, such as "Drive ready" or "Dosing pump 2".</summary>
    public string? Label { get => GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    /// <summary>
    /// Gets or sets whether the label is drawn. When false the lamp stands alone; the label and state stay in the tooltip
    /// and are reported to assistive technology. Defaults to true.
    /// </summary>
    public bool ShowLabel { get => GetValue(ShowLabelProperty); set => SetValue(ShowLabelProperty, value); }
    /// <summary>
    /// Gets or sets a domain word that replaces the localized state word, such as "Running" for
    /// <see cref="StatusState.Normal"/>. Null or empty uses <see cref="Strings"/>.
    /// </summary>
    public string? StateText { get => GetValue(StateTextProperty); set => SetValue(StateTextProperty, value); }
    /// <summary>Gets or sets a short secondary line supplied by the host, such as "Suction pressure low · since 14:02".</summary>
    public string? Detail { get => GetValue(DetailProperty); set => SetValue(DetailProperty, value); }
    /// <summary>
    /// Gets or sets whether the state needs the operator's attention, for example an unacknowledged alarm. It adds a halo
    /// around the lamp and the <see cref="StatusStrings.Attention"/> phrase to the description. The host decides when
    /// attention is no longer needed; the control never clears it.
    /// </summary>
    public bool RequiresAttention { get => GetValue(RequiresAttentionProperty); set => SetValue(RequiresAttentionProperty, value); }
    /// <summary>
    /// Gets or sets the lamp diameter in DIPs, from 4 to 256. Themes choose a size per appearance (14 for dots, 12 inside
    /// badges, 26 on tiles); a value set on the control wins. Marks are drawn from 10 DIPs.
    /// </summary>
    public double IndicatorSize { get => GetValue(IndicatorSizeProperty); set => SetValue(IndicatorSizeProperty, value); }
    /// <summary>Gets or sets the brush for <see cref="StatusState.Normal"/>.</summary>
    public IBrush? NormalBrush { get => GetValue(NormalBrushProperty); set => SetValue(NormalBrushProperty, value); }
    /// <summary>Gets or sets the brush for <see cref="StatusState.Warning"/>.</summary>
    public IBrush? WarningBrush { get => GetValue(WarningBrushProperty); set => SetValue(WarningBrushProperty, value); }
    /// <summary>Gets or sets the brush for <see cref="StatusState.Error"/>.</summary>
    public IBrush? ErrorBrush { get => GetValue(ErrorBrushProperty); set => SetValue(ErrorBrushProperty, value); }
    /// <summary>Gets or sets the brush for <see cref="StatusState.Disabled"/>.</summary>
    public IBrush? DisabledBrush { get => GetValue(DisabledBrushProperty); set => SetValue(DisabledBrushProperty, value); }
    /// <summary>Gets or sets the brush for <see cref="StatusState.Unknown"/>.</summary>
    public IBrush? UnknownBrush { get => GetValue(UnknownBrushProperty); set => SetValue(UnknownBrushProperty, value); }
    /// <summary>Gets or sets the state words; null uses <see cref="StatusStrings.Default"/>.</summary>
    public StatusStrings? Strings { get => GetValue(StringsProperty); set => SetValue(StringsProperty, value); }
    /// <summary>
    /// Gets or sets whether a soft ring travels outwards from the halo while <see cref="RequiresAttention"/> is set.
    /// Off by default; ignored while <see cref="ReducedMotion"/> is set. State changes are always immediate.
    /// </summary>
    public bool IsAnimationEnabled { get => GetValue(IsAnimationEnabledProperty); set => SetValue(IsAnimationEnabledProperty, value); }
    /// <summary>Gets or sets whether motion is suppressed; themes bind it to the <c>Dialarium.Motion.Reduced</c> resource.</summary>
    public bool ReducedMotion { get => GetValue(ReducedMotionProperty); set => SetValue(ReducedMotionProperty, value); }
    /// <summary>
    /// Gets the state that is drawn: <see cref="State"/>, or <see cref="StatusState.Unknown"/> while a bound property has
    /// a validation error or an undefined or undrawable value, so a rejected update never leaves a state on display.
    /// </summary>
    public StatusState EffectiveState => _effectiveState;
    /// <summary>Gets the brush of <see cref="EffectiveState"/>: the matching state brush property.</summary>
    public IBrush? EffectiveBrush => _effectiveBrush;
    /// <summary>
    /// Gets <see cref="StateText"/> when it is set, otherwise the localized word for <see cref="State"/>. While a bound
    /// property has a validation error it is <see cref="StatusStrings.InvalidConfiguration"/>.
    /// </summary>
    public string EffectiveStateText => _effectiveStateText;
    /// <summary>
    /// Gets the main text of dot and tile compositions: the label, or the state word when there is no label. Empty while
    /// <see cref="ShowLabel"/> is false.
    /// </summary>
    public string Caption => _caption;
    /// <summary>Gets whether <see cref="ShowLabel"/> is set and <see cref="Label"/> has text.</summary>
    public bool HasLabel => _hasLabel;
    /// <summary>Gets whether <see cref="Detail"/> has text.</summary>
    public bool HasDetail => _hasDetail;
    /// <summary>
    /// Gets the full description used for the tooltip and assistive technology, such as
    /// "Dosing pump 2 · Warning · Needs attention · Low flow".
    /// </summary>
    public string Description => _description;

    /// <summary>Validates a lamp diameter: finite, from 4 to 256 DIPs.</summary>
    internal static bool IsValidIndicatorSize(double value) => double.IsFinite(value) && value is >= 4 and <= 256;

    /// <inheritdoc />
    protected override AutomationPeer OnCreateAutomationPeer() => new StatusIndicatorAutomationPeer(this);

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var property = change.Property;
        if (property == StateProperty || property == AppearanceProperty || property == LabelProperty || property == ShowLabelProperty
            || property == StateTextProperty || property == DetailProperty || property == RequiresAttentionProperty
            || property == StringsProperty || property == IsAnimationEnabledProperty || property == ReducedMotionProperty
            || property == NormalBrushProperty || property == WarningBrushProperty || property == ErrorBrushProperty
            || property == DisabledBrushProperty || property == UnknownBrushProperty
            || property == IndicatorSizeProperty || property == DataValidationErrors.HasErrorsProperty)
        {
            UpdateState();
        }
    }

    private void UpdateState()
    {
        var strings = Strings ?? StatusStrings.Default;
        // Bindings can deliver values that a local assignment would reject; none of them may leave a state on display.
        var invalid = DataValidationErrors.GetHasErrors(this) || !Enum.IsDefined(State) || !Enum.IsDefined(Appearance)
            || !IsValidIndicatorSize(IndicatorSize);
        var state = invalid ? StatusState.Unknown : State;
        var stateText = invalid ? strings.InvalidConfiguration : string.IsNullOrEmpty(StateText) ? strings.For(state) : StateText;
        var label = Label;
        var hasLabel = ShowLabel && !string.IsNullOrWhiteSpace(label);
        var detail = Detail;
        var hasDetail = !string.IsNullOrWhiteSpace(detail);
        var brush = state switch
        {
            StatusState.Normal => NormalBrush,
            StatusState.Warning => WarningBrush,
            StatusState.Error => ErrorBrush,
            StatusState.Disabled => DisabledBrush,
            _ => UnknownBrush,
        };

        var parts = new List<string>(4);
        if (!string.IsNullOrWhiteSpace(label))
        {
            parts.Add(label);
        }

        parts.Add(stateText);
        if (RequiresAttention)
        {
            parts.Add(strings.Attention);
        }

        if (hasDetail)
        {
            parts.Add(detail!);
        }

        SetAndRaise(EffectiveStateProperty, ref _effectiveState, state);
        SetAndRaise(EffectiveBrushProperty, ref _effectiveBrush, brush);
        SetAndRaise(EffectiveStateTextProperty, ref _effectiveStateText, stateText);
        SetAndRaise(CaptionProperty, ref _caption, ShowLabel ? (hasLabel ? label! : stateText) : string.Empty);
        SetAndRaise(HasLabelProperty, ref _hasLabel, hasLabel);
        SetAndRaise(HasDetailProperty, ref _hasDetail, hasDetail);
        SetAndRaise(DescriptionProperty, ref _description, string.Join(" · ", parts));

        var appearance = Appearance;
        PseudoClasses.Set(":dot", appearance == StatusIndicatorAppearance.Dot);
        PseudoClasses.Set(":badge", appearance == StatusIndicatorAppearance.Badge);
        PseudoClasses.Set(":tile", appearance == StatusIndicatorAppearance.Tile);
        PseudoClasses.Set(":status-unknown", state == StatusState.Unknown);
        PseudoClasses.Set(":status-normal", state == StatusState.Normal);
        PseudoClasses.Set(":status-warning", state == StatusState.Warning);
        PseudoClasses.Set(":status-error", state == StatusState.Error);
        PseudoClasses.Set(":status-disabled", state == StatusState.Disabled);
        PseudoClasses.Set(":attention", RequiresAttention);
        PseudoClasses.Set(":animated", RequiresAttention && IsAnimationEnabled && !ReducedMotion);
        PseudoClasses.Set(":has-detail", hasDetail);
        (ControlAutomationPeer.FromElement(this) as StatusIndicatorAutomationPeer)?.NotifyStateChanged();
    }
}
