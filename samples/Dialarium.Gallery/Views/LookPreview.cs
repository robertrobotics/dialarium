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
            GaugeEditing.ApplyLook(_gauge, look);
            // Thumbnails stay minimal: the card names the instrument and history needs a live signal.
            _gauge.Label = null;
            if (_gauge is RadialGauge radial)
            {
                radial.ShowHistory = false;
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
        }
    }
}
