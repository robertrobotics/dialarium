using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Simple;
using Avalonia.VisualTree;
using Dialarium.Avalonia.Themes;

namespace Dialarium.Avalonia.Tests.Themes;

public sealed class ThemeTests
{
    [AvaloniaFact]
    public void RepeatedPaletteAndVariantSwitchesReplaceTheVisibleTemplate()
    {
        var theme = new DialariumTheme();
        var surface = CreateSurface();
        var window = CreateWindow(theme, surface);
        window.Show();
        try
        {
            var resourceCount = theme.Resources.MergedDictionaries.Count;
            var styleCount = theme.Count;
            for (var cycle = 0; cycle < 3; cycle++)
            {
                foreach (var palette in Enum.GetValues<DialariumPalette>())
                {
                    theme.Palette = palette;
                    foreach (var variant in new[] { ThemeVariant.Light, ThemeVariant.Dark })
                    {
                        window.RequestedThemeVariant = variant;
                        window.UpdateLayout();

                        Assert.Same(Resource<ControlTheme>(theme, "Dialarium.ControlTheme.Surface", variant), surface.Theme);
                        Assert.Equal(Resource<ISolidColorBrush>(theme, "Dialarium.Surface.Control", variant).Color,
                            Assert.IsAssignableFrom<ISolidColorBrush>(surface.Background).Color);
                        var roots = surface.GetVisualDescendants().OfType<Border>()
                            .Where(border => border.Name?.EndsWith("Surface", StringComparison.Ordinal) == true);
                        Assert.Equal($"PART_{palette}Surface", Assert.Single(roots).Name);
                    }
                }
            }

            Assert.Equal(resourceCount, theme.Resources.MergedDictionaries.Count);
            Assert.Equal(styleCount, theme.Count);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ScopedPalettesAndBrightnessDoNotLeakIntoSiblingScopes()
    {
        var firstTheme = new DialariumTheme();
        var secondTheme = new DialariumTheme { Palette = DialariumPalette.Industrial };
        var firstSurface = CreateSurface();
        var secondSurface = CreateSurface();
        var firstScope = new ThemeVariantScope { Child = firstSurface, RequestedThemeVariant = ThemeVariant.Light };
        var secondScope = new ThemeVariantScope { Child = secondSurface, RequestedThemeVariant = ThemeVariant.Dark };
        firstScope.Styles.Add(firstTheme);
        secondScope.Styles.Add(secondTheme);
        var window = new Window
        {
            Width = 400,
            Height = 200,
            Content = new StackPanel { Children = { firstScope, secondScope } },
        };
        window.Show();
        try
        {
            var secondBrush = secondSurface.Background;
            var secondControlTheme = secondSurface.Theme;
            firstTheme.Palette = DialariumPalette.Classic;
            firstScope.RequestedThemeVariant = ThemeVariant.Dark;
            window.UpdateLayout();

            Assert.Same(secondBrush, secondSurface.Background);
            Assert.Same(secondControlTheme, secondSurface.Theme);
            Assert.NotEqual(firstSurface.Background, secondSurface.Background);
            Assert.Equal(ThemeVariant.Dark, firstSurface.ActualThemeVariant);
            Assert.Equal(ThemeVariant.Dark, secondSurface.ActualThemeVariant);
            Assert.Same(Resource<ControlTheme>(firstTheme, "Dialarium.ControlTheme.Surface", ThemeVariant.Dark),
                firstSurface.Theme);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void LocalValuesAndScopedResourcesSurvivePaletteReplacement()
    {
        var theme = new DialariumTheme();
        var surface = CreateSurface();
        surface.Background = Brushes.Magenta;
        surface.Padding = new Thickness(31);
        var window = CreateWindow(theme, surface);
        window.Resources["Dialarium.Text.Primary"] = Brushes.Yellow;
        window.Show();
        try
        {
            theme.Palette = DialariumPalette.Industrial;
            window.RequestedThemeVariant = ThemeVariant.Dark;
            window.UpdateLayout();

            Assert.Same(Brushes.Magenta, surface.Background);
            Assert.Same(Brushes.Yellow, surface.Foreground);
            Assert.Equal(new Thickness(31), surface.Padding);

            var customTheme = new ControlTheme { TargetType = typeof(ContentControl) };
            surface.Theme = customTheme;
            theme.Palette = DialariumPalette.Classic;
            window.UpdateLayout();
            Assert.Same(customTheme, surface.Theme);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task AttachedThemeRejectsWorkerThreadChangesBeforeReplacingResources()
    {
        var theme = new DialariumTheme();
        var surface = CreateSurface();
        var window = CreateWindow(theme, surface);
        window.Show();
        try
        {
            var originalTheme = surface.Theme;
            await Task.Run(() =>
                Assert.Throws<InvalidOperationException>(() => theme.Palette = DialariumPalette.Classic));
            Assert.Equal(DialariumPalette.Modern, theme.Palette);
            Assert.Same(originalTheme, surface.Theme);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void InvalidPaletteLeavesTheActiveResourcesIntact()
    {
        var theme = new DialariumTheme { Palette = DialariumPalette.Classic };
        var original = Resource<ControlTheme>(theme, "Dialarium.ControlTheme.Surface", ThemeVariant.Light);

        Assert.Throws<ArgumentOutOfRangeException>(() => theme.Palette = (DialariumPalette)(-1));

        Assert.Equal(DialariumPalette.Classic, theme.Palette);
        Assert.Same(original, Resource<ControlTheme>(theme, "Dialarium.ControlTheme.Surface", ThemeVariant.Light));
    }

    [AvaloniaFact]
    public void EveryPaletteProvidesAccessibleTextAndAnExplicitDefaultVariant()
    {
        var foregroundKeys = new[]
        {
            "Dialarium.Text.Primary", "Dialarium.Text.Secondary", "Dialarium.Accent.Brush",
            "Dialarium.State.Normal", "Dialarium.State.Warning", "Dialarium.State.Critical",
            "Dialarium.State.Unknown", "Dialarium.State.Disabled",
        };

        foreach (var palette in Enum.GetValues<DialariumPalette>())
        {
            var theme = new DialariumTheme { Palette = palette };
            foreach (var variant in new[] { ThemeVariant.Light, ThemeVariant.Dark, ThemeVariant.Default })
            {
                var background = Resource<ISolidColorBrush>(theme, "Dialarium.Surface.Control", variant).Color;
                foreach (var key in foregroundKeys)
                {
                    var foreground = Resource<ISolidColorBrush>(theme, key, variant).Color;
                    var ratio = Contrast(foreground, background);
                    Assert.True(ratio >= 4.5, $"{palette}/{variant}/{key}: contrast was {ratio:F2}:1.");
                }
            }
        }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void OptInActionRetainsKeyboardBehaviorWithEitherHostTheme(bool useSimple)
    {
        if (useSimple)
        {
            var app = Assert.IsType<TestApplication>(Application.Current);
            app.Styles.Clear();
            app.Styles.Add(new SimpleTheme());
        }

        var button = new Button
        {
            Content = "Advance",
            Classes = { "dialarium-action" },
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8),
        };
        var clicked = 0;
        button.Click += (_, _) => clicked++;
        var window = CreateWindow(new DialariumTheme(), button);
        window.Show();
        try
        {
            var size = button.Bounds.Size;
            button.Focus(NavigationMethod.Tab);
            window.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
            window.KeyRelease(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
            window.UpdateLayout();

            Assert.True(button.IsFocused);
            Assert.Equal(1, clicked);
            Assert.NotNull(button.Theme);
            Assert.Equal(size, button.Bounds.Size);
            Assert.True(button.GetVisualDescendants().OfType<Border>()
                .Single(border => border.Name == "PART_FocusRing").IsVisible);
        }
        finally
        {
            window.Close();
        }
    }

    internal static ContentControl CreateSurface() =>
        new() { Classes = { "dialarium-surface" }, MinHeight = 60 };

    internal static Window CreateWindow(DialariumTheme theme, Control content)
    {
        var window = new Window { Width = 320, Height = 160, Content = content };
        window.Styles.Add(theme);
        return window;
    }

    internal static T Resource<T>(DialariumTheme theme, string key, ThemeVariant variant)
    {
        Assert.True(theme.TryGetResource(key, variant, out var value), $"Resource {key} was not found.");
        return Assert.IsAssignableFrom<T>(value);
    }

    internal static double Contrast(Color first, Color second)
    {
        static double Linear(byte value)
        {
            var channel = value / 255.0;
            return channel <= 0.04045 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
        }

        static double Luminance(Color color) =>
            (0.2126 * Linear(color.R)) + (0.7152 * Linear(color.G)) + (0.0722 * Linear(color.B));

        var a = Luminance(first);
        var b = Luminance(second);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }
}
