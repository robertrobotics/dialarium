using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Dialarium.Avalonia.Tests.Themes;
using Dialarium.Avalonia.Themes;
using Dialarium.Gallery.ViewModels;
using Dialarium.Gallery.Views;

namespace Dialarium.Avalonia.Tests.Rendering;

public sealed class FoundationRenderingTests
{
    [AvaloniaTheory]
    [InlineData(DialariumPalette.Modern, false)]
    [InlineData(DialariumPalette.Modern, true)]
    [InlineData(DialariumPalette.Industrial, false)]
    [InlineData(DialariumPalette.Industrial, true)]
    [InlineData(DialariumPalette.Classic, false)]
    [InlineData(DialariumPalette.Classic, true)]
    public void SurfacePaintsTheSelectedVariantUsingRealPixels(DialariumPalette palette, bool dark)
    {
        var theme = new DialariumTheme { Palette = palette };
        var surface = ThemeTests.CreateSurface();
        surface.Padding = new Thickness(0);
        surface.BorderThickness = new Thickness(0);
        var window = ThemeTests.CreateWindow(theme, surface);
        window.RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            using var pixels = frame.Lock();
            Assert.True(pixels.Format == PixelFormat.Bgra8888 || pixels.Format == PixelFormat.Rgba8888);
            var expected = ThemeTests.Resource<ISolidColorBrush>(
                theme, "Dialarium.Surface.Control", window.ActualThemeVariant).Color;
            var x = pixels.Size.Width / 2;
            var y = pixels.Size.Height / 2;
            var address = IntPtr.Add(pixels.Address, (y * pixels.RowBytes) + (x * 4));
            var channels = new byte[4];
            Marshal.Copy(address, channels, 0, channels.Length);
            var actual = pixels.Format == PixelFormat.Bgra8888
                ? Color.FromArgb(channels[3], channels[2], channels[1], channels[0])
                : Color.FromArgb(channels[3], channels[0], channels[1], channels[2]);

            Assert.Equal(expected, actual);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void GalleryPagesRenderAndCanProduceReviewArtifacts()
    {
        var window = new MainWindow();
        window.Show();
        try
        {
            foreach (var palette in Enum.GetValues<DialariumPalette>())
            {
                window.ViewModel.Palette = palette;
                foreach (var brightness in new[] { GalleryBrightness.Light, GalleryBrightness.Dark })
                {
                    window.ViewModel.Brightness = brightness;
                    foreach (var section in Enum.GetValues<GallerySection>())
                    {
                        window.ViewModel.Section = section;
                        CaptureReviewFrame(window, $"{palette}-{brightness}-{section}".ToLowerInvariant());
                    }
                }
            }

            window.ViewModel.Palette = DialariumPalette.Modern;
            window.ViewModel.Brightness = GalleryBrightness.Dark;
            window.ViewModel.Section = GallerySection.RadialGauge;
            var radialPage = Assert.IsType<RadialGaugePage>(window.FindControl<RadialGaugePage>("RadialPage"));
            CaptureReviewFrame(window, "modern-dark-radialgauge-quick-setup");
            Assert.IsType<ListBox>(radialPage.FindControl<ListBox>("InspectorMode")).SelectedIndex = 1;
            var inspectorTabs = Assert.IsType<TabControl>(radialPage.FindControl<TabControl>("InspectorTabs"));
            inspectorTabs.SelectedIndex = 1;
            CaptureReviewFrame(window, "modern-dark-radialgauge-scale");
            var ranges = Assert.IsType<Expander>(radialPage.FindControl<Expander>("RangeOptions"));
            ranges.IsExpanded = true;
            window.UpdateLayout();
            ranges.BringIntoView();
            CaptureReviewFrame(window, "modern-dark-radialgauge-range-editor");
            ranges.IsExpanded = false;
            var looks = Assert.IsType<StackPanel>(radialPage.FindControl<StackPanel>("LookSection"));
            window.UpdateLayout();
            looks.BringIntoView();
            CaptureReviewFrame(window, "modern-dark-radialgauge-looks");
            window.ViewModel.Brightness = GalleryBrightness.Light;
            CaptureReviewFrame(window, "modern-light-radialgauge-looks");
            window.ViewModel.Brightness = GalleryBrightness.Dark;
            window.ViewModel.SelectedGaugeLook = GaugeLook.All.First(look => look.Name == "Process plant");
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            Assert.IsType<SelectableTextBlock>(radialPage.FindControl<SelectableTextBlock>("GaugeXamlText")).BringIntoView();
            CaptureReviewFrame(window, "industrial-dark-radialgauge-xaml");
            window.ViewModel.SelectedGaugeLook = GaugeLook.All[0];
            Dispatcher.UIThread.RunJobs();
            Assert.IsType<ScrollViewer>(window.FindControl<ScrollViewer>("PageScroll")).Offset = default;
            inspectorTabs.SelectedIndex = 2;
            CaptureReviewFrame(window, "modern-dark-radialgauge-style");
            var unit = Assert.IsType<TextBox>(radialPage.FindControl<TextBox>("GaugeUnitEditor"));
            Assert.True(unit.Focus());
            CaptureReviewFrame(window, "modern-dark-radialgauge-text-focus");
            window.ViewModel.GaugeUnit = string.Empty;
            CaptureReviewFrame(window, "modern-dark-radialgauge-placeholder");
            window.ViewModel.GaugeUnit = "kPa";
            inspectorTabs.SelectedIndex = 0;
            window.UpdateLayout();
            var editor = Assert.IsType<NumericUpDown>(radialPage.FindControl<NumericUpDown>("GaugeValueEditor"));
            var editorText = Assert.Single(editor.GetVisualDescendants().OfType<TextBox>());
            Assert.True(editorText.Focus());
            CaptureReviewFrame(window, "modern-dark-radialgauge-number-focus");
            window.ViewModel.Brightness = GalleryBrightness.Light;
            CaptureReviewFrame(window, "modern-light-radialgauge-number-focus");
            window.ViewModel.Brightness = GalleryBrightness.Dark;
            window.SetRenderScaling(2);
            CaptureReviewFrame(window, "modern-dark-radialgauge-number-focus-2x");
            window.SetRenderScaling(1);
            DataValidationErrors.SetError(editor, new DataValidationException("Invalid input"));
            CaptureReviewFrame(window, "modern-dark-radialgauge-number-error");
            DataValidationErrors.SetError(editor, null);
            var scenario = Assert.IsType<ComboBox>(radialPage.FindControl<ComboBox>("GaugeScenarioPicker"));
            scenario.IsDropDownOpen = true;
            CaptureReviewFrame(window, "modern-dark-radialgauge-scenario-open");
            window.ViewModel.Brightness = GalleryBrightness.Light;
            CaptureReviewFrame(window, "modern-light-radialgauge-scenario-open");
            scenario.IsDropDownOpen = false;
            window.ViewModel.Brightness = GalleryBrightness.Dark;
            window.ViewModel.GaugeValue = 140;
            window.ViewModel.GaugeMaximum = 200;
            CaptureReviewFrame(window, "modern-dark-radialgauge-extremes");
            window.ViewModel.ResetGauge();
            window.ViewModel.NavigationFilter = "gauge";
            CaptureReviewFrame(window, "modern-dark-navigation-search");
            window.ViewModel.NavigationFilter = string.Empty;
            window.ViewModel.Section = GallerySection.Overview;
            window.Width = 720;
            CaptureReviewFrame(window, "modern-dark-overview-compact");
            Assert.Equal(720, window.Bounds.Width);
            window.ViewModel.Section = GallerySection.RadialGauge;
            CaptureReviewFrame(window, "modern-dark-radialgauge-compact");
        }
        finally
        {
            window.Close();
        }
    }

    internal static void CaptureReviewFrame(MainWindow window, string name)
    {
        using var frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        Assert.True(frame.PixelSize.Width >= 720 && frame.PixelSize.Height >= 620);

        var output = Environment.GetEnvironmentVariable("DIALARIUM_SCREENSHOTS");
        if (!string.IsNullOrWhiteSpace(output))
        {
            Directory.CreateDirectory(output);
            frame.Save(Path.Combine(output, $"gallery-{name}.png"), PngBitmapEncoderOptions.Default);
        }
    }
}
