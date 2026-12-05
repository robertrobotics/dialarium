using Dialarium.Measurements;

namespace Dialarium.Avalonia.Tests.Measurements;

public sealed class GaugeMathTests
{
    [Theory]
    [InlineData(0, 0, 360, 0)]
    [InlineData(360, 0, 360, 0)]
    [InlineData(-1, 0, 360, 359)]
    [InlineData(1081, 0, 360, 1)]
    [InlineData(-1081, 0, 360, 359)]
    [InlineData(180, -180, 180, -180)]
    [InlineData(-181, -180, 180, 179)]
    [InlineData(181, -180, 180, -179)]
    [InlineData(15, 10, 20, 15)]
    [InlineData(-15, 10, 20, 15)]
    [InlineData(1e308, -1e308, 0, -1e308)]
    [InlineData(double.Epsilon, 0, double.Epsilon, 0)]
    public void CyclicReadingsWrapIntoTheHalfOpenIntervalWithoutSubtractionOverflow(
        double value, double minimum, double maximum, double expected) =>
        Assert.Equal(expected, GaugeMath.Wrap(value, minimum, maximum));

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
