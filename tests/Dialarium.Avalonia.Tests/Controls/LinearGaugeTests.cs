using System.Collections.ObjectModel;
using System.Globalization;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Primitives;
using Dialarium.Avalonia.Rendering;
using Dialarium.Avalonia.Tests.Rendering;
using Dialarium.Avalonia.Themes;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Tests.Controls;

public sealed class LinearGaugeTests
{
    [AvaloniaTheory]
    [InlineData(Orientation.Horizontal)]
    [InlineData(Orientation.Vertical)]
    public void MovingTapeSlidesLabelsInAndFadesThemAtTheWindowEnds(Orientation orientation)
    {
        var gauge = new LinearGauge
        {
            Orientation = orientation,
            MovementMode = LinearGaugeMovementMode.MovingScale,
            Minimum = -100,
            Maximum = 100,
            Value = 24.5,
            MajorTickCount = 9,
            MinorTickCount = 0,
            TickLabelFormat = "F0",
            TickBrush = Brushes.Magenta,
            Background = Brushes.Black,
            ShowNeedle = false,
        };
        var window = RadialGaugeTests.CreateWindow(gauge);
        window.Width = 440;
        window.Height = 420;
        window.Show();
        try
        {
            var found = false;
            foreach (var value in new[] { 24.5, 23.0, 22.0, 21.0, 20.0, 19.0, 18.0, 17.0, 16.0 })
            {
                gauge.Value = value;
                using var frame = window.CaptureRenderedFrame();
                var presenter = Presenter(gauge);
                var axis = LinearGeometry.Layout(gauge, presenter.Bounds.Size);
                var viewport = axis.Horizontal
                    ? new Rect(Math.Min(axis.Start.X, axis.End.X), 0, axis.Length, presenter.Bounds.Height)
                    : new Rect(0, Math.Min(axis.Start.Y, axis.End.Y), presenter.Bounds.Width, axis.Length);
                var translated = presenter.LabelBounds.Select(bounds => bounds.Translate(presenter.ScaleOffset)).ToArray();
                // A label near the window's end is still drawn, faded, so the numbers slide in rather than pop.
                double Edge(Point point) => axis.Horizontal
                    ? Math.Min(point.X - viewport.Left, viewport.Right - point.X)
                    : Math.Min(point.Y - viewport.Top, viewport.Bottom - point.Y);
                var partial = translated.FirstOrDefault(bounds => Edge(bounds.Center) is >= 8 and <= 20);
                if (partial == default)
                {
                    continue;
                }

                var central = translated.OrderBy(bounds => Math.Abs(bounds.Center.X - viewport.Center.X) + Math.Abs(bounds.Center.Y - viewport.Center.Y)).First();
                var faded = Ink(partial.Intersect(viewport));
                Assert.True(faded > 10, $"The sliding label should be drawn, found {faded}.");
                Assert.True(faded < Ink(central), "A label at the window's end should be fainter than one in the middle.");
                found = true;
                break;

                int Ink(Rect bounds)
                {
                    var strongest = 0;
                    for (var y = (int)Math.Ceiling(bounds.Top); y < bounds.Bottom; y++)
                    {
                        for (var x = (int)Math.Ceiling(bounds.Left); x < bounds.Right; x++)
                        {
                            var point = presenter.TranslatePoint(new Point(x, y), window)!.Value;
                            var color = RadialGaugeRenderingTests.Pixel(frame!, point);
                            if (color.G < 40)
                            {
                                strongest = Math.Max(strongest, Math.Min(color.R, color.B));
                            }
                        }
                    }

                    return strongest;
                }
            }

            Assert.True(found, "Expected a label to cross the tape viewport.");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void CyclicReadingsWrapReadoutRangesAndAutomationWithoutChangingRawValue()
    {
        var north = new GaugeRange { From = 0, To = 45, Label = "North" };
        var west = new GaugeRange { From = 270, To = 360, Label = "West" };
        var gauge = new LinearGauge
        {
            IsCyclic = true,
            Maximum = 360,
            FormatString = "F0",
            Culture = CultureInfo.InvariantCulture,
            Ranges = new[] { north, west },
        };
        var window = RadialGaugeTests.CreateWindow(gauge);
        window.Show();
        try
        {
            using var initial = window.CaptureRenderedFrame();
            var peer = ControlAutomationPeer.CreatePeerForElement(gauge)!;
            foreach (var (raw, wrapped) in new[] { (360d, 0d), (-1d, 359d), (721d, 1d) })
            {
                gauge.Value = raw;
                Assert.Equal(raw, gauge.Value);
                Assert.Equal(wrapped, gauge.EffectiveValue);
                Assert.Equal(wrapped.ToString("F0", CultureInfo.InvariantCulture), gauge.FormattedValue);
                Assert.Equal(ReadingState.Normal, gauge.ReadingState);
                Assert.Same(wrapped < 45 ? north : west, gauge.ActiveRange);
                var range = Assert.IsAssignableFrom<IRangeValueProvider>(peer.GetProvider<IRangeValueProvider>());
                Assert.Equal(wrapped, range.Value);
                Assert.True(range.IsReadOnly);
            }

            gauge.Minimum = -180;
            gauge.Maximum = 180;
            gauge.Value = 181;
            Assert.Equal(-179, gauge.EffectiveValue);
            gauge.IsCyclic = false;
            Assert.Equal(181, gauge.Value);
            Assert.Equal("181", gauge.FormattedValue);
            Assert.Equal(180, gauge.EffectiveValue);
            Assert.Equal(ReadingState.AboveRange, gauge.ReadingState);
            gauge.IsCyclic = true;
            foreach (var value in new[] { double.NaN, double.PositiveInfinity })
            {
                gauge.Value = value;
                Assert.False(gauge.HasUsableReading);
                Assert.Null(peer.GetProvider<IRangeValueProvider>());
            }

            gauge.Value = 0;
            gauge.Quality = MeasurementQuality.Bad;
            Assert.False(gauge.HasUsableReading);
            gauge.Quality = MeasurementQuality.Good;
            gauge.Minimum = -double.MaxValue;
            gauge.Maximum = double.MaxValue;
            Assert.NotNull(gauge.ConfigurationError);
            Assert.False(gauge.HasUsableReading);
            gauge.IsCyclic = false;
            Assert.Null(gauge.ConfigurationError);
            Assert.True(gauge.HasUsableReading);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void CyclicTapeRepeatsTrackBandsAndNorthTickWithoutRebuildingOrDuplicatingTheSeam()
    {
        var gauge = new LinearGauge
        {
            ValueStyle = LinearGaugeValueStyle.Bar,
            IsCyclic = true,
            MovementMode = LinearGaugeMovementMode.MovingScale,
            Maximum = 360,
            MajorTickCount = 5,
            MinorTickCount = 0,
            TickLabelFormat = "F0",
            TrackThickness = 6,
            RangeThickness = 4,
            TickThickness = 3,
            TrackBrush = Brushes.Blue,
            NeedleBrush = Brushes.White,
            TickBrush = Brushes.Yellow,
            Background = Brushes.Black,
            Ranges = new[] { new GaugeRange { From = 0, To = 360, Brush = Brushes.Lime } },
        };
        var window = RadialGaugeTests.CreateWindow(gauge);
        window.Width = 440;
        window.Height = 420;
        window.Show();
        try
        {
            foreach (var orientation in new[] { Orientation.Horizontal, Orientation.Vertical })
            {
                gauge.Orientation = orientation;
                foreach (var reversed in new[] { false, true })
                {
                    gauge.IsDirectionReversed = reversed;
                    using var configured = window.CaptureRenderedFrame();
                    var presenter = Presenter(gauge);
                    var axis = LinearGeometry.Layout(gauge, presenter.Bounds.Size);
                    var builds = presenter.ScaleBuildCount;
                    Assert.Equal(4, presenter.LabelBounds.Count);
                    foreach (var raw in new[] { 359d, 0d, 1d, -1d, 360d, 721d })
                    {
                        gauge.Value = raw;
                        using var frame = window.CaptureRenderedFrame();
                        Assert.NotNull(frame);
                        Assert.Equal(axis.PointAt(0.5), presenter.Marker);
                        Assert.Equal(builds, presenter.ScaleBuildCount);
                        foreach (var progress in new[] { 0.05, 0.25, 0.75, 0.95 })
                        {
                            Assert.Equal(Colors.Blue, Sample(axis.PointAt(progress)));
                            Assert.Equal(Colors.Lime, Sample(axis.PointAt(progress, 8)));
                        }

                        var north = 0.5 - gauge.EffectiveValue!.Value / 360;
                        Assert.Equal(Colors.Yellow, Sample(axis.PointAt(north < 0 ? north + 1 : north, 18)));

                        Color Sample(Point point) =>
                            RadialGaugeRenderingTests.Pixel(frame, presenter.TranslatePoint(point, window)!.Value);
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
    [InlineData(359, 1, 1)]
    [InlineData(1, 359, -1)]
    public async Task CyclicTapeAnimatesAcrossNorthByTheShortestPathAndRetargetsWithoutJumping(
        double initialValue, double nextValue, int direction)
    {
        var gauge = new LinearGauge
        {
            IsCyclic = true,
            MovementMode = LinearGaugeMovementMode.MovingScale,
            Maximum = 360,
            Value = initialValue,
            IsAnimationEnabled = true,
            AnimationDuration = TimeSpan.FromSeconds(1),
        };
        var window = RadialGaugeTests.CreateWindow(gauge);
        window.Show();
        try
        {
            using var initial = window.CaptureRenderedFrame();
            var presenter = Presenter(gauge);
            var start = initialValue / 360;
            var target = start + direction * 2.0 / 360;
            var builds = presenter.ScaleBuildCount;
            gauge.Value = nextValue;
            for (var index = 0; index < 3; index++)
            {
                await Task.Delay(16);
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            }

            Assert.InRange(presenter.VisualProgress, Math.Min(start, target), Math.Max(start, target));
            Assert.NotEqual(start, presenter.VisualProgress);
            var beforeRetarget = presenter.VisualProgress;
            gauge.Value = initialValue;
            Assert.Equal(beforeRetarget, presenter.VisualProgress, 6);
            gauge.ReducedMotion = true;
            Assert.Equal(start, presenter.VisualProgress, 6);
            Assert.Equal(builds, presenter.ScaleBuildCount);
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
    public void MovingScaleTranslatesTicksAndBandsBeneathAFixedLineWithoutFillingTheTrack(DialariumPalette palette, bool dark)
    {
        var gauge = new LinearGauge
        {
            ValueStyle = LinearGaugeValueStyle.Bar,
            ShowTrail = false,
            ShowPrediction = false,
            MovementMode = LinearGaugeMovementMode.MovingScale,
            Value = 40,
            TrackThickness = 6,
            RangeThickness = 4,
            NeedleThickness = 3,
            MajorTickCount = 3,
            TickThickness = 3,
            TickBrush = Brushes.Yellow,
            ValueBrush = Brushes.Magenta,
            TrackBrush = Brushes.Blue,
            NeedleBrush = Brushes.White,
            Background = Brushes.Black,
            Ranges = new[] { new GaugeRange { From = 0, To = 100, Brush = Brushes.Lime } },
        };
        var window = RadialGaugeTests.CreateWindow(gauge, new DialariumTheme { Palette = palette });
        window.RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
        window.Width = 440;
        window.Height = 420;
        window.Show();
        try
        {
            foreach (var orientation in new[] { Orientation.Horizontal, Orientation.Vertical })
            {
                gauge.Orientation = orientation;
                foreach (var reversed in new[] { false, true })
                {
                    gauge.IsDirectionReversed = reversed;
                    using var configured = window.CaptureRenderedFrame();
                    var presenter = Presenter(gauge);
                    var builds = presenter.ScaleBuildCount;
                    foreach (var value in new[] { 40, 60 })
                    {
                        gauge.Value = value;
                        using var frame = window.CaptureRenderedFrame();
                        Assert.NotNull(frame);
                        var axis = LinearGeometry.Layout(gauge, presenter.Bounds.Size);
                        var expectedOffset = (axis.End - axis.Start) * (0.5 - value / 100.0);
                        Assert.Equal(expectedOffset, presenter.ScaleOffset);
                        Assert.Equal(axis.PointAt(0.5), presenter.Marker);
                        if (orientation == Orientation.Vertical)
                        {
                            var readout = Assert.Single(gauge.GetVisualDescendants().OfType<GaugeValuePresenter>());
                            var readoutCenter = readout.TranslatePoint(new Point(readout.Bounds.Width / 2, 0), window)!.Value;
                            var marker = presenter.TranslatePoint(presenter.Marker, window)!.Value;
                            Assert.Equal(readoutCenter.X, marker.X, 6);
                        }

                        Assert.Equal(builds, presenter.ScaleBuildCount);
                        Assert.Equal(Colors.White, Sample(axis.PointAt(0.5)));
                        Assert.Equal(Colors.Blue, Sample(axis.PointAt(0.45)));
                        Assert.Equal(Colors.Lime, Sample(axis.PointAt(0.5, 8) + expectedOffset));
                        Assert.Equal(Colors.Yellow, Sample(axis.PointAt(0.5, 18) + expectedOffset));
                        var side = orientation == Orientation.Horizontal ? new Vector(3, 0) : new Vector(0, 3);
                        Assert.NotEqual(Colors.White, Sample(axis.PointAt(0.5, -12) + side));
                        var outside = axis.PointAt(-0.02, 8);
                        Assert.NotEqual(Colors.Lime, Sample(outside));

                        Color Sample(Point point)
                        {
                            var location = presenter.TranslatePoint(point, window)!.Value;
                            return RadialGaugeRenderingTests.Pixel(frame, location);
                        }
                    }

                    foreach (var value in new[] { -25, 0, 100, 125 })
                    {
                        gauge.Value = value;
                        using var frame = window.CaptureRenderedFrame();
                        var axis = LinearGeometry.Layout(gauge, presenter.Bounds.Size);
                        Assert.Equal(axis.PointAt(0.5), presenter.Marker);
                        Assert.Equal((axis.End - axis.Start) * (value <= 0 ? 0.5 : -0.5), presenter.ScaleOffset);
                        Assert.Equal(value, gauge.Value);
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
    [InlineData(LinearGaugeMovementMode.MovingPointer)]
    [InlineData(LinearGaugeMovementMode.MovingScale)]
    public void PointerStyleOverridesTheModeDefaultInBothOrientations(LinearGaugeMovementMode mode)
    {
        var gauge = new LinearGauge
        {
            MovementMode = mode,
            Value = 50,
            TrackThickness = 6,
            NeedleThickness = 2,
            NeedleBrush = Brushes.White,
            Background = Brushes.Black,
        };
        var window = RadialGaugeTests.CreateWindow(gauge);
        window.Width = 440;
        window.Height = 420;
        window.Show();
        try
        {
            foreach (var orientation in new[] { Orientation.Horizontal, Orientation.Vertical })
            {
                gauge.Orientation = orientation;
                foreach (var style in Enum.GetValues<LinearGaugePointerStyle>())
                {
                    gauge.PointerStyle = style;
                    using var frame = window.CaptureRenderedFrame();
                    Assert.NotNull(frame);
                    var presenter = Presenter(gauge);
                    var axis = LinearGeometry.Layout(gauge, presenter.Bounds.Size);
                    var side = orientation == Orientation.Horizontal ? new Vector(0.5, 0) : new Vector(0, 0.5);
                    var point = presenter.TranslatePoint(axis.PointAt(0.5, -12) + side, window)!.Value;
                    var isTriangle = style == LinearGaugePointerStyle.Triangle
                        || style == LinearGaugePointerStyle.Auto && mode == LinearGaugeMovementMode.MovingPointer;
                    var color = RadialGaugeRenderingTests.Pixel(frame, point);
                    Assert.True(isTriangle == (color == Colors.White), $"{orientation} {style} {color}");
                }

                gauge.ShowNeedle = false;
                using var hidden = window.CaptureRenderedFrame();
                var axisWithoutNeedle = LinearGeometry.Layout(gauge, Presenter(gauge).Bounds.Size);
                var needlePoint = Presenter(gauge).TranslatePoint(axisWithoutNeedle.PointAt(0.5, -8), window)!.Value;
                Assert.NotEqual(Colors.White, RadialGaugeRenderingTests.Pixel(hidden!, needlePoint));
                gauge.ShowNeedle = true;
            }
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(GaugeAnimationEasing.Linear)]
    [InlineData(GaugeAnimationEasing.EaseOut)]
    public async Task MovingScaleAnimatesAndRetargetsCachedGeometryAndHidesUnusableReadings(GaugeAnimationEasing easing)
    {
        var gauge = new LinearGauge
        {
            MovementMode = LinearGaugeMovementMode.MovingScale,
            Value = 20,
            IsAnimationEnabled = true,
            AnimationDuration = TimeSpan.FromSeconds(1),
            AnimationEasing = easing,
            TrackBrush = Brushes.Blue,
            NeedleBrush = Brushes.White,
            Background = Brushes.Black,
        };
        var window = RadialGaugeTests.CreateWindow(gauge);
        window.Show();
        try
        {
            using var initial = window.CaptureRenderedFrame();
            var presenter = Presenter(gauge);
            var axis = LinearGeometry.Layout(gauge, presenter.Bounds.Size);
            var builds = presenter.ScaleBuildCount;
            gauge.Value = 80;
            for (var index = 0; index < 3; index++)
            {
                await Task.Delay(16);
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            }

            Assert.InRange(presenter.VisualProgress, 0.201, 0.799);
            Assert.Equal(axis.PointAt(0.5), presenter.Marker);
            Assert.Equal((axis.End - axis.Start) * (0.5 - presenter.VisualProgress), presenter.ScaleOffset);
            var beforeRetarget = presenter.VisualProgress;
            gauge.Value = 40;
            Assert.Equal(beforeRetarget, presenter.VisualProgress, 6);
            gauge.TrackBrush = Brushes.Yellow;
            using var restyled = window.CaptureRenderedFrame();
            Assert.InRange(presenter.VisualProgress, Math.Min(beforeRetarget, 0.4), Math.Max(beforeRetarget, 0.4));
            Assert.Equal((axis.End - axis.Start) * (0.5 - presenter.VisualProgress), presenter.ScaleOffset);
            gauge.ReducedMotion = true;
            Assert.Equal(0.4, presenter.VisualProgress, 6);
            Assert.Equal((axis.End.X - axis.Start.X) * 0.1, presenter.ScaleOffset.X, 6);
            Assert.Equal((axis.End.Y - axis.Start.Y) * 0.1, presenter.ScaleOffset.Y, 6);
            Assert.Equal(builds + 1, presenter.ScaleBuildCount);

            foreach (var value in new[] { double.NaN, double.PositiveInfinity, 40 })
            {
                gauge.Value = value;
                gauge.Quality = value == 40 ? MeasurementQuality.Bad : MeasurementQuality.Good;
                using var frame = window.CaptureRenderedFrame();
                Assert.NotNull(frame);
                var point = presenter.TranslatePoint(axis.PointAt(0.5), window)!.Value;
                var color = RadialGaugeRenderingTests.Pixel(frame, point);
                Assert.NotEqual(Colors.White, color);
                Assert.NotEqual(Colors.Yellow, color);
            }

            gauge.Quality = MeasurementQuality.Good;
            using var recovered = window.CaptureRenderedFrame();
            Assert.Equal(0.4, presenter.VisualProgress, 6);
            Assert.Equal(axis.PointAt(0.5), presenter.Marker);
            gauge.Maximum = gauge.Minimum;
            using var invalid = window.CaptureRenderedFrame();
            Assert.Equal(ReadingState.InvalidRange, gauge.ReadingState);
            Assert.Empty(presenter.LabelBounds);
            gauge.Maximum = 100;
            using var valid = window.CaptureRenderedFrame();
            Assert.Equal(0.4, presenter.VisualProgress, 6);
            Assert.NotEmpty(presenter.LabelBounds);
            window.Content = null;
            gauge.Value = 60;
            window.Content = gauge;
            using var reattached = window.CaptureRenderedFrame();
            Assert.Equal(0.6, Presenter(gauge).VisualProgress, 6);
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
    public void PointerStaysAboveTheFillAtItsExactEndpointAndDoesNotCrossThresholdBands(DialariumPalette palette, bool dark)
    {
        var gauge = new LinearGauge
        {
            ValueStyle = LinearGaugeValueStyle.Bar,
            // The values jump between frames on the real clock, so a prediction could land beside the pointer.
            ShowTrail = false,
            ShowPrediction = false,
            Value = 50,
            TrackThickness = 6,
            RangeThickness = 4,
            NeedleThickness = 3,
            ValueBrush = Brushes.Magenta,
            TrackBrush = Brushes.Blue,
            NeedleBrush = Brushes.White,
            Ranges = new[] { new GaugeRange { From = 0, To = 100, Brush = Brushes.Lime } },
        };
        var window = RadialGaugeTests.CreateWindow(gauge, new DialariumTheme { Palette = palette });
        window.RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
        window.Width = 440;
        window.Height = 420;
        window.Show();
        try
        {
            foreach (var scaling in new[] { 1.0, 2.0 })
            {
                window.SetRenderScaling(scaling);
                foreach (var orientation in new[] { Orientation.Horizontal, Orientation.Vertical })
                {
                    gauge.Orientation = orientation;
                    foreach (var reversed in new[] { false, true })
                    {
                        gauge.IsDirectionReversed = reversed;
                        foreach (var value in new[] { 0, 50, 100 })
                        {
                            gauge.Value = value;
                            using var frame = window.CaptureRenderedFrame();
                            Assert.NotNull(frame);
                            var presenter = Presenter(gauge);
                            var axis = LinearGeometry.Layout(gauge, presenter.Bounds.Size);
                            var progress = value / 100.0;
                            Assert.Equal(Colors.White, Sample(axis.PointAt(progress)));
                            var bandProgress = Math.Clamp(progress, 4 / axis.Length, 1 - 4 / axis.Length);
                            Assert.Equal(Colors.Lime, Sample(axis.PointAt(bandProgress, 8)));
                            Assert.Equal(Colors.White, Sample(axis.PointAt(progress, -8)));
                            if (value == 50)
                            {
                                var step = 4 / axis.Length;
                                Assert.Equal(Colors.Magenta, Sample(axis.PointAt(progress - step)));
                                Assert.Equal(Colors.Blue, Sample(axis.PointAt(progress + step)));
                            }

                            Color Sample(Point point)
                            {
                                var location = presenter.TranslatePoint(point, window)!.Value;
                                return RadialGaugeRenderingTests.Pixel(frame, new Point(location.X * scaling, location.Y * scaling));
                            }
                        }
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
    public void FilledBarTrackBandsAndMarkerRenderInBothOrientationsAndDirections(DialariumPalette palette, bool dark)
    {
        var gauge = new LinearGauge
        {
            ValueStyle = LinearGaugeValueStyle.Bar,
            Value = 50,
            ShowNeedle = false,
            TrackThickness = 6,
            RangeThickness = 4,
            ValueBrush = Brushes.Magenta,
            TrackBrush = Brushes.Blue,
            TickBrush = Brushes.White,
            Ranges = new[] { new GaugeRange { From = 20, To = 80, Brush = Brushes.Lime } },
        };
        var window = RadialGaugeTests.CreateWindow(gauge, new DialariumTheme { Palette = palette });
        window.RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
        window.Width = 440;
        window.Height = 420;
        window.Show();
        try
        {
            foreach (var orientation in new[] { Orientation.Horizontal, Orientation.Vertical })
            {
                gauge.Orientation = orientation;
                foreach (var reversed in new[] { false, true })
                {
                    gauge.IsDirectionReversed = reversed;
                    using var frame = window.CaptureRenderedFrame();
                    Assert.NotNull(frame);
                    var presenter = Presenter(gauge);
                    var axis = LinearGeometry.Layout(gauge, presenter.Bounds.Size);
                    var expectedStart = orientation == Orientation.Horizontal ? axis.Start.X < axis.End.X : axis.Start.Y > axis.End.Y;
                    Assert.Equal(!reversed, expectedStart);
                    var filled = presenter.TranslatePoint(axis.PointAt(0.25), window)!.Value;
                    var unfilled = presenter.TranslatePoint(axis.PointAt(0.75), window)!.Value;
                    var band = presenter.TranslatePoint(axis.PointAt(0.5, 8), window)!.Value;
                    Assert.Equal(Colors.Magenta, RadialGaugeRenderingTests.Pixel(frame, filled));
                    Assert.Equal(Colors.Blue, RadialGaugeRenderingTests.Pixel(frame, unfilled));
                    Assert.Equal(Colors.Lime, RadialGaugeRenderingTests.Pixel(frame, band));
                    Assert.Equal(axis.PointAt(0.5), presenter.Marker);
                    gauge.Value = 100;
                    using var maximum = window.CaptureRenderedFrame();
                    Assert.Equal(axis.End, presenter.Marker);
                    gauge.Value = 0;
                    using var minimum = window.CaptureRenderedFrame();
                    Assert.Equal(axis.Start, presenter.Marker);
                    gauge.Value = 50;
                }
            }
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void PaletteSwitchesReplaceFamilyStylingAndKeepLocalOverrides()
    {
        var theme = new DialariumTheme();
        var gauge = new LinearGauge { Value = 50, ValueBrush = Brushes.Magenta };
        var window = RadialGaugeTests.CreateWindow(gauge, theme);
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
                    Assert.True(theme.TryGetResource("Dialarium.ControlTheme.LinearGauge", variant, out var controlTheme));
                    Assert.Same(controlTheme, gauge.Theme);
                    Assert.Same(Brushes.Magenta, gauge.ValueBrush);
                    var label = Assert.Single(gauge.GetVisualDescendants().OfType<TextBlock>(), text => text.Name == "PART_LinearLabel");
                    Assert.Equal(palette == DialariumPalette.Industrial ? FontWeight.Bold : FontWeight.SemiBold, label.FontWeight);
                    var readout = Assert.Single(gauge.GetVisualDescendants().OfType<Border>(), border => border.Name == "PART_LinearReadout");
                    Assert.Equal(palette switch
                    {
                        DialariumPalette.Industrial => new Thickness(1),
                        DialariumPalette.Classic => new Thickness(0, 1, 0, 0),
                        _ => default,
                    }, readout.BorderThickness);
                }
            }
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(Orientation.Horizontal)]
    [InlineData(Orientation.Vertical)]
    public void DenseLongLabelsStayInsideTheScaleWithoutCollisionsAndCompactScalesOmitThem(Orientation orientation)
    {
        var gauge = new LinearGauge
        {
            Orientation = orientation,
            Value = 25000,
            Minimum = -100000,
            Maximum = 100000,
            MajorTickCount = 101,
            Culture = CultureInfo.InvariantCulture,
            TickLabelFormat = "F2",
        };
        var window = RadialGaugeTests.CreateWindow(gauge);
        window.Width = 480;
        window.Height = 420;
        window.Show();
        try
        {
            foreach (var reversed in new[] { false, true })
            {
                gauge.IsDirectionReversed = reversed;
                using var frame = window.CaptureRenderedFrame();
                var presenter = Presenter(gauge);
                Assert.NotEmpty(presenter.LabelBounds);
                foreach (var label in presenter.LabelBounds)
                {
                    Assert.True(new Rect(presenter.Bounds.Size).Contains(label));
                    foreach (var other in presenter.LabelBounds.Where(other => other != label))
                    {
                        Assert.False(label.Intersects(other));
                    }
                }
            }

            window.Width = 110;
            window.Height = 150;
            using var compact = window.CaptureRenderedFrame();
            Assert.Empty(Presenter(gauge).LabelBounds);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void UnusableReadingsHideValueVisualsAndExposeReadOnlyTelemetryWithoutCoercingRawValues()
    {
        var gauge = new LinearGauge { Value = 125, Label = "Pressure", Culture = CultureInfo.InvariantCulture, ValueBrush = Brushes.Magenta };
        var window = RadialGaugeTests.CreateWindow(gauge);
        window.Show();
        try
        {
            using var initial = window.CaptureRenderedFrame();
            Assert.Equal(125, gauge.Value);
            Assert.Equal("125.0", gauge.FormattedValue);
            Assert.Equal(100, gauge.EffectiveValue);
            Assert.Equal(ReadingState.AboveRange, gauge.ReadingState);
            Assert.Equal(1, Presenter(gauge).VisualProgress);
            var peer = ControlAutomationPeer.CreatePeerForElement(gauge)!;
            var text = Assert.IsAssignableFrom<IValueProvider>(peer.GetProvider<IValueProvider>());
            var range = Assert.IsAssignableFrom<IRangeValueProvider>(peer.GetProvider<IRangeValueProvider>());
            Assert.True(range.IsReadOnly);
            Assert.Contains("125.0", text.Value, StringComparison.Ordinal);
            Assert.Equal(100, range.Value);
            Assert.Throws<InvalidOperationException>(() => range.SetValue(10));
            foreach (var value in new[] { double.NaN, double.PositiveInfinity })
            {
                gauge.Value = value;
                using var frame = window.CaptureRenderedFrame();
                Assert.Null(peer.GetProvider<IRangeValueProvider>());
                Assert.False(gauge.HasUsableReading);
                var presenter = Presenter(gauge);
                var point = presenter.TranslatePoint(LinearGeometry.Layout(gauge, presenter.Bounds.Size).PointAt(0.5), window)!.Value;
                Assert.NotEqual(Colors.Magenta, RadialGaugeRenderingTests.Pixel(frame!, point));
            }

            gauge.Value = 50;
            gauge.Quality = MeasurementQuality.Bad;
            Assert.Null(peer.GetProvider<IRangeValueProvider>());
            gauge.Quality = MeasurementQuality.Stale;
            Assert.True(gauge.HasUsableReading);
            Assert.Contains(gauge.Strings.Stale, gauge.StatusText, StringComparison.Ordinal);
            gauge.Maximum = gauge.Minimum;
            Assert.Equal(ReadingState.InvalidRange, gauge.ReadingState);
            Assert.NotNull(gauge.ConfigurationError);
            gauge.Maximum = 100;
            using var recovered = window.CaptureRenderedFrame();
            Assert.Equal(0.5, Presenter(gauge).VisualProgress);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(GaugeAnimationEasing.Linear)]
    [InlineData(GaugeAnimationEasing.EaseOut)]
    public async Task AnimationRetargetsWithoutRebuildingTheScaleAndReducedMotionSnaps(GaugeAnimationEasing easing)
    {
        var ranges = new ObservableCollection<GaugeRange>
        {
            new() { From = 70, To = 100, Severity = ThresholdSeverity.Warning },
        };
        var gauge = new LinearGauge
        {
            ValueStyle = LinearGaugeValueStyle.Bar,
            Value = 0,
            IsAnimationEnabled = true,
            AnimationDuration = TimeSpan.FromSeconds(1),
            AnimationEasing = easing,
            ValueColoring = GaugeValueColoring.All,
            Ranges = ranges,
        };
        var window = RadialGaugeTests.CreateWindow(gauge);
        window.Show();
        try
        {
            using var initial = window.CaptureRenderedFrame();
            var presenter = Presenter(gauge);
            var builds = presenter.ScaleBuildCount;
            gauge.Value = 100;
            for (var index = 0; index < 3; index++)
            {
                await Task.Delay(16);
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            }

            Assert.InRange(presenter.VisualProgress, 0.001, 0.999);
            Assert.Same(gauge.WarningRangeBrush, gauge.EffectiveValueBrush);
            Assert.Same(gauge.WarningRangeBrush, gauge.EffectiveReadoutBrush);
            var beforeRetarget = presenter.VisualProgress;
            gauge.Value = 60;
            Assert.Equal(beforeRetarget, presenter.VisualProgress, 6);
            gauge.NeedleBrush = Brushes.White;
            gauge.ShowNeedle = false;
            using var retargeted = window.CaptureRenderedFrame();
            Assert.Equal(builds, presenter.ScaleBuildCount);
            gauge.ReducedMotion = true;
            Assert.Equal(0.6, presenter.VisualProgress, 6);
            Assert.Same(gauge.ValueBrush, gauge.EffectiveValueBrush);
            gauge.Value = 80;
            Assert.Equal(0.8, presenter.VisualProgress, 6);
            ranges[0].Brush = Brushes.Lime;
            ranges[0].From = 75;
            gauge.MajorTickCount = 9;
            gauge.MinorTickCount = 2;
            using var edited = window.CaptureRenderedFrame();
            Assert.Equal(builds + 1, presenter.ScaleBuildCount);
            Assert.Same(Brushes.Lime, gauge.EffectiveValueBrush);
            window.Content = null;
            gauge.Value = 20;
            ranges.Clear();
            window.Content = gauge;
            using var reattached = window.CaptureRenderedFrame();
            Assert.Equal(0.2, Presenter(gauge).VisualProgress, 6);
            Assert.Null(gauge.ActiveRange);
        }
        finally
        {
            window.Close();
        }
    }

    private static LinearGaugePresenter Presenter(LinearGauge gauge) =>
        Assert.Single(gauge.GetVisualDescendants().OfType<LinearGaugePresenter>());
}
