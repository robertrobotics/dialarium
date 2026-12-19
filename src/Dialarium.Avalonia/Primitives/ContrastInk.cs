using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Dialarium.Avalonia.Primitives;

/// <summary>Picks a legible ink for marks and text drawn on a solid fill, using WCAG relative luminance.</summary>
internal static class ContrastInk
{
    /// <summary>The near-black ink used on light fills.</summary>
    public static IBrush Dark { get; } = new ImmutableSolidColorBrush(Color.FromRgb(0x10, 0x14, 0x18));

    /// <summary>The white ink used on dark fills.</summary>
    public static IBrush Light { get; } = new ImmutableSolidColorBrush(Colors.White);

    /// <summary>
    /// Returns <paramref name="preferred"/> when it is opaque and reaches 4.5:1 against a solid
    /// <paramref name="fill"/>, otherwise near-black or white, whichever reads better on the fill.
    /// </summary>
    public static IBrush Resolve(IBrush? fill, IBrush? preferred)
    {
        if (fill is not ISolidColorBrush { Color: var color })
        {
            return preferred ?? Light;
        }

        var fillLuminance = Luminance(color);
        if (preferred is ISolidColorBrush { Color: var ink } && ink.A > 200 && Contrast(Luminance(ink), fillLuminance) >= 4.5)
        {
            return preferred;
        }

        return Contrast(Luminance(Color.FromRgb(0x10, 0x14, 0x18)), fillLuminance) >= Contrast(1, fillLuminance) ? Dark : Light;
    }

    /// <summary>Returns the WCAG contrast ratio of two relative luminances.</summary>
    public static double Contrast(double first, double second) =>
        (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);

    /// <summary>Returns the WCAG relative luminance of a color, ignoring alpha.</summary>
    public static double Luminance(Color color)
    {
        static double Channel(byte value)
        {
            var c = value / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(color.R)) + (0.7152 * Channel(color.G)) + (0.0722 * Channel(color.B));
    }
}
