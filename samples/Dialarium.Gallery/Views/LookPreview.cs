using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Themes;
using Dialarium.Gallery.ViewModels;

namespace Dialarium.Gallery.Views;

/// <summary>A static, non-interactive thumbnail of a <see cref="GaugeLook"/> rendered in its own palette.</summary>
public sealed class LookPreview : Border
{
    public static readonly StyledProperty<GaugeLook?> LookProperty =
        AvaloniaProperty.Register<LookPreview, GaugeLook?>(nameof(Look));
    public static readonly StyledProperty<bool> IsLinearProperty =
        AvaloniaProperty.Register<LookPreview, bool>(nameof(IsLinear));

    private readonly DialariumTheme _theme = new();
    private InstrumentGaugeBase _gauge;

    public LookPreview()
    {
        Styles.Add(_theme);
        _gauge = CreateGauge();
        Child = _gauge;
        IsHitTestVisible = false;
    }

    public bool IsLinear
    {
        get => GetValue(IsLinearProperty);
        set => SetValue(IsLinearProperty, value);
    }

    public GaugeLook? Look
    {
        get => GetValue(LookProperty);
        set => SetValue(LookProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsLinearProperty)
        {
            _gauge = CreateGauge();
            Child = _gauge;
            ApplyLook();
        }
        else if (change.Property == LookProperty)
        {
            ApplyLook();
        }
    }

    private InstrumentGaugeBase CreateGauge()
    {
        InstrumentGaugeBase gauge = IsLinear ? new LinearGauge() : new RadialGauge();
        gauge.IsAnimationEnabled = false;
        gauge.ShowTickLabels = false;
        if (IsLinear)
        {
            gauge.MinorTickCount = 0;
        }

        gauge.IsHitTestVisible = false;
        gauge.Focusable = false;
        gauge.ShowValue = true;
        gauge.ValueFontSize = 20;
        gauge.Padding = new Thickness(8);
        // The card carries the accessible name; the thumbnail is decorative.
        AutomationProperties.SetAccessibilityView(gauge, AccessibilityView.Raw);
        return gauge;
    }

    private void ApplyLook()
    {
        if (Look is { } look)
        {
            _theme.Palette = look.Palette;
            _gauge.Minimum = look.Minimum;
            _gauge.Maximum = look.Maximum;
            _gauge.Value = look.Value;
            _gauge.Unit = look.Unit;
            _gauge.FormatString = look.Format;
            if (_gauge is RadialGauge radial)
            {
                foreach (var property in GaugeEditing.EditedProperties)
                {
                    radial.ClearValue(property);
                }

                radial.ClearValue(RadialGauge.ValueStyleProperty);
                radial.ClearValue(RadialGauge.BackgroundProperty);
                radial.ClearValue(RadialGauge.ForegroundProperty);
                radial.StartAngle = look.StartAngle;
                radial.SweepAngle = look.SweepAngle;
                radial.Setpoint = look.Setpoint;
                radial.SetpointTolerance = look.SetpointTolerance;
                radial.IsSetpointAligned = look.SetpointAligned;
                if (look.AutomotiveAccent is not null)
                {
                    GaugeEditing.ApplyAutomotiveAppearance(radial, look);
                }

                radial.ShowTickLabels = look.AutomotiveAccent is not null;
            }
            else if (_gauge is LinearGauge linear)
            {
                foreach (var property in GaugeEditing.EditedProperties)
                {
                    linear.ClearValue(property);
                }

                linear.MinorTickCount = 0;
                linear.IsCyclic = look.IsCyclic;
                linear.Orientation = look.LinearOrientation;
                linear.IsDirectionReversed = look.LinearDirectionReversed;
                linear.MovementMode = look.LinearMovementMode;
                linear.PointerStyle = look.LinearPointerStyle;
                linear.ShowTickLabels = look.IsCyclic || look.LinearMovementMode == LinearGaugeMovementMode.MovingScale;
                if (look.IsCyclic)
                {
                    GaugeEditing.ApplyHeadingAppearance(linear);
                }
            }

            if (Child is Viewbox previous)
            {
                previous.Child = null;
            }

            Child = null;
            var vertical = IsLinear && look.LinearOrientation == Orientation.Vertical;
            _gauge.Width = vertical ? 180 : double.NaN;
            _gauge.Height = vertical ? 280 : double.NaN;
            _gauge.ValueFontSize = vertical ? 32 : 20;
            if (vertical)
            {
                _gauge.TickFontSize = 16;
            }

            Child = vertical ? new Viewbox { Child = _gauge, Stretch = Stretch.Uniform } : _gauge;
            _gauge.MajorTickCount = look.MajorTicks;
            _gauge.ShowNeedle = look.ShowNeedle;
            _gauge.ValueColoring = look.ValueColoring;
            _gauge.Ranges = look.PreviewRanges;
        }
    }
}
