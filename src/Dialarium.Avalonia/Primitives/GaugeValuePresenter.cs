using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;

namespace Dialarium.Avalonia.Primitives;

/// <summary>Native numeric text that fits down to 14 DIPs, then displays an explicit overflow marker.</summary>
public sealed class GaugeValuePresenter : TextBlock
{
    /// <summary>Defines <see cref="ValueText"/>.</summary>
    public static readonly StyledProperty<string> ValueTextProperty =
        AvaloniaProperty.Register<GaugeValuePresenter, string>(nameof(ValueText), "--");
    /// <summary>Defines <see cref="OverflowText"/>.</summary>
    public static readonly StyledProperty<string> OverflowTextProperty =
        AvaloniaProperty.Register<GaugeValuePresenter, string>(nameof(OverflowText), "Overflow");
    /// <summary>Defines <see cref="MaximumFontSize"/>.</summary>
    public static readonly StyledProperty<double> MaximumFontSizeProperty =
        AvaloniaProperty.Register<GaugeValuePresenter, double>(nameof(MaximumFontSize), 36,
            validate: value => double.IsFinite(value) && value > 0);

    private TextLayout? _measurement;

    /// <summary>Gets or sets the complete formatted number. Do not bind the inherited Text output.</summary>
    public string ValueText { get => GetValue(ValueTextProperty); set => SetValue(ValueTextProperty, value); }
    /// <summary>Gets or sets the localized marker used instead of truncating significant digits.</summary>
    public string OverflowText { get => GetValue(OverflowTextProperty); set => SetValue(OverflowTextProperty, value); }
    /// <summary>Gets or sets the requested font size before fitting.</summary>
    public double MaximumFontSize { get => GetValue(MaximumFontSizeProperty); set => SetValue(MaximumFontSizeProperty, value); }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        if (!double.IsFinite(MaximumFontSize) || MaximumFontSize <= 0)
        {
            SetCurrentValue(TextProperty, OverflowText);
            SetCurrentValue(FontSizeProperty, 14);
            return base.MeasureOverride(availableSize);
        }

        _measurement ??= new TextLayout(ValueText, new Typeface(FontFamily, FontStyle, FontWeight, FontStretch),
            MaximumFontSize, Foreground);
        var width = _measurement.WidthIncludingTrailingWhitespace;
        var size = width > 0 ? MaximumFontSize * Math.Min(1, availableSize.Width / width) : MaximumFontSize;
        var minimum = Math.Min(14, MaximumFontSize);
        SetCurrentValue(TextProperty, size >= minimum ? ValueText : OverflowText);
        SetCurrentValue(FontSizeProperty, Math.Max(minimum, size));
        return base.MeasureOverride(availableSize);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ValueTextProperty || change.Property == OverflowTextProperty
            || change.Property == MaximumFontSizeProperty || change.Property == FontFamilyProperty
            || change.Property == FontStyleProperty || change.Property == FontWeightProperty
            || change.Property == FontStretchProperty || change.Property == ForegroundProperty)
        {
            _measurement?.Dispose();
            _measurement = null;
            InvalidateMeasure();
        }
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _measurement?.Dispose();
        _measurement = null;
        base.OnDetachedFromVisualTree(e);
    }
}
