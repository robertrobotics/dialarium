using Dialarium.Measurements;

namespace Dialarium.Avalonia.Tests.Measurements;

public sealed class GaugeMathTests
{
    [Theory]
    [InlineData(-double.MaxValue, double.MaxValue, 0, 0.5)]
    [InlineData(-double.MaxValue, double.MaxValue, double.MaxValue, 1)]
    [InlineData(0, double.Epsilon, double.Epsilon, 1)]
    [InlineData(-100, -20, -60, 0.5)]
    public void FiniteExtremeAndTinyScalesNormalizeWithoutOverflow(double minimum, double maximum, double value, double expected)
    {
        Assert.Equal(expected, GaugeMath.Normalize(value, minimum, maximum));
        Assert.Equal(value, GaugeMath.Interpolate(minimum, maximum, expected));
    }
}
