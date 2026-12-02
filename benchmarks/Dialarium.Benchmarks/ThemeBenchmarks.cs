using Avalonia;
using Avalonia.Headless;
using Avalonia.Styling;
using BenchmarkDotNet.Attributes;
using Dialarium.Avalonia.Themes;

namespace Dialarium.Benchmarks;

[MemoryDiagnoser]
public class ThemeBenchmarks
{
    private DialariumTheme _theme = null!;

    [GlobalSetup]
    public void Setup()
    {
        AppBuilder.Configure<Application>().UseHeadless(new AvaloniaHeadlessPlatformOptions())
            .SetupWithoutStarting();
        _theme = new DialariumTheme();
        Application.Current!.Styles.Add(_theme);
    }

    [Benchmark]
    public object ResolveDarkAccent()
    {
        if (!_theme.TryGetResource("Dialarium.Accent.Brush", ThemeVariant.Dark, out var brush) || brush is null)
        {
            throw new InvalidOperationException("The selected palette has no accent resource.");
        }

        return brush;
    }

    [Benchmark]
    public void SwitchPalette() =>
        _theme.Palette = (DialariumPalette)(((int)_theme.Palette + 1) % 3);
}
