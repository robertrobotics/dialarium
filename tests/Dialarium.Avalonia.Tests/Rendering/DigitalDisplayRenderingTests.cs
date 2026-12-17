using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Primitives;
using Dialarium.Avalonia.Tests.Controls;
using Dialarium.Avalonia.Themes;
using Dialarium.Measurements;
using static Dialarium.Avalonia.Tests.Rendering.RadialHaloRenderingTests;

namespace Dialarium.Avalonia.Tests.Rendering;

public sealed class DigitalDisplayRenderingTests
{
    [AvaloniaTheory]
    [InlineData(DialariumPalette.Modern, "Dark")]
    [InlineData(DialariumPalette.Modern, "Light")]
    [InlineData(DialariumPalette.Industrial, "Light")]
    [InlineData(DialariumPalette.Industrial, "Dark")]
    [InlineData(DialariumPalette.Classic, "Light")]
    [InlineData(DialariumPalette.Night, "Dark")]
    public void EveryCompositionAndStateRendersInEveryPaletteAndVariant(DialariumPalette palette, string variant)
    {
        // Each display replays a deterministic signal at 5 Hz on its own clock, so its sparkline and trend are reproducible.
        var displays = new List<DigitalDisplay>();
        DigitalDisplay Make(string label, string unit, Action<DigitalDisplay> setup, Func<int, double> signal, int samples = 300)
        {
            var clock = new ManualClock();
            var display = new DigitalDisplay { Label = label, Unit = unit, TimeProvider = clock, Width = 300 };
            setup(display);
            for (var index = 0; index < samples; index++)
            {
                display.Value = signal(index);
                clock.Advance(TimeSpan.FromMilliseconds(200));
            }

            displays.Add(display);
            return display;
        }

        var coolant = Make("Coolant temperature", "°C", d =>
        {
            d.FormatString = "F1";
            d.Ranges = [new GaugeRange { From = 105, To = 115, Severity = ThresholdSeverity.Warning, Label = "Hot" },
                        new GaugeRange { From = 115, To = 140, Severity = ThresholdSeverity.Critical, Label = "Overheat" }];
        }, i => 88 + (i * 0.06) + (Math.Sin(i / 6.0) * 0.8));
        var speed = Make("Speed over ground", "kn", d =>
        {
            d.FormatString = "F1";
            d.Setpoint = 14;
            d.SetpointTolerance = 0.5;
        }, i => 13.2 + (Math.Sin(i / 25.0) * 0.6) + (i * 0.002));
        var pressure = Make("Line pressure", "bar", d =>
        {
            d.FormatString = "F2";
            d.ShowScale = true;
            d.Minimum = 0;
            d.Maximum = 16;
            d.Setpoint = 9;
            d.Ranges = [new GaugeRange { From = 12, To = 14, Severity = ThresholdSeverity.Warning, Label = "High" },
                        new GaugeRange { From = 14, To = 16, Severity = ThresholdSeverity.Critical, Label = "Limit" }];
        }, i => 9 + (i * 0.012) + (Math.Sin(i / 9.0) * 0.15));
        var stale = Make("Fuel flow", "L/h", d => { d.FormatString = "F1"; }, i => 42 + Math.Sin(i / 12.0) * 3);
        stale.Quality = MeasurementQuality.Stale;
        var bad = Make("Shaft torque", "kN·m", d => { d.FormatString = "F1"; }, i => 310 + Math.Sin(i / 12.0) * 10);
        bad.Quality = MeasurementQuality.Bad;
        var readout = Make("Engine speed", "rpm", d => { d.FormatString = "F0"; d.DisplayStyle = DigitalDisplayStyle.Readout; }, i => 3900 + i * 0.6);
        var readoutScale = Make("Battery", "%", d =>
        {
            d.FormatString = "F0"; d.DisplayStyle = DigitalDisplayStyle.Readout; d.ShowScale = true;
            d.Ranges = [new GaugeRange { From = 0, To = 15, Severity = ThresholdSeverity.Warning, Label = "Low" }];
        }, i => 66);
        var compacts = new[]
        {
            Make("Cyl 1 exhaust", "°C", d => { d.DisplayStyle = DigitalDisplayStyle.Compact; d.FormatString = "F0"; }, i => 412 + Math.Sin(i / 7.0) * 6),
            Make("Cyl 2 exhaust", "°C", d =>
            {
                d.DisplayStyle = DigitalDisplayStyle.Compact; d.FormatString = "F0";
                d.Ranges = [new GaugeRange { From = 450, To = 480, Severity = ThresholdSeverity.Warning, Label = "High" }];
            }, i => 420 + i * 0.12),
            Make("Cyl 3 exhaust", "°C", d => { d.DisplayStyle = DigitalDisplayStyle.Compact; d.FormatString = "F0"; }, i => 409 + Math.Sin(i / 5.0) * 4),
            Make("Turbo speed", "rpm", d => { d.DisplayStyle = DigitalDisplayStyle.Compact; d.FormatString = "N0"; }, i => 28400 + Math.Sin(i / 9.0) * 300),
        };
        compacts[2].Quality = MeasurementQuality.Uncertain;
        var missing = Make("Wind speed", "kn", d => { d.DisplayStyle = DigitalDisplayStyle.Compact; }, i => double.NaN, 1);
        var overflow = Make("Particle count", "1/m³", d => { d.FormatString = "N0"; d.OverflowBehavior = DigitalDisplayOverflow.Scientific; d.Width = 260; }, i => 123456789012 + i, 3);

        var column1 = new StackPanel { Spacing = 12, Children = { coolant, speed, pressure } };
        var column2 = new StackPanel { Spacing = 12, Children = { stale, bad, overflow } };
        var compactList = new StackPanel { Spacing = 6, Width = 380 };
        foreach (var row in compacts)
        {
            row.Width = double.NaN;
            compactList.Children.Add(row);
        }

        missing.Width = double.NaN;
        compactList.Children.Add(missing);
        var column3 = new StackPanel { Spacing = 18, Children = { compactList, readout, readoutScale } };
        readout.Width = double.NaN;
        readoutScale.Width = 220;
        var root = new StackPanel { Orientation = global::Avalonia.Layout.Orientation.Horizontal, Spacing = 16, Margin = new Thickness(16), Children = { column1, column2, column3 } };
        var window = new Window
        {
            Width = 1100,
            Height = 760,
            Content = root,
            RequestedThemeVariant = variant == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light,
        };
        window.Styles.Add(new DialariumTheme { Palette = palette });
        window.Bind(Window.BackgroundProperty, window.GetResourceObservable("Dialarium.Surface.Canvas"));
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            Save(frame!, $"digital-showcase-{palette}-{variant}".ToLowerInvariant());
            Assert.All(displays, display =>
            {
                Assert.Null(display.ConfigurationError);
                Assert.True(display.Bounds.Width > 0 && display.Bounds.Height > 0);
                Assert.NotNull(DigitalDisplayTests.Part<GaugeValuePresenter>(display, "PART_DisplayValue"));
            });
            Assert.True(coolant.HasAlert);
            Assert.Equal("STALE", stale.QualityText);
            Assert.Same(TextDecorations.Strikethrough, DigitalDisplayTests.Part<GaugeValuePresenter>(bad, "PART_DisplayValue").TextDecorations);
            Assert.Equal("--", missing.FormattedValue);
            Assert.Equal(ReadingState.Normal, readout.ReadingState);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void SparklineReducesAFullBufferToAFewVerticesPerPixelWithoutLosingASpike()
    {
        var clock = new ManualClock();
        var display = new DigitalDisplay { Label = "Vibration", Unit = "mm/s", TimeProvider = clock, HistoryDuration = TimeSpan.FromMinutes(10) };
        var window = RadialGaugeTests.CreateWindow(display);
        window.Show();
        try
        {
            for (var index = 0; index < 4096; index++)
            {
                display.Value = index == 2000 ? 40 : 4 + Math.Sin(index / 30.0);
                clock.Advance(TimeSpan.FromMilliseconds(100));
            }

            using var frame = window.CaptureRenderedFrame();
            var presenter = DigitalDisplayTests.Part<DigitalDisplayPresenter>(display, "PART_DisplayContext");
            var plot = presenter.SparklineBounds;
            Assert.True(plot.Width > 100);
            Assert.InRange(presenter.TraceVertexCount, (int)(plot.Width / 2), (int)(plot.Width * 4) + 4);
            // The spike survives reduction, so the labelled maximum is the spike's value.
            Assert.Equal(2, presenter.LabelCount);
            Assert.Equal(40, display.History.Extremes(display.HistoryDuration)!.Value.Maximum);
            // The newest sample sits at "now", with the prediction gutter to its right.
            Assert.Equal(presenter.NowX!.Value, presenter.LatestPoint!.Value.X, 3);
            Assert.InRange(plot.Right - presenter.NowX.Value, 20, 50);
            Save(frame!, "digital-sparkline-full-buffer");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void PredictionContinuesTheTraceAndLimitsAndSetpointFrameIt()
    {
        var clock = new ManualClock();
        var display = new DigitalDisplay
        {
            Label = "Coolant",
            Unit = "°C",
            TimeProvider = clock,
            Setpoint = 90,
            Ranges = [new GaugeRange { From = 100, To = 130, Severity = ThresholdSeverity.Warning }],
        };
        var window = RadialGaugeTests.CreateWindow(display);
        window.Show();
        try
        {
            DigitalDisplayTests.Feed(display, clock, index => 90 + (index * 0.1), 80);
            using var rising = window.CaptureRenderedFrame();
            var presenter = DigitalDisplayTests.Part<DigitalDisplayPresenter>(display, "PART_DisplayContext");
            Assert.True(display.HasPrediction);
            var latest = presenter.LatestPoint!.Value;
            var predicted = presenter.PredictionPoint!.Value;
            Assert.True(predicted.X > latest.X);
            Assert.Equal(presenter.NowX!.Value, latest.X, 3);
            // Rising readings are drawn upward, and the prediction keeps climbing.
            Assert.True(predicted.Y < latest.Y);
            Assert.True(presenter.SparklineBounds.Contains(predicted));
            Assert.Equal(1, presenter.LimitCount);

            display.Quality = MeasurementQuality.Stale;
            using var stale = window.CaptureRenderedFrame();
            Assert.Null(presenter.PredictionPoint);
            Assert.NotNull(presenter.LatestPoint);

            display.ShowHistory = false;
            using var hidden = window.CaptureRenderedFrame();
            Assert.Equal(0, presenter.DesiredSize.Height);
            Assert.Equal(default, presenter.SparklineBounds);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void AFastProjectionIsClippedSoItCannotFlattenTheTrace()
    {
        var clock = new ManualClock();
        var display = new DigitalDisplay { Label = "Coolant", Unit = "°C", TimeProvider = clock, Setpoint = 5000 };
        var window = RadialGaugeTests.CreateWindow(display);
        window.Show();
        try
        {
            DigitalDisplayTests.Feed(display, clock, index => 120 - (index * 0.5), 60);
            using var frame = window.CaptureRenderedFrame();
            var presenter = DigitalDisplayTests.Part<DigitalDisplayPresenter>(display, "PART_DisplayContext");
            Assert.True(display.HasPrediction);
            Assert.Equal(40.5, display.PredictedValue!.Value, 6);
            Assert.True(presenter.PredictionIsClipped);
            var plot = presenter.SparklineBounds;
            // The trace keeps at least a third of the height although the projection and the setpoint lie far off.
            Assert.True(presenter.LatestPoint!.Value.Y - plot.Y > plot.Height / 3);
            Assert.True(presenter.PredictionPoint!.Value.Y <= plot.Bottom);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ScaleStripMarksPositionSetpointAndOutOfRangeReadings()
    {
        var display = new DigitalDisplay
        {
            Label = "Line pressure",
            Unit = "bar",
            ShowScale = true,
            ShowHistory = false,
            Minimum = 0,
            Maximum = 16,
            Setpoint = 9,
            Value = 4,
            Ranges = [new GaugeRange { From = 14, To = 16, Severity = ThresholdSeverity.Critical }],
        };
        var window = RadialGaugeTests.CreateWindow(display);
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            var presenter = DigitalDisplayTests.Part<DigitalDisplayPresenter>(display, "PART_DisplayContext");
            var strip = presenter.StripBounds;
            Assert.True(strip.Width > 100);
            Assert.Equal(strip.X + (strip.Width * 0.25), presenter.MarkerX!.Value, 3);
            Assert.False(presenter.MarkerIsHollow);

            display.Value = 30;
            using var above = window.CaptureRenderedFrame();
            Assert.Equal(strip.Right, presenter.MarkerX!.Value, 3);
            Assert.True(presenter.MarkerIsHollow);

            display.Quality = MeasurementQuality.Bad;
            using var bad = window.CaptureRenderedFrame();
            Assert.Null(presenter.MarkerX);

            display.ShowScale = false;
            using var hidden = window.CaptureRenderedFrame();
            Assert.Equal(default, presenter.StripBounds);
        }
        finally
        {
            window.Close();
        }
    }

    internal static void Save(WriteableBitmap bitmap, string name)
    {
        var directory = Environment.GetEnvironmentVariable("DIALARIUM_SCREENSHOTS");
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
            bitmap.Save(Path.Combine(directory, name + ".png"), PngBitmapEncoderOptions.Default);
        }
    }
}
