using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Tests.Rendering;
using Dialarium.Gallery.ViewModels;
using Dialarium.Gallery.Views;

namespace Dialarium.Avalonia.Tests.Gallery;

/// <summary>The linear Studio applies each look's Rail options and opens with recent history to show.</summary>
public sealed class GalleryLinearStudioTests
{
    [AvaloniaTheory]
    [InlineData("Bow thruster")]
    [InlineData("Drive power")]
    [InlineData("Loop deviation")]
    [InlineData("Joint with memory")]
    [InlineData("Battery charge")]
    [InlineData("Airspeed tape")]
    public void LinearLooksApplyTheirPresentationAndOpenWithHistory(string name)
    {
        var look = Assert.Single(GaugeLook.Linear, candidate => candidate.Name == name);
        var window = new MainWindow();
        window.ViewModel.Section = GallerySection.LinearGauge;
        window.Show();
        try
        {
            window.ViewModel.SelectedGaugeLook = look;
            Dispatcher.UIThread.RunJobs();
            var page = Assert.Single(window.GetVisualDescendants().OfType<LinearGaugePage>());
            var gauge = page.FindControl<LinearGauge>("LiveGauge")!;
            Assert.Equal(look.LinearValueStyle, gauge.ValueStyle);
            Assert.Equal(look.LinearOrigin, gauge.Origin);
            Assert.Equal(look.Setpoint, gauge.Setpoint);
            Assert.Equal(look.SetpointAligned, gauge.IsSetpointAligned);
            Assert.Equal(look.ShowHistory, gauge.ShowHistory);
            // The warm-up minute gives the trail, rate, and history something to show before Play.
            Assert.True(gauge.History.Count > (look.ShowHistory ? 500 : 40));
            Assert.NotNull(gauge.RatePerSecond);
            FoundationRenderingTests.CaptureReviewFrame(window, "linear-studio-" + name.Replace(' ', '-').ToLowerInvariant());
        }
        finally
        {
            window.Close();
        }
    }
}
