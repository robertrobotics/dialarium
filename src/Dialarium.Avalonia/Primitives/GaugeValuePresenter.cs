using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;

namespace Dialarium.Avalonia.Primitives;

/// <summary>
/// Native numeric text that fits down to 14 DIPs, then tries an optional shorter <see cref="FallbackText"/>, such as
/// scientific notation, and finally displays an explicit overflow marker. Significant digits are never truncated.
/// </summary>
public sealed class GaugeValuePresenter : TextBlock
{
    /// <summary>Defines <see cref="ValueText"/>.</summary>
    public static readonly StyledProperty<string> ValueTextProperty =
        AvaloniaProperty.Register<GaugeValuePresenter, string>(nameof(ValueText), "--");
    /// <summary>Defines <see cref="OverflowText"/>.</summary>
    public static readonly StyledProperty<string> OverflowTextProperty =
        AvaloniaProperty.Register<GaugeValuePresenter, string>(nameof(OverflowText), "Overflow");
    /// <summary>Defines <see cref="FallbackText"/>.</summary>
    public static readonly StyledProperty<string?> FallbackTextProperty =
        AvaloniaProperty.Register<GaugeValuePresenter, string?>(nameof(FallbackText));
    /// <summary>Defines <see cref="MinimumFontSize"/>.</summary>
    public static readonly StyledProperty<double> MinimumFontSizeProperty =
        AvaloniaProperty.Register<GaugeValuePresenter, double>(nameof(MinimumFontSize), 14,
            validate: value => double.IsFinite(value) && value > 0);
    /// <summary>Defines <see cref="MaximumFontSize"/>.</summary>
    public static readonly StyledProperty<double> MaximumFontSizeProperty =
        AvaloniaProperty.Register<GaugeValuePresenter, double>(nameof(MaximumFontSize), 36,
            validate: value => double.IsFinite(value) && value > 0);

    private TextLayout? _measurement;
    private TextLayout? _fallback;

    /// <summary>Gets or sets the complete formatted number. Do not bind the inherited Text output.</summary>
    public string ValueText { get => GetValue(ValueTextProperty); set => SetValue(ValueTextProperty, value); }
    /// <summary>Gets or sets the localized marker used instead of truncating significant digits.</summary>
    public string OverflowText { get => GetValue(OverflowTextProperty); set => SetValue(OverflowTextProperty, value); }
    /// <summary>
    /// Gets or sets an equivalent, shorter rendering of the same number, such as scientific notation, shown when
    /// <see cref="ValueText"/> cannot fit at <see cref="MinimumFontSize"/>. Null or empty skips straight to the overflow marker.
    /// </summary>
    public string? FallbackText { get => GetValue(FallbackTextProperty); set => SetValue(FallbackTextProperty, value); }
    /// <summary>Gets or sets the smallest legible size the number may shrink to before a fallback is used; defaults to 14 DIPs.</summary>
    public double MinimumFontSize { get => GetValue(MinimumFontSizeProperty); set => SetValue(MinimumFontSizeProperty, value); }
    /// <summary>Gets whether the last layout had to show <see cref="FallbackText"/> or <see cref="OverflowText"/>.</summary>
    public bool IsOverflowing { get; private set; }
    /// <summary>Gets or sets the requested font size before fitting.</summary>
    public double MaximumFontSize { get => GetValue(MaximumFontSizeProperty); set => SetValue(MaximumFontSizeProperty, value); }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var minimum = Math.Min(MinimumFontSize, MaximumFontSize);
        if (!double.IsFinite(MaximumFontSize) || MaximumFontSize <= 0)
        {
            Show(OverflowText, 14, overflowing: true);
            return base.MeasureOverride(availableSize);
        }

        _measurement ??= CreateLayout(ValueText);
        var size = FittedSize(_measurement, availableSize.Width);
        if (size >= minimum)
        {
            Show(ValueText, size, overflowing: false);
        }
        else if (!string.IsNullOrEmpty(FallbackText) && FittedSize(_fallback ??= CreateLayout(FallbackText), availableSize.Width) is var fallback
            && fallback >= minimum)
        {
            Show(FallbackText, fallback, overflowing: true);
        }
        else
        {
            Show(OverflowText, minimum, overflowing: true);
        }

        return base.MeasureOverride(availableSize);
    }

    private TextLayout CreateLayout(string text) =>
        new(text, new Typeface(FontFamily, FontStyle, FontWeight, FontStretch), MaximumFontSize, Foreground,
            fontFeatures: FontFeatures);

    private double FittedSize(TextLayout layout, double available)
    {
        var width = layout.WidthIncludingTrailingWhitespace;
        return width > 0 ? MaximumFontSize * Math.Min(1, available / width) : MaximumFontSize;
    }

    private void Show(string text, double size, bool overflowing)
    {
        IsOverflowing = overflowing;
        SetCurrentValue(TextProperty, text);
        SetCurrentValue(FontSizeProperty, size);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ValueTextProperty || change.Property == OverflowTextProperty
            || change.Property == FallbackTextProperty || change.Property == MinimumFontSizeProperty
            || change.Property == MaximumFontSizeProperty || change.Property == FontFamilyProperty
            || change.Property == FontStyleProperty || change.Property == FontWeightProperty
            || change.Property == FontStretchProperty || change.Property == ForegroundProperty
            || change.Property == FontFeaturesProperty)
        {
            ReleaseLayouts();
            InvalidateMeasure();
        }
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ReleaseLayouts();
        base.OnDetachedFromVisualTree(e);
    }

    private void ReleaseLayouts()
    {
        _measurement?.Dispose();
        _measurement = null;
        _fallback?.Dispose();
        _fallback = null;
    }
}
