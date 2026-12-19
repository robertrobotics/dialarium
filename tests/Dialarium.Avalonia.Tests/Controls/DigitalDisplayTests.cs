using System.Globalization;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Primitives;
using Dialarium.Avalonia.Themes;
using Dialarium.Measurements;
using static Dialarium.Avalonia.Tests.Rendering.RadialHaloRenderingTests;

namespace Dialarium.Avalonia.Tests.Controls;

public sealed class DigitalDisplayTests
{
    [AvaloniaFact]
    public void DefaultsDescribeAScalelessPanelThatRecordsHistory()
    {
        var display = new DigitalDisplay();
        Assert.Equal(DigitalDisplayStyle.Panel, display.DisplayStyle);
        Assert.Equal(DigitalDisplayOverflow.Indicator, display.OverflowBehavior);
        Assert.False(display.ShowScale);
        Assert.True(display.ShowQuality);
        Assert.True(display.ShowHistory);
        Assert.False(new LinearGauge().ShowHistory);
        Assert.Equal("0.###E+0", display.ScientificFormat);
        Assert.Contains(":panel", display.Classes);
        Assert.DoesNotContain(":scale", display.Classes);
        Assert.Equal(ReadingState.Missing, display.ReadingState);
        Assert.Equal("--", display.FormattedValue);
        Assert.Equal(string.Empty, display.QualityText);
        Assert.Equal(string.Empty, display.ScientificValue);
    }

    [AvaloniaFact]
    public void WithoutAScaleReadingsAreNeverOutOfRangeOrClamped()
    {
        var hot = new GaugeRange { From = 105, To = 115, Severity = ThresholdSeverity.Warning, Label = "Hot" };
        var display = new DigitalDisplay { FormatString = "F1", Ranges = [hot] };
        display.Value = 4321.26;
        Assert.Equal(ReadingState.Normal, display.ReadingState);
        Assert.Equal(4321.26, display.EffectiveValue);
        Assert.Equal(4321.26, display.Value);
        Assert.Equal("4321.3", display.FormattedValue.Replace(CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator, ".", StringComparison.Ordinal));
        Assert.Empty(display.Bands);
        Assert.Empty(display.TickLabels);
        Assert.DoesNotContain("range", display.StatusText, StringComparison.OrdinalIgnoreCase);

        display.Value = -50;
        Assert.Equal(ReadingState.Normal, display.ReadingState);
        Assert.Equal(-50, display.EffectiveValue);

        display.Value = 110;
        Assert.Same(hot, display.ActiveRange);
        Assert.True(display.HasAlert);
        Assert.Equal("HOT", display.AlertText);
        Assert.Contains("Hot", display.RangeDescription, StringComparison.Ordinal);

        // A range ending at the unused Maximum must not become inclusive there.
        display.Ranges = [new GaugeRange { From = 0, To = 100, Severity = ThresholdSeverity.Warning }];
        display.Value = 100;
        Assert.Null(display.ActiveRange);
    }

    [AvaloniaFact]
    public void BoundsAreIgnoredUntilTheScaleIsShown()
    {
        var display = new DigitalDisplay { Minimum = 50, Maximum = 10, Value = 3 };
        Assert.Null(display.ConfigurationError);
        Assert.Equal(ReadingState.Normal, display.ReadingState);

        display.ShowScale = true;
        Assert.Equal(GaugeStrings.Default.InvalidScale, display.ConfigurationError);
        Assert.Equal(ReadingState.InvalidRange, display.ReadingState);
        Assert.Contains(":scale", display.Classes);

        display.Minimum = 0;
        display.Maximum = 16;
        display.Value = 20;
        Assert.Null(display.ConfigurationError);
        Assert.Equal(ReadingState.AboveRange, display.ReadingState);
        Assert.Equal(16, display.EffectiveValue);
        Assert.Equal(20, display.Value);
        Assert.Contains(GaugeStrings.Default.AboveRange, display.StatusText, StringComparison.Ordinal);
        Assert.Equal(6, display.TickLabels.Length);

        display.ShowScale = false;
        Assert.Equal(ReadingState.Normal, display.ReadingState);
        Assert.Equal(20, display.EffectiveValue);
    }

