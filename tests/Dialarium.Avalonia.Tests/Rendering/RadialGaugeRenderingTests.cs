using System.Globalization;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Primitives;
using Dialarium.Avalonia.Rendering;
using Dialarium.Avalonia.Tests.Controls;
using Dialarium.Avalonia.Themes;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Tests.Rendering;

public sealed class RadialGaugeRenderingTests
{
    [AvaloniaFact]
    public async Task SectorFollowsAnimatedProgressWithoutRebuildingTheScale()
    {
        var gauge = new RadialGauge
        {
            ValueStyle = RadialGaugeValueStyle.Sector,
            StartAngle = 0,
            SweepAngle = 270,
            Value = 0,
            ShowNeedle = false,
            ShowValue = false,
            ShowTickLabels = false,
            MajorTickLength = 0,
            MinorTickLength = 0,
            TrackThickness = 2,
            ValueBrush = Brushes.Magenta,
            IsAnimationEnabled = true,
            // The headless animation clock follows wall time: stop ticking as soon as the linear animation
            // has visibly started, which leaves ~0.8 s of slack before it could finish on a slow runner.
            AnimationDuration = TimeSpan.FromSeconds(1),
            AnimationEasing = GaugeAnimationEasing.Linear,
        };
        var window = RadialGaugeTests.CreateWindow(gauge);
        window.Show();
        try
        {
            using var initial = window.CaptureRenderedFrame();
            var presenter = Assert.Single(gauge.GetVisualDescendants().OfType<RadialGaugePresenter>());
            var builds = presenter.ScaleBuildCount;
            gauge.Value = 100;
            var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(10);
            while (presenter.VisualProgress < 0.1 && DateTime.UtcNow < deadline)
            {
                await Task.Delay(16);
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            }

            using var intermediate = window.CaptureRenderedFrame();
            Assert.NotNull(intermediate);
            Assert.InRange(presenter.VisualProgress, 0.1, 0.9);
            var (center, radius) = RadialScaleLayer.Layout(presenter.Bounds.Size, gauge.TrackThickness);
            var filled = presenter.TranslatePoint(RadialGeometry.PointAt(center, (radius - 1) * 0.8,
                270 * presenter.VisualProgress / 2), window)!.Value;
            var unfilled = presenter.TranslatePoint(RadialGeometry.PointAt(center, (radius - 1) * 0.8,
                270 * (presenter.VisualProgress + (1 - presenter.VisualProgress) / 2)), window)!.Value;
            Assert.Equal(Colors.Magenta, Pixel(intermediate, filled));
            Assert.NotEqual(Colors.Magenta, Pixel(intermediate, unfilled));
            Assert.NotEqual(Colors.Magenta, Pixel(intermediate, presenter.TranslatePoint(center, window)!.Value));
            Assert.Equal(builds, presenter.ScaleBuildCount);
            gauge.ReducedMotion = true;
            using var snapped = window.CaptureRenderedFrame();
            Assert.Equal(1, presenter.VisualProgress);
            Assert.Equal(Colors.Magenta, Pixel(snapped!, unfilled));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void SectorIsBehindScaleTicks()
    {
        var gauge = new RadialGauge
        {
            ValueStyle = RadialGaugeValueStyle.Sector,
            StartAngle = 0,
            SweepAngle = 180,
            Value = 100,
            MajorTickCount = 3,
            MinorTickCount = 0,
            ShowNeedle = false,
            ShowValue = false,
            TrackThickness = 2,
            RangeThickness = 3,
            MajorTickLength = 12,
            TickThickness = 3,
            TickBrush = Brushes.White,
            ValueBrush = Brushes.Magenta,
        };
        var window = RadialGaugeTests.CreateWindow(gauge);
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            var presenter = Assert.Single(gauge.GetVisualDescendants().OfType<RadialGaugePresenter>());
            var (center, radius) = RadialScaleLayer.Layout(presenter.Bounds.Size, gauge.TrackThickness);
            var tickRadius = radius - gauge.TrackThickness / 2 - gauge.RangeThickness - 8;
            var point = presenter.TranslatePoint(RadialGeometry.PointAt(center, tickRadius - 6, 90), window)!.Value;
            Assert.Equal(Colors.White, Pixel(frame!, point));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(270)]
    [InlineData(-270)]
    [InlineData(360)]
    [InlineData(-360)]
    public void SectorFillsOnlyTheMeasuredPartAndDisappearsForUnusableData(double sweep)
    {
        var gauge = new RadialGauge
        {
            ValueStyle = RadialGaugeValueStyle.Sector,
            StartAngle = 0,
            SweepAngle = sweep,
            Value = 0,
            ShowNeedle = false,
            ShowValue = false,
            ShowTickLabels = false,
            MajorTickLength = 0,
            MinorTickLength = 0,
            TrackThickness = 2,
            ValueBrush = Brushes.Magenta,
        };
        var window = RadialGaugeTests.CreateWindow(gauge);
        window.Show();
        try
        {
            var presenter = Assert.Single(gauge.GetVisualDescendants().OfType<RadialGaugePresenter>());
            Color SectorAt(double fraction)
            {
                using var frame = window.CaptureRenderedFrame();
                Assert.NotNull(frame);
                var (center, radius) = RadialScaleLayer.Layout(presenter.Bounds.Size, gauge.TrackThickness);
                var point = presenter.TranslatePoint(RadialGeometry.PointAt(center, (radius - 1) * 0.8, sweep * fraction), window)!.Value;
                return Pixel(frame, point);
            }

            Assert.NotEqual(Colors.Magenta, SectorAt(0.25));
            gauge.Value = 50;
            Assert.Equal(Colors.Magenta, SectorAt(0.25));
            Assert.NotEqual(Colors.Magenta, SectorAt(0.75));
            gauge.Value = 100;
            Assert.Equal(Colors.Magenta, SectorAt(0.75));
            gauge.ValueStyle = RadialGaugeValueStyle.Arc;
            Assert.NotEqual(Colors.Magenta, SectorAt(0.25));
            gauge.ValueStyle = RadialGaugeValueStyle.Sector;
            Assert.Equal(Colors.Magenta, SectorAt(0.25));
            gauge.Quality = MeasurementQuality.Bad;
            Assert.NotEqual(Colors.Magenta, SectorAt(0.25));
            gauge.Quality = MeasurementQuality.Good;
            gauge.Value = double.NaN;
            Assert.NotEqual(Colors.Magenta, SectorAt(0.25));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(DialariumPalette.Modern)]
    [InlineData(DialariumPalette.Industrial)]
    [InlineData(DialariumPalette.Classic)]
    public void LiveSweepEditsRenderTheCorrectFilledArcTrackAndGapInBothDirections(DialariumPalette palette)
    {
        var gauge = new RadialGauge
        {
            ValueStyle = RadialGaugeValueStyle.Arc,
            Value = 50,
            ShowNeedle = false,
            ValueBrush = Brushes.Magenta,
            TrackBrush = Brushes.Blue,
            TrackThickness = 6,
        };
        var window = RadialGaugeTests.CreateWindow(gauge, new DialariumTheme { Palette = palette });
        window.Show();
        try
        {
            foreach (var start in new[] { 0.0, 225 })
            {
                foreach (var sweep in new[] { -360.0, -330, -155.5, -30, 30, 155.5, 330, 360 })
                {
                    gauge.StartAngle = start;
                    gauge.SweepAngle = sweep;
                    using var frame = window.CaptureRenderedFrame();
                    Assert.NotNull(frame);
                    var presenter = Assert.Single(gauge.GetVisualDescendants().OfType<RadialGaugePresenter>());
                    var (center, radius) = RadialScaleLayer.Layout(presenter.Bounds.Size, gauge.TrackThickness);
                    var filled = presenter.TranslatePoint(RadialGeometry.PointAt(center, radius, start + sweep * 0.25), window)!.Value;
                    var unfilled = presenter.TranslatePoint(RadialGeometry.PointAt(center, radius, start + sweep * 0.75), window)!.Value;
                    Assert.Equal(Colors.Magenta, Pixel(frame, filled));
                    Assert.Equal(Colors.Blue, Pixel(frame, unfilled));
                    if (Math.Abs(sweep) < 360)
                    {
                        var gap = presenter.TranslatePoint(RadialGeometry.PointAt(center, radius,
                            start + sweep + Math.Sign(sweep) * (360 - Math.Abs(sweep)) * 0.5), window)!.Value;
                        var color = Pixel(frame, gap);
                        Assert.NotEqual(Colors.Magenta, color);
                        Assert.NotEqual(Colors.Blue, color);
                    }
                }
            }
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(DialariumPalette.Modern)]
    [InlineData(DialariumPalette.Industrial)]
    [InlineData(DialariumPalette.Classic)]
    public void NeedleHasConstantVisibleLengthAtEveryAngleWithCenterReadout(DialariumPalette palette)
    {
        var gauge = new RadialGauge
        {
            ValueStyle = RadialGaugeValueStyle.Arc,
            StartAngle = 0,
            SweepAngle = 360,
            Value = 0,
            NeedleBrush = Brushes.Magenta,
            NeedleThickness = 3,
            Culture = CultureInfo.InvariantCulture,
        };
        var window = RadialGaugeTests.CreateWindow(gauge, new DialariumTheme { Palette = palette });
        window.Show();
        try
        {
            foreach (var size in new[] { new Size(160, 160), new Size(240, 240), new Size(360, 360), new Size(420, 300) })
            {
                window.Width = size.Width;
                window.Height = size.Height;
                double? expectedLength = null;
                foreach (var angle in new[] { 0, 45, 90, 135, 180, 225, 270, 315 })
                {
                    gauge.Value = angle / 3.6;
                    using var frame = window.CaptureRenderedFrame();
                    Assert.NotNull(frame);
                    var layer = Assert.Single(gauge.GetVisualDescendants().OfType<RadialValueLayer>());
                    var (start, end) = layer.Needle;
                    var length = Math.Sqrt(Math.Pow(end.X - start.X, 2) + Math.Pow(end.Y - start.Y, 2));
                    expectedLength ??= length;
                    Assert.Equal(expectedLength.Value, length, 8);
                    Assert.True(length > 5);
                    for (var sample = 1; sample <= 9; sample++)
                    {
                        var point = layer.TranslatePoint(start + ((end - start) * (sample / 10.0)), window)!.Value;
                        Assert.Equal(Colors.Magenta, Pixel(frame, point));
                    }
                }
            }
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(DialariumPalette.Modern, false)]
    [InlineData(DialariumPalette.Modern, true)]
    [InlineData(DialariumPalette.Industrial, false)]
    [InlineData(DialariumPalette.Industrial, true)]
    [InlineData(DialariumPalette.Classic, false)]
    [InlineData(DialariumPalette.Classic, true)]
    public void DialRendersAtReviewSizesAndScalingWithoutCollidingLabels(DialariumPalette palette, bool dark)
    {
        var gauge = new RadialGauge
        {
            Label = "Line pressure",
            Unit = "bar",
            Value = 62.5,
            Culture = CultureInfo.InvariantCulture,
            Ranges = new[]
            {
                new GaugeRange { From = 0, To = 70, Label = "Operating" },
                new GaugeRange { From = 70, To = 90, Severity = ThresholdSeverity.Warning },
                new GaugeRange { From = 90, To = 100, Severity = ThresholdSeverity.Critical },
            },
        };
        var window = RadialGaugeTests.CreateWindow(gauge, new DialariumTheme { Palette = palette });
        window.RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
        window.Show();
        try
        {
            foreach (var size in new[] { 160, 240, 360 })
            {
                window.Width = window.Height = size;
                foreach (var scaling in new[] { 1.0, 1.25, 1.5, 2.0 })
                {
                    window.SetRenderScaling(scaling);
                    using var frame = window.CaptureRenderedFrame();
                    Assert.NotNull(frame);
                    Assert.Equal((int)(size * scaling), frame.PixelSize.Width);
                    var presenter = Assert.Single(gauge.GetVisualDescendants().OfType<RadialGaugePresenter>());
                    for (var first = 0; first < presenter.LabelBounds.Count; first++)
                    {
                        for (var second = first + 1; second < presenter.LabelBounds.Count; second++)
                        {
                            Assert.False(presenter.LabelBounds[first].Intersects(presenter.LabelBounds[second]));
                        }
                    }

                    var value = Assert.Single(gauge.GetVisualDescendants().OfType<GaugeValuePresenter>());
                    Assert.Equal("62.5", value.Text);
                    Assert.True(value.FontSize >= 14);
                    if (scaling == 1)
                    {
                        Save(frame, $"radial-{palette}-{(dark ? "dark" : "light")}-{size}".ToLowerInvariant());
                    }
                }
            }

            gauge.Measure(default);
            gauge.Arrange(default);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(360, 25, 90)]
    [InlineData(-360, 25, -90)]
    [InlineData(270, 100, 270)]
    public void ValueMarkerUsesTheDocumentedAngleAndDisappearsForBadQuality(double sweep, double value, double angle)
    {
        var gauge = new RadialGauge { ValueStyle = RadialGaugeValueStyle.Arc, StartAngle = 0, SweepAngle = sweep, Value = value, ValueBrush = Brushes.Magenta };
        var window = RadialGaugeTests.CreateWindow(gauge);
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            var presenter = Assert.Single(gauge.GetVisualDescendants().OfType<RadialGaugePresenter>());
            var (center, radius) = RadialScaleLayer.Layout(presenter.Bounds.Size, gauge.TrackThickness);
            var point = presenter.TranslatePoint(RadialGeometry.PointAt(center, radius, angle), window)!.Value;
            Assert.Equal(Colors.Magenta, Pixel(frame, point));
            gauge.Quality = MeasurementQuality.Bad;
            using var bad = window.CaptureRenderedFrame();
            Assert.NotNull(bad);
            Assert.NotEqual(Colors.Magenta, Pixel(bad, point));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void DenseFullCircleAndLongNumbersHaveExplicitCompactPresentation()
    {
        var gauge = new RadialGauge
        {
            StartAngle = double.MaxValue,
            SweepAngle = -360,
            MajorTickCount = 101,
            MinorTickCount = 10,
            Value = double.MaxValue,
            FormatString = "F99",
            Culture = CultureInfo.InvariantCulture,
        };
        var window = RadialGaugeTests.CreateWindow(gauge);
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            var value = Assert.Single(gauge.GetVisualDescendants().OfType<GaugeValuePresenter>());
            Assert.Equal(gauge.Strings.Overflow, value.Text);
            Assert.True(gauge.FormattedValue.Length > 300);
            var presenter = Assert.Single(gauge.GetVisualDescendants().OfType<RadialGaugePresenter>());
            Assert.True(presenter.LabelBounds.Count < 101);
            gauge.ShowValue = false;
            gauge.ShowNeedle = false;
            gauge.MinorTickCount = 0;
            using var compact = window.CaptureRenderedFrame();
            Assert.NotNull(compact);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(DialariumPalette.Modern)]
    [InlineData(DialariumPalette.Industrial)]
    [InlineData(DialariumPalette.Classic)]
    public void ArcColoringRendersTheActiveRangeColorAndReturnsToTheValueBrush(DialariumPalette palette)
    {
        var gauge = new RadialGauge
        {
            ValueStyle = RadialGaugeValueStyle.Arc,
            Value = 30,
            ShowNeedle = false,
            TrackThickness = 6,
            ValueBrush = Brushes.Magenta,
            ValueColoring = GaugeValueColoring.Arc,
            Ranges = new[]
            {
                new GaugeRange { From = 0, To = 50, Brush = Brushes.Lime },
                new GaugeRange { From = 50, To = 100, Severity = ThresholdSeverity.Critical, Brush = Brushes.Red },
            },
        };
        var window = RadialGaugeTests.CreateWindow(gauge, new DialariumTheme { Palette = palette });
        window.Show();
        try
        {
            Color ArcColor()
            {
                using var frame = window.CaptureRenderedFrame();
                Assert.NotNull(frame);
                var presenter = Assert.Single(gauge.GetVisualDescendants().OfType<RadialGaugePresenter>());
                var (center, radius) = RadialScaleLayer.Layout(presenter.Bounds.Size, gauge.TrackThickness);
                var start = gauge.StartAngle;
                var point = presenter.TranslatePoint(RadialGeometry.PointAt(center, radius, start + gauge.SweepAngle * 0.1), window)!.Value;
                return Pixel(frame, point);
            }

            Assert.Equal(Colors.Lime, ArcColor());
            gauge.Value = 80;
            Assert.Equal(Colors.Red, ArcColor());
            gauge.ValueColoring = GaugeValueColoring.None;
            Assert.Equal(Colors.Magenta, ArcColor());
        }
        finally
        {
            window.Close();
        }
    }

    internal static Color Pixel(WriteableBitmap bitmap, Point point)
    {
        using var pixels = bitmap.Lock();
        Assert.True(pixels.Format == PixelFormat.Bgra8888 || pixels.Format == PixelFormat.Rgba8888);
        var channels = new byte[4];
        Marshal.Copy(IntPtr.Add(pixels.Address, ((int)point.Y * pixels.RowBytes) + ((int)point.X * 4)), channels, 0, 4);
        return pixels.Format == PixelFormat.Bgra8888
            ? Color.FromArgb(channels[3], channels[2], channels[1], channels[0])
            : Color.FromArgb(channels[3], channels[0], channels[1], channels[2]);
    }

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
