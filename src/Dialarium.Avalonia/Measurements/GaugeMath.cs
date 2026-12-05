using System.Globalization;

namespace Dialarium.Measurements;

internal static class GaugeMath
{
    public static double Wrap(double value, double minimum, double maximum)
    {
        if (value >= minimum && value < maximum)
        {
            return value;
        }

        var span = maximum - minimum;
        // Reduce operands separately so subtracting opposite-sign finite values cannot overflow.
        var valueRemainder = value % span;
        var minimumRemainder = minimum % span;
        if (valueRemainder < 0)
        {
            valueRemainder += span;
        }

        if (minimumRemainder < 0)
        {
            minimumRemainder += span;
        }

        var offset = valueRemainder - minimumRemainder;
        if (offset < 0)
        {
            offset += span;
        }

        var result = minimum + offset;
        return result >= maximum ? minimum : result;
    }

    public static double Normalize(double value, double minimum, double maximum)
    {
        var span = maximum - minimum;
        // Halving is needed only for overflowing, opposite-sign finite bounds.
        return Math.Clamp(double.IsFinite(span)
            ? (value - minimum) / span
            : ((value * 0.5) - (minimum * 0.5)) / ((maximum * 0.5) - (minimum * 0.5)), 0, 1);
    }

    public static double Interpolate(double minimum, double maximum, double fraction)
    {
        if (fraction <= 0)
        {
            return minimum;
        }

        if (fraction >= 1)
        {
            return maximum;
        }

        var span = maximum - minimum;
        return double.IsFinite(span)
            ? minimum + (span * fraction)
            : (minimum * (1 - fraction)) + (maximum * fraction);
    }

    public static bool IsValidFormat(string? format, CultureInfo culture)
    {
        if (format is null || format.Length > 128)
        {
            return false;
        }

        if (format.Length > 1 && char.IsAsciiLetter(format[0]))
        {
            var precision = 0;
            var standard = true;
            foreach (var character in format.AsSpan(1))
            {
                if (!char.IsAsciiDigit(character))
                {
                    standard = false;
                    break;
                }

                precision = Math.Min(100, (precision * 10) + character - '0');
            }

            if (standard && precision > 99)
            {
                return false;
            }
        }

        try
        {
            _ = 1.25.ToString(format, culture);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
