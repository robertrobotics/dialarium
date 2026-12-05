using Avalonia;
using Avalonia.Layout;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Controls;

/// <summary>A lookless linear instrument with threshold bands and an optional animated pointer.</summary>
public class LinearGauge : InstrumentGaugeBase
{
    /// <summary>Defines <see cref="Orientation"/>.</summary>
    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<LinearGauge, Orientation>(nameof(Orientation), Orientation.Horizontal,
            validate: Enum.IsDefined, enableDataValidation: true);
    /// <summary>Defines <see cref="IsDirectionReversed"/>.</summary>
    public static readonly StyledProperty<bool> IsDirectionReversedProperty =
        AvaloniaProperty.Register<LinearGauge, bool>(nameof(IsDirectionReversed));
    /// <summary>Defines <see cref="MovementMode"/>.</summary>
    public static readonly StyledProperty<LinearGaugeMovementMode> MovementModeProperty =
        AvaloniaProperty.Register<LinearGauge, LinearGaugeMovementMode>(nameof(MovementMode),
            validate: Enum.IsDefined, enableDataValidation: true);
    /// <summary>Defines <see cref="PointerStyle"/>.</summary>
    public static readonly StyledProperty<LinearGaugePointerStyle> PointerStyleProperty =
        AvaloniaProperty.Register<LinearGauge, LinearGaugePointerStyle>(nameof(PointerStyle),
            validate: Enum.IsDefined, enableDataValidation: true);
    /// <summary>Defines <see cref="IsCyclic"/>.</summary>
    public static readonly StyledProperty<bool> IsCyclicProperty =
        AvaloniaProperty.Register<LinearGauge, bool>(nameof(IsCyclic));

    /// <summary>Gets or sets the scale orientation. Horizontal increases rightward; vertical increases upward.</summary>
    public Orientation Orientation { get => GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }
    /// <summary>Gets or sets whether the minimum and maximum ends are exchanged.</summary>
    public bool IsDirectionReversed { get => GetValue(IsDirectionReversedProperty); set => SetValue(IsDirectionReversedProperty, value); }
    /// <summary>Gets or sets whether the pointer moves along the scale or the scale moves beneath a centered pointer.</summary>
    public LinearGaugeMovementMode MovementMode { get => GetValue(MovementModeProperty); set => SetValue(MovementModeProperty, value); }
    /// <summary>Gets or sets pointer shape. Auto uses Triangle in MovingPointer mode and Line in MovingScale mode.</summary>
    public LinearGaugePointerStyle PointerStyle { get => GetValue(PointerStyleProperty); set => SetValue(PointerStyleProperty, value); }
    /// <summary>Gets or sets wrapping into [Minimum, Maximum), for example 360 degrees back to zero. Value remains raw.</summary>
    public bool IsCyclic { get => GetValue(IsCyclicProperty); set => SetValue(IsCyclicProperty, value); }

    internal LinearGaugePointerStyle ResolvedPointerStyle => PointerStyle == LinearGaugePointerStyle.Auto
        ? MovementMode == LinearGaugeMovementMode.MovingScale ? LinearGaugePointerStyle.Line : LinearGaugePointerStyle.Triangle
        : PointerStyle;

    /// <inheritdoc />
    protected override bool IsConfigurationValid() => base.IsConfigurationValid() && Enum.IsDefined(Orientation)
        && Enum.IsDefined(MovementMode) && Enum.IsDefined(PointerStyle)
        && (!IsCyclic || double.IsFinite(Maximum - Minimum));

    /// <inheritdoc />
    protected override double GetPresentationValue(double value) =>
        IsCyclic ? GaugeMath.Wrap(value, Minimum, Maximum) : value;

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == OrientationProperty || change.Property == IsDirectionReversedProperty
            || change.Property == MovementModeProperty || change.Property == PointerStyleProperty || change.Property == IsCyclicProperty)
        {
            RefreshConfiguration();
        }
    }
}
