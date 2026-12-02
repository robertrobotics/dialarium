using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Themes;
using Dialarium.Gallery.ViewModels;

namespace Dialarium.Gallery.Views;

/// <summary>A static, non-interactive thumbnail of a <see cref="GaugeLook"/> rendered in its own palette.</summary>
public sealed class LookPreview : Border
{
    public static readonly StyledProperty<GaugeLook?> LookProperty =
        AvaloniaProperty.Register<LookPreview, GaugeLook?>(nameof(Look));

    private readonly DialariumTheme _theme = new();
    private readonly RadialGauge _gauge = new()
    {
        IsAnimationEnabled = false,
        ShowTickLabels = false,
        IsHitTestVisible = false,
        Focusable = false,
        ShowValue = true,
        ValueFontSize = 20,
        Padding = new Thickness(8),
    };

    public LookPreview()
    {
        Styles.Add(_theme);
        Child = _gauge;
        IsHitTestVisible = false;
        // The card that hosts the preview carries the accessible name; the thumbnail is decorative.
        AutomationProperties.SetAccessibilityView(_gauge, AccessibilityView.Raw);
    }

    public GaugeLook? Look
    {
        get => GetValue(LookProperty);
        set => SetValue(LookProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == LookProperty && change.GetNewValue<GaugeLook?>() is { } look)
        {
            _theme.Palette = look.Palette;
            _gauge.Minimum = look.Minimum;
            _gauge.Maximum = look.Maximum;
            _gauge.Value = look.Value;
            _gauge.Unit = look.Unit;
            _gauge.FormatString = look.Format;
            _gauge.StartAngle = look.StartAngle;
            _gauge.SweepAngle = look.SweepAngle;
            _gauge.MajorTickCount = look.MajorTicks;
            _gauge.ShowNeedle = look.ShowNeedle;
            _gauge.ValueColoring = look.ValueColoring;
            _gauge.Ranges = look.PreviewRanges;
        }
    }
}
