using System.Globalization;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Primitives;
using Dialarium.Avalonia.Rendering;
using Dialarium.Avalonia.Tests.Controls;
using Dialarium.Avalonia.Themes;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Tests.Rendering;

public sealed class RadialHaloRenderingTests
{
    [AvaloniaFact]
    public void HaloIsTheDefaultAndStaysNeutralUntilAWarningOrCriticalRange()
    {
        var gauge = CreatePressureGauge(48);
        var window = RadialGaugeTests.CreateWindow(gauge);
        window.Show();
        try
        {
            Assert.Equal(RadialGaugeValueStyle.Halo, gauge.ValueStyle);
            Assert.Same(gauge.NeedleBrush, gauge.EffectiveValueBrush);
            Assert.Same(gauge.Foreground, gauge.EffectiveReadoutBrush);
            Assert.False(gauge.HasAlert);
            var badge = Assert.Single(gauge.GetVisualDescendants().OfType<GaugeAlertBadge>());
            Assert.False(badge.IsVisible);

            gauge.Value = 80;
            Assert.Same(gauge.WarningRangeBrush, gauge.EffectiveValueBrush);
            Assert.Same(gauge.WarningRangeBrush, gauge.EffectiveReadoutBrush);
            Assert.True(gauge.HasAlert);
            Assert.Equal(ThresholdSeverity.Warning, gauge.AlertSeverity);
            Assert.Equal("HIGH", gauge.AlertText);
            using var warning = window.CaptureRenderedFrame();
            Assert.True(badge.IsVisible);
            Assert.True(badge.Bounds.Width > 0);

            // A transparent gauge face must not make the badge text vanish into its own fill.
            gauge.Background = Brushes.Transparent;
            gauge.Foreground = gauge.WarningRangeBrush;
            using var transparent = window.CaptureRenderedFrame();
            var ink = Assert.IsAssignableFrom<ISolidColorBrush>(badge.ResolveInk()).Color;
            Assert.Equal(255, ink.A);
            Assert.NotEqual(Assert.IsAssignableFrom<ISolidColorBrush>(gauge.WarningRangeBrush).Color, ink);
            gauge.ClearValue(RadialGauge.BackgroundProperty);
            gauge.ClearValue(RadialGauge.ForegroundProperty);

            gauge.Value = 95;
            Assert.Equal(ThresholdSeverity.Critical, gauge.AlertSeverity);
            Assert.Equal("CRITICAL", gauge.AlertText);
            Assert.Same(gauge.CriticalRangeBrush, gauge.EffectiveValueBrush);

            // Unusable data never borrows an alarm's meaning.
            gauge.Quality = MeasurementQuality.Bad;
            Assert.False(gauge.HasAlert);
            Assert.Same(gauge.NeedleBrush, gauge.EffectiveValueBrush);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void RateTrailAndPredictionFollowTimestampedSamples()
    {
        var clock = new ManualClock();
        var gauge = CreatePressureGauge(double.NaN);
        gauge.TimeProvider = clock;
        var window = RadialGaugeTests.CreateWindow(gauge);
        window.Show();
        try
        {
            Assert.Null(gauge.RatePerSecond);
            Assert.False(gauge.HasTrend);
            for (var index = 0; index <= 40; index++)
            {
                // 2 units per second at 10 Hz.
                gauge.Value = 50 + (index * 0.2);
                clock.Advance(TimeSpan.FromMilliseconds(100));
            }

            Assert.Equal(2, gauge.RatePerSecond!.Value, 6);
            Assert.Equal(58 + 20, gauge.PredictedValue!.Value, 6);
            Assert.Equal("▲ +2.0/s", gauge.TrendText);
            Assert.True(gauge.HasTrend);

            using var frame = window.CaptureRenderedFrame();
            var presenter = Assert.Single(gauge.GetVisualDescendants().OfType<RadialGaugePresenter>());
            // Only four seconds of samples exist, so the five-second trail starts at the first one.
            Assert.Equal(0.5, presenter.Insight.TrailStart!.Value, 6);
            Assert.Equal(0.78, presenter.Insight.PredictionProgress!.Value, 6);

            gauge.ShowTrail = false;
            gauge.ShowPrediction = false;
            Assert.False(gauge.HasPrediction);
            Assert.Equal(string.Empty, gauge.PredictionText);
            using var hidden = window.CaptureRenderedFrame();
            Assert.Null(presenter.Insight.TrailStart);
            Assert.Null(presenter.Insight.PredictionProgress);

            gauge.ClearHistory();
            Assert.Null(gauge.RatePerSecond);
            Assert.Null(gauge.PredictedValue);

            // A burst of edits a few milliseconds apart is a step change, not a rate.
            for (var index = 0; index < 5; index++)
            {
                gauge.Value = 10 + (index * 10);
                clock.Advance(TimeSpan.FromMilliseconds(5));
            }

            Assert.Null(gauge.RatePerSecond);
            Assert.False(gauge.HasTrend);

            // Changing the scale discards samples drawn against the old one.
            clock.Advance(TimeSpan.FromSeconds(1));
            gauge.Value = 60;
            gauge.Maximum = 200;
            Assert.Equal(0, gauge.History.Count);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void SetpointAlignmentPutsTheSetpointAtTwelveAndReportsDeviation()
    {
        var gauge = new RadialGauge
        {
            Minimum = 0,
            Maximum = 200,
            Setpoint = 150,
            SetpointTolerance = 5,
            Value = 162,
            Unit = "°C",
            Culture = CultureInfo.InvariantCulture,
        };
        var window = RadialGaugeTests.CreateWindow(gauge);
        window.Show();
        try
        {
            Assert.True(gauge.HasSetpoint);
            Assert.Equal("+12.0 °C vs SP 150", gauge.DeviationText);
            Assert.Equal(225, gauge.EffectiveStartAngle);
            gauge.IsSetpointAligned = true;
            var setpointAngle = gauge.EffectiveStartAngle + (gauge.SweepAngle * 0.75);
            Assert.Equal(0, setpointAngle, 6);

            gauge.Setpoint = double.NaN;
            Assert.False(gauge.HasSetpoint);
            Assert.Equal(string.Empty, gauge.DeviationText);
            Assert.Equal(225, gauge.EffectiveStartAngle);
            Assert.Throws<ArgumentException>(() => gauge.SetValue(RadialGauge.SetpointToleranceProperty, -1.0));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void HistoryBuildsADwellRibbonExtremesAndASparklineInTheGap()
    {
        var clock = new ManualClock();
        var gauge = CreatePressureGauge(double.NaN);
        gauge.TimeProvider = clock;
        gauge.ShowHistory = true;
        var window = RadialGaugeTests.CreateWindow(gauge);
        window.Show();
        try
        {
            Feed(gauge, clock, 40, 60, 600);
            using var frame = window.CaptureRenderedFrame();
            var presenter = Assert.Single(gauge.GetVisualDescendants().OfType<RadialGaugePresenter>());
            Assert.True(presenter.Insight.SparklineBounds.Height > 0);
            Assert.True(presenter.Insight.Dwell.Sum() > 0);
            Assert.True(presenter.Insight.Dwell.Take(DwellBin(39)).Sum() == 0);
            var extremes = gauge.History.Extremes(gauge.HistoryDuration)!.Value;
            Assert.InRange(extremes.Minimum, 39, 61);
            Assert.InRange(extremes.Maximum, 39, 61);

            // The readout moves up so it never covers the sparkline.
            var readout = Assert.Single(gauge.GetVisualDescendants().OfType<GaugeValuePresenter>());
            var readoutBottom = readout.TranslatePoint(new Point(0, readout.Bounds.Height), presenter)!.Value.Y;
            Assert.True(readoutBottom <= presenter.Insight.SparklineBounds.Top + 1);

            // Full circles have no gap, so no sparkline.
            gauge.SweepAngle = 360;
            using var full = window.CaptureRenderedFrame();
            Assert.Equal(0, presenter.Insight.SparklineBounds.Height);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void HistoryIsBoundedAndSurvivesABackwardClockStep()
    {
        var clock = new ManualClock();
        var gauge = new RadialGauge { TimeProvider = clock, ShowHistory = true, HistoryDuration = TimeSpan.FromHours(1) };
        for (var index = 0; index < ReadingHistory.Capacity + 50; index++)
        {
            gauge.Value = index % 100;
            clock.Advance(TimeSpan.FromMilliseconds(10));
        }

        Assert.Equal(ReadingHistory.Capacity, gauge.History.Count);
        clock.Advance(TimeSpan.FromSeconds(-30));
        gauge.Value = 1;
        Assert.Equal(1, gauge.History.Count);
        Assert.Throws<ArgumentNullException>(() => gauge.TimeProvider = null!);
    }

    [AvaloniaTheory]
    [InlineData(DialariumPalette.Modern, false)]
    [InlineData(DialariumPalette.Modern, true)]
    [InlineData(DialariumPalette.Industrial, true)]
    [InlineData(DialariumPalette.Classic, false)]
    [InlineData(DialariumPalette.Night, true)]
    public void ReviewFramesShowEveryHaloState(DialariumPalette palette, bool dark)
    {
        var states = new (string Name, double From, double To, Action<RadialGauge>? Setup)[]
        {
            ("normal", 47.6, 48, null),
            ("rising-warning", 66, 74.2, null),
            ("critical", 88, 93.5, null),
            ("deviation", 54, 67, gauge =>
            {
                gauge.Setpoint = 55;
                gauge.SetpointTolerance = 5;
                gauge.IsSetpointAligned = true;
            }),
            ("chrono", 70, 76, gauge => gauge.ShowHistory = true),
        };

        foreach (var (name, from, to, setup) in states)
        {
            var clock = new ManualClock();
            var gauge = CreatePressureGauge(double.NaN);
            gauge.TimeProvider = clock;
            setup?.Invoke(gauge);
            var window = RadialGaugeTests.CreateWindow(gauge, new DialariumTheme { Palette = palette });
            window.RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
            window.Show();
            try
            {
                if (gauge.ShowHistory)
                {
                    Feed(gauge, clock, 52, 70, 500);
                }

                Feed(gauge, clock, from, to, 50);
                using var frame = window.CaptureRenderedFrame();
                Assert.NotNull(frame);
                Save(frame, $"halo-{palette}-{(dark ? "dark" : "light")}-{name}".ToLowerInvariant());
            }
            finally
            {
                window.Close();
            }
        }
    }

    [AvaloniaFact]
    public void ReviewFrameShowsAnAlignedBankWithOneDeviation()
    {
        var panel = new global::Avalonia.Controls.Primitives.UniformGrid { Columns = 4, Rows = 2 };
        var setpoints = new[] { 50.0, 30, 80, 65, 40, 70, 20, 55 };
        var values = new[] { 52.0, 31, 78, 64, 40, 88, 21, 55 };
        for (var index = 0; index < setpoints.Length; index++)
        {
            panel.Children.Add(new RadialGauge
            {
                Label = $"Loop {index + 1}",
                Setpoint = setpoints[index],
                SetpointTolerance = 4,
                IsSetpointAligned = true,
                Value = values[index],
                ShowTickLabels = false,
                FormatString = "F0",
                Culture = CultureInfo.InvariantCulture,
                Ranges = new[]
                {
                    new GaugeRange { From = setpoints[index] - 10, To = setpoints[index] + 10 },
                    new GaugeRange { From = setpoints[index] + 10, To = 100, Severity = ThresholdSeverity.Warning },
                },
            });
        }

        var window = new global::Avalonia.Controls.Window { Width = 880, Height = 460, Content = panel };
        window.Styles.Add(new DialariumTheme());
        window.RequestedThemeVariant = ThemeVariant.Dark;
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            Save(frame, "halo-modern-dark-bank");
        }
        finally
        {
            window.Close();
        }
    }

    private static RadialGauge CreatePressureGauge(double value) => new()
    {
        Label = "Line pressure",
        Unit = "bar",
        Value = value,
        Culture = CultureInfo.InvariantCulture,
        Ranges = new[]
        {
            new GaugeRange { From = 0, To = 70, Label = "Operating" },
            new GaugeRange { From = 70, To = 90, Severity = ThresholdSeverity.Warning, Label = "High" },
            new GaugeRange { From = 90, To = 100, Severity = ThresholdSeverity.Critical },
        },
    };

    private static void Feed(RadialGauge gauge, ManualClock clock, double from, double to, int samples)
    {
        var random = new Random(7);
        for (var index = 0; index < samples; index++)
        {
            var t = (double)index / Math.Max(1, samples - 1);
            gauge.Value = from + ((to - from) * t) + ((index == samples - 1 ? 0 : 1) * (random.NextDouble() - 0.5) * 0.6);
            clock.Advance(TimeSpan.FromMilliseconds(100));
        }
    }

    private static int DwellBin(double value) => (int)(value / 100 * RadialInsightLayer.DwellBins);

    private static void Save(WriteableBitmap bitmap, string name)
    {
        var directory = Environment.GetEnvironmentVariable("DIALARIUM_SCREENSHOTS");
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
            bitmap.Save(Path.Combine(directory, name + ".png"), PngBitmapEncoderOptions.Default);
        }
    }

    internal sealed class ManualClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public void Advance(TimeSpan delta) => _now += delta;

        public override DateTimeOffset GetUtcNow() => _now;
    }
}
