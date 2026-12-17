using Avalonia;
using Avalonia.Controls;

namespace Dialarium.Avalonia.Primitives;

/// <summary>
/// Lays out its visible children in a row on a shared text baseline, so a large number and its smaller unit read as
/// one quantity at any size. The first child is measured last and takes the width the others leave, so a
/// <see cref="GaugeValuePresenter"/> placed first can shrink to fit instead of pushing its unit out of view.
/// Children that are not text blocks sit on the baseline.
/// </summary>
public sealed class GaugeBaselinePanel : Panel
{
    /// <summary>Defines <see cref="Spacing"/>.</summary>
    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<GaugeBaselinePanel, double>(nameof(Spacing), 4, validate: value => double.IsFinite(value) && value >= 0);

    static GaugeBaselinePanel()
    {
        AffectsMeasure<GaugeBaselinePanel>(SpacingProperty);
    }

    /// <summary>Gets or sets the horizontal gap between visible children.</summary>
    public double Spacing { get => GetValue(SpacingProperty); set => SetValue(SpacingProperty, value); }

    /// <summary>Gets the baseline offset from the panel's top after the last measure.</summary>
    internal double Baseline { get; private set; }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var visible = Children.Where(child => child.IsVisible).ToArray();
        if (visible.Length == 0)
        {
            Baseline = 0;
            return default;
        }

        var others = 0.0;
        for (var index = 1; index < visible.Length; index++)
        {
            visible[index].Measure(new Size(double.PositiveInfinity, availableSize.Height));
            others += visible[index].DesiredSize.Width + Spacing;
        }

        var lead = double.IsFinite(availableSize.Width) ? Math.Max(0, availableSize.Width - others) : double.PositiveInfinity;
        visible[0].Measure(new Size(lead, availableSize.Height));

        var ascent = 0.0;
        var descent = 0.0;
        foreach (var child in visible)
        {
            var baseline = BaselineOf(child);
            ascent = Math.Max(ascent, baseline);
            descent = Math.Max(descent, child.DesiredSize.Height - baseline);
        }

        Baseline = ascent;
        return new Size(visible[0].DesiredSize.Width + others, ascent + descent);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        var x = 0.0;
        foreach (var child in Children)
        {
            if (!child.IsVisible)
            {
                continue;
            }

            var width = child.DesiredSize.Width;
            child.Arrange(new Rect(x, Baseline - BaselineOf(child), width, child.DesiredSize.Height));
            x += width + Spacing;
        }

        return finalSize;
    }

    /// <summary>The distance from a child's top margin edge to its first text baseline, or its full height.</summary>
    private static double BaselineOf(Control child) => child is TextBlock { TextLayout: { } layout } text
        ? child.Margin.Top + text.Padding.Top + layout.Baseline
        : child.DesiredSize.Height - child.Margin.Bottom;
}
