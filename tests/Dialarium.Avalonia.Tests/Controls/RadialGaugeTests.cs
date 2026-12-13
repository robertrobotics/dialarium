using System.Collections.ObjectModel;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Primitives;
using Dialarium.Avalonia.Themes;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Tests.Controls;

public sealed class RadialGaugeTests
{
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void GaugeEasingDefaultsToEaseOutAndCanBeOverridden(bool linear)
    {
        InstrumentGaugeBase gauge = linear ? new LinearGauge() : new RadialGauge();
        Assert.Equal(GaugeAnimationEasing.EaseOut, gauge.AnimationEasing);
        gauge.AnimationEasing = GaugeAnimationEasing.Linear;
        Assert.Equal(GaugeAnimationEasing.Linear, gauge.AnimationEasing);
        gauge.ClearValue(InstrumentGaugeBase.AnimationEasingProperty);
        Assert.Equal(GaugeAnimationEasing.EaseOut, gauge.AnimationEasing);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReadoutContentSupportsStringsControlsTemplatesAndThemeChanges(bool linear)
    {
        InstrumentGaugeBase gauge = linear ? new LinearGauge() : new RadialGauge();
        gauge.Value = 42;
        var theme = new DialariumTheme();
        var window = CreateWindow(gauge, theme);
        window.Show();
        try
        {
            using var initial = window.CaptureRenderedFrame();
            var peer = ControlAutomationPeer.CreatePeerForElement(gauge)!;
            Assert.False(gauge.HasReadoutContent);
            gauge.ReadoutContent = "Target: 50";
            using var textFrame = window.CaptureRenderedFrame();
            Assert.True(gauge.HasReadoutContent);
            Assert.Contains("Target: 50", peer.GetHelpText(), StringComparison.Ordinal);
            foreach (var palette in Enum.GetValues<DialariumPalette>())
            {
                theme.Palette = palette;
                foreach (var variant in new[] { ThemeVariant.Light, ThemeVariant.Dark })
                {
                    window.RequestedThemeVariant = variant;
                    using var frame = window.CaptureRenderedFrame();
                    var content = Assert.Single(gauge.GetVisualDescendants().OfType<ContentPresenter>(),
                        presenter => presenter.Name == "PART_ReadoutContent");
                    Assert.True(content.IsEffectivelyVisible);
                    Assert.Equal("Target: 50", content.Content);
                    Assert.Contains(content.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "Target: 50");
                }
            }

            var source = new TextSource { Text = "Custom note" };
            gauge.DataContext = source;
            var custom = new TextBlock { FontWeight = FontWeight.Bold };
            custom.Bind(TextBlock.TextProperty, new Binding(nameof(TextSource.Text)));
            gauge.ReadoutContent = custom;
            using var customFrame = window.CaptureRenderedFrame();
            Assert.Contains(custom, gauge.GetVisualDescendants());
            Assert.Equal("Custom note", custom.Text);
            source.Text = "Updated note";
            Assert.Equal("Updated note", custom.Text);
            theme.Palette = DialariumPalette.Modern;
            using var rethemed = window.CaptureRenderedFrame();
            Assert.Contains(custom, gauge.GetVisualDescendants());
            Assert.Equal("Updated note", custom.Text);
            gauge.ReadoutContentTemplate = new FuncDataTemplate<string>((value, _) => new TextBlock { Text = "Styled " + value });
            gauge.ReadoutContent = "details";
            using var templateFrame = window.CaptureRenderedFrame();
            Assert.Contains(gauge.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "Styled details");
            gauge.ShowValue = false;
            using var hidden = window.CaptureRenderedFrame();
            var hiddenContent = Assert.Single(gauge.GetVisualDescendants().OfType<ContentPresenter>(),
                presenter => presenter.Name == "PART_ReadoutContent");
            Assert.False(hiddenContent.IsEffectivelyVisible);
            Assert.Equal(42, gauge.EffectiveValue);
            gauge.ShowValue = true;
            gauge.ReadoutContent = null;
            using var cleared = window.CaptureRenderedFrame();
            Assert.False(gauge.HasReadoutContent);
            Assert.DoesNotContain("details", peer.GetHelpText(), StringComparison.Ordinal);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(GaugeAnimationEasing.Linear)]
    [InlineData(GaugeAnimationEasing.EaseOut)]
    public async Task AnimationMovesThroughRenderedIntermediateFramesAndReachesTheLatestReading(GaugeAnimationEasing easing)
    {
        var gauge = new RadialGauge { Value = 0, IsAnimationEnabled = true, AnimationDuration = TimeSpan.FromSeconds(1), AnimationEasing = easing };
        var window = CreateWindow(gauge);
        window.Show();
        try
        {
            using var initial = window.CaptureRenderedFrame();
            var presenter = Assert.Single(gauge.GetVisualDescendants().OfType<RadialGaugePresenter>());
            var builds = presenter.ScaleBuildCount;
            gauge.Value = 100;
            Assert.Equal(100, gauge.EffectiveValue);
            for (var index = 0; index < 3; index++)
            {
                await Task.Delay(16);
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            }
            using var intermediate = window.CaptureRenderedFrame();
            Assert.InRange(presenter.VisualProgress, 0.001, 0.999);
            gauge.ValueBrush = Brushes.Magenta;
            gauge.NeedleBrush = Brushes.White;
            gauge.TrackBrush = Brushes.Blue;
            gauge.TickBrush = Brushes.White;
            gauge.ShowNeedle = false;
            using var restyled = window.CaptureRenderedFrame();
            Assert.InRange(presenter.VisualProgress, 0.001, 0.999);
            var retargetStart = presenter.VisualProgress;
            gauge.Value = 60;
            for (var index = 0; index < 80; index++)
            {
                await Task.Delay(16);
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
                Assert.InRange(presenter.VisualProgress, Math.Min(retargetStart, 0.6), Math.Max(retargetStart, 0.6));
            }
            using var complete = window.CaptureRenderedFrame();
            Assert.Equal(0.6, presenter.VisualProgress, 6);
            Assert.Equal(builds + 1, presenter.ScaleBuildCount);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task EaseOutMovesFurtherThanLinearAndChangesApplyOnTheNextReading()
    {
        var linear = new RadialGauge { Value = 0, IsAnimationEnabled = true, AnimationDuration = TimeSpan.FromSeconds(1), AnimationEasing = GaugeAnimationEasing.Linear };
        var eased = new RadialGauge { Value = 0, IsAnimationEnabled = true, AnimationDuration = TimeSpan.FromSeconds(1) };
        var window = new Window { Width = 600, Height = 300, Content = new StackPanel { Orientation = Orientation.Horizontal, Children = { linear, eased } } };
        window.Styles.Add(new DialariumTheme());
        window.Show();
        try
        {
            using var initial = window.CaptureRenderedFrame();
            var linearPresenter = Assert.Single(linear.GetVisualDescendants().OfType<RadialGaugePresenter>());
            var easedPresenter = Assert.Single(eased.GetVisualDescendants().OfType<RadialGaugePresenter>());
            linear.Value = 100;
            eased.Value = 100;
            for (var index = 0; index < 8; index++)
            {
                await Task.Delay(16);
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            }

            Assert.InRange(linearPresenter.VisualProgress, 0.001, 0.9);
            Assert.True(easedPresenter.VisualProgress > linearPresenter.VisualProgress + 0.05);
            var linearStart = linearPresenter.VisualProgress;
            var easedStart = easedPresenter.VisualProgress;
            linear.AnimationEasing = GaugeAnimationEasing.EaseOut;
            eased.AnimationEasing = GaugeAnimationEasing.Linear;
            Assert.Equal(linearStart, linearPresenter.VisualProgress);
            Assert.Equal(easedStart, easedPresenter.VisualProgress);
            linear.Value = 0;
            eased.Value = 0;
            Assert.Equal(linearStart, linearPresenter.VisualProgress, 6);
            Assert.Equal(easedStart, easedPresenter.VisualProgress, 6);
            for (var index = 0; index < 8; index++)
            {
                await Task.Delay(16);
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            }

            var easeOutProgress = 1 - linearPresenter.VisualProgress / linearStart;
            var linearProgress = 1 - easedPresenter.VisualProgress / easedStart;
            Assert.True(easeOutProgress > linearProgress + 0.05);
            for (var index = 0; index < 72; index++)
            {
                await Task.Delay(16);
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
                Assert.InRange(linearPresenter.VisualProgress, 0, linearStart);
                Assert.InRange(easedPresenter.VisualProgress, 0, easedStart);
            }

            Assert.Equal(0, linearPresenter.VisualProgress, 6);
            Assert.Equal(0, easedPresenter.VisualProgress, 6);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ConfigurationEditsAreCoalescedAndDynamicStylingDoesNotRebuildTheScale()
    {
        var gauge = new RadialGauge { Value = 50 };
        var window = CreateWindow(gauge);
        window.Show();
        try
        {
            using var initial = window.CaptureRenderedFrame();
            var presenter = Assert.Single(gauge.GetVisualDescendants().OfType<RadialGaugePresenter>());
            var builds = presenter.ScaleBuildCount;
            gauge.StartAngle = 30;
            gauge.SweepAngle = -155;
            gauge.MajorTickCount = 11;
            gauge.MinorTickCount = 2;
            Assert.Equal(builds, presenter.ScaleBuildCount);
            using var configured = window.CaptureRenderedFrame();
            Assert.Equal(builds + 1, presenter.ScaleBuildCount);
            gauge.ValueBrush = Brushes.Magenta;
            gauge.NeedleBrush = Brushes.White;
            gauge.ShowNeedle = false;
            for (var value = 0; value < 100; value++)
            {
                gauge.Value = value;
            }

            using var updated = window.CaptureRenderedFrame();
            Assert.Equal(builds + 1, presenter.ScaleBuildCount);
            Assert.Equal(0.99, presenter.VisualProgress);
            gauge.TrackBrush = Brushes.Blue;
            gauge.TickBrush = Brushes.White;
            using var recolored = window.CaptureRenderedFrame();
            Assert.Equal(builds + 2, presenter.ScaleBuildCount);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(-25, ReadingState.BelowRange, 0, "-25.0")]
    [InlineData(125, ReadingState.AboveRange, 100, "125.0")]
    [InlineData(50, ReadingState.Normal, 50, "50.0")]
    public void RawReadingsRemainDistinctFromTheClampedPointer(double value, ReadingState state, double effective, string text)
    {
        var source = new SampleSource { Value = value };
        var gauge = new RadialGauge { Culture = CultureInfo.InvariantCulture };
        using var binding = gauge.Bind(GaugeBase.ValueProperty, new Binding(nameof(SampleSource.Value)) { Source = source });

        Assert.Equal(value, gauge.Value);
        Assert.Equal(effective, gauge.EffectiveValue);
        Assert.Equal(state, gauge.ReadingState);
        Assert.Equal(text, gauge.FormattedValue);
        Assert.Equal(value, source.Value);
        gauge.Maximum = 10;
        Assert.Equal(value, source.Value);
        source.Value = 5;
        Assert.Equal(5, gauge.Value);
        Assert.Equal(ReadingState.Normal, gauge.ReadingState);
    }

    [AvaloniaFact]
    public void MissingInfiniteAndInvalidBoundsRecoverWithoutAFalseReading()
    {
        var gauge = new RadialGauge { Value = 50 };
        gauge.Maximum = 0;
        Assert.NotNull(gauge.ConfigurationError);
        Assert.Equal(ReadingState.InvalidRange, gauge.ReadingState);
        Assert.Null(gauge.EffectiveValue);
        gauge.Maximum = 100;
        Assert.Null(gauge.ConfigurationError);
        Assert.Equal(50, gauge.EffectiveValue);
        gauge.Value = double.NaN;
        Assert.Equal(ReadingState.Missing, gauge.ReadingState);
        Assert.Equal("--", gauge.FormattedValue);
        Assert.Null(gauge.EffectiveValue);
        foreach (var infinity in new[] { double.PositiveInfinity, double.NegativeInfinity })
        {
            gauge.Value = infinity;
            Assert.Equal(ReadingState.InvalidValue, gauge.ReadingState);
            Assert.Null(gauge.EffectiveValue);
        }

        gauge.Value = 25;
        Assert.Equal(25, gauge.EffectiveValue);
        Assert.Equal(ReadingState.Normal, gauge.ReadingState);
    }

    [AvaloniaFact]
    public void InvalidBoundSourceCannotLeaveAnApparentlyValidOldScale()
    {
        var source = new SampleSource { Value = 100 };
        var gauge = new RadialGauge { Value = 50 };
        using var binding = gauge.Bind(GaugeBase.MaximumProperty, new Binding(nameof(SampleSource.Value)) { Source = source });
        source.Value = double.PositiveInfinity;
        Assert.Equal(gauge.Strings.InvalidScale, gauge.ConfigurationError);
        Assert.Equal(ReadingState.InvalidRange, gauge.ReadingState);
        Assert.Null(gauge.EffectiveValue);
        source.Value = 200;
        Assert.False(DataValidationErrors.GetHasErrors(gauge));
        Assert.Null(gauge.ConfigurationError);
        Assert.Equal(50, gauge.EffectiveValue);
    }

    [AvaloniaFact]
    public void InvalidBoundGeometryAndTickCountsAreGuardedBeforeDrawingOrAllocation()
    {
        var source = new SampleSource { Value = 0 };
        var gauge = new RadialGauge { Value = 50 };
        using var angleBinding = gauge.Bind(RadialGauge.SweepAngleProperty,
            new Binding(nameof(SampleSource.Value)) { Source = source });
        Assert.Equal(gauge.Strings.InvalidConfiguration, gauge.ConfigurationError);
        Assert.Null(gauge.EffectiveValue);
        source.Value = 270;
        Assert.Null(gauge.ConfigurationError);
        var tickSource = new SampleSource { Value = 1000000 };
        using var ticks = gauge.Bind(GaugeBase.MajorTickCountProperty,
            new Binding(nameof(SampleSource.Value)) { Source = tickSource });
        Assert.NotNull(gauge.ConfigurationError);
        Assert.Empty(gauge.TickLabels);
        tickSource.Value = 6;
        Assert.Null(gauge.ConfigurationError);
    }

    [AvaloniaFact]
    public void InvalidConfigurationIsRejectedThroughThePropertySystem()
    {
        var gauge = new RadialGauge();
        Assert.Throws<ArgumentException>(() => gauge.SetValue(GaugeBase.MinimumProperty, double.NaN));
        Assert.Throws<ArgumentException>(() => gauge.SetValue(GaugeBase.MaximumProperty, double.PositiveInfinity));
        Assert.Throws<ArgumentException>(() => gauge.SetValue(GaugeBase.MajorTickCountProperty, 1));
        Assert.Throws<ArgumentException>(() => gauge.SetValue(GaugeBase.MinorTickCountProperty, 11));
        Assert.Throws<ArgumentException>(() => gauge.SetValue(RadialGauge.SweepAngleProperty, 0));
        Assert.Throws<ArgumentException>(() => gauge.SetValue(RadialGauge.SweepAngleProperty, -361));
        Assert.Throws<ArgumentException>(() => gauge.SetValue(RadialGauge.ValueStyleProperty, (RadialGaugeValueStyle)99));
        Assert.Throws<ArgumentException>(() => gauge.SetValue(GaugeBase.AnimationDurationProperty, TimeSpan.FromSeconds(2)));
        Assert.Throws<ArgumentException>(() => gauge.SetValue(RadialGauge.AnimationEasingProperty, (GaugeAnimationEasing)99));
        Assert.Throws<ArgumentException>(() => gauge.SetValue(GaugeBase.QualityProperty, (MeasurementQuality)99));
        Assert.Throws<ArgumentException>(() => gauge.SetValue(RadialGauge.TrackThicknessProperty, -1));
    }

    [AvaloniaFact]
    public void InvalidBoundAnimationEasingIsReportedAndCanRecover()
    {
        var source = new EasingSource { Value = (GaugeAnimationEasing)99 };
        var gauge = new RadialGauge { Value = 50 };
        using var binding = gauge.Bind(RadialGauge.AnimationEasingProperty,
            new Binding(nameof(EasingSource.Value)) { Source = source });
        Assert.NotNull(gauge.ConfigurationError);
        Assert.Null(gauge.EffectiveValue);
        source.Value = GaugeAnimationEasing.EaseOut;
        Assert.Null(gauge.ConfigurationError);
        Assert.Equal(50, gauge.EffectiveValue);
    }

    [AvaloniaFact]
    public void FormatsCulturesAndMessagesAreExplicitAndRecoverable()
    {
        var gauge = new RadialGauge { Value = -1234.125, Culture = CultureInfo.GetCultureInfo("de-DE"), FormatString = "N2" };
        Assert.Equal("-1.234,12", gauge.FormattedValue);
        gauge.Culture = CultureInfo.GetCultureInfo("en-US");
        Assert.Equal("-1,234.12", gauge.FormattedValue);
        foreach (var invalid in new[] { "Q2", "F100000000", "G100", new string('0', 129) })
        {
            gauge.FormatString = invalid;
            Assert.NotNull(gauge.ConfigurationError);
            Assert.Null(gauge.EffectiveValue);
            Assert.Equal(gauge.Strings.InvalidValue, gauge.FormattedValue);
        }

        gauge.FormatString = "F2";
        Assert.Null(gauge.ConfigurationError);
        gauge.Strings = GaugeStrings.Default with { Missing = "[?] Missing sample", MissingValue = "N/A" };
        gauge.Value = double.NaN;
        Assert.Equal("N/A", gauge.FormattedValue);
        Assert.Contains("Missing sample", gauge.StatusText, StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public void ThresholdsUseRawValuesSeverityOrderAndObservableEditsWithoutRetainingOldCollections()
    {
        var normal = new GaugeRange { From = 0, To = 100, Label = "Operating" };
        var warning = new GaugeRange { From = 50, To = 100, Severity = ThresholdSeverity.Warning };
        var critical = new GaugeRange { From = 75, To = 150, Severity = ThresholdSeverity.Critical };
        var ranges = new ObservableCollection<GaugeRange> { normal, warning, critical };
        var gauge = new RadialGauge { Value = 75, Ranges = ranges };
        var window = CreateWindow(gauge);
        window.Show();
        try
        {
            Assert.Same(critical, gauge.ActiveRange);
            Assert.All(gauge.Bands.Where(band => band.From >= 0.75), band => Assert.Same(critical, band.Range));
            gauge.Value = 125;
            Assert.Same(critical, gauge.ActiveRange);
            Assert.Equal(100, gauge.EffectiveValue);
            var laterCritical = new GaugeRange { From = 100, To = 150, Severity = ThresholdSeverity.Critical };
            ranges.Add(laterCritical);
            Assert.Same(laterCritical, gauge.ActiveRange);
            ranges.Remove(laterCritical);
            Assert.Same(critical, gauge.ActiveRange);
            gauge.Value = 100;
            ranges.Remove(critical);
            Assert.Same(warning, gauge.ActiveRange);
            gauge.Value = 50;
            Assert.Same(warning, gauge.ActiveRange);
            warning.From = 55;
            Assert.Same(normal, gauge.ActiveRange);
            warning.To = 40;
            Assert.NotNull(gauge.ConfigurationError);
            Assert.Null(gauge.ActiveRange);
            warning.To = 100;
            Assert.Null(gauge.ConfigurationError);

            gauge.Ranges = new[] { normal };
            warning.To = 0;
            ranges.Clear();
            Assert.Null(gauge.ConfigurationError);
            Assert.Same(normal, gauge.ActiveRange);

            window.Content = null;
            normal.To = 25;
            Assert.Same(normal, gauge.ActiveRange);
            window.Content = gauge;
            window.UpdateLayout();
            Assert.Null(gauge.ActiveRange);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ValueColoringFollowsTheActiveRangeOnlyForUsableReadingsAndSelectedParts()
    {
        var custom = new SolidColorBrush(Colors.Purple);
        var gauge = new RadialGauge
        {
            ValueStyle = RadialGaugeValueStyle.Arc,
            Value = 50,
            Ranges = new[]
            {
                new GaugeRange { From = 0, To = 70 },
                new GaugeRange { From = 70, To = 90, Severity = ThresholdSeverity.Warning },
                new GaugeRange { From = 90, To = 100, Severity = ThresholdSeverity.Critical, Brush = custom },
            },
        };
        var window = CreateWindow(gauge);
        window.Show();
        try
        {
            var readout = Assert.Single(gauge.GetVisualDescendants().OfType<GaugeValuePresenter>());
            Assert.Equal(GaugeValueColoring.None, gauge.ValueColoring);
            Assert.Same(gauge.ValueBrush, gauge.EffectiveValueBrush);
            Assert.Same(gauge.Foreground, gauge.EffectiveReadoutBrush);
            Assert.Same(gauge.Foreground, readout.Foreground);

            gauge.ValueColoring = GaugeValueColoring.All;
            Assert.Same(gauge.NormalRangeBrush, gauge.EffectiveValueBrush);
            Assert.Same(gauge.NormalRangeBrush, readout.Foreground);
            gauge.Value = 80;
            Assert.Same(gauge.WarningRangeBrush, gauge.EffectiveValueBrush);
            gauge.Value = 95;
            Assert.Same(custom, gauge.EffectiveValueBrush);
            Assert.Same(custom, readout.Foreground);

            var replacement = new SolidColorBrush(Colors.Orange);
            gauge.Value = 80;
            gauge.WarningRangeBrush = replacement;
            Assert.Same(replacement, gauge.EffectiveReadoutBrush);

            gauge.ValueColoring = GaugeValueColoring.Arc;
            Assert.Same(replacement, gauge.EffectiveValueBrush);
            Assert.Same(gauge.Foreground, readout.Foreground);
            gauge.ValueColoring = GaugeValueColoring.Readout;
            Assert.Same(gauge.ValueBrush, gauge.EffectiveValueBrush);
            Assert.Same(replacement, readout.Foreground);

            // Unusable or out-of-band readings must not borrow a band's meaning.
            gauge.Quality = MeasurementQuality.Bad;
            Assert.Same(gauge.Foreground, gauge.EffectiveReadoutBrush);
            gauge.Quality = MeasurementQuality.Good;
            gauge.Value = 150;
            Assert.Same(gauge.Foreground, gauge.EffectiveReadoutBrush);
            gauge.Value = double.NaN;
            Assert.Same(gauge.Foreground, gauge.EffectiveReadoutBrush);

            Assert.Throws<ArgumentException>(() => gauge.SetValue(RadialGauge.ValueColoringProperty, (GaugeValueColoring)4));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void BoundariesGapsAndExcessiveRangesDoNotLookNormal()
    {
        var first = new GaugeRange { From = 10, To = 20 };
        var second = new GaugeRange { From = 20, To = 30, Severity = ThresholdSeverity.Warning };
        var gauge = new RadialGauge { Ranges = new[] { first, second }, Value = 20 };
        Assert.Same(second, gauge.ActiveRange);
        gauge.Value = 30;
        Assert.Null(gauge.ActiveRange);
        gauge.Maximum = 30;
        Assert.Same(second, gauge.ActiveRange);
        gauge.Ranges = Enumerable.Repeat(first, 257);
        Assert.NotNull(gauge.ConfigurationError);
        Assert.Null(gauge.ActiveRange);
        gauge.Ranges = null;
        Assert.Null(gauge.ConfigurationError);
    }

    [AvaloniaFact]
    public void AutomationDescribesRawDataAndNeverFabricatesMissingNumericValues()
    {
        var gauge = new RadialGauge { Label = "Pressure", Unit = "bar", Value = 125, Culture = CultureInfo.InvariantCulture };
        var peer = ControlAutomationPeer.CreatePeerForElement(gauge);
        Assert.Equal("Pressure", peer.GetName());
        var text = Assert.IsAssignableFrom<IValueProvider>(peer.GetProvider<IValueProvider>());
        var range = Assert.IsAssignableFrom<IRangeValueProvider>(peer.GetProvider<IRangeValueProvider>());
        Assert.Contains("125.0 bar", text.Value, StringComparison.Ordinal);
        Assert.Contains("Above range", text.Value, StringComparison.Ordinal);
        Assert.Equal(100, range.Value);
        Assert.True(range.IsReadOnly);
        Assert.Throws<InvalidOperationException>(() => range.SetValue(1));
        Assert.Throws<InvalidOperationException>(() => text.SetValue("1"));
        Assert.Empty(peer.GetChildren());
        Assert.False(peer.IsKeyboardFocusable());
        AutomationProperties.SetName(gauge, "Outlet pressure");
        Assert.Equal("Outlet pressure", peer.GetName());
        gauge.Quality = MeasurementQuality.Stale;
        Assert.Contains("Stale", peer.GetHelpText(), StringComparison.Ordinal);
        gauge.Quality = MeasurementQuality.Bad;
        Assert.Null(peer.GetProvider<IRangeValueProvider>());
        Assert.Contains("Bad", text.Value, StringComparison.Ordinal);
        gauge.Value = double.NaN;
        Assert.Null(peer.GetProvider<IRangeValueProvider>());
        Assert.Throws<InvalidOperationException>(() => range.Value);
        Assert.Contains("No sample", text.Value, StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public void ValueUpdatesReuseTheScaleAndAnimationNeverDelaysLogicalState()
    {
        var gauge = new RadialGauge { Value = 0, Culture = CultureInfo.InvariantCulture, IsAnimationEnabled = true };
        var window = CreateWindow(gauge);
        window.Show();
        try
        {
            using var initial = window.CaptureRenderedFrame();
            var presenter = Assert.Single(gauge.GetVisualDescendants().OfType<RadialGaugePresenter>());
            var builds = presenter.ScaleBuildCount;
            Assert.Equal(0, presenter.VisualProgress);
            gauge.Value = 100;
            Assert.Equal(100, gauge.EffectiveValue);
            Assert.Equal("100.0", gauge.FormattedValue);
            Assert.Equal(0, presenter.VisualProgress);
            gauge.Value = 50;
            gauge.ReducedMotion = true;
            Assert.Equal(0.5, presenter.VisualProgress);
            for (var index = 0; index < 100; index++)
            {
                gauge.Value = index;
            }

            using var updated = window.CaptureRenderedFrame();
            Assert.Equal(builds, presenter.ScaleBuildCount);
            Assert.Equal(0.99, presenter.VisualProgress);
            gauge.ReducedMotion = false;
            gauge.Value = 10;
            window.Content = null;
            window.Content = gauge;
            using var reattached = window.CaptureRenderedFrame();
            Assert.Equal(0.1, presenter.VisualProgress);
            gauge.Value = 90;
            gauge.IsAnimationEnabled = false;
            Assert.Equal(0.9, presenter.VisualProgress);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ThemesLocalOverridesQualityAndReplacementTemplatesRemainIndependent()
    {
        var gauge = new RadialGauge { Value = 80, TrackThickness = 7, ValueBrush = Brushes.Magenta };
        var theme = new DialariumTheme();
        var window = CreateWindow(gauge, theme);
        window.Show();
        try
        {
            foreach (var palette in Enum.GetValues<DialariumPalette>())
            {
                theme.Palette = palette;
                foreach (var variant in new[] { ThemeVariant.Light, ThemeVariant.Dark })
                {
                    window.RequestedThemeVariant = variant;
                    using var frame = window.CaptureRenderedFrame();
                    Assert.Equal(7, gauge.TrackThickness);
                    Assert.Same(Brushes.Magenta, gauge.ValueBrush);
                    Assert.Contains(gauge.GetVisualDescendants().OfType<Border>(),
                        border => border.Name == $"PART_{palette}Gauge");
                }
            }

            gauge.IsEnabled = false;
            gauge.Quality = MeasurementQuality.Bad;
            Assert.Contains("Bad", gauge.StatusText, StringComparison.Ordinal);
            Assert.Equal(1, gauge.Opacity);
            var replacement = new ControlTheme { TargetType = typeof(RadialGauge) };
            gauge.Theme = replacement;
            theme.Palette = DialariumPalette.Modern;
            Assert.Same(replacement, gauge.Theme);
        }
        finally
        {
            window.Close();
        }
    }

    internal static Window CreateWindow(GaugeBase gauge, DialariumTheme? theme = null)
    {
        var window = new Window { Width = 360, Height = 360, Content = gauge };
        window.Styles.Add(theme ?? new DialariumTheme());
        return window;
    }

    private sealed class SampleSource : AvaloniaObject
    {
        public static readonly StyledProperty<double> ValueProperty = AvaloniaProperty.Register<SampleSource, double>(nameof(Value));
        public double Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    }

    private sealed class TextSource : AvaloniaObject
    {
        public static readonly StyledProperty<string> TextProperty = AvaloniaProperty.Register<TextSource, string>(nameof(Text), "");
        public string Text { get => GetValue(TextProperty); set => SetValue(TextProperty, value); }
    }

    private sealed class EasingSource : AvaloniaObject
    {
        public static readonly StyledProperty<GaugeAnimationEasing> ValueProperty =
            AvaloniaProperty.Register<EasingSource, GaugeAnimationEasing>(nameof(Value));
        public GaugeAnimationEasing Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    }
}
