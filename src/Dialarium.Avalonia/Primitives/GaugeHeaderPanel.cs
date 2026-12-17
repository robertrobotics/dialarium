using Avalonia;
using Avalonia.Controls;

namespace Dialarium.Avalonia.Primitives;

/// <summary>
/// Lays out a gauge header: the first child is the label and the second an optional trailing element, such as the
/// alert badge. When <see cref="IsCentered"/> is true and there is room, the label is centred on the whole header, so
/// a badge appearing beside it does not shift it; otherwise the label takes the space left of the trailing element.
/// </summary>
public sealed class GaugeHeaderPanel : Panel
{
    /// <summary>Defines <see cref="IsCentered"/>.</summary>
    public static readonly StyledProperty<bool> IsCenteredProperty =
        AvaloniaProperty.Register<GaugeHeaderPanel, bool>(nameof(IsCentered), true);
    /// <summary>Defines <see cref="Spacing"/>.</summary>
    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<GaugeHeaderPanel, double>(nameof(Spacing), 6, validate: value => double.IsFinite(value) && value >= 0);

    static GaugeHeaderPanel()
    {
        AffectsMeasure<GaugeHeaderPanel>(IsCenteredProperty, SpacingProperty);
    }

    /// <summary>Gets or sets whether the label is centred on the whole header when it fits.</summary>
    public bool IsCentered { get => GetValue(IsCenteredProperty); set => SetValue(IsCenteredProperty, value); }
    /// <summary>Gets or sets the gap between the label and the trailing element.</summary>
    public double Spacing { get => GetValue(SpacingProperty); set => SetValue(SpacingProperty, value); }

    private Control? Label => Children.Count > 0 ? Children[0] : null;
    private Control? Trailing => Children.Count > 1 && Children[1].IsVisible ? Children[1] : null;

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var trailing = Trailing;
        trailing?.Measure(availableSize);
        var reserved = TrailingWidth();
        var label = Label;
        label?.Measure(availableSize.WithWidth(Math.Max(0, availableSize.Width - reserved)));
        for (var index = 2; index < Children.Count; index++)
        {
            Children[index].Measure(availableSize);
        }

        var width = (label?.DesiredSize.Width ?? 0) + (IsCentered ? 2 * reserved : reserved);
        var height = Math.Max(label?.DesiredSize.Height ?? 0, trailing?.DesiredSize.Height ?? 0);
        return new Size(double.IsFinite(availableSize.Width) ? Math.Min(width, availableSize.Width) : width, height);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        var reserved = TrailingWidth();
        if (Trailing is { } trailing)
        {
            trailing.Arrange(new Rect(finalSize.Width - trailing.DesiredSize.Width, 0, trailing.DesiredSize.Width, finalSize.Height));
        }

        if (Label is { } label)
        {
            // Centre on the whole header only when the label fits between two equal margins.
            var centered = IsCentered && label.DesiredSize.Width <= finalSize.Width - (2 * reserved) + 0.5;
            label.Arrange(centered
                ? new Rect(reserved, 0, Math.Max(0, finalSize.Width - (2 * reserved)), finalSize.Height)
                : new Rect(0, 0, Math.Max(0, finalSize.Width - reserved), finalSize.Height));
        }

        for (var index = 2; index < Children.Count; index++)
        {
            Children[index].Arrange(new Rect(finalSize));
        }

        return finalSize;
    }

    private double TrailingWidth() => Trailing is { DesiredSize.Width: > 0 } trailing ? trailing.DesiredSize.Width + Spacing : 0;
}
