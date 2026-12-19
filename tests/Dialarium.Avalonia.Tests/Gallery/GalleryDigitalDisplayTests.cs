using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Tests.Rendering;
using Dialarium.Gallery.ViewModels;
using Dialarium.Gallery.Views;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Tests.Gallery;

/// <summary>The DigitalDisplay page opens from the catalogue with a warmed-up console and every composition.</summary>
public sealed class GalleryDigitalDisplayTests
{
    [AvaloniaFact]
    public void PageOpensFromNavigationWithAWarmedUpConsole()
    {
        var window = new MainWindow();
        window.Show();
        try
        {
            window.ViewModel.SelectedNavigationEntry = window.ViewModel.NavigationItems.First(entry => entry.Title == "DigitalDisplay");
            Assert.Equal(GallerySection.DigitalDisplay, window.ViewModel.Section);
            Assert.Equal("INSTRUMENTATION / DIGITALDISPLAY", window.ViewModel.PageEyebrow);
            Dispatcher.UIThread.RunJobs();
            var page = Assert.IsType<DigitalDisplayPage>(window.FindControl<DigitalDisplayPage>("DisplayPage"));
            Assert.True(page.IsEffectivelyVisible);
            Assert.True(page.Driver.IsTimerRunning);
            Assert.Equal(11, page.Displays.Count);
            Assert.Contains(page.Displays, display => display.DisplayStyle == DigitalDisplayStyle.Panel);
            Assert.Contains(page.Displays, display => display.DisplayStyle == DigitalDisplayStyle.Compact);
            Assert.Contains(page.Displays, display => display.DisplayStyle == DigitalDisplayStyle.Readout);
            Assert.All(page.Displays, display =>
            {
                Assert.Null(display.ConfigurationError);
                // The warm-up gives every sparkline and trend something to show before the first live tick.
                Assert.True(display.History.Count > 100);
                Assert.NotNull(display.RatePerSecond);
            });
            Assert.Contains("<d:DigitalDisplay", DigitalDisplayPage.Source, StringComparison.Ordinal);
            FoundationRenderingTests.CaptureReviewFrame(window, "digital-display-steady");

            window.ViewModel.Section = GallerySection.Overview;
            Dispatcher.UIThread.RunJobs();
            Assert.False(page.Driver.IsTimerRunning);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void AlarmScenarioRaisesAlertsAndNarrowWindowsStackTheConsole()
    {
        var window = new MainWindow();
        window.ViewModel.Section = GallerySection.DigitalDisplay;
        window.Show();
        try
        {
            var page = Assert.IsType<DigitalDisplayPage>(window.FindControl<DigitalDisplayPage>("DisplayPage"));
            Assert.IsType<ListBox>(page.FindControl<ListBox>("DisplayMoodPicker")).SelectedIndex = 2;
            for (var index = 0; index < 120; index++)
            {
                page.Driver.Advance();
            }

            Assert.Contains(page.Displays, display => display.HasAlert);
            FoundationRenderingTests.CaptureReviewFrame(window, "digital-display-alarm");

            window.Width = 900;
            Dispatcher.UIThread.RunJobs();
            Assert.True(page.IsCompact);
            var console = Assert.IsType<Grid>(page.FindControl<Grid>("DisplayConsole"));
            Assert.Single(console.ColumnDefinitions);
            Assert.All(console.Children, child => Assert.Equal(0, Grid.GetColumn(child)));
            FoundationRenderingTests.CaptureReviewFrame(window, "digital-display-narrow");
            window.ViewModel.Brightness = GalleryBrightness.Light;
            window.Width = 1440;
            Dispatcher.UIThread.RunJobs();
            Assert.False(page.IsCompact);
            FoundationRenderingTests.CaptureReviewFrame(window, "digital-display-light");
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
        window.ViewModel.Section = GallerySection.DigitalDisplay;
        window.Show();
        try
        {
            var page = Assert.IsType<DigitalDisplayPage>(window.FindControl<DigitalDisplayPage>("DisplayPage"));
            var display = page.PlaygroundDisplay;
            Assert.True(display.History.Count > 100);
            Assert.DoesNotContain("DisplayStyle", page.PlayXaml, StringComparison.Ordinal);
            Assert.DoesNotContain("ValueFontSize", page.PlayXaml, StringComparison.Ordinal);
            Assert.Contains("<d:GaugeRange From=\"105\" To=\"115\" Severity=\"Warning\" Label=\"Hot\" />", page.PlayXaml, StringComparison.Ordinal);

            T Editor<T>(string name) where T : Control => Assert.IsType<T>(page.FindControl<T>(name));

            Editor<ComboBox>("PlayStyleEditor").SelectedItem = DigitalDisplayStyle.Compact;
            Editor<ComboBox>("PlayQualityEditor").SelectedItem = MeasurementQuality.Stale;
            Editor<ComboBox>("PlayColoringEditor").SelectedItem = GaugeValueColoring.Readout;
            Editor<ComboBox>("PlayOverflowEditor").SelectedItem = DigitalDisplayOverflow.Scientific;
            Assert.Equal(DigitalDisplayStyle.Compact, display.DisplayStyle);
            Assert.Equal(MeasurementQuality.Stale, display.Quality);
            Assert.Equal(GaugeValueColoring.Readout, display.ValueColoring);
            Assert.Equal(DigitalDisplayOverflow.Scientific, display.OverflowBehavior);

            // Without the live signal the slider owns the value, and the driver no longer overwrites it.
            Editor<CheckBox>("PlayLiveEditor").IsChecked = false;
            Editor<Slider>("PlayValueEditor").Value = 120;
            page.Driver.Advance();
            Assert.Equal(120, display.Value);

            Editor<CheckBox>("PlaySetpointEditor").IsChecked = true;
            Editor<Slider>("PlaySetpointValue").Value = 100;
            Editor<CheckBox>("PlayLimitsEditor").IsChecked = false;
            Editor<CheckBox>("PlayScaleEditor").IsChecked = true;
            Editor<Slider>("PlayHorizon").Value = 20;
            Editor<Slider>("PlaySizeEditor").Value = 56;
            Editor<CheckBox>("PlayHistoryEditor").IsChecked = false;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(100, display.Setpoint);
            Assert.Empty(display.Ranges ?? []);
            Assert.True(display.ShowScale);
            Assert.False(display.ShowHistory);
            Assert.Equal(TimeSpan.FromSeconds(20), display.PredictionHorizon);
            Assert.Null(display.ConfigurationError);

            foreach (var expected in new[]
            {
                "DisplayStyle=\"Compact\"", "Quality=\"Stale\"", "ValueColoring=\"Readout\"", "OverflowBehavior=\"Scientific\"",
                "Setpoint=\"100\"", "ShowScale=\"True\"", "Minimum=\"40\"", "ShowHistory=\"False\"", "PredictionHorizon=\"00:00:20\"", "ValueFontSize=\"56\"",
            })
            {
                Assert.Contains(expected, page.PlayXaml, StringComparison.Ordinal);
            }

            Assert.DoesNotContain("GaugeRange", page.PlayXaml, StringComparison.Ordinal);

            Editor<Border>("PlaygroundCard").BringIntoView();
            Dispatcher.UIThread.RunJobs();
            FoundationRenderingTests.CaptureReviewFrame(window, "digital-display-playground-edited");

            page.ResetPlayground();
            Assert.DoesNotContain("ValueFontSize", page.PlayXaml, StringComparison.Ordinal);
            Assert.Equal(DigitalDisplayStyle.Panel, display.DisplayStyle);
            Assert.Equal(MeasurementQuality.Good, display.Quality);
            Assert.True(double.IsNaN(display.Setpoint));
            Assert.True(Editor<CheckBox>("PlayLiveEditor").IsChecked);
            var before = display.Value;
            page.Driver.Advance();
            Assert.NotEqual(before, display.Value);

            Editor<Border>("PlaygroundCard").BringIntoView();
            Dispatcher.UIThread.RunJobs();
            FoundationRenderingTests.CaptureReviewFrame(window, "digital-display-playground");
        }
        finally
        {
            window.Close();
        }
    }
}
