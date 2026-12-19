using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Primitives;
using Dialarium.Avalonia.Tests.Controls;
using Dialarium.Avalonia.Themes;

namespace Dialarium.Avalonia.Tests.Rendering;

public sealed class StatusIndicatorRenderingTests
{
    /// <summary>Builds the review sheet: tiles for a water treatment plant, a lamp column, sizes, and badges.</summary>
    internal static (Window Window, IReadOnlyList<StatusIndicator> Indicators) CreateShowcase(DialariumPalette palette, string variant)
    {
        var indicators = new List<StatusIndicator>();
        StatusIndicator Make(StatusIndicatorAppearance appearance, StatusState state, string? label, Action<StatusIndicator>? setup = null)
        {
            var indicator = new StatusIndicator { Appearance = appearance, State = state, Label = label };
            setup?.Invoke(indicator);
            indicators.Add(indicator);
            return indicator;
        }

        var tiles = new StackPanel
        {
            Spacing = 10,
            Width = 340,
            Children =
            {
                Make(StatusIndicatorAppearance.Tile, StatusState.Normal, "Raw water intake", i => { i.StateText = "Running"; i.Detail = "1,240 m³/h · 3 pumps"; }),
                Make(StatusIndicatorAppearance.Tile, StatusState.Warning, "Chlorine dosing", i => { i.Detail = "Residual low · 0.3 mg/L"; i.RequiresAttention = true; }),
                Make(StatusIndicatorAppearance.Tile, StatusState.Error, "Gas detection loop 2", i => { i.StateText = "Fault"; i.Detail = "Open circuit · since 14:02"; i.RequiresAttention = true; }),
                Make(StatusIndicatorAppearance.Tile, StatusState.Error, "Intake pump 1", i => { i.StateText = "Tripped"; i.Detail = "Acknowledged 14:05"; }),
                Make(StatusIndicatorAppearance.Tile, StatusState.Disabled, "Standby generator", i => { i.StateText = "Off"; i.Detail = "Grid supply healthy"; }),
                Make(StatusIndicatorAppearance.Tile, StatusState.Unknown, "Sludge press", i => { i.Detail = "No data from PLC"; }),
            },
        };

        var lamps = new StackPanel { Spacing = 8, Width = 230 };
        foreach (var (state, label) in new[]
        {
            (StatusState.Normal, "Drive ready"), (StatusState.Warning, "Filter differential"), (StatusState.Error, "Emergency stop"),
            (StatusState.Disabled, "Heater (off)"), (StatusState.Unknown, "Door interlock"),
        })
        {
            lamps.Children.Add(Make(StatusIndicatorAppearance.Dot, state, label));
        }

        lamps.Children.Add(Make(StatusIndicatorAppearance.Dot, StatusState.Warning, "Unacknowledged", i => i.RequiresAttention = true));
        var bare = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Margin = new Thickness(0, 8, 0, 0) };
        foreach (var state in Enum.GetValues<StatusState>())
        {
            bare.Children.Add(Make(StatusIndicatorAppearance.Dot, state, null, i => i.ShowLabel = false));
        }

        lamps.Children.Add(bare);
        var sizes = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 8, 0, 0) };
        foreach (var size in new[] { 8.0, 10, 14, 20, 32 })
        {
            foreach (var state in new[] { StatusState.Normal, StatusState.Warning, StatusState.Error })
            {
                sizes.Children.Add(Make(StatusIndicatorAppearance.Dot, state, null, i => { i.ShowLabel = false; i.IndicatorSize = size; }));
            }
        }

        var largeRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        foreach (var state in new[] { StatusState.Disabled, StatusState.Unknown })
        {
            largeRow.Children.Add(Make(StatusIndicatorAppearance.Dot, state, null, i => { i.ShowLabel = false; i.IndicatorSize = 32; }));
        }

        largeRow.Children.Add(Make(StatusIndicatorAppearance.Dot, StatusState.Error, null, i => { i.ShowLabel = false; i.IndicatorSize = 32; i.RequiresAttention = true; }));
        lamps.Children.Add(new WrapPanel { Children = { sizes } });
        lamps.Children.Add(largeRow);

        var badges = new StackPanel { Spacing = 10, Width = 260 };
        badges.Children.Add(Make(StatusIndicatorAppearance.Badge, StatusState.Normal, "Drive", i => i.StateText = "Ready"));
        badges.Children.Add(Make(StatusIndicatorAppearance.Badge, StatusState.Warning, "Comms", i => i.StateText = "Degraded"));
        badges.Children.Add(Make(StatusIndicatorAppearance.Badge, StatusState.Error, "Hydraulics", i => i.RequiresAttention = true));
        badges.Children.Add(Make(StatusIndicatorAppearance.Badge, StatusState.Disabled, "Remote access", i => i.StateText = "Locked"));
        badges.Children.Add(Make(StatusIndicatorAppearance.Badge, StatusState.Unknown, "Historian"));
        badges.Children.Add(Make(StatusIndicatorAppearance.Badge, StatusState.Normal, null));

        var root = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 28,
            Margin = new Thickness(20),
            Children = { tiles, lamps, badges },
        };
        var window = new Window
        {
            Width = 960,
            Height = 520,
            Content = root,
            RequestedThemeVariant = variant == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light,
        };
        window.Styles.Add(new DialariumTheme { Palette = palette });
        window.Bind(Window.BackgroundProperty, window.GetResourceObservable("Dialarium.Surface.Canvas"));
        return (window, indicators);
    }

    [AvaloniaTheory]
    [InlineData(DialariumPalette.Modern, "Dark")]
    [InlineData(DialariumPalette.Modern, "Light")]
    [InlineData(DialariumPalette.Industrial, "Light")]
    [InlineData(DialariumPalette.Industrial, "Dark")]
    [InlineData(DialariumPalette.Classic, "Light")]
    [InlineData(DialariumPalette.Classic, "Dark")]
    [InlineData(DialariumPalette.Night, "Dark")]
    public void EveryAppearanceAndStateRendersInEveryPaletteAndVariant(DialariumPalette palette, string variant)
    {
        var (window, indicators) = CreateShowcase(palette, variant);
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            DigitalDisplayRenderingTests.Save(frame!, $"status-showcase-{palette}-{variant}".ToLowerInvariant());
            Assert.All(indicators, indicator =>
            {
                Assert.True(indicator.Bounds.Width > 0 && indicator.Bounds.Height > 0);
                Assert.NotNull(indicator.EffectiveBrush);
                Assert.NotNull(DigitalDisplayTests.Part<StatusGlyph>(indicator, "PART_StatusGlyph"));
            });
        }
        finally
        {
            window.Close();
        }
    }
}
