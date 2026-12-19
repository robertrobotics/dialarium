using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Avalonia.Headless.XUnit;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Tests.Rendering;
using Dialarium.Avalonia.Themes;
using Dialarium.Gallery.ViewModels;
using Dialarium.Gallery.Views;

namespace Dialarium.Avalonia.Tests.Gallery;

/// <summary>The StatusIndicator page opens from the catalogue, plays the host, and keeps its playground XAML honest.</summary>
public sealed class GalleryStatusIndicatorTests
{
    [AvaloniaFact]
    public void PageOpensFromNavigationAndScenariosRaiseAttentionUntilAcknowledged()
    {
        var window = new MainWindow();
        window.Show();
        try
        {
            window.ViewModel.SelectedNavigationEntry = window.ViewModel.NavigationItems.First(entry => entry.Title == "StatusIndicator");
            Assert.Equal(GallerySection.StatusIndicator, window.ViewModel.Section);
            Assert.Equal("STATUS / STATUSINDICATOR", window.ViewModel.PageEyebrow);
            Assert.Equal("Studio  /  Status", window.ViewModel.BreadcrumbTrail);
            Dispatcher.UIThread.RunJobs();
            var page = Assert.IsType<StatusIndicatorPage>(window.FindControl<StatusIndicatorPage>("StatusPage"));
            Assert.True(page.IsEffectivelyVisible);
            Assert.Equal(19, page.LiveIndicators.Count);
            Assert.Contains(page.LiveIndicators, indicator => indicator.Appearance == StatusIndicatorAppearance.Tile);
            Assert.Contains(page.LiveIndicators, indicator => indicator.Appearance == StatusIndicatorAppearance.Dot);
            Assert.Contains(page.LiveIndicators, indicator => indicator.Appearance == StatusIndicatorAppearance.Badge);
            Assert.DoesNotContain(page.LiveIndicators, indicator => indicator.RequiresAttention);
            Assert.Equal(15, page.MatrixIndicators.Count);
            Assert.All(Enum.GetValues<StatusState>(), state => Assert.Contains(page.MatrixIndicators, indicator => indicator.State == state));
            Assert.Contains("<d:StatusIndicator", StatusIndicatorPage.Source, StringComparison.Ordinal);
            Assert.Contains("BooleanToStatusConverter", StatusIndicatorPage.Source, StringComparison.Ordinal);
            var acknowledge = Assert.IsType<Button>(page.FindControl<Button>("AcknowledgeButton"));
            Assert.False(acknowledge.IsEnabled);
            FoundationRenderingTests.CaptureReviewFrame(window, "status-running");

            Assert.IsType<ListBox>(page.FindControl<ListBox>("ScenarioPicker")).SelectedIndex = 2;
            Assert.Equal(PlantScenario.Emergency, page.Scenario);
            var fire = Assert.Single(page.LiveIndicators, indicator => indicator.Label == "Gas detection");
            Assert.Equal(StatusState.Error, fire.State);
            Assert.True(fire.RequiresAttention);
            Assert.All(page.LiveIndicators.Where(indicator => indicator.State is StatusState.Normal or StatusState.Disabled && indicator.Label is "Lab LIMS" or "UV reactor"),
                indicator => Assert.False(indicator.RequiresAttention));
            Assert.True(acknowledge.IsEnabled);
            Assert.Contains("waiting for acknowledgement", Assert.IsType<TextBlock>(page.FindControl<TextBlock>("AttentionSummary")).Text, StringComparison.Ordinal);
            FoundationRenderingTests.CaptureReviewFrame(window, "status-emergency");

            // A return to normal keeps the halo until the operator acknowledges it.
            Assert.IsType<ListBox>(page.FindControl<ListBox>("ScenarioPicker")).SelectedIndex = 0;
            Assert.Equal(StatusState.Normal, fire.State);
            Assert.True(fire.RequiresAttention);
            page.AcknowledgeAll();
            Assert.DoesNotContain(page.LiveIndicators, indicator => indicator.RequiresAttention);
            Assert.False(acknowledge.IsEnabled);

            Assert.IsType<CheckBox>(page.FindControl<CheckBox>("PulseEditor")).IsChecked = true;
            Assert.All(page.LiveIndicators, indicator => Assert.True(indicator.IsAnimationEnabled));

            Assert.IsType<ListBox>(page.FindControl<ListBox>("ScenarioPicker")).SelectedIndex = 3;
            Assert.Contains(page.LiveIndicators, indicator => indicator.State == StatusState.Unknown && indicator.EffectiveStateText == "No data");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void NarrowWindowsStackTheOverviewAndEveryPaletteRendersThePage()
    {
        var window = new MainWindow();
        window.ViewModel.Section = GallerySection.StatusIndicator;
        window.Show();
        try
        {
            var page = Assert.IsType<StatusIndicatorPage>(window.FindControl<StatusIndicatorPage>("StatusPage"));
            Assert.IsType<ListBox>(page.FindControl<ListBox>("ScenarioPicker")).SelectedIndex = 1;
            window.Width = 900;
            Dispatcher.UIThread.RunJobs();
            Assert.True(page.IsCompact);
            var console = Assert.IsType<Grid>(page.FindControl<Grid>("StatusConsole"));
            Assert.Single(console.ColumnDefinitions);
            Assert.All(console.Children, child => Assert.Equal(0, Grid.GetColumn(child)));
            Assert.Equal(1, Assert.IsType<UniformGrid>(page.FindControl<UniformGrid>("TileGrid")).Columns);
            FoundationRenderingTests.CaptureReviewFrame(window, "status-narrow");

            window.Width = 1440;
            Dispatcher.UIThread.RunJobs();
            Assert.False(page.IsCompact);
            foreach (var palette in Enum.GetValues<DialariumPalette>())
            {
                foreach (var brightness in Enum.GetValues<GalleryBrightness>())
                {
                    window.ViewModel.Palette = palette;
                    window.ViewModel.Brightness = brightness;
                    Dispatcher.UIThread.RunJobs();
                    Assert.All(page.LiveIndicators, indicator => Assert.NotNull(indicator.EffectiveBrush));
                    if (brightness == GalleryBrightness.Light || palette == DialariumPalette.Night)
                    {
                        FoundationRenderingTests.CaptureReviewFrame(window, $"status-{palette}-{brightness}".ToLowerInvariant());
                    }
                }
            }

            window.ViewModel.Palette = DialariumPalette.Modern;
            window.ViewModel.Brightness = GalleryBrightness.Dark;
            var matrix = Assert.IsType<Grid>(page.FindControl<Grid>("StateMatrix"));
            matrix.BringIntoView();
            window.UpdateLayout();
            FoundationRenderingTests.CaptureReviewFrame(window, "status-matrix");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void PlaygroundEditsEveryFeatureAndWritesMatchingXaml()
    {
        var window = new MainWindow();
        window.ViewModel.Section = GallerySection.StatusIndicator;
        window.Show();
        try
        {
            var page = Assert.IsType<StatusIndicatorPage>(window.FindControl<StatusIndicatorPage>("StatusPage"));
            var indicator = page.PlaygroundIndicator;
            T Editor<T>(string name) where T : Control => Assert.IsType<T>(page.FindControl<T>(name));

            Assert.Contains("Appearance=\"Tile\"", page.PlayXaml, StringComparison.Ordinal);
            Assert.DoesNotContain("IndicatorSize", page.PlayXaml, StringComparison.Ordinal);
            Assert.Equal(26, Editor<Slider>("PlaySizeEditor").Value);

            Editor<ComboBox>("PlayStateEditor").SelectedItem = StatusState.Error;
            Editor<ComboBox>("PlayAppearanceEditor").SelectedItem = StatusIndicatorAppearance.Badge;
            Assert.Equal(StatusState.Error, indicator.State);
            Assert.Equal(StatusIndicatorAppearance.Badge, indicator.Appearance);
            Assert.Equal(12, Editor<Slider>("PlaySizeEditor").Value);
            Assert.Contains("Appearance=\"Badge\"", page.PlayXaml, StringComparison.Ordinal);

            Editor<TextBox>("PlayStateTextEditor").Text = "Tripped";
            Assert.Equal("Tripped", indicator.EffectiveStateText);
            Assert.Contains("StateText=\"Tripped\"", page.PlayXaml, StringComparison.Ordinal);

            Editor<Slider>("PlaySizeEditor").Value = 20;
            Assert.Equal(20, indicator.IndicatorSize);
            Assert.Contains("IndicatorSize=\"20\"", page.PlayXaml, StringComparison.Ordinal);

            Editor<CheckBox>("PlayPulseEditor").IsChecked = true;
            Editor<CheckBox>("PlayLabelEditor").IsChecked = false;
            Editor<CheckBox>("PlayCalmEditor").IsChecked = true;
            Assert.True(indicator.IsAnimationEnabled);
            Assert.False(indicator.ShowLabel);
            Assert.Contains("IsAnimationEnabled=\"True\"", page.PlayXaml, StringComparison.Ordinal);
            Assert.Contains("ShowLabel=\"False\"", page.PlayXaml, StringComparison.Ordinal);
            Assert.Contains("NormalBrush=\"{DynamicResource Dialarium.Text.Secondary}\"", page.PlayXaml, StringComparison.Ordinal);
            indicator.State = StatusState.Normal;
            Assert.True(window.TryFindResource("Dialarium.Text.Secondary", window.ActualThemeVariant, out var calm));
            Assert.Same(calm, indicator.EffectiveBrush);

            page.ResetPlayground();
            Assert.Equal(StatusState.Warning, indicator.State);
            Assert.Equal(StatusIndicatorAppearance.Tile, indicator.Appearance);
            Assert.Equal(26, indicator.IndicatorSize);
            Assert.True(indicator.ShowLabel);
            Assert.Null(indicator.StateText);
            Assert.DoesNotContain("IndicatorSize", page.PlayXaml, StringComparison.Ordinal);
            Assert.DoesNotContain("NormalBrush", page.PlayXaml, StringComparison.Ordinal);

            // Every snippet the playground writes must load as real XAML.
            var root = (UserControl)AvaloniaRuntimeXamlLoader.Load(
                "<UserControl xmlns=\"https://github.com/avaloniaui\" xmlns:d=\"using:Dialarium.Avalonia.Controls\">"
                + page.PlayXaml.Replace("{Binding DosingState}", "Warning", StringComparison.Ordinal)
                    .Replace("{Binding DosingDetail}", "Detail", StringComparison.Ordinal)
                    .Replace("{Binding DosingUnacknowledged}", "True", StringComparison.Ordinal)
                + "</UserControl>", typeof(StatusIndicator).Assembly);
            Assert.IsType<StatusIndicator>(root.Content);
            var playground = Assert.IsType<Border>(page.FindControl<Border>("PlaygroundCard"));
            playground.BringIntoView();
            window.UpdateLayout();
            FoundationRenderingTests.CaptureReviewFrame(window, "status-playground");
        }
        finally
        {
            window.Close();
        }
    }
}
