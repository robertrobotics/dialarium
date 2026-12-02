using BenchmarkDotNet.Attributes;
using Dialarium.Measurements;

namespace Dialarium.Benchmarks;

[MemoryDiagnoser]
public class GaugeMathBenchmarks
{
    private readonly double[] _values = new double[256];
    private readonly double[] _fractions = new double[256];

    [GlobalSetup]
    public void Setup()
    {
        for (var index = 0; index < _values.Length; index++)
        {
            _fractions[index] = (index + 0.5) / _values.Length;
            _values[index] = (_fractions[index] - 0.5) * double.MaxValue;
        }
    }

    [Benchmark(OperationsPerInvoke = 256)]
    public double NormalizeExtremeRange()
    {
        var total = 0.0;
        foreach (var value in _values)
        {
            total += GaugeMath.Normalize(value, -double.MaxValue, double.MaxValue);
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = 256)]
    public double InterpolateExtremeTick()
    {
        var total = 0.0;
        foreach (var fraction in _fractions)
        {
            total += GaugeMath.Interpolate(-double.MaxValue, double.MaxValue, fraction) * 1e-308;
        }

        return total;
    }
}
