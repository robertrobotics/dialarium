using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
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
using static Dialarium.Avalonia.Tests.Rendering.RadialHaloRenderingTests;

namespace Dialarium.Avalonia.Tests.Rendering;

public sealed class LinearRailRenderingTests
{
    [AvaloniaFact]
    public void RailIsTheDefaultAndStaysNeutralUntilAWarningOrCriticalRange()
    {
        var gauge = CreatePressureGauge(48);
        var window = RadialGaugeTests.CreateWindow(gauge);
        window.Show();
        try
        {
            Assert.Equal(LinearGaugeValueStyle.Rail, gauge.ValueStyle);
            Assert.Same(gauge.NeedleBrush, gauge.EffectiveValueBrush);
            Assert.Same(gauge.Foreground, gauge.EffectiveReadoutBrush);
            using var normal = window.CaptureRenderedFrame();
            var presenter = Presenter(gauge);
            var badge = Assert.Single(gauge.GetVisualDescendants().OfType<GaugeAlertBadge>(), candidate => candidate.Name == "PART_LinearAlert");
            Assert.False(badge.IsVisible);
            // Rail draws no bar without an origin or setpoint: the pointer alone carries the reading.
            Assert.Equal(default, presenter.FillBounds);
            Assert.False(presenter.Insight.DrewAlarmGlow);
            var scaleTop = presenter.TranslatePoint(default, window)!.Value;

            gauge.Value = 80;
            Assert.Same(gauge.WarningRangeBrush, gauge.EffectiveValueBrush);
            Assert.Same(gauge.WarningRangeBrush, gauge.EffectiveReadoutBrush);
            Assert.Equal("HIGH", gauge.AlertText);
            using var warning = window.CaptureRenderedFrame();
            Assert.True(badge.IsVisible);
            Assert.True(presenter.Insight.DrewAlarmGlow);
            // An alarm must not move the scale under the operator's eyes.
            Assert.Equal(scaleTop, presenter.TranslatePoint(default, window)!.Value);
            // The badge must not push the label off the gauge's centre line.
            var label = Assert.Single(gauge.GetVisualDescendants().OfType<TextBlock>(), text => text.Name == "PART_LinearLabel");
            var labelCenter = label.TranslatePoint(new Point(label.Bounds.Width / 2, 0), gauge)!.Value.X;
            Assert.Equal(gauge.Bounds.Width / 2, labelCenter, 1);

            gauge.Value = 95;
            Assert.Equal(ThresholdSeverity.Critical, gauge.AlertSeverity);
            Assert.Same(gauge.CriticalRangeBrush, gauge.EffectiveValueBrush);

            gauge.Quality = MeasurementQuality.Bad;
            Assert.False(gauge.HasAlert);
            Assert.Same(gauge.NeedleBrush, gauge.EffectiveValueBrush);
            using var bad = window.CaptureRenderedFrame();
            Assert.False(presenter.Insight.DrewAlarmGlow);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void TrailAndGhostPredictionFollowTimestampedSamplesInBothOrientations()
    {
        foreach (var orientation in new[] { Orientation.Horizontal, Orientation.Vertical })
        {
            var clock = new ManualClock();
            var gauge = CreatePressureGauge(double.NaN);
            gauge.Orientation = orientation;
            gauge.TimeProvider = clock;
            var window = RadialGaugeTests.CreateWindow(gauge);
            window.Show();
            try
            {
                for (var index = 0; index <= 40; index++)
                {
                    gauge.Value = 50 + (index * 0.2);
                    clock.Advance(TimeSpan.FromMilliseconds(100));
                }

                Assert.Equal(2, gauge.RatePerSecond!.Value, 6);
                Assert.Equal("→ 78.0 in 10 s", gauge.PredictionText);
                using var frame = window.CaptureRenderedFrame();
                var presenter = Presenter(gauge);
                Assert.Equal(0.5, presenter.Insight.TrailStart!.Value, 6);
                Assert.Equal(0.78, presenter.Insight.PredictionProgress!.Value, 6);

                gauge.ShowTrail = false;
                gauge.ShowPrediction = false;
                using var hidden = window.CaptureRenderedFrame();
                Assert.Null(presenter.Insight.TrailStart);
                Assert.Null(presenter.Insight.PredictionProgress);
                Assert.False(gauge.HasPrediction);
            }
            finally
            {
                window.Close();
            }
        }
    }

    [AvaloniaFact]
    public void OriginAndSetpointGrowSignedBars()
    {
        var gauge = new LinearGauge
        {
            Minimum = -100,
            Maximum = 100,
            Origin = 0,
            Value = 40,
            Label = "Bow thruster",
            Unit = "%",
            Culture = CultureInfo.InvariantCulture,
        };
        var window = RadialGaugeTests.CreateWindow(gauge);
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            var presenter = Presenter(gauge);
            var axis = LinearGeometry.Layout(gauge, presenter.Bounds.Size);
            var fill = presenter.FillBounds;
            Assert.Equal(axis.PointAt(0.5).X, fill.Left, 6);
            Assert.Equal(axis.PointAt(0.7).X, fill.Right, 6);

            gauge.Value = -60;
            using var negative = window.CaptureRenderedFrame();
            Assert.Equal(axis.PointAt(0.2).X, presenter.FillBounds.Left, 6);
            Assert.Equal(axis.PointAt(0.5).X, presenter.FillBounds.Right, 6);

            // An origin outside the scale is clamped for drawing; the raw property is untouched.
            gauge.Origin = 500;
            Assert.Equal(500, gauge.Origin);
            Assert.Equal(1, gauge.BarOrigin);

            // Without an origin, Rail draws the error from the setpoint.
            gauge.Origin = double.NaN;
            gauge.Setpoint = 20;
            Assert.Equal(0.6, gauge.BarOrigin!.Value, 6);
            Assert.Equal("-80.0 % vs SP 20", gauge.DeviationText);

            gauge.ValueStyle = LinearGaugeValueStyle.Bar;
            gauge.Setpoint = double.NaN;
            Assert.Equal(0, gauge.BarOrigin);

            gauge.MovementMode = LinearGaugeMovementMode.MovingScale;
            Assert.Null(gauge.BarOrigin);

            Assert.Throws<ArgumentException>(() => gauge.SetValue(LinearGauge.OriginProperty, double.PositiveInfinity));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void SetpointAlignmentCentersTheSetpointAndShortensTheFarSide()
    {
        var gauge = CreatePressureGauge(67);
        gauge.Setpoint = 25;
        gauge.SetpointTolerance = 5;
        gauge.IsSetpointAligned = true;
        var window = RadialGaugeTests.CreateWindow(gauge);
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            var presenter = Presenter(gauge);
            var aligned = LinearGeometry.Layout(gauge, presenter.Bounds.Size);
            gauge.IsSetpointAligned = false;
            var plain = LinearGeometry.Layout(gauge, presenter.Bounds.Size);
            gauge.IsSetpointAligned = true;

            // The setpoint lands on the middle of the full track; the longer side fills its half.
            Assert.Equal(plain.PointAt(0.5).X, aligned.PointAt(0.25).X, 6);
            Assert.Equal(plain.PointAt(1).X, aligned.PointAt(1).X, 6);
            Assert.True(aligned.PointAt(0).X > plain.PointAt(0).X);
            Assert.Equal(0.25, gauge.BarOrigin!.Value, 6);
            Assert.Equal("+42.0 bar vs SP 25", gauge.DeviationText);

            // A setpoint outside the scale cannot be centered, so the scale stays as it is.
            gauge.Setpoint = 150;
            Assert.Equal(plain, LinearGeometry.Layout(gauge, presenter.Bounds.Size));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void MovingScaleDrawsATrendVectorAndWrapsCyclicPredictions()
    {
        var clock = new ManualClock();
        var gauge = new LinearGauge
        {
            MovementMode = LinearGaugeMovementMode.MovingScale,
            IsCyclic = true,
            Maximum = 360,
            TimeProvider = clock,
            Culture = CultureInfo.InvariantCulture,
            FormatString = "F0",
        };
        var window = RadialGaugeTests.CreateWindow(gauge);
        window.Show();
        try
        {
            // Turning right through north at 3 degrees per second.
            for (var index = 0; index <= 30; index++)
            {
                gauge.Value = 350 + (index * 0.3);
                clock.Advance(TimeSpan.FromMilliseconds(100));
            }

            Assert.Equal(3, gauge.RatePerSecond!.Value, 6);
            Assert.Equal(29, gauge.PredictedValue!.Value - 360, 6);
            Assert.Equal("→ 29 in 10 s", gauge.PredictionText);
            using var frame = window.CaptureRenderedFrame();
            var presenter = Presenter(gauge);
            // The prediction is unwrapped next to the current heading, so the vector runs the short way across north.
            var current = gauge.EffectiveValue!.Value / 360;
            Assert.Equal(current + (30.0 / 360), presenter.Insight.PredictionProgress!.Value, 6);

            // A heading source reports wrapped values. Crossing north must not flip the rate or the vector.
            for (var index = 31; index <= 70; index++)
            {
                gauge.Value = (350 + (index * 0.3)) % 360;
                clock.Advance(TimeSpan.FromMilliseconds(100));
                Assert.Equal(3, gauge.RatePerSecond!.Value, 6);
                using var crossing = window.CaptureRenderedFrame();
                var heading = presenter.Insight.PredictionProgress!.Value - (gauge.EffectiveValue!.Value / 360);
                Assert.Equal(30.0 / 360, heading - Math.Round(heading), 6);
            }

            // A fast turn covers more than half the dial in the horizon. The vector must stay ahead, capped inside
            // the visible half-turn, rather than wrapping round to point backwards.
            var turn = gauge.EffectiveValue!.Value;
            for (var index = 0; index < 40; index++)
            {
                turn = (turn + 4) % 360;
                gauge.Value = turn;
                clock.Advance(TimeSpan.FromMilliseconds(100));
                using var fast = window.CaptureRenderedFrame();
                if (gauge.RatePerSecond is > 30)
                {
                    var ahead = presenter.Insight.PredictionProgress!.Value - (gauge.EffectiveValue!.Value / 360);
                    Assert.Equal(0.46, ahead, 6);
                }
            }

            Assert.Equal(40, gauge.RatePerSecond!.Value, 6);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void HistoryAddsExtremesAndATrendPlotBesideTheTrack()
    {
        var clock = new ManualClock();
        var gauge = CreatePressureGauge(double.NaN);
        gauge.TimeProvider = clock;
        gauge.ShowHistory = true;
        var window = RadialGaugeTests.CreateWindow(gauge);
        window.Show();
        try
        {
            for (var index = 0; index < 300; index++)
            {
                gauge.Value = (index < 200 ? 50 : 75) + (index % 2 * 0.1);
                clock.Advance(TimeSpan.FromMilliseconds(100));
            }

            using var frame = window.CaptureRenderedFrame();
            var presenter = Presenter(gauge);
            var insight = presenter.Insight;
            Assert.True(insight.Dwell[DwellBin(50)] > insight.Dwell[DwellBin(75)]);
            Assert.True(insight.Dwell[DwellBin(75)] > 0);
            var sparkline = insight.SparklineBounds;
            Assert.True(sparkline.Height > 12);
            var axis = LinearGeometry.Layout(gauge, presenter.Bounds.Size);
            // The trend plot spans the track and sits on the pointer side.
            Assert.Equal(axis.PointAt(0).X, sparkline.Left, 6);
            Assert.Equal(axis.PointAt(1).X, sparkline.Right, 6);
            Assert.True(sparkline.Bottom < axis.Start.Y);

            gauge.MovementMode = LinearGaugeMovementMode.MovingScale;
            using var tape = window.CaptureRenderedFrame();
            Assert.Equal(default, presenter.Insight.SparklineBounds);
            Assert.True(presenter.Insight.Dwell[DwellBin(75)] > 0);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void InsightPropertiesAreSharedWithTheRadialGauge()
    {
        Assert.Same(RadialGauge.SetpointProperty, LinearGauge.SetpointProperty);
        Assert.Same(RadialGauge.ShowHistoryProperty, LinearGauge.ShowHistoryProperty);
        Assert.Same(RadialGauge.PredictionTextProperty, LinearGauge.PredictionTextProperty);
        Assert.Equal(typeof(InstrumentGaugeBase), LinearGauge.ShowTrailProperty.OwnerType);
    }

    [AvaloniaTheory]
    [InlineData(DialariumPalette.Modern, true)]
    [InlineData(DialariumPalette.Modern, false)]
    [InlineData(DialariumPalette.Industrial, true)]
    [InlineData(DialariumPalette.Classic, false)]
    [InlineData(DialariumPalette.Night, true)]
    public void ReviewFramesShowEveryRailState(DialariumPalette palette, bool dark)
    {
        var states = new (string Name, double From, double To, Orientation Orientation, Action<LinearGauge>? Setup)[]
        {
            ("normal", 47.6, 48, Orientation.Horizontal, null),
            ("rising-warning", 66, 74.2, Orientation.Horizontal, null),
            ("critical", 88, 93.5, Orientation.Horizontal, null),
            ("vertical-warning", 66, 74.2, Orientation.Vertical, null),
            ("deviation", 54, 67, Orientation.Horizontal, gauge =>
            {
                gauge.Setpoint = 55;
                gauge.SetpointTolerance = 5;
                gauge.IsSetpointAligned = true;
            }),
            ("history", 70, 76, Orientation.Horizontal, gauge => gauge.ShowHistory = true),
            ("vertical-history", 70, 76, Orientation.Vertical, gauge => gauge.ShowHistory = true),
            ("tape", 66, 74.2, Orientation.Vertical, gauge =>
            {
                gauge.MovementMode = LinearGaugeMovementMode.MovingScale;
                gauge.Setpoint = 70;
            }),
            ("bar", 66, 74.2, Orientation.Horizontal, gauge => gauge.ValueStyle = LinearGaugeValueStyle.Bar),
        };

        foreach (var (name, from, to, orientation, setup) in states)
        {
            var clock = new ManualClock();
            var gauge = CreatePressureGauge(double.NaN);
            gauge.TimeProvider = clock;
            gauge.Orientation = orientation;
            setup?.Invoke(gauge);
            var window = RadialGaugeTests.CreateWindow(gauge, new DialariumTheme { Palette = palette });
            window.RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
            window.Width = orientation == Orientation.Horizontal ? 380 : 220;
            window.Height = orientation == Orientation.Horizontal ? (gauge.ShowHistory ? 300 : 250) : 420;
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
                Save(frame, $"rail-{palette}-{(dark ? "dark" : "light")}-{name}".ToLowerInvariant());
            }
            finally
            {
                window.Close();
            }
        }
    }

    [AvaloniaFact]
    public void ReviewFrameShowsBanksAndSignedBars()
    {
        var tanks = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        var levels = new[] { 52.0, 48, 55, 50, 83, 47, 53, 49 };
        for (var index = 0; index < levels.Length; index++)
        {
            tanks.Children.Add(new LinearGauge
            {
                Orientation = Orientation.Vertical,
                Label = $"T{index + 1}",
                Value = levels[index],
                FormatString = "F0",
                ShowTickLabels = false,
                Width = 92,
                Height = 300,
                Culture = CultureInfo.InvariantCulture,
                Ranges = new[]
                {
                    new GaugeRange { From = 40, To = 60 },
                    new GaugeRange { From = 80, To = 92, Severity = ThresholdSeverity.Warning, Label = "High" },
                    new GaugeRange { From = 92, To = 100, Severity = ThresholdSeverity.Critical },
                },
            });
        }

        var signed = new StackPanel { Spacing = 8, Width = 380 };
        signed.Children.Add(new LinearGauge
        {
            Label = "Bow thruster",
            Unit = "% stbd",
            Minimum = -100,
            Maximum = 100,
            Origin = 0,
            Setpoint = 50,
            SetpointTolerance = 5,
            Value = 42,
            FormatString = "+0;-0;0",
            Culture = CultureInfo.InvariantCulture,
        });
        signed.Children.Add(new LinearGauge
        {
            Label = "Power",
            Unit = "kW",
            Minimum = -100,
            Maximum = 250,
            MajorTickCount = 8,
            Origin = 0,
            Value = -38,
            FormatString = "F0",
            Culture = CultureInfo.InvariantCulture,
            Ranges = new[]
            {
                new GaugeRange { From = -100, To = -60, Severity = ThresholdSeverity.Warning, Label = "Regen limit" },
                new GaugeRange { From = 200, To = 250, Severity = ThresholdSeverity.Warning, Label = "Power limit" },
            },
        });

        var root = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16, Margin = new Thickness(12) };
        root.Children.Add(tanks);
        root.Children.Add(signed);
        var window = new Window { Width = 1220, Height = 340, Content = root };
        window.Styles.Add(new DialariumTheme());
        window.RequestedThemeVariant = ThemeVariant.Dark;
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            Save(frame, "rail-modern-dark-banks");
        }
        finally
        {
            window.Close();
        }
    }

    private static LinearGaugePresenter Presenter(LinearGauge gauge) =>
        Assert.Single(gauge.GetVisualDescendants().OfType<LinearGaugePresenter>());

    private static LinearGauge CreatePressureGauge(double value) => new()
    {
        Label = "Line pressure",
        Unit = "bar",
        Value = value,
        Culture = CultureInfo.InvariantCulture,
        Ranges = new[]
        {
            new GaugeRange { From = 35, To = 65, Label = "Operating" },
            new GaugeRange { From = 70, To = 90, Severity = ThresholdSeverity.Warning, Label = "High" },
            new GaugeRange { From = 90, To = 100, Severity = ThresholdSeverity.Critical, Label = "Limit" },
        },
    };

    private static void Feed(LinearGauge gauge, ManualClock clock, double from, double to, int samples)
    {
        var random = new Random(7);
        for (var index = 0; index < samples; index++)
        {
            var t = (double)index / Math.Max(1, samples - 1);
            gauge.Value = from + ((to - from) * t) + ((index == samples - 1 ? 0 : 1) * (random.NextDouble() - 0.5) * 0.6);
            clock.Advance(TimeSpan.FromMilliseconds(100));
        }
    }

    private static int DwellBin(double value) => (int)(value / 100 * LinearInsightLayer.DwellBins);

    private static void Save(WriteableBitmap bitmap, string name)
    {
        var directory = Environment.GetEnvironmentVariable("DIALARIUM_SCREENSHOTS");
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
            bitmap.Save(Path.Combine(directory, name + ".png"), PngBitmapEncoderOptions.Default);
        }
    }
}
