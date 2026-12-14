using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Themes;
using Dialarium.Gallery.ViewModels;
using Dialarium.Gallery.Views;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Tests.Gallery;

/// <summary>The showroom, capability tour, and Studio explanations that present the instruments.</summary>
public sealed class GalleryShowcaseTests
{
    [Fact]
    public void DemoSignalsAreDeterministicAndReachEachMoodsZone()
    {
        foreach (var look in GaugeLook.Radial.Concat(GaugeLook.Linear).Where(look => !look.IsCyclic))
        {
            var signal = new DemoSignal(look);
            var again = new DemoSignal(look);
            var steady = Enumerable.Range(0, 1200).Select(index => signal.Sample(index, DemoMood.Steady)).ToArray();
            Assert.Equal(steady, Enumerable.Range(0, 1200).Select(index => again.Sample(index, DemoMood.Steady)));
            var span = look.Maximum - look.Minimum;
            Assert.All(steady, value => Assert.InRange(value, look.Value - span * 0.05, look.Value + span * 0.05));

            var warning = look.Ranges.Where(range => range.Severity == ThresholdSeverity.Warning && range.From >= look.Value)
                .Select(range => (double?)range.From).Min();
            if (warning is { } threshold)
            {
                var alarm = Enumerable.Range(0, 400).Select(index => signal.Sample(index, DemoMood.Alarm)).ToArray();
                Assert.Contains(alarm, value => value >= threshold);
            }
        }
    }

    [Fact]
    public void CyclicSignalsWrapInsideTheScale()
    {
        var heading = GaugeLook.Linear.First(look => look.IsCyclic);
        var signal = new DemoSignal(heading);
        foreach (var mood in Enum.GetValues<DemoMood>())
        {
            Assert.All(Enumerable.Range(0, 600).Select(index => signal.Sample(index, mood)),
                value => Assert.InRange(value, heading.Minimum, heading.Maximum));
        }
    }

