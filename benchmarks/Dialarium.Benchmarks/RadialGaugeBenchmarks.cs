using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using BenchmarkDotNet.Attributes;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Themes;
using Dialarium.Measurements;

namespace Dialarium.Benchmarks;

[MemoryDiagnoser]
public class RadialGaugeBenchmarks
{
    private Window _window = null!;
    private RadialGauge[] _gauges = [];
    private int _sample;

    [Params(1, 16, 64, 256)]
    public int ControlCount { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        AppBuilder.Configure<Application>().UseHeadless(new AvaloniaHeadlessPlatformOptions()).SetupWithoutStarting();
        Application.Current!.Styles.Add(new DialariumTheme());
        var panel = new UniformGrid { Columns = (int)Math.Ceiling(Math.Sqrt(ControlCount)) };
        _gauges = new RadialGauge[ControlCount];
        for (var index = 0; index < _gauges.Length; index++)
        {
            var gauge = new RadialGauge
            {
                Width = 240,
                Height = 240,
                Value = 50,
                Label = "Pressure",
                Unit = "bar",
                Culture = CultureInfo.InvariantCulture,
                Ranges = new[]
                {
                    new GaugeRange { From = 0, To = 70 },
                    new GaugeRange { From = 70, To = 90, Severity = ThresholdSeverity.Warning },
                    new GaugeRange { From = 90, To = 100, Severity = ThresholdSeverity.Critical },
                },
            };
            _gauges[index] = gauge;
            panel.Children.Add(gauge);
        }

        _window = new Window { Width = panel.Columns * 240, Height = panel.Columns * 240, Content = panel };
        _window.Show();
        _window.UpdateLayout();
    }

    [Benchmark]
    public void UpdateValues()
    {
        _sample = (_sample + 1) % 1000;
        var value = _sample * 0.1;
        for (var index = 0; index < _gauges.Length; index++)
        {
            _gauges[index].Value = value;
        }
    }

    [Benchmark]
    public void ReconfigureScale()
    {
        var start = _gauges[0].StartAngle == 225 ? 240 : 225;
        for (var index = 0; index < _gauges.Length; index++)
        {
            _gauges[index].StartAngle = start;
        }

        _window.UpdateLayout();
    }

    [GlobalCleanup]
    public void Cleanup() => _window.Close();
}
