using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Tests.Rendering;
using Dialarium.Gallery.ViewModels;
using Dialarium.Gallery.Views;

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
            Assert.Equal(10, page.Displays.Count);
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
}