    [AvaloniaFact]
    public void ShowroomScenesUseTheirPaletteAndPlayScenarios()
    {
        var window = new MainWindow();
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            var showroom = Required<ShowroomView>(window, "Showroom");
            showroom.Driver.IsPlaying = false;
            var scenes = Required<ListBox>(showroom, "ScenePicker");
            Assert.Equal(ShowroomScene.All.Count, scenes.ItemCount);
            Assert.Equal("Automotive", showroom.Scene.Name);

            foreach (var scene in ShowroomScene.All)
            {
                scenes.SelectedItem = scene;
                Dispatcher.UIThread.RunJobs();
                using var shown = window.CaptureRenderedFrame();
                Assert.Same(scene, showroom.Scene);
                Assert.Equal(scene.Title, Required<TextBlock>(showroom, "SceneTitle").Text);
                Assert.Equal(scene.Instruments.Count, showroom.Instruments.Count);
                for (var index = 0; index < scene.Instruments.Count; index++)
                {
                    Assert.Equal(scene.Instruments[index].Look.Label, showroom.Instruments[index].Label);
                    Assert.Equal(scene.Instruments[index].IsLinear, showroom.Instruments[index] is LinearGauge);
                    Assert.True(showroom.Instruments[index].IsEffectivelyVisible);
                }

                var console = Required<Grid>(showroom, "SceneConsole");
                // The scene scales down instead of clipping: every instrument stays inside the stage.
                var stage = Required<Border>(showroom, "ShowroomStage");
                Assert.All(showroom.Instruments, gauge =>
                {
                    var left = gauge.TranslatePoint(new Point(0, 0), stage)!.Value;
                    var right = gauge.TranslatePoint(new Point(gauge.Bounds.Width, 0), stage)!.Value;
                    Assert.True(left.X >= 0 && right.X <= stage.Bounds.Width, $"{scene.Name}: {gauge.Label} is clipped.");
                });
                Assert.Contains(console.Styles, style => style is DialariumTheme theme && theme.Palette == scene.Palette);
                // Every scene's XAML names each instrument and states the palette once.
                var xaml = showroom.SceneXaml();
                Assert.Single(System.Text.RegularExpressions.Regex.Matches(xaml, "DialariumTheme"));
                Assert.Single(System.Text.RegularExpressions.Regex.Matches(xaml, "xmlns:controls"));
                Assert.All(scene.Instruments, item => Assert.Contains($"Label=\"{item.Look.Label}\"", xaml, StringComparison.Ordinal));
            }

            scenes.SelectedIndex = 0;
            Dispatcher.UIThread.RunJobs();
            var moods = Required<ListBox>(showroom, "MoodPicker");
            moods.SelectedIndex = 2;
            Assert.Equal(DemoMood.Alarm, showroom.Driver.Mood);
            var tachometer = Assert.IsType<RadialGauge>(showroom.Instruments[^1]);
            var reachedAlarm = false;
            for (var sample = 0; sample < 400 && !reachedAlarm; sample++)
            {
                showroom.Driver.Advance();
                reachedAlarm = tachometer.HasAlert;
            }

            Assert.True(reachedAlarm, "The Alarm scenario must drive the tachometer into its shift or redline zone.");
            using var alarm = window.CaptureRenderedFrame();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ShowroomCustomizeOpensTheInstrumentInTheStudio()
    {
        var window = new MainWindow();
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            var showroom = Required<ShowroomView>(window, "Showroom");
            Required<ListBox>(showroom, "ScenePicker").SelectedItem = ShowroomScene.All.First(scene => scene.Name == "Laboratory");
            Dispatcher.UIThread.RunJobs();
            using var laboratory = window.CaptureRenderedFrame();
            window.ViewModel.PageMode = InstrumentPageMode.Capabilities;
            var customize = showroom.GetVisualDescendants().OfType<Button>()
                .First(button => button.Classes.Contains("tile-action"));
            Activate(window, customize);
            Assert.Equal(GallerySection.RadialGauge, window.ViewModel.Section);
            Assert.Equal("Laboratory", window.ViewModel.SelectedGaugeLook.Name);
            Assert.Equal(DialariumPalette.Classic, window.ViewModel.Palette);
            Assert.Equal(InstrumentPageMode.Studio, window.ViewModel.PageMode);
            Assert.False(showroom.Driver.IsActive && showroom.IsEffectivelyVisible);

            window.ViewModel.Section = GallerySection.Overview;
            Required<ListBox>(showroom, "ScenePicker").SelectedItem = ShowroomScene.All.First(scene => scene.Name == "Process");
            Dispatcher.UIThread.RunJobs();
            Activate(window, Required<Button>(showroom, "OpenSceneButton"));
            Assert.Equal("Setpoint control", window.ViewModel.SelectedGaugeLook.Name);
            Assert.Equal(DialariumPalette.Industrial, window.ViewModel.Palette);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void CapabilityTourComparesEachCapabilityWithAndWithoutIt()
    {
        var window = new MainWindow();
        window.ViewModel.Section = GallerySection.RadialGauge;
        window.ViewModel.PageMode = InstrumentPageMode.Capabilities;
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            var page = Required<RadialGaugePage>(window, "RadialPage");
            Assert.False(Required<StackPanel>(page, "StudioView").IsVisible);
            var tour = Required<CapabilityTour>(page, "Tour");
            Assert.True(tour.IsEffectivelyVisible);
            tour.Driver.IsPlaying = false;
            var without = Required<RadialGauge>(tour, "WithoutGauge");
            var with = Required<RadialGauge>(tour, "WithGauge");

            foreach (var capability in Capability.All)
            {
                tour.Show(capability);
                Dispatcher.UIThread.RunJobs();
                for (var sample = 0; sample < 40; sample++)
                {
                    tour.Driver.Advance();
                }

                using var shown = window.CaptureRenderedFrame();
                Assert.Same(capability, tour.Current);
                Assert.Equal(capability.Headline, Required<TextBlock>(tour, "CapabilityHeadline").Text);
                Assert.Equal(capability.Snippet, Required<SelectableTextBlock>(tour, "CapabilitySnippet").Text);
                Assert.Equal($"CAPABILITY {capability.Number} OF {Capability.All.Count}", Required<TextBlock>(tour, "CapabilityPosition").Text);
                Assert.Equal(capability.IsLive, tour.Driver.IsActive);
                Assert.False(string.IsNullOrWhiteSpace(Required<TextBlock>(tour, "CapabilityLive").Text));
                // Both gauges show the same reading, so the only difference is the capability.
                Assert.Equal(without.Value, with.Value);
                Assert.Equal(without.Label, with.Label);
                switch (capability.Name)
                {
                    case "Motion trail":
                        Assert.False(without.ShowTrail);
                        Assert.True(with.ShowTrail);
                        break;
                    case "Prediction":
                        Assert.False(without.ShowPrediction);
                        Assert.True(with.ShowPrediction);
                        Assert.True(with.HasPrediction);
                        Assert.False(without.ShowTrail);
                        Assert.False(with.ShowTrail);
                        break;
                    case "Deviation from setpoint":
                        Assert.False(without.HasSetpoint);
                        Assert.True(with.HasSetpoint);
                        Assert.True(with.IsSetpointAligned);
                        break;
                    case "A minute of history":
                        Assert.False(without.ShowHistory);
                        Assert.True(with.ShowHistory);
                        break;
                    case "Honest signal quality":
                        Assert.Equal(MeasurementQuality.Good, without.Quality);
                        Assert.Equal(MeasurementQuality.Stale, with.Quality);
                        break;
                    case "Calm by default":
                    case "Alarms that speak":
                        Assert.Equal(RadialGaugeValueStyle.Arc, without.ValueStyle);
                        Assert.Equal(RadialGaugeValueStyle.Halo, with.ValueStyle);
                        break;
                    default:
                        throw new InvalidOperationException($"Capability '{capability.Name}' has no comparison check.");
                }
            }

            tour.Show(Capability.All.First(capability => capability.Name == "Prediction"));
            Activate(window, Required<Button>(tour, "TryInStudioButton"));
            Assert.Equal(InstrumentPageMode.Studio, window.ViewModel.PageMode);
            Assert.Equal("Halo insight", window.ViewModel.SelectedGaugeLook.Name);
            Assert.True(window.ViewModel.IsGaugePlaying);
            Assert.True(Required<ToggleSwitch>(page, "ExplainToggle").IsChecked);
            Assert.False(tour.Driver.IsActive && tour.IsEffectivelyVisible);
            window.ViewModel.IsGaugePlaying = false;
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void StudioReadingGuideExplainsEveryVisibleMarkAndQuickScenariosDriveTheGauge()
    {
        var window = new MainWindow();
        window.ViewModel.Section = GallerySection.RadialGauge;
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            var page = Required<RadialGaugePage>(window, "RadialPage");
            var gauge = Required<RadialGauge>(page, "LiveGauge");
            var guide = Required<Border>(page, "ReadingGuide");
            Assert.True(guide.IsEffectivelyVisible);
            Assert.Equal(gauge.HasSetpoint, Required<TextBlock>(page, "GuideSetpoint").IsEffectivelyVisible);
            Assert.Equal(gauge.DeviationText, Required<TextBlock>(page, "GuideSetpoint").Text);
            Assert.Contains("10 s", Required<TextBlock>(page, "GuidePrediction").Text, StringComparison.Ordinal);

            window.ViewModel.GaugeShowPrediction = false;
            using var withoutPrediction = window.CaptureRenderedFrame();
            Assert.False(Required<TextBlock>(page, "GuidePrediction").IsEffectivelyVisible);
            window.ViewModel.GaugeShowPrediction = true;

            var chips = Required<ListBox>(page, "ScenarioChips");
            Assert.Equal(GaugeScenario.Normal, chips.SelectedItem);
            chips.SelectedItem = GaugeScenario.Critical;
            using var critical = window.CaptureRenderedFrame();
            Assert.Equal(GaugeScenario.Critical, window.ViewModel.GaugeScenario);
            Assert.True(gauge.HasAlert);
            Assert.Contains(gauge.AlertText, Required<TextBlock>(page, "GuideAlert").Text, StringComparison.Ordinal);

            window.ViewModel.GaugeValue = 12;
            Assert.Equal(GaugeScenario.Custom, window.ViewModel.GaugeScenario);
            Assert.Null(chips.SelectedItem);

            Required<ToggleSwitch>(page, "ExplainToggle").IsChecked = false;
            using var hidden = window.CaptureRenderedFrame();
            Assert.False(guide.IsVisible);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void CodeDockColoursXamlAndHighlightsOnlyTheChangedLines()
    {
        var window = new MainWindow();
        window.ViewModel.Section = GallerySection.RadialGauge;
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            Dispatcher.UIThread.RunJobs();
            var page = Required<RadialGaugePage>(window, "RadialPage");
            var code = Required<SelectableTextBlock>(page, "GaugeXamlText");
            var runs = Assert.IsAssignableFrom<IEnumerable<Inline>>(code.Inlines).OfType<Run>().ToArray();
            Assert.Contains(runs, run => run.Text == "RadialGauge" || run.Text == "controls:RadialGauge");
            Assert.True(runs.Select(run => run.Foreground).Distinct().Count() >= 4, "Elements, attributes, values and punctuation are coloured.");

            window.ViewModel.GaugeLabel = "Coolant outlet";
            Dispatcher.UIThread.RunJobs();
            using var edited = window.CaptureRenderedFrame();
            runs = Assert.IsAssignableFrom<IEnumerable<Inline>>(code.Inlines).OfType<Run>().ToArray();
            var changed = runs.Where(run => run.Background is not null).ToArray();
            Assert.NotEmpty(changed);
            Assert.Contains("Coolant outlet", string.Concat(changed.Select(run => run.Text)), StringComparison.Ordinal);
            Assert.DoesNotContain(changed, run => (run.Text ?? string.Empty).Contains("Minimum", StringComparison.Ordinal));
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void ChangedLinesIgnoreRewritesAndReorders()
    {
        Assert.Empty(XamlHighlighter.ChangedLines(string.Empty, "a\nb"));
        Assert.Empty(XamlHighlighter.ChangedLines("a\nb", "a\nb"));
        Assert.Equal([2], XamlHighlighter.ChangedLines("a\nb\nc\nd", "a\nb\nC\nd"));
        // A new look rewrites the snippet; highlighting everything would say nothing.
        Assert.Empty(XamlHighlighter.ChangedLines("a\nb\nc", "x\ny\nz"));
    }

    [AvaloniaFact]
    public void CopiedSceneXamlLoadsBackIntoEquivalentGauges()
    {
        var window = new MainWindow();
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            var showroom = Required<ShowroomView>(window, "Showroom");
            var xaml = showroom.SceneXaml();
            var root = (UserControl)AvaloniaRuntimeXamlLoader.Load(
                "<UserControl xmlns=\"https://github.com/avaloniaui\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" "
                + "xmlns:controls=\"using:Dialarium.Avalonia.Controls\" xmlns:collections=\"using:Avalonia.Collections\">"
                + "<StackPanel>" + xaml + "</StackPanel></UserControl>", typeof(RadialGauge).Assembly);
            var panel = Assert.IsType<StackPanel>(root.Content);
            var loaded = panel.Children.OfType<InstrumentGaugeBase>().ToArray();
            Assert.Equal(showroom.Instruments.Count, loaded.Length);
            for (var index = 0; index < loaded.Length; index++)
            {
                Assert.Equal(showroom.Instruments[index].GetType(), loaded[index].GetType());
                Assert.Equal(showroom.Instruments[index].Label, loaded[index].Label);
                Assert.Equal(showroom.Instruments[index].Maximum, loaded[index].Maximum);
            }
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(GallerySection.RadialGauge)]
    [InlineData(GallerySection.LinearGauge)]
    public void QuickSetupEditsNameScaleZonesAndExtrasOnTheLiveInstrument(GallerySection section)
    {
        var window = new MainWindow();
        window.ViewModel.Section = section;
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            Control page = section == GallerySection.RadialGauge
                ? Required<RadialGaugePage>(window, "RadialPage")
                : Required<LinearGaugePage>(window, "LinearPage");
            var gauge = page.FindControl<InstrumentGaugeBase>("LiveGauge")!;
            var quick = Required<QuickSetup>(page, "QuickSetup");
            // Quick setup is the default; the full property tabs wait behind "All properties".
            Assert.True(quick.IsVisible);
            Assert.False(Required<StackPanel>(page, "AllProperties").IsVisible);

            Required<TextBox>(quick, "QuickLabel").Text = "Spindle load";
            Required<TextBox>(quick, "QuickUnit").Text = "%";
            Required<NumericUpDown>(quick, "QuickMinimum").Value = 10;
            Required<NumericUpDown>(quick, "QuickMaximum").Value = 150;
            Assert.Equal("Spindle load", gauge.Label);
            Assert.Equal("%", gauge.Unit);
            Assert.Equal(10, gauge.Minimum);
            Assert.Equal(150, gauge.Maximum);

            var zones = window.ViewModel.GaugeRanges.Count;
            Activate(window, Required<Button>(quick, "QuickAddZone"));
            using var added = window.CaptureRenderedFrame();
            Assert.Equal(zones + 1, window.ViewModel.GaugeRanges.Count);
            var zone = window.ViewModel.GaugeRanges[^1];
            Assert.Equal(ThresholdSeverity.Warning, zone.Severity);
            Assert.InRange(zone.From, 10, 150);
            Assert.Equal(150, zone.To);
            var chips = quick.GetVisualDescendants().OfType<Button>().Where(button => button.Classes.Contains("zone-chip")).ToArray();
            Assert.Equal(zones + 1, chips.Length);
            Activate(window, chips[^1]);
            Assert.Equal(ThresholdSeverity.Critical, zone.Severity);
            Activate(window, chips[^1]);
            Assert.Equal(ThresholdSeverity.Normal, zone.Severity);
            var remove = quick.GetVisualDescendants().OfType<Button>().Where(button => button.Classes.Contains("icon-button")).ToArray();
            Activate(window, remove[^1]);
            Assert.Equal(zones, window.ViewModel.GaugeRanges.Count);

            Required<ToggleSwitch>(quick, "QuickNeedle").IsChecked = false;
            Assert.False(gauge.ShowNeedle);
            Assert.Equal(section == GallerySection.RadialGauge, Required<ToggleSwitch>(quick, "QuickTrail").IsEffectivelyVisible);
            if (gauge is RadialGauge radial)
            {
                Required<ToggleSwitch>(quick, "QuickPrediction").IsChecked = false;
                Assert.False(radial.ShowPrediction);
            }

            // The transport sits under the instrument: play, step, and scenarios in one place.
            var transport = Required<Border>(page, "Transport");
            Assert.Contains(Required<Button>(page, "GaugePlayButton"), transport.GetVisualDescendants());
            Assert.Contains(Required<ListBox>(page, "ScenarioChips"), transport.GetVisualDescendants());
            Required<ListBox>(page, "ScenarioChips").SelectedItem = GaugeScenario.Critical;
            Assert.Equal(GaugeScenario.Critical, window.ViewModel.GaugeScenario);
            Required<ToggleSwitch>(page, "GaugeAnimateToggle").IsChecked = false;
            Assert.False(gauge.IsAnimationEnabled);

            Required<ListBox>(page, "InspectorMode").SelectedIndex = 1;
            Assert.False(quick.IsVisible);
            Assert.True(Required<StackPanel>(page, "AllProperties").IsVisible);
        }
        finally
        {
            window.Close();
        }
    }

    private static void Activate(Window window, Button button)
    {
        button.Focus();
        window.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
        window.KeyRelease(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
    }

    private static T Required<T>(Control root, string name) where T : Control =>
        Assert.IsType<T>(root.FindControl<T>(name));
}