    [AvaloniaFact]
    public void AutomationReadsTextWithoutAScaleAndARangeWithOne()
    {
        var display = new DigitalDisplay { Label = "Coolant", Unit = "°C", Value = 92.5, FormatString = "F1" };
        var window = RadialGaugeTests.CreateWindow(display);
        window.Show();
        try
        {
            var peer = ControlAutomationPeer.CreatePeerForElement(display);
            Assert.Equal(AutomationControlType.Text, peer.GetAutomationControlType());
            Assert.Null(peer.GetProvider<IRangeValueProvider>());
            var value = Assert.IsAssignableFrom<IValueProvider>(peer.GetProvider<IValueProvider>());
            Assert.True(value.IsReadOnly);
            Assert.StartsWith(display.FormattedValue + " °C", value.Value, StringComparison.Ordinal);
            Assert.Equal("Coolant", peer.GetName());

            display.Quality = MeasurementQuality.Stale;
            Assert.Contains(GaugeStrings.Default.Stale, peer.GetItemStatus(), StringComparison.Ordinal);

            display.ShowScale = true;
            Assert.Equal(AutomationControlType.ProgressBar, peer.GetAutomationControlType());
            var range = Assert.IsAssignableFrom<IRangeValueProvider>(peer.GetProvider<IRangeValueProvider>());
            Assert.Equal(92.5, range.Value);
            Assert.Throws<InvalidOperationException>(() => value.SetValue("1"));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void QualityIsMarkedBesideTheNumberInLocalizedWords()
    {
        var display = new DigitalDisplay { Value = 12 };
        foreach (var (quality, word) in new[]
                 {
                     (MeasurementQuality.Uncertain, "UNCERTAIN"), (MeasurementQuality.Stale, "STALE"), (MeasurementQuality.Bad, "BAD"),
                 })
        {
            display.Quality = quality;
            Assert.Equal(word, display.QualityText);
            Assert.True(display.HasQualityMarker);
            Assert.Contains(":quality-marker", display.Classes);
        }

        display.Strings = GaugeStrings.Default with { BadBadge = "Defekt" };
        Assert.Equal("DEFEKT", display.QualityText);
        display.ShowQuality = false;
        Assert.Equal(string.Empty, display.QualityText);
        Assert.False(display.HasQualityMarker);
        // The status line still reports quality when the marker is hidden.
        Assert.Contains(GaugeStrings.Default.Bad, display.StatusText, StringComparison.Ordinal);
        display.ShowQuality = true;
        display.Quality = MeasurementQuality.Good;
        Assert.False(display.HasQualityMarker);
        Assert.DoesNotContain(":quality-marker", display.Classes);
    }

    [AvaloniaFact]
    public void ScientificFallbackFollowsTheRawReadingAndValidatesItsFormat()
    {
        var display = new DigitalDisplay { Culture = CultureInfo.InvariantCulture, Value = 123456789012 };
        Assert.Equal(string.Empty, display.ScientificValue);
        display.OverflowBehavior = DigitalDisplayOverflow.Scientific;
        Assert.Equal("1.235E+11", display.ScientificValue);
        display.Value = 0.000012345;
        Assert.Equal("1.235E-5", display.ScientificValue);
        display.Value = double.NaN;
        Assert.Equal(string.Empty, display.ScientificValue);
        display.Value = 5;
        display.ScientificFormat = "E200";
        Assert.NotNull(display.ConfigurationError);
        Assert.Equal(string.Empty, display.ScientificValue);
        display.ScientificFormat = "E2";
        Assert.Null(display.ConfigurationError);
        Assert.Equal("5.00E+000", display.ScientificValue);
    }

    [AvaloniaTheory]
    [InlineData(DigitalDisplayOverflow.Scientific, "1.235E+11")]
    [InlineData(DigitalDisplayOverflow.Indicator, "Overflow")]
    public void ANumberThatCannotFitFallsBackWithoutTruncatingDigits(DigitalDisplayOverflow behavior, string shown)
    {
        var display = new DigitalDisplay
        {
            DisplayStyle = DigitalDisplayStyle.Compact,
            Culture = CultureInfo.InvariantCulture,
            FormatString = "N0",
            OverflowBehavior = behavior,
            Label = "Particles",
            Value = 123456789012,
            ShowHistory = false,
        };
        var window = new Window { Width = 150, Height = 80, Content = display };
        window.Styles.Add(new DialariumTheme());
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            var value = Part<GaugeValuePresenter>(display, "PART_DisplayValue");
            Assert.True(value.IsOverflowing);
            Assert.Equal(shown, value.Text);
            Assert.True(value.FontSize >= value.MinimumFontSize);
            // The complete number stays available to the tooltip and assistive technology.
            Assert.Equal("123,456,789,012", display.FormattedValue);
            Assert.StartsWith("123,456,789,012", ControlAutomationPeer.CreatePeerForElement(display).GetProvider<IValueProvider>()!.Value,
                StringComparison.Ordinal);

            window.Width = 600;
            using var wide = window.CaptureRenderedFrame();
            Assert.False(value.IsOverflowing);
            Assert.Equal("123,456,789,012", value.Text);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("F1", 0.1)]
    [InlineData("F0", 1)]
    [InlineData("N2", 0.01)]
    [InlineData("P1", 0.001)]
    [InlineData("0.###", 0.001)]
    public void DisplayResolutionIsTheSmallestStepTheFormatShows(string format, double expected)
    {
        var display = new DigitalDisplay { FormatString = format, Culture = CultureInfo.InvariantCulture };
        Assert.Equal(expected, display.DisplayResolution, 12);
    }

    [AvaloniaFact]
    public void TrendAndPredictionAreJudgedAgainstTheDisplayedResolution()
    {
        var clock = new ManualClock();
        var display = new DigitalDisplay { FormatString = "F1", Culture = CultureInfo.InvariantCulture, TimeProvider = clock };
        // 0.005 units per second takes twenty seconds to move the last digit: steady, and nothing to predict.
        Feed(display, clock, index => 3000 + (index * 0.0005), 40);
        Assert.StartsWith(GaugeStrings.Default.TrendSteady, display.TrendText, StringComparison.Ordinal);
        Assert.False(display.HasPrediction);

        display.ClearHistory();
        // Far above the unused 0-100 bounds, a ramp still predicts.
        Feed(display, clock, index => 3000 + (index * 0.5), 40);
        Assert.StartsWith(GaugeStrings.Default.TrendRising, display.TrendText, StringComparison.Ordinal);
        Assert.Equal(5, display.RatePerSecond!.Value, 6);
        Assert.Equal("→ 3069.5 in 10 s", display.PredictionText);

        display.Quality = MeasurementQuality.Stale;
        Assert.False(display.HasPrediction);
        Assert.Null(display.PredictedValue);
        display.Quality = MeasurementQuality.Good;
        Assert.True(display.HasPrediction);
    }

    [AvaloniaFact]
    public void NumberStaysNeutralUntilAnAlarmUnlessValueColoringAsksForEveryRange()
    {
        var normal = new GaugeRange { From = 0, To = 80, Severity = ThresholdSeverity.Normal };
        var warning = new GaugeRange { From = 80, To = 90, Severity = ThresholdSeverity.Warning };
        var display = new DigitalDisplay { Ranges = [normal, warning], Value = 50 };
        var window = RadialGaugeTests.CreateWindow(display);
        window.Show();
        try
        {
            Assert.Same(display.Foreground, display.EffectiveReadoutBrush);
            display.Value = 85;
            Assert.Same(display.WarningRangeBrush, display.EffectiveReadoutBrush);
            display.Quality = MeasurementQuality.Bad;
            Assert.Same(display.Foreground, display.EffectiveReadoutBrush);
            Assert.False(display.HasAlert);
            display.Quality = MeasurementQuality.Good;

            display.ValueColoring = GaugeValueColoring.Readout;
            display.Value = 50;
            Assert.Same(display.NormalRangeBrush, display.EffectiveReadoutBrush);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void InvalidEnumsAndFormatsAreRejectedVisibly()
    {
        var display = new DigitalDisplay();
        Assert.Throws<ArgumentException>(() => display.DisplayStyle = (DigitalDisplayStyle)42);
        Assert.Throws<ArgumentException>(() => display.OverflowBehavior = (DigitalDisplayOverflow)42);
        display.FormatString = "F200";
        Assert.Equal(GaugeStrings.Default.InvalidFormat, display.ConfigurationError);
        display.FormatString = "F1";
        Assert.Null(display.ConfigurationError);
        display.Value = double.PositiveInfinity;
        Assert.Equal(ReadingState.InvalidValue, display.ReadingState);
        Assert.Equal(GaugeStrings.Default.InvalidValue, display.FormattedValue);
    }

    [AvaloniaTheory]
    [InlineData(DigitalDisplayStyle.Panel)]
    [InlineData(DigitalDisplayStyle.Readout)]
    [InlineData(DigitalDisplayStyle.Compact)]
    public void EveryCompositionSharesPartNamesAndAlignsTheUnitOnTheNumbersBaseline(DigitalDisplayStyle style)
    {
        var display = new DigitalDisplay { DisplayStyle = style, Label = "Speed", Unit = "kn", Value = 13.5 };
        var window = RadialGaugeTests.CreateWindow(display);
        window.Width = 420;
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            Assert.Contains(":" + style.ToString().ToLowerInvariant(), display.Classes);
            var value = Part<GaugeValuePresenter>(display, "PART_DisplayValue");
            var unit = Part<TextBlock>(display, "PART_DisplayUnit");
            Assert.NotNull(Part<DigitalDisplayPresenter>(display, "PART_DisplayContext"));
            Assert.Contains(FontFeatures(value), feature => feature.Tag == "tnum" && feature.Value == 1);
            var valueBaseline = value.TranslatePoint(new(0, value.Padding.Top + value.TextLayout.Baseline), display)!.Value.Y;
            var unitBaseline = unit.TranslatePoint(new(0, unit.Padding.Top + unit.TextLayout.Baseline), display)!.Value.Y;
            Assert.Equal(valueBaseline, unitBaseline, 0.5);
            Assert.True(unit.Bounds.Width > 0);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void BadReadingsAreStruckThroughAndAlarmsRingThePanel()
    {
        var display = new DigitalDisplay
        {
            Label = "Torque",
            Value = 95,
            Ranges = [new GaugeRange { From = 90, To = 100, Severity = ThresholdSeverity.Critical, Label = "Limit" }],
        };
        var window = RadialGaugeTests.CreateWindow(display);
        window.Show();
        try
        {
            using var alarm = window.CaptureRenderedFrame();
            var ring = Part<Border>(display, "PART_DisplayAlarmRing");
            Assert.True(ring.IsVisible);
            Assert.Same(display.CriticalRangeBrush, ring.BorderBrush);
            Assert.True(Part<GaugeAlertBadge>(display, "PART_DisplayAlert").IsVisible);
            var value = Part<GaugeValuePresenter>(display, "PART_DisplayValue");
            Assert.Null(value.TextDecorations);

            display.Quality = MeasurementQuality.Bad;
            using var bad = window.CaptureRenderedFrame();
            Assert.False(ring.IsVisible);
            Assert.Same(TextDecorations.Strikethrough, value.TextDecorations);
            Assert.True(value.Opacity < 1);
            Assert.True(Part<Border>(display, "PART_DisplayQuality").IsVisible);

            display.Quality = MeasurementQuality.Good;
            display.IsEnabled = false;
            using var disabled = window.CaptureRenderedFrame();
            // Disabling the control is UI state; it must not erase an active alarm.
            Assert.True(ring.IsVisible);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void CompactRowsShowTheStatusInTheirTooltipAndPreferTheAlertOverTheQualityMarker()
    {
        var display = new DigitalDisplay
        {
            DisplayStyle = DigitalDisplayStyle.Compact,
            Label = "Cyl 2 exhaust",
            Unit = "°C",
            Value = 465,
            Quality = MeasurementQuality.Uncertain,
            Ranges = [new GaugeRange { From = 450, To = 480, Severity = ThresholdSeverity.Warning, Label = "High" }],
        };
        var window = RadialGaugeTests.CreateWindow(display);
        window.Width = 420;
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            Assert.Equal(display.StatusText, ToolTip.GetTip(display));
            Assert.True(Part<GaugeAlertBadge>(display, "PART_DisplayAlert").IsVisible);
            Assert.False(Part<Border>(display, "PART_DisplayQuality").IsVisible);
            display.Value = 420;
            Assert.True(Part<Border>(display, "PART_DisplayQuality").IsVisible);
            Assert.Equal(display.StatusText, ToolTip.GetTip(display));
        }
        finally
        {
            window.Close();
        }
    }

    internal static void Feed(DigitalDisplay display, ManualClock clock, Func<int, double> signal, int samples)
    {
        for (var index = 0; index < samples; index++)
        {
            display.Value = signal(index);
            clock.Advance(TimeSpan.FromMilliseconds(100));
        }
    }

    internal static T Part<T>(Control owner, string name) where T : Control =>
        Assert.Single(owner.GetVisualDescendants().OfType<T>(), candidate => candidate.Name == name);

    private static FontFeatureCollection FontFeatures(TextBlock text) => text.FontFeatures ?? [];
}
