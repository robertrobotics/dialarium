using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Markup.Xaml;
using Avalonia.Media.TextFormatting;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Primitives;
using Dialarium.Avalonia.Tests.Themes;
using Dialarium.Avalonia.Tests.Rendering;
using Dialarium.Avalonia.Themes;
using Dialarium.Gallery.ViewModels;
using Dialarium.Gallery.Views;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Tests.Gallery;

public sealed class GalleryTests
{
    [AvaloniaFact]
    public void InvalidLookCategoryDoesNotChangeTheFilter()
    {
        var viewModel = new GalleryViewModel { SelectedLookCategory = GaugeLookCategory.Industrial };
        Assert.Throws<ArgumentOutOfRangeException>(() => viewModel.SelectedLookCategory = (GaugeLookCategory)999);
        Assert.Equal(GaugeLookCategory.Industrial, viewModel.SelectedLookCategory);
        Assert.All(viewModel.FilteredGaugeLooks, look => Assert.Equal(GaugeLookCategory.Industrial, look.Category));
    }

    [AvaloniaTheory]
    [InlineData(GallerySection.RadialGauge)]
    [InlineData(GallerySection.LinearGauge)]
    public void IndustryCategoriesFilterCardsWithoutChangingTheLiveLookAndRespectReducedMotion(GallerySection section)
    {
        var window = new MainWindow();
        window.ViewModel.Section = section;
        window.Show();
        try
        {
            using var initial = window.CaptureRenderedFrame();
            var page = section == GallerySection.RadialGauge
                ? (Control)Required<RadialGaugePage>(window, "RadialPage")
                : Required<LinearGaugePage>(window, "LinearPage");
            var categoryPicker = Required<LookCategoryPicker>(page, "LookCategories");
            var categories = Required<ListBox>(categoryPicker, "Categories");
            var looks = Required<ListBox>(page, "GaugeLookPicker");
            categoryPicker.BringIntoView();
            using var displayed = window.CaptureRenderedFrame();
            var all = section == GallerySection.RadialGauge ? GaugeLook.Radial : GaugeLook.Linear;
            Assert.Null(Assert.IsType<LookCategory>(categories.SelectedItem).Category);
            Assert.Equal("All looks", Assert.IsType<LookCategory>(categories.SelectedItem).Name);
            Assert.Equal(all.Count, looks.ItemCount);
            var current = window.ViewModel.SelectedGaugeLook;
            var industrial = Assert.Single(window.ViewModel.LookCategories, category => category.Category == GaugeLookCategory.Industrial);
            Assert.Equal("Industrial", industrial.Name);
            Assert.Equal(all.Count(look => look.Category == GaugeLookCategory.Industrial), industrial.Count);
            var categoryItem = Assert.IsType<ListBoxItem>(categories.ContainerFromItem(industrial));
            categoryItem.BringIntoView();
            using var scrolled = window.CaptureRenderedFrame();
            var point = categoryItem.TranslatePoint(new Point(categoryItem.Bounds.Width / 2, categoryItem.Bounds.Height / 2), window)!.Value;
            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
            using var filtered = window.CaptureRenderedFrame();
            Assert.Equal(GaugeLookCategory.Industrial, window.ViewModel.SelectedLookCategory);
            Assert.Same(current, window.ViewModel.SelectedGaugeLook);
            Assert.Equal(industrial.Count, looks.ItemCount);
            Assert.All(looks.Items.Cast<GaugeLook>(), look => Assert.Equal(GaugeLookCategory.Industrial, look.Category));
            categories.SelectedItem = null;
            Assert.Equal("Industrial", Assert.IsType<LookCategory>(categories.SelectedItem).Name);
            var selectedCategory = Assert.IsType<ListBoxItem>(categories.ContainerFromItem(categories.SelectedItem));
            var categoryPresenter = Assert.Single(selectedCategory.GetVisualDescendants().OfType<ContentPresenter>(),
                presenter => presenter.Name == "PART_ContentPresenter");
            Assert.NotEmpty(categoryPresenter.Transitions!);
            window.ViewModel.ReducedMotion = true;
            using var reduced = window.CaptureRenderedFrame();
            Assert.True(categoryPresenter.Transitions is null || categoryPresenter.Transitions.Count == 0);

            FoundationRenderingTests.CaptureReviewFrame(window, $"industry-{section}-desktop");
            var lookToApply = Assert.Single(looks.Items.Cast<GaugeLook>(), look => look.Name == "Process plant");
            var lookCard = Assert.IsType<ListBoxItem>(looks.ContainerFromItem(lookToApply));
            lookCard.BringIntoView();
            using var lookFrame = window.CaptureRenderedFrame();
            var lookPoint = lookCard.TranslatePoint(new Point(lookCard.Bounds.Width / 2, lookCard.Bounds.Height / 2), window)!.Value;
            window.MouseDown(lookPoint, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(lookPoint, MouseButton.Left, RawInputModifiers.None);
            using var applied = window.CaptureRenderedFrame();
            Assert.Same(lookToApply, window.ViewModel.SelectedGaugeLook);

            window.Width = 720;
            FoundationRenderingTests.CaptureReviewFrame(window, $"industry-{section}-compact");
            Assert.True(categoryPicker.IsCompact);
            window.ViewModel.SelectedLookCategory = null;
            using var allFrame = window.CaptureRenderedFrame();
            Assert.Equal(all.Count, looks.ItemCount);
            Assert.Same(lookToApply, looks.SelectedItem);
            var allCategory = Assert.IsType<ListBoxItem>(categories.ContainerFromItem(categories.SelectedItem));
            Assert.True(allCategory.Focus());
            window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
            window.KeyRelease(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
            using var keyboard = window.CaptureRenderedFrame();
            Assert.NotNull(window.ViewModel.SelectedLookCategory);
            Assert.Same(lookToApply, window.ViewModel.SelectedGaugeLook);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void IndustryCategorySwitchesBetweenGaugesAndFallsBackWhenUnavailable()
    {
        var window = new MainWindow();
        window.ViewModel.Section = GallerySection.LinearGauge;
        window.Show();
        try
        {
            using var initial = window.CaptureRenderedFrame();
            window.ViewModel.SelectedLookCategory = GaugeLookCategory.Navigation;
            using var navigation = window.CaptureRenderedFrame();
            var linear = Required<LinearGaugePage>(window, "LinearPage");
            var linearLooks = Required<ListBox>(linear, "GaugeLookPicker");
            Assert.Equal(3, linearLooks.ItemCount);
            var heading = Assert.Single(GaugeLook.Linear, look => look.Name == "Vertical heading");
            var card = Assert.IsType<ListBoxItem>(linearLooks.ContainerFromItem(heading));
            card.BringIntoView();
            using var scrolled = window.CaptureRenderedFrame();
            var point = card.TranslatePoint(new Point(card.Bounds.Width / 2, card.Bounds.Height / 2), window)!.Value;
            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
            using var selected = window.CaptureRenderedFrame();
            Assert.Same(heading, window.ViewModel.SelectedGaugeLook);
            window.ViewModel.Section = GallerySection.RadialGauge;
            using var radial = window.CaptureRenderedFrame();
            Assert.Null(window.ViewModel.SelectedLookCategory);
            Assert.Equal(GaugeLook.Radial.Count, Required<ListBox>(Required<RadialGaugePage>(window, "RadialPage"), "GaugeLookPicker").ItemCount);
            Assert.Same(GaugeLook.Flagship, window.ViewModel.SelectedGaugeLook);
            window.ViewModel.SelectedLookCategory = GaugeLookCategory.Robotics;
            window.ViewModel.Section = GallerySection.LinearGauge;
            using var returned = window.CaptureRenderedFrame();
            Assert.Equal(GaugeLookCategory.Robotics, window.ViewModel.SelectedLookCategory);
            Assert.Equal(2, linearLooks.ItemCount);
            Assert.All(linearLooks.Items.Cast<GaugeLook>(), look => Assert.Equal(GaugeLookCategory.Robotics, look.Category));
            var category = Required<ListBox>(Required<LookCategoryPicker>(linear, "LookCategories"), "Categories");
            Assert.Equal("Robotics", Assert.IsType<LookCategory>(category.SelectedItem).Name);
            window.ViewModel.Section = GallerySection.Overview;
            window.ViewModel.Section = GallerySection.LinearGauge;
            using var reopened = window.CaptureRenderedFrame();
            Assert.Equal("Robotics", Assert.IsType<LookCategory>(category.SelectedItem).Name);
            Assert.Equal(2, linearLooks.ItemCount);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(GallerySection.RadialGauge)]
    [InlineData(GallerySection.LinearGauge)]
    public void RangeLegendTracksEditsColorsFormattingAndEmptyState(GallerySection section)
    {
        var window = new MainWindow();
        window.ViewModel.Section = section;
        window.ViewModel.SelectedGaugeLook = GaugeLook.All[0];
        window.Show();
        try
        {
            using var initial = window.CaptureRenderedFrame();
            var legend = section == GallerySection.RadialGauge
                ? Required<RangeLegend>(Required<RadialGaugePage>(window, "RadialPage"), "GaugeRangeLegend")
                : Required<RangeLegend>(Required<LinearGaugePage>(window, "LinearPage"), "GaugeRangeLegend");
            var gauge = Assert.IsAssignableFrom<InstrumentGaugeBase>(legend.Gauge);
            var range = window.ViewModel.GaugeRanges[0];
            var cards = Required<ItemsControl>(legend, "RangeItems");
            Assert.Equal(3, cards.ItemCount);
            Assert.True(legend.IsVisible);

            range.Label = "Custom zone";
            range.From = 2.5;
            range.To = 12.5;
            range.Severity = ThresholdSeverity.Warning;
            range.Brush = Brushes.Magenta;
            gauge.Culture = CultureInfo.GetCultureInfo("de-DE");
            gauge.TickLabelFormat = "F1";
            gauge.Strings = GaugeEditing.Messages[1];
            using var edited = window.CaptureRenderedFrame();
            var card = Assert.Single(cards.GetVisualDescendants().OfType<Border>(),
                border => border.Classes.Contains("range-legend-item") && ReferenceEquals(border.DataContext, range));
            Assert.Contains(card.GetVisualDescendants().OfType<TextBlock>(),
                text => text.Text == "\u26A0 High · Custom zone");
            Assert.Contains(card.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "2,5 – 12,5");
            var swatch = Assert.Single(card.GetVisualDescendants().OfType<Border>(), border => border.Width == 4);
            Assert.Same(Brushes.Magenta, swatch.Background);
            range.Brush = null;
            gauge.WarningRangeBrush = Brushes.Cyan;
            using var recolored = window.CaptureRenderedFrame();
            Assert.Same(Brushes.Cyan, swatch.Background);

            gauge.TickLabelFormat = "Q";
            using var invalid = window.CaptureRenderedFrame();
            Assert.NotNull(gauge.ConfigurationError);
            Assert.Contains(card.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "2,5 – 12,5");
            gauge.TickLabelFormat = "F1";
            window.Width = 720;
            FoundationRenderingTests.CaptureReviewFrame(window, $"range-legend-{section}-compact");
            Assert.True(legend.IsVisible);
            window.ViewModel.GaugeRanges.Clear();
            using var empty = window.CaptureRenderedFrame();
            Assert.Equal(0, cards.ItemCount);
            Assert.False(legend.IsVisible);
            window.ViewModel.GaugeRanges.Add(range);
            using var restored = window.CaptureRenderedFrame();
            Assert.True(legend.IsVisible);
            Assert.Equal(1, cards.ItemCount);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void LinearOnlyLookSelectionNeverWritesAnEmptySelectionFromTheHiddenRadialPicker()
    {
        var window = new MainWindow();
        window.ViewModel.Section = GallerySection.LinearGauge;
        window.Show();
        try
        {
            using var initial = window.CaptureRenderedFrame();
            var page = Required<LinearGaugePage>(window, "LinearPage");
            var picker = Required<ListBox>(page, "GaugeLookPicker");
            var radialPicker = Required<ListBox>(Required<RadialGaugePage>(window, "RadialPage"), "GaugeLookPicker");
            foreach (var look in GaugeLook.Linear.Where(look => !GaugeLook.All.Contains(look)))
            {
                var card = Assert.IsType<ListBoxItem>(picker.ContainerFromItem(look));
                card.BringIntoView();
                using var scrolled = window.CaptureRenderedFrame();
                var point = card.TranslatePoint(new Point(card.Bounds.Width / 2, card.Bounds.Height / 2), window)!.Value;
                window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
                window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
                using var selected = window.CaptureRenderedFrame();
                Assert.Same(look, window.ViewModel.SelectedGaugeLook);
                radialPicker.SelectedItem = GaugeLook.All[1];
                radialPicker.SelectedItem = null;
                Assert.Same(look, window.ViewModel.SelectedGaugeLook);
                Assert.False(DataValidationErrors.GetHasErrors(radialPicker));
                picker.SelectedItem = null;
                Dispatcher.UIThread.RunJobs();
                Assert.Same(look, window.ViewModel.SelectedGaugeLook);
                Assert.False(DataValidationErrors.GetHasErrors(picker));
                Assert.Same(look, picker.SelectedItem);
                window.ViewModel.Section = GallerySection.RadialGauge;
                using var radial = window.CaptureRenderedFrame();
                Assert.Same(GaugeLook.Flagship, window.ViewModel.SelectedGaugeLook);
                window.ViewModel.Section = GallerySection.LinearGauge;
            }
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void GalleryWindowLoadsItsApplicationIcon()
    {
        var window = new MainWindow();
        Assert.NotNull(window.Icon);
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            var mark = Required<Viewbox>(window, "ApplicationMark");
            var glyphs = mark.GetVisualDescendants().OfType<global::Avalonia.Controls.Shapes.Path>().ToArray();
            Assert.NotEmpty(glyphs);
            var dark = glyphs[1].Stroke;
            window.ViewModel.Brightness = GalleryBrightness.Light;
            using var light = window.CaptureRenderedFrame();
            Assert.NotSame(dark, glyphs[1].Stroke);
            Assert.True(window.TryFindResource("Gallery.Accent", out var accent));
            Assert.Same(accent, glyphs[1].Stroke);
            window.ViewModel.Brightness = GalleryBrightness.Dark;
            using var restored = window.CaptureRenderedFrame();
            var output = Environment.GetEnvironmentVariable("DIALARIUM_SCREENSHOTS");
            if (!string.IsNullOrWhiteSpace(output))
            {
                Directory.CreateDirectory(output);
                using var icon = new RenderTargetBitmap(new PixelSize(256, 256), new Vector(96, 96));
                icon.Render(mark.Child!);
                icon.Save(System.IO.Path.Combine(output, "application-icon.png"), PngBitmapEncoderOptions.Default);
            }
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void SweepBoundsAndMotionEditorsDriveTheLiveInstrumentWithoutClampingRawReadings()
    {
        var window = new MainWindow();
        window.ViewModel.Section = GallerySection.RadialGauge;
        window.Show();
        try
        {
            using var initial = window.CaptureRenderedFrame();
            var page = Required<RadialGaugePage>(window, "RadialPage");
            var gauge = Required<RadialGauge>(page, "LiveGauge");
            Required<NumericUpDown>(page, "GaugeMinimumEditor").Value = -40;
            Required<NumericUpDown>(page, "GaugeMaximumEditor").Value = 160;
            Required<NumericUpDown>(page, "GaugeValueEditor").Value = 1000000;
            Assert.Equal(1000000, gauge.Value);
            Assert.Equal(160, gauge.EffectiveValue);
            Required<NumericUpDown>(page, "GaugeMinimumEditor").Value = 2000;
            Required<NumericUpDown>(page, "GaugeMaximumEditor").Value = 3000;
            Assert.Equal(1000000, gauge.Value);
            Assert.Equal(3000, gauge.EffectiveValue);
            Required<NumericUpDown>(page, "GaugeMinimumEditor").Value = -40;
            Required<NumericUpDown>(page, "GaugeMaximumEditor").Value = 160;
            window.ViewModel.GaugeScenario = GaugeScenario.AboveRange;
            Assert.Equal(210, gauge.Value);
            window.ViewModel.GaugeValue = 73.25;
            window.ViewModel.GaugeScenario = GaugeScenario.Custom;
            Assert.Equal(73.25, gauge.Value);
            Required<TabControl>(page, "InspectorTabs").SelectedIndex = 1;
            using var appearance = window.CaptureRenderedFrame();
            Required<NumericUpDown>(page, "GaugeSweepEditor").Value = 155.5m;
            Required<CheckBox>(page, "GaugeDirectionEditor").IsChecked = true;
            Assert.Equal(-155.5, gauge.SweepAngle);
            Assert.Equal(155.5, Required<Slider>(page, "GaugeSweepSlider").Value);
            Required<Slider>(page, "GaugeSweepSlider").Value = 360;
            Assert.Equal(-360, gauge.SweepAngle);
            Required<CheckBox>(page, "GaugeDirectionEditor").IsChecked = false;
            Assert.Equal(360, gauge.SweepAngle);
            Required<NumericUpDown>(page, "GaugeMajorTicksEditor").Value = 17;
            Assert.Equal(17, gauge.MajorTickCount);
            Required<TabControl>(page, "InspectorTabs").SelectedIndex = 2;
            using var style = window.CaptureRenderedFrame();
            Required<CheckBox>(page, "GaugeNeedleEditor").IsChecked = false;
            Required<CheckBox>(page, "GaugeValueVisibilityEditor").IsChecked = false;
            Assert.False(gauge.ShowNeedle);
            Assert.False(gauge.ShowValue);
            Required<CheckBox>(page, "GaugeNeedleEditor").IsChecked = true;
            Required<CheckBox>(page, "GaugeValueVisibilityEditor").IsChecked = true;
            Required<TabControl>(page, "InspectorTabs").SelectedIndex = 0;
            using var reading = window.CaptureRenderedFrame();
            Required<NumericUpDown>(page, "GaugeDurationEditor").Value = 600;
            Assert.Equal(TimeSpan.FromMilliseconds(600), gauge.AnimationDuration);
            Required<ComboBox>(page, "GaugeEasingEditor").SelectedItem = GaugeAnimationEasing.Linear;
            Assert.Equal(GaugeAnimationEasing.Linear, gauge.AnimationEasing);
            using var configured = window.CaptureRenderedFrame();
            var presenter = Assert.Single(gauge.GetVisualDescendants().OfType<RadialGaugePresenter>());
            var motion = Required<Button>(page, "GaugeMotionButton");
            Activate(window, motion);
            Assert.True(gauge.IsAnimationEnabled);
            Assert.Equal(-20, gauge.Value);
            Assert.NotEqual(0.1, presenter.VisualProgress);
            var reducedMotion = Required<CheckBox>(page, "GaugeReducedMotionEditor");
            Activate(window, reducedMotion);
            Assert.True(reducedMotion.IsChecked);
            Assert.True(gauge.ReducedMotion);
            Assert.Equal(0.1, presenter.VisualProgress, 8);
            Assert.False(motion.IsEffectivelyEnabled);
            Assert.False(Required<CheckBox>(page, "GaugeAnimateEditor").IsEffectivelyEnabled);
            Assert.False(Required<ComboBox>(page, "GaugeEasingEditor").IsEffectivelyEnabled);
            window.ViewModel.GaugeValue = 140;
            Assert.Equal(0.9, presenter.VisualProgress, 8);
            Activate(window, reducedMotion);
            Assert.False(gauge.ReducedMotion);
            window.ViewModel.GaugeValue = 20;
            Assert.NotEqual(0.3, presenter.VisualProgress, 8);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(GalleryBrightness.Light)]
    [InlineData(GalleryBrightness.Dark)]
    public void AdvancedEditorsUpdateFormattingRangesDimensionsAndBrushesAndResetRestoresTheTheme(GalleryBrightness brightness)
    {
        var window = new MainWindow();
        window.ViewModel.Section = GallerySection.RadialGauge;
        window.ViewModel.SelectedGaugeLook = GaugeLook.All[0];
        window.ViewModel.Brightness = brightness;
        window.Show();
        try
        {
            using var initial = window.CaptureRenderedFrame();
            var page = Required<RadialGaugePage>(window, "RadialPage");
            var gauge = Required<RadialGauge>(page, "LiveGauge");
            var defaults = GaugeEditing.EditedProperties.ToDictionary(property => property, property => gauge.GetValue(property));
            var tabs = Required<TabControl>(page, "InspectorTabs");
            tabs.SelectedIndex = 1;
            using var scale = window.CaptureRenderedFrame();
            Required<NumericUpDown>(page, "MinorTicksEditor").Value = 7;
            Required<CheckBox>(page, "TickLabelsEditor").IsChecked = false;
            Required<TextBox>(page, "TickFormatEditor").Text = "F2";
            tabs.SelectedIndex = 2;
            using var style = window.CaptureRenderedFrame();
            Required<TextBox>(page, "LabelEditor").Text = "Outlet torque";
            Required<ComboBox>(page, "CultureEditor").SelectedItem = CultureInfo.GetCultureInfo("de-DE");
            Required<ComboBox>(page, "MessagesEditor").SelectedItem = GaugeEditing.Messages[1];
            Required<TextBox>(page, "GaugeFormatEditor").Text = "F2";
            Assert.Equal("Outlet torque", gauge.Label);
            Assert.Equal(7, gauge.MinorTickCount);
            Assert.Equal("62,50", gauge.FormattedValue);
            Assert.Equal("F2", gauge.TickLabelFormat);
            window.ViewModel.GaugeScenario = GaugeScenario.Missing;
            Assert.Equal("N/A", gauge.FormattedValue);
            window.ViewModel.GaugeScenario = GaugeScenario.Normal;
            using var noLabels = window.CaptureRenderedFrame();
            var presenter = Assert.Single(gauge.GetVisualDescendants().OfType<RadialGaugePresenter>());
            Assert.Empty(presenter.LabelBounds);
            tabs.SelectedIndex = 1;
            Required<Expander>(page, "RangeOptions").IsExpanded = true;
            using var rangeFrame = window.CaptureRenderedFrame();
            var header = Assert.Single(Required<Expander>(page, "RangeOptions").GetVisualDescendants().OfType<ToggleButton>(),
                button => button.Name == "ExpanderHeader");
            Assert.True(ThemeTests.Contrast(BrushColor(header.Foreground), BrushColor(header.Background)) >= 4.5);
            Activate(window, Required<Button>(page, "AddRangeButton"));
            Assert.Equal(4, window.ViewModel.GaugeRanges.Count);
            using var addedRange = window.CaptureRenderedFrame();
            var range = window.ViewModel.GaugeRanges[^1];
            var rangeInputs = page.GetVisualDescendants().OfType<NumericUpDown>()
                .Where(editor => ReferenceEquals(editor.DataContext, range)).ToArray();
            Assert.Equal(2, rangeInputs.Length);
            rangeInputs[0].Value = 50;
            rangeInputs[1].Value = 65;
            var severity = Assert.Single(page.GetVisualDescendants().OfType<ComboBox>(),
                editor => ReferenceEquals(editor.DataContext, range));
            severity.SelectedItem = ThresholdSeverity.Critical;
            Assert.Same(range, gauge.ActiveRange);
            var legend = Required<RangeLegend>(page, "GaugeRangeLegend");
            using var legendFrame = window.CaptureRenderedFrame();
            Assert.Contains(legend.GetVisualDescendants().OfType<TextBlock>(),
                text => text.Text?.Contains("New range", StringComparison.Ordinal) == true);
            var remove = Assert.Single(page.GetVisualDescendants().OfType<Button>(),
                button => ReferenceEquals(button.DataContext, range) && Equals(button.Content, "Remove range"));
            Activate(window, remove);
            Assert.Equal(3, window.ViewModel.GaugeRanges.Count);
            Assert.NotSame(range, gauge.ActiveRange);
            Required<Expander>(page, "RangeOptions").IsExpanded = false;
            tabs.SelectedIndex = 2;
            Required<Expander>(page, "DimensionOptions").IsExpanded = true;
            using var dimensions = window.CaptureRenderedFrame();
            var dimensionEdits = new (string Name, StyledProperty<double> Property, decimal Value)[]
            {
                ("TrackThicknessEditor", RadialGauge.TrackThicknessProperty, 7),
                ("RangeThicknessEditor", RadialGauge.RangeThicknessProperty, 4),
                ("MajorTickLengthEditor", RadialGauge.MajorTickLengthProperty, 12),
                ("MinorTickLengthEditor", RadialGauge.MinorTickLengthProperty, 6),
                ("TickThicknessEditor", RadialGauge.TickThicknessProperty, 2),
                ("NeedleThicknessEditor", RadialGauge.NeedleThicknessProperty, 3),
                ("ValueFontSizeEditor", RadialGauge.ValueFontSizeProperty, 30),
                ("TickFontSizeEditor", RadialGauge.TickFontSizeProperty, 11),
            };
            foreach (var (name, property, value) in dimensionEdits)
            {
                Required<NumericUpDown>(page, name).Value = value;
                Assert.Equal((double)value, gauge.GetValue(property));
            }

            Required<Expander>(page, "DimensionOptions").IsExpanded = false;
            Required<Expander>(page, "BrushOptions").IsExpanded = true;
            using var colors = window.CaptureRenderedFrame();
            var brushProperties = GaugeEditing.EditedProperties.Where(property => property.PropertyType == typeof(IBrush)).ToArray();
            Assert.Equal(8, brushProperties.Length);
            foreach (var property in brushProperties)
            {
                Required<TextBox>(page, property.Name + "Editor").Text = "#FF12AB34";
                Assert.Equal(Color.Parse("#FF12AB34"), BrushColor(gauge.GetValue(property) as IBrush));
            }

            var valueBrush = Required<TextBox>(page, "ValueBrushEditor");
            valueBrush.Text = "not a color";
            Assert.True(DataValidationErrors.GetHasErrors(valueBrush));
            Assert.Equal(Color.Parse("#FF12AB34"), BrushColor(gauge.ValueBrush));
            Activate(window, Required<Button>(page, "GaugeResetButton"));
            using var reset = window.CaptureRenderedFrame();
            Assert.All(defaults, item => Assert.Equal(item.Value, gauge.GetValue(item.Key)));
            Assert.False(DataValidationErrors.GetHasErrors(valueBrush));
            Assert.Equal(62.5.ToString("F1", CultureInfo.CurrentCulture), gauge.FormattedValue);
            Assert.Equal(3, window.ViewModel.GaugeRanges.Count);
            Assert.Equal("Line pressure", gauge.Label);
            Assert.Equal("Line pressure", Required<TextBox>(page, "LabelEditor").Text);
            valueBrush.Text = "not a color";
            Assert.True(DataValidationErrors.GetHasErrors(valueBrush));
            Activate(window, Required<Button>(page, "GaugeResetButton"));
            Assert.False(DataValidationErrors.GetHasErrors(valueBrush));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void SustainedPlaybackAndRedundantEditorUpdatesDoNotPauseTheSignal()
    {
        var window = new MainWindow();
        window.ViewModel.Section = GallerySection.RadialGauge;
        window.ViewModel.SelectedGaugeLook = GaugeLook.All[0];
        // Only the test's own AdvanceGauge calls may move the signal; real timer ticks would depend on runner speed.
        window.SimulationInterval = TimeSpan.FromDays(1);
        window.Show();
        try
        {
            using var initial = window.CaptureRenderedFrame();
            var page = Required<RadialGaugePage>(window, "RadialPage");
            var gauge = Required<RadialGauge>(page, "LiveGauge");
            window.ViewModel.IsGaugePlaying = true;
            for (var index = 0; index < 30; index++)
            {
                window.ViewModel.AdvanceGauge();
                window.ViewModel.GaugeValue = window.ViewModel.GaugeValue;
                using var frame = window.CaptureRenderedFrame();
                Assert.True(window.IsSimulationActive);
                Assert.Equal(window.ViewModel.GaugeReading, gauge.Value);
            }

            Assert.InRange(gauge.Value, 80, 95);
            Required<NumericUpDown>(page, "GaugeValueEditor").Value = 25;
            Assert.False(window.IsSimulationActive);
            Assert.Equal(25, gauge.Value);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(GalleryBrightness.Light, 1.0)]
    [InlineData(GalleryBrightness.Light, 1.25)]
    [InlineData(GalleryBrightness.Light, 1.5)]
    [InlineData(GalleryBrightness.Light, 2.0)]
    [InlineData(GalleryBrightness.Dark, 1.0)]
    [InlineData(GalleryBrightness.Dark, 1.25)]
    [InlineData(GalleryBrightness.Dark, 1.5)]
    [InlineData(GalleryBrightness.Dark, 2.0)]
    public void PlaygroundInputTextIsCenteredAndRemainsEditable(GalleryBrightness brightness, double scaling)
    {
        var window = new MainWindow();
        window.ViewModel.Section = GallerySection.RadialGauge;
        window.ViewModel.Brightness = brightness;
        window.SetRenderScaling(scaling);
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            var page = Required<RadialGaugePage>(window, "RadialPage");
            var editor = Assert.IsType<NumericUpDown>(page.FindControl<NumericUpDown>("GaugeValueEditor"));
            var textBox = Assert.Single(editor.GetVisualDescendants().OfType<TextBox>());
            AssertTextCentered(textBox);

            var scenario = Assert.IsType<ComboBox>(page.FindControl<ComboBox>("GaugeScenarioPicker"));
            var selection = Assert.Single(scenario.GetVisualDescendants().OfType<ContentControl>(),
                control => control.Name == "ContentPresenter");
            var selectedText = Assert.Single(selection.GetVisualDescendants().OfType<TextBlock>(),
                block => block.Text == "Normal operation");
            var selectedCenter = selectedText.TranslatePoint(
                new Point(selectedText.Bounds.Width / 2, selectedText.Bounds.Height / 2), selection)!.Value;
            Assert.InRange(Math.Abs(selectedCenter.X - (selection.Bounds.Width / 2)), 0, 1.5);
            Assert.InRange(Math.Abs(selectedCenter.Y - (selection.Bounds.Height / 2)), 0, 1.5);

            textBox.Focus();
            textBox.SelectAll();
            window.KeyTextInput("71");
            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, "\r");
            window.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, "\r");
            Assert.Equal(71m, editor.Value);
            Assert.Equal(71, window.ViewModel.GaugeReading);
            editor.Value = 140;
            using var maximum = window.CaptureRenderedFrame();
            AssertTextCentered(textBox);

            var tabs = Assert.IsType<TabControl>(page.FindControl<TabControl>("InspectorTabs"));
            tabs.SelectedIndex = 1;
            using var appearance = window.CaptureRenderedFrame();
            var angle = Assert.IsType<NumericUpDown>(page.FindControl<NumericUpDown>("GaugeAngleEditor"));
            angle.Value = 360;
            using var fullAngle = window.CaptureRenderedFrame();
            AssertTextCentered(Assert.Single(angle.GetVisualDescendants().OfType<TextBox>()));
            tabs.SelectedIndex = 2;
            using var style = window.CaptureRenderedFrame();
            var unit = Assert.IsType<TextBox>(page.FindControl<TextBox>("GaugeUnitEditor"));
            AssertTextCentered(unit);
            window.ViewModel.GaugeUnit = string.Empty;
            using var emptyUnit = window.CaptureRenderedFrame();
            var placeholder = Assert.Single(unit.GetVisualDescendants().OfType<TextBlock>(),
                block => block.Name == "PART_Placeholder" && block.IsVisible);
            Assert.Equal(TextAlignment.Center, placeholder.TextAlignment);
            Assert.Equal(1, placeholder.Opacity);
            Assert.True(ThemeTests.Contrast(BrushColor(placeholder.Foreground), BrushColor(unit.Background)) >= 4.5);
            var placeholderCenter = placeholder.TranslatePoint(
                new Point(placeholder.Bounds.Width / 2, placeholder.Bounds.Height / 2), unit)!.Value;
            Assert.InRange(Math.Abs(placeholderCenter.X - (unit.Bounds.Width / 2)), 0, 1.5);
            Assert.InRange(Math.Abs(placeholderCenter.Y - (unit.Bounds.Height / 2)), 0, 1.5);
            unit.Focus();
            unit.SelectAll();
            window.KeyTextInput("bar");
            Assert.Equal("bar", window.ViewModel.GaugeUnit);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(DialariumPalette.Modern, GalleryBrightness.Light)]
    [InlineData(DialariumPalette.Modern, GalleryBrightness.Dark)]
    [InlineData(DialariumPalette.Industrial, GalleryBrightness.Light)]
    [InlineData(DialariumPalette.Industrial, GalleryBrightness.Dark)]
    [InlineData(DialariumPalette.Classic, GalleryBrightness.Light)]
    [InlineData(DialariumPalette.Classic, GalleryBrightness.Dark)]
    public void InputFocusAndSpinnerInteractionsRemainClearAndUsable(DialariumPalette palette, GalleryBrightness brightness)
    {
        var window = new MainWindow();
        window.ViewModel.Section = GallerySection.RadialGauge;
        window.ViewModel.SelectedGaugeLook = GaugeLook.All[0];
        window.ViewModel.Palette = palette;
        window.ViewModel.Brightness = brightness;
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            var page = Required<RadialGaugePage>(window, "RadialPage");
            var editor = Assert.IsType<NumericUpDown>(page.FindControl<NumericUpDown>("GaugeValueEditor"));
            var textBox = Assert.Single(editor.GetVisualDescendants().OfType<TextBox>());
            var normalBorder = BrushColor(editor.BorderBrush);
            Assert.True(textBox.Focus());
            Assert.True(editor.IsKeyboardFocusWithin);
            Assert.NotEqual(normalBorder, BrushColor(editor.BorderBrush));
            Assert.True(ThemeTests.Contrast(BrushColor(editor.Foreground), BrushColor(editor.Background)) >= 4.5);
            Assert.True(ThemeTests.Contrast(BrushColor(textBox.SelectionForegroundBrush), BrushColor(textBox.SelectionBrush)) >= 4.5);
            Assert.True(ThemeTests.Contrast(BrushColor(editor.BorderBrush), BrushColor(editor.Background)) >= 3);

            var increase = Assert.Single(editor.GetVisualDescendants().OfType<RepeatButton>(),
                button => button.Name == "PART_IncreaseButton");
            var decrease = Assert.Single(editor.GetVisualDescendants().OfType<RepeatButton>(),
                button => button.Name == "PART_DecreaseButton");
            var increasePresenter = Assert.Single(increase.GetVisualDescendants().OfType<ContentPresenter>());
            var normalBackground = BrushColor(increasePresenter.Background);
            var point = increase.TranslatePoint(new Point(increase.Bounds.Width / 2, increase.Bounds.Height / 2), window)!.Value;
            window.MouseMove(point, RawInputModifiers.None);
            Assert.NotEqual(normalBackground, BrushColor(increasePresenter.Background));
            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
            Assert.Equal(62.6m, editor.Value);
            Assert.Equal(62.6, window.ViewModel.GaugeReading, 8);

            editor.Maximum = 140;
            editor.Value = editor.Maximum;
            Assert.False(increase.IsEffectivelyEnabled);
            Assert.True(decrease.IsEffectivelyEnabled);
            Assert.True(increasePresenter.Opacity < 1);
            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
            Assert.Equal(140m, editor.Value);
            point = decrease.TranslatePoint(new Point(decrease.Bounds.Width / 2, decrease.Bounds.Height / 2), window)!.Value;
            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
            Assert.Equal(139.9m, editor.Value);

            Assert.True(textBox.Focus());
            Assert.True(editor.IsKeyboardFocusWithin);
            DataValidationErrors.SetError(editor, new DataValidationException("Invalid input"));
            Assert.NotEqual(normalBorder, BrushColor(editor.BorderBrush));
            Assert.NotEqual(BrushColor(textBox.CaretBrush), BrushColor(editor.BorderBrush));
            Assert.True(ThemeTests.Contrast(BrushColor(editor.BorderBrush), BrushColor(editor.Background)) >= 3);
            using var invalidInput = window.CaptureRenderedFrame();
            var message = Assert.Single(editor.GetVisualDescendants().OfType<TextBlock>(),
                block => block.Text == "Invalid input");
            var inspector = Assert.IsType<Border>(page.FindControl<Border>("GaugeInspector"));
            Assert.True(ThemeTests.Contrast(BrushColor(message.Foreground), BrushColor(inspector.Background)) >= 4.5);
            DataValidationErrors.SetError(editor, null);

            var scenario = Assert.IsType<ComboBox>(page.FindControl<ComboBox>("GaugeScenarioPicker"));
            Assert.True(scenario.Focus(NavigationMethod.Tab));
            var highlight = Assert.Single(scenario.GetVisualDescendants().OfType<Border>(),
                element => element.Name == "HighlightBackground");
            var focusBorder = BrushColor(highlight.BorderBrush);
            DataValidationErrors.SetError(scenario, new ArgumentException("Invalid scenario"));
            Assert.NotEqual(focusBorder, BrushColor(highlight.BorderBrush));
            var comboBackground = Assert.Single(scenario.GetVisualDescendants().OfType<Border>(),
                element => element.Name == "Background");
            Assert.Equal(BrushColor(comboBackground.BorderBrush), BrushColor(highlight.BorderBrush));
            Assert.True(ThemeTests.Contrast(BrushColor(highlight.BorderBrush), BrushColor(comboBackground.Background)) >= 3);
            DataValidationErrors.SetError(scenario, null);
            var previousSelection = scenario.SelectedIndex;
            window.MouseMove(new Point(5, 5), RawInputModifiers.None);
            window.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
            window.KeyRelease(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
            Assert.True(scenario.IsDropDownOpen);
            using var dropdown = window.CaptureRenderedFrame();
            var selectedItem = Assert.IsType<ComboBoxItem>(scenario.ContainerFromIndex(previousSelection));
            var selectedPresenter = Assert.Single(selectedItem.GetVisualDescendants().OfType<ContentPresenter>());
            var popupBorder = Assert.Single(selectedItem.GetVisualAncestors().OfType<Border>(),
                border => border.Name == "PopupBorder");
            Assert.True(popupBorder.CornerRadius.TopLeft >= 10);
            Assert.True(selectedItem.TranslatePoint(default, popupBorder)!.Value.X >= 6);
            var play = Assert.IsType<Button>(page.FindControl<Button>("GaugePlayButton"));
            Assert.Equal(BrushColor(play.Background), BrushColor(selectedPresenter.Background));
            Assert.True(ThemeTests.Contrast(BrushColor(selectedPresenter.Foreground),
                BrushColor(selectedPresenter.Background)) >= 4.5);

            var nextItem = Assert.IsType<ComboBoxItem>(scenario.ContainerFromIndex(previousSelection + 1));
            var nextPresenter = Assert.Single(nextItem.GetVisualDescendants().OfType<ContentPresenter>());
            var itemBackground = BrushColor(nextPresenter.Background);
            var popupTop = Assert.IsAssignableFrom<TopLevel>(TopLevel.GetTopLevel(nextItem));
            point = nextItem.TranslatePoint(new Point(nextItem.Bounds.Width / 2, nextItem.Bounds.Height / 2), popupTop)!.Value;
            popupTop.MouseMove(point, RawInputModifiers.None);
            Assert.NotEqual(itemBackground, BrushColor(nextPresenter.Background));
            Assert.True(ThemeTests.Contrast(BrushColor(nextPresenter.Foreground),
                BrushColor(nextPresenter.Background)) >= 4.5);
            popupTop.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            Assert.True(ThemeTests.Contrast(BrushColor(nextPresenter.Foreground),
                BrushColor(nextPresenter.Background)) >= 4.5);
            popupTop.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
            Assert.False(scenario.IsDropDownOpen);
            Assert.Equal(previousSelection + 1, scenario.SelectedIndex);

            Assert.True(scenario.Focus(NavigationMethod.Tab));
            window.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
            window.KeyRelease(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
            Assert.True(scenario.IsDropDownOpen);
            window.KeyPress(Key.Down, RawInputModifiers.None, PhysicalKey.ArrowDown, "");
            window.KeyRelease(Key.Down, RawInputModifiers.None, PhysicalKey.ArrowDown, "");
            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, "\r");
            window.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, "\r");
            Assert.False(scenario.IsDropDownOpen);
            Assert.Equal(previousSelection + 2, scenario.SelectedIndex);

            var tabs = Assert.IsType<TabControl>(page.FindControl<TabControl>("InspectorTabs"));
            tabs.SelectedIndex = 2;
            using var appearance = window.CaptureRenderedFrame();
            var unit = Assert.IsType<TextBox>(page.FindControl<TextBox>("GaugeUnitEditor"));
            var border = Assert.Single(unit.GetVisualDescendants().OfType<Border>(),
                element => element.Name == "PART_BorderElement");
            var unitBorder = BrushColor(border.BorderBrush);
            Assert.True(unit.Focus());
            Assert.NotEqual(unitBorder, BrushColor(border.BorderBrush));
            DataValidationErrors.SetError(unit, new ArgumentException("Invalid unit"));
            Assert.NotEqual(BrushColor(unit.CaretBrush), BrushColor(border.BorderBrush));
            DataValidationErrors.SetError(unit, null);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void PlaygroundEditorsExposeValuesAndPausePlaybackWhenEdited()
    {
        var window = new MainWindow();
        window.ViewModel.SelectedGaugeLook = GaugeLook.All[0];
        window.Show();
        try
        {
            window.ViewModel.Section = GallerySection.RadialGauge;
            using var frame = window.CaptureRenderedFrame();
            var page = Required<RadialGaugePage>(window, "RadialPage");
            var slider = Assert.IsType<Slider>(page.FindControl<Slider>("GaugeValueSlider"));
            var editor = Assert.IsType<NumericUpDown>(page.FindControl<NumericUpDown>("GaugeValueEditor"));
            window.ViewModel.IsGaugePlaying = true;
            window.ViewModel.AdvanceGauge();
            Assert.True(window.IsSimulationActive);
            slider.Value = 42.5;
            Assert.Equal(42.5m, editor.Value);
            Assert.Equal(42.5, window.ViewModel.GaugeReading);
            Assert.False(window.IsSimulationActive);
            editor.Value = 76.2m;
            Assert.Equal(76.2, slider.Value, 8);
            Assert.Equal(GaugeScenario.Custom, window.ViewModel.GaugeScenario);
            slider.Focus();
            window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, "");
            window.KeyRelease(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, "");
            Assert.Equal(76.3, slider.Value, 8);
            Assert.Equal(76.3m, editor.Value);
            window.ViewModel.GaugeScenario = GaugeScenario.Missing;
            editor.Value = 63;
            Assert.Equal(63, window.ViewModel.GaugeReading);
            var tabs = Assert.IsType<TabControl>(page.FindControl<TabControl>("InspectorTabs"));
            tabs.SelectedIndex = 1;
            window.UpdateLayout();
            var angle = Assert.IsType<NumericUpDown>(page.FindControl<NumericUpDown>("GaugeAngleEditor"));
            angle.Value = 90;
            Assert.Equal(90, window.ViewModel.GaugeStartAngle);
            tabs.SelectedIndex = 0;
            window.Width = 720;
            using var narrow = window.CaptureRenderedFrame();
            var inspector = Assert.IsType<Border>(page.FindControl<Border>("GaugeInspector"));
            Assert.Equal(1, Grid.GetRow(inspector));
            Activate(window, Assert.IsType<Button>(page.FindControl<Button>("GaugeResetButton")));
            Assert.Equal(62.5, window.ViewModel.GaugeReading);
            Assert.Equal(100, window.ViewModel.GaugeMaximum);
            Assert.Equal(225, window.ViewModel.GaugeStartAngle);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void SearchableNavigationOpensLiveInstrumentsAndKeepsUpcomingOnesInert()
    {
        var window = new MainWindow();
        window.Show();
        try
        {
            using var overview = window.CaptureRenderedFrame();
            var navigation = Required<ListBox>(window, "Navigation");
            var upcoming = Assert.IsType<ListBoxItem>(navigation.ContainerFromItem(
                window.ViewModel.NavigationItems.First(entry => entry.Title == "DigitalDisplay")));
            Assert.False(upcoming.IsEffectivelyEnabled);
            var header = Assert.IsType<ListBoxItem>(navigation.ContainerFromItem(
                window.ViewModel.NavigationItems.First(entry => entry.IsHeader)));
            Assert.False(header.IsEffectivelyEnabled);
            window.ViewModel.SelectedNavigationEntry = window.ViewModel.NavigationItems.First(entry => entry.Title == "DigitalDisplay");
            Assert.Equal(GallerySection.Overview, window.ViewModel.Section);

            var catalogue = Required<ItemsControl>(window, "InstrumentCatalogue");
            var cards = catalogue.GetVisualDescendants().OfType<Button>().ToArray();
            Assert.Equal(NavigationEntry.All.Count(entry => entry.IsInstrument), cards.Length);
            Assert.Equal(2, cards.Count(card => card.IsEffectivelyEnabled));
            Activate(window, Assert.Single(cards, card => card.DataContext is NavigationEntry { Section: GallerySection.RadialGauge }));
            Assert.Equal(GallerySection.RadialGauge, window.ViewModel.Section);
            Assert.Equal("RadialGauge", window.ViewModel.BreadcrumbCurrent);
            Assert.Same(navigation.SelectedItem, window.ViewModel.SelectedNavigationEntry);
            window.ViewModel.Section = GallerySection.Overview;

            var search = Required<TextBox>(window, "NavigationSearch");
            window.KeyPress(Key.K, OperatingSystem.IsMacOS() ? RawInputModifiers.Meta : RawInputModifiers.Control,
                PhysicalKey.K, "k");
            Assert.True(search.IsFocused);
            window.KeyTextInput("radial");
            Assert.Equal("radial", window.ViewModel.NavigationFilter);
            Assert.Equal(["Instrumentation", "RadialGauge"], window.ViewModel.NavigationItems.Select(entry => entry.Title));
            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, "\r");
            Assert.Equal(GallerySection.RadialGauge, window.ViewModel.Section);
            window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, "");
            Assert.Equal(string.Empty, window.ViewModel.NavigationFilter);
            Assert.Equal(NavigationEntry.All.Count, window.ViewModel.NavigationItems.Count);

            window.ViewModel.NavigationFilter = "no such instrument";
            using var empty = window.CaptureRenderedFrame();
            Assert.False(window.ViewModel.HasNavigationResults);
            Assert.True(Required<StackPanel>(window, "NavigationEmpty").IsVisible);
            Assert.Equal(GallerySection.RadialGauge, window.ViewModel.Section);
            window.ViewModel.NavigationFilter = string.Empty;

            Required<ListBox>(window, "PalettePicker").SelectedItem = DialariumPalette.Industrial;
            Required<ListBox>(window, "BrightnessPicker").SelectedItem = GalleryBrightness.Light;
            window.UpdateLayout();
            Assert.Equal(DialariumPalette.Industrial, window.ViewModel.Palette);
            Assert.Equal(ThemeVariant.Light, window.ActualThemeVariant);
            Assert.Contains("controls:RadialGauge", window.ViewModel.ExampleSource, StringComparison.Ordinal);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ChromelessWindowKeepsDragAreasInteractiveControlsAndWindowButtons()
    {
        var window = new MainWindow();
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            Assert.True(window.ExtendClientAreaToDecorationsHint);
            Assert.Equal(WindowDecorationsElementRole.TitleBar,
                WindowDecorationProperties.GetElementRole(Required<Border>(window, "TitleBar")));
            Assert.Equal(WindowDecorationsElementRole.TitleBar,
                WindowDecorationProperties.GetElementRole(Required<Border>(window, "SidebarDragArea")));
            foreach (var name in new[] { "PalettePicker", "BrightnessPicker", "CompactNavigation", "MaximizeButton", "CloseButton" })
            {
                Assert.Equal(WindowDecorationsElementRole.User, WindowDecorationProperties.GetElementRole(window.FindControl<Control>(name)!));
            }

            Assert.Equal(!OperatingSystem.IsMacOS(), Required<StackPanel>(window, "WindowButtons").IsVisible);

            var maximize = Required<Button>(window, "MaximizeButton");
            maximize.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(WindowState.Maximized, window.WindowState);
            Assert.Equal("Restore window", AutomationProperties.GetName(maximize));
            maximize.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(WindowState.Normal, window.WindowState);
            Assert.Equal("Maximize window", AutomationProperties.GetName(maximize));
            Required<Button>(window, "MinimizeButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(WindowState.Minimized, window.WindowState);

            var closed = false;
            window.Closed += (_, _) => closed = true;
            Required<Button>(window, "CloseButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.True(closed);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(1280)]
    [InlineData(720)]
    public void AppearanceIconsSupportClickKeyboardProgrammaticChangesAndReducedMotion(int width)
    {
        var window = new MainWindow { Width = width };
        window.Show();
        try
        {
            using var initial = window.CaptureRenderedFrame();
            var palettes = Required<ListBox>(window, "PalettePicker");
            var modes = Required<ListBox>(window, "BrightnessPicker");
            Assert.Equal(Enum.GetValues<DialariumPalette>().Length, palettes.ItemCount);
            Assert.Equal(3, modes.ItemCount);
            foreach (var value in Enum.GetValues<DialariumPalette>())
            {
                var item = Assert.IsType<ListBoxItem>(palettes.ContainerFromItem(value));
                Assert.Equal(value.ToString(), AutomationProperties.GetName(item));
                var point = item.TranslatePoint(new Point(item.Bounds.Width / 2, item.Bounds.Height / 2), window)!.Value;
                Assert.InRange(point.X, 0, window.Bounds.Width);
                window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
                window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
                Assert.Equal(value, window.ViewModel.Palette);
            }

            var light = Assert.IsType<ListBoxItem>(modes.ContainerFromItem(GalleryBrightness.Light));
            Assert.Equal("Light", AutomationProperties.GetName(light));
            var lightPoint = light.TranslatePoint(new Point(light.Bounds.Width / 2, light.Bounds.Height / 2), window)!.Value;
            Assert.InRange(lightPoint.X, 0, window.Bounds.Width);
            window.MouseDown(lightPoint, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(lightPoint, MouseButton.Left, RawInputModifiers.None);
            Assert.Equal(GalleryBrightness.Light, window.ViewModel.Brightness);
            Assert.Equal(ThemeVariant.Light, window.ActualThemeVariant);
            window.ViewModel.Brightness = GalleryBrightness.System;
            window.ViewModel.Palette = DialariumPalette.Modern;
            using var updated = window.CaptureRenderedFrame();
            Assert.Equal(GalleryBrightness.System, modes.SelectedItem);
            Assert.Equal(DialariumPalette.Modern, palettes.SelectedItem);
            palettes.SelectedItem = null;
            modes.SelectedItem = null;
            Assert.Equal(DialariumPalette.Modern, palettes.SelectedItem);
            Assert.Equal(GalleryBrightness.System, modes.SelectedItem);
            var modern = Assert.IsType<ListBoxItem>(palettes.ContainerFromItem(DialariumPalette.Modern));
            Assert.True(modern.Focus());
            window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
            window.KeyRelease(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
            Assert.Equal(DialariumPalette.Industrial, window.ViewModel.Palette);
            var selected = Assert.IsType<ListBoxItem>(palettes.ContainerFromItem(DialariumPalette.Industrial));
            var presenter = Assert.Single(selected.GetVisualDescendants().OfType<ContentPresenter>(),
                control => control.Name == "PART_ContentPresenter");
            Assert.NotEmpty(presenter.Transitions!);
            FoundationRenderingTests.CaptureReviewFrame(window, $"appearance-icons-{width}");
            window.ViewModel.ReducedMotion = true;
            using var reduced = window.CaptureRenderedFrame();
            Assert.True(presenter.Transitions is null || presenter.Transitions.Count == 0);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void RadialPlaygroundInitiallyShowsTheHaloInsightLookWithWarmHistory()
    {
        var window = new MainWindow();
        window.ViewModel.Section = GallerySection.RadialGauge;
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            var page = Required<RadialGaugePage>(window, "RadialPage");
            var gauge = Required<RadialGauge>(page, "LiveGauge");
            Assert.Same(GaugeLook.Flagship, window.ViewModel.SelectedGaugeLook);
            Assert.Equal("Cell temperature", gauge.Label);
            Assert.Equal(41, gauge.Value);
            Assert.Equal(RadialGaugeValueStyle.Halo, gauge.ValueStyle);
            Assert.True(gauge.ShowHistory);
            Assert.True(gauge.HasSetpoint);
            // A replayed warm-up minute makes the trail, rate, prediction, and history visible before Play.
            Assert.True(gauge.History.Count > 500);
            Assert.True(gauge.HasTrend);
            Assert.True(gauge.HasPrediction);
            Assert.True(gauge.RatePerSecond > 0);
            FoundationRenderingTests.CaptureReviewFrame(window, "radialgauge-default-halo-insight");
            page.UpdateXaml();
            Assert.Contains("ShowHistory=\"True\"", window.ViewModel.ExampleSource, StringComparison.Ordinal);
            Assert.Contains("Setpoint=\"40\"", window.ViewModel.ExampleSource, StringComparison.Ordinal);
            window.ViewModel.Palette = DialariumPalette.Classic;
            using var changed = window.CaptureRenderedFrame();
            Assert.Same(GaugeLook.Flagship, window.ViewModel.SelectedGaugeLook);
            Assert.Equal(DialariumPalette.Classic, Required<ListBox>(window, "PalettePicker").SelectedItem);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void TouringSpeedAdaptsToBrightnessAndPreservesCustomBrushes()
    {
        var window = new MainWindow();
        window.ViewModel.Section = GallerySection.RadialGauge;
        window.ViewModel.SelectedGaugeLook = GaugeLook.RoadSpeed;
        window.ViewModel.Brightness = GalleryBrightness.Light;
        window.Show();
        try
        {
            using var light = window.CaptureRenderedFrame();
            var gauge = Required<RadialGauge>(Required<RadialGaugePage>(window, "RadialPage"), "LiveGauge");
            var lightText = Assert.IsAssignableFrom<ISolidColorBrush>(gauge.Foreground).Color;
            var lightTicks = Assert.IsAssignableFrom<ISolidColorBrush>(gauge.TickBrush).Color;
            gauge.ValueBrush = Brush.Parse("#FF123456");
            window.ViewModel.Brightness = GalleryBrightness.Dark;
            using var dark = window.CaptureRenderedFrame();
            Assert.NotEqual(lightText, Assert.IsAssignableFrom<ISolidColorBrush>(gauge.Foreground).Color);
            Assert.NotEqual(lightTicks, Assert.IsAssignableFrom<ISolidColorBrush>(gauge.TickBrush).Color);
            Assert.Equal(Color.Parse("#FF123456"), Assert.IsAssignableFrom<ISolidColorBrush>(gauge.ValueBrush).Color);
            Assert.Equal(Colors.Transparent, Assert.IsAssignableFrom<ISolidColorBrush>(gauge.Background).Color);
            window.ViewModel.ResetGauge();
            Assert.Equal(Color.Parse(GaugeLook.RoadSpeed.AutomotiveAccent!),
                Assert.IsAssignableFrom<ISolidColorBrush>(gauge.ValueBrush).Color);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(GallerySection.RadialGauge)]
    [InlineData(GallerySection.LinearGauge)]
    public void ReadoutNoteEditorUpdatesAndExportsTheGauge(GallerySection section)
    {
        var window = new MainWindow();
        window.ViewModel.Section = section;
        window.Show();
        try
        {
            using var initial = window.CaptureRenderedFrame();
            var page = section == GallerySection.RadialGauge
                ? (Control)Required<RadialGaugePage>(window, "RadialPage")
                : Required<LinearGaugePage>(window, "LinearPage");
            var gauge = section == GallerySection.RadialGauge
                ? (InstrumentGaugeBase)Required<RadialGauge>(page, "LiveGauge")
                : Required<LinearGauge>(page, "LiveGauge");
            Required<TabControl>(page, "InspectorTabs").SelectedIndex = 2;
            using var style = window.CaptureRenderedFrame();
            Required<TextBox>(page, "ReadoutNoteEditor").Text = "Target: <50>";
            using var edited = window.CaptureRenderedFrame();
            Assert.Equal("Target: <50>", gauge.ReadoutContent);
            Assert.True(gauge.HasReadoutContent);
            if (page is RadialGaugePage radial)
            {
                radial.UpdateXaml();
            }
            else
            {
                ((LinearGaugePage)page).UpdateXaml();
            }

            var source = window.ViewModel.ExampleSource;
            Assert.Contains("ReadoutContent=\"Target: &lt;50>\"", source, StringComparison.Ordinal);
            var root = (UserControl)AvaloniaRuntimeXamlLoader.Load(
                "<UserControl xmlns=\"https://github.com/avaloniaui\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" "
                + "xmlns:controls=\"using:Dialarium.Avalonia.Controls\" xmlns:collections=\"using:Avalonia.Collections\">"
                + source + "</UserControl>");
            Assert.Equal("Target: <50>", Assert.IsAssignableFrom<InstrumentGaugeBase>(root.Content).ReadoutContent);
            FoundationRenderingTests.CaptureReviewFrame(window, $"custom-readout-{section}".ToLowerInvariant());
            window.ViewModel.ResetGauge();
            Assert.False(gauge.HasReadoutContent);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ExampleXamlFollowsLooksAndEditsAndLoadsIntoAnEquivalentGauge()
    {
        var window = new MainWindow();
        window.ViewModel.Section = GallerySection.RadialGauge;
        window.ViewModel.SelectedGaugeLook = GaugeLook.All[0];
        window.Show();
        try
        {
            using var initial = window.CaptureRenderedFrame();
            Dispatcher.UIThread.RunJobs();
            var page = Required<RadialGaugePage>(window, "RadialPage");
            var gauge = Required<RadialGauge>(page, "LiveGauge");
            var essential = window.ViewModel.ExampleSource;
            Assert.Contains("Label=\"Line pressure\"", essential, StringComparison.Ordinal);
            Assert.Equal(essential, Required<SelectableTextBlock>(page, "GaugeXamlText").Text);
            // Theme setters, layout chrome, and system motion preferences are not part of the user's configuration.
            Assert.DoesNotContain("TrackBrush", essential, StringComparison.Ordinal);
            Assert.DoesNotContain("Padding", essential, StringComparison.Ordinal);
            Assert.DoesNotContain("ReducedMotion", essential, StringComparison.Ordinal);

            var plant = GaugeLook.All.First(look => look.Name == "Process plant");
            window.ViewModel.SelectedGaugeLook = plant;
            Dispatcher.UIThread.RunJobs();
            var source = window.ViewModel.ExampleSource;
            Assert.Contains($"Palette=\"{plant.Palette}\"", source, StringComparison.Ordinal);
            Assert.Contains($"Label=\"{plant.Label}\"", source, StringComparison.Ordinal);
            Assert.Contains("ValueColoring=\"All\"", source, StringComparison.Ordinal);
            Assert.All(plant.Ranges, range => Assert.Contains($"Label=\"{range.Label}\"", source, StringComparison.Ordinal));

            gauge.TrackThickness = 9;
            gauge.CriticalRangeBrush = Brushes.Magenta;
            gauge.Culture = CultureInfo.GetCultureInfo("de-DE");
            window.ViewModel.GaugeAnimationEasing = GaugeAnimationEasing.Linear;
            window.ViewModel.GaugeValue = 12.25;
            Dispatcher.UIThread.RunJobs();
            source = window.ViewModel.ExampleSource;
            Assert.Contains("TrackThickness=\"9\"", source, StringComparison.Ordinal);
            Assert.Contains("AnimationEasing=\"Linear\"", source, StringComparison.Ordinal);
            Assert.Contains("CriticalRangeBrush=\"#ffff00ff\"", source, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("\"de-DE\"", source, StringComparison.Ordinal);
            Assert.Equal(1, source.Split("xmlns:controls").Length - 1);
            Assert.DoesNotContain("<controls:RadialGauge xmlns", source, StringComparison.Ordinal);

            var root = (UserControl)AvaloniaRuntimeXamlLoader.Load(
                "<UserControl xmlns=\"https://github.com/avaloniaui\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" "
                + "xmlns:controls=\"using:Dialarium.Avalonia.Controls\" xmlns:collections=\"using:Avalonia.Collections\">"
                + source + "</UserControl>");
            var loaded = Assert.IsType<RadialGauge>(root.Content);
            Assert.Equal(gauge.Label, loaded.Label);
            Assert.Equal(gauge.Unit, loaded.Unit);
            Assert.Equal(gauge.Minimum, loaded.Minimum);
            Assert.Equal(gauge.Maximum, loaded.Maximum);
            Assert.Equal(12.25, loaded.Value);
            Assert.Equal(gauge.FormatString, loaded.FormatString);
            Assert.Equal(gauge.StartAngle, loaded.StartAngle);
            Assert.Equal(gauge.SweepAngle, loaded.SweepAngle);
            Assert.Equal(gauge.MajorTickCount, loaded.MajorTickCount);
            Assert.Equal(gauge.ShowNeedle, loaded.ShowNeedle);
            Assert.Equal(GaugeValueColoring.All, loaded.ValueColoring);
            Assert.Equal(9, loaded.TrackThickness);
            Assert.Equal(Colors.Magenta, Assert.IsAssignableFrom<ISolidColorBrush>(loaded.CriticalRangeBrush).Color);
            Assert.Equal(gauge.AnimationDuration, loaded.AnimationDuration);
            Assert.Equal(gauge.AnimationEasing, loaded.AnimationEasing);
            Assert.Equal(
                window.ViewModel.GaugeRanges.Select(range => (range.From, range.To, range.Severity, range.Label)),
                Assert.IsAssignableFrom<IEnumerable<GaugeRange>>(loaded.Ranges).Select(range => (range.From, range.To, range.Severity, range.Label)));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(GallerySection.RadialGauge)]
    [InlineData(GallerySection.LinearGauge)]
    public void GalleryStartsAndResetsWithEaseOut(GallerySection section)
    {
        var window = new MainWindow();
        window.ViewModel.Section = section;
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            InstrumentGaugeBase gauge = section == GallerySection.RadialGauge
                ? Required<RadialGauge>(Required<RadialGaugePage>(window, "RadialPage"), "LiveGauge")
                : Required<LinearGauge>(Required<LinearGaugePage>(window, "LinearPage"), "LiveGauge");
            Assert.Equal(GaugeAnimationEasing.EaseOut, gauge.AnimationEasing);
            window.ViewModel.GaugeAnimationEasing = GaugeAnimationEasing.Linear;
            Assert.Equal(GaugeAnimationEasing.Linear, gauge.AnimationEasing);
            window.ViewModel.ResetGauge();
            Assert.Equal(GaugeAnimationEasing.EaseOut, gauge.AnimationEasing);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void LooksApplyACompleteIndustryConfigurationAndResetReturnsToTheActiveLook()
    {
        var window = new MainWindow();
        window.ViewModel.Section = GallerySection.RadialGauge;
        window.Show();
        try
        {
            using var initial = window.CaptureRenderedFrame();
            var page = Required<RadialGaugePage>(window, "RadialPage");
            var gauge = Required<RadialGauge>(page, "LiveGauge");
            var picker = Required<ListBox>(page, "GaugeLookPicker");
            Assert.Equal(GaugeLook.Radial.Count, picker.ItemCount);
            Assert.Same(GaugeLook.Flagship, picker.SelectedItem);

            Required<TabControl>(page, "InspectorTabs").SelectedIndex = 2;
            Required<Expander>(page, "DimensionOptions").IsExpanded = true;
            using var expanded = window.CaptureRenderedFrame();
            Required<NumericUpDown>(page, "TrackThicknessEditor").Value = 3;
            Assert.Equal(3, gauge.TrackThickness);

            var robotics = GaugeLook.All.First(look => look.Name == "Robotics");
            var card = Assert.IsType<ListBoxItem>(picker.ContainerFromItem(robotics));
            card.BringIntoView();
            using var scrolled = window.CaptureRenderedFrame();
            var point = card.TranslatePoint(new Point(card.Bounds.Width / 2, card.Bounds.Height / 2), window)!.Value;
            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
            using var applied = window.CaptureRenderedFrame();
            Assert.Same(robotics, window.ViewModel.SelectedGaugeLook);
            Assert.Equal(robotics.Palette, window.ViewModel.Palette);
            Assert.Equal(robotics.Label, gauge.Label);
            Assert.Equal(robotics.Unit, gauge.Unit);
            Assert.Equal(robotics.Minimum, gauge.Minimum);
            Assert.Equal(robotics.Maximum, gauge.Maximum);
            Assert.Equal(robotics.Value, gauge.Value);
            Assert.Equal(robotics.StartAngle, gauge.StartAngle);
            Assert.Equal(robotics.SweepAngle, gauge.SweepAngle);
            Assert.Equal(robotics.Ranges.Count, window.ViewModel.GaugeRanges.Count);
            Assert.Equal(robotics.Ranges.Select(range => range.Label),
                window.ViewModel.GaugeRanges.Select(range => range.Label));
            Assert.NotEqual(3, gauge.TrackThickness);
            Assert.Equal(robotics.Label, Required<TextBox>(page, "LabelEditor").Text);
            Assert.Contains(robotics.Name, Required<Button>(page, "LookBadge").GetVisualDescendants().OfType<TextBlock>()
                .Select(block => block.Text ?? string.Empty).Aggregate(string.Concat), StringComparison.Ordinal);

            var activePill = Assert.Single(card.GetVisualDescendants().OfType<Border>(), border => border.Classes.Contains("active-pill"));
            Assert.True(activePill.IsVisible);

            window.ViewModel.GaugeMaximum = 500;
            window.ViewModel.GaugeUnit = "rpm";
            window.ViewModel.GaugeAnimationEasing = GaugeAnimationEasing.Linear;
            Activate(window, Required<Button>(page, "GaugeResetButton"));
            Assert.Equal(robotics.Maximum, gauge.Maximum);
            Assert.Equal(robotics.Unit, gauge.Unit);
            Assert.Equal(GaugeAnimationEasing.EaseOut, gauge.AnimationEasing);
            Assert.Same(robotics, window.ViewModel.SelectedGaugeLook);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(GalleryBrightness.Dark)]
    [InlineData(GalleryBrightness.Light)]
    public void SportTachometerScaleRemainsReadableAcrossItsSector(GalleryBrightness brightness)
    {
        var window = new MainWindow();
        window.ViewModel.Section = GallerySection.RadialGauge;
        window.ViewModel.Brightness = brightness;
        window.ViewModel.SelectedGaugeLook = Assert.Single(GaugeLook.Radial, look => look.Name == "Sport tachometer");
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            var page = Required<RadialGaugePage>(window, "RadialPage");
            var gauge = Required<RadialGauge>(page, "LiveGauge");
            var ticks = BrushColor(gauge.TickBrush);
            var sector = BrushColor(gauge.ValueBrush);
            Assert.InRange(sector.A, (byte)1, (byte)254);
            var stageBorder = Assert.IsType<Border>(Required<Grid>(page, "GaugeLayout").Children[0]);
            var stage = Assert.IsAssignableFrom<ILinearGradientBrush>(stageBorder.Background);
            foreach (var stop in stage.GradientStops)
            {
                var background = stop.Color;
                var alpha = sector.A / 255.0;
                var blended = Color.FromRgb(
                    (byte)Math.Round((sector.R * alpha) + (background.R * (1 - alpha))),
                    (byte)Math.Round((sector.G * alpha) + (background.G * (1 - alpha))),
                    (byte)Math.Round((sector.B * alpha) + (background.B * (1 - alpha))));
                Assert.True(ThemeTests.Contrast(ticks, background) >= 4.5,
                    $"{brightness}: ticks {ticks} against stage {background}");
                Assert.True(ThemeTests.Contrast(ticks, blended) >= 4.5,
                    $"{brightness}: ticks {ticks} against sector {blended}");
            }

            window.ViewModel.Brightness = brightness == GalleryBrightness.Light
                ? GalleryBrightness.Dark : GalleryBrightness.Light;
            using var switched = window.CaptureRenderedFrame();
            Assert.NotEqual(ticks, BrushColor(gauge.TickBrush));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(GalleryBrightness.Dark)]
    [InlineData(GalleryBrightness.Light)]
    public void AutomotiveCardsApplyAndExportTheirAppearanceAndResetWhenSwitching(GalleryBrightness brightness)
    {
        var window = new MainWindow();
        window.ViewModel.Section = GallerySection.RadialGauge;
        window.ViewModel.Brightness = brightness;
        window.Show();
        try
        {
            using var initial = window.CaptureRenderedFrame();
            var page = Required<RadialGaugePage>(window, "RadialPage");
            var live = Required<RadialGauge>(page, "LiveGauge");
            var picker = Required<ListBox>(page, "GaugeLookPicker");
            window.ViewModel.SelectedLookCategory = GaugeLookCategory.Automotive;
            using var filtered = window.CaptureRenderedFrame();
            Assert.Equal(3, picker.ItemCount);
            picker.BringIntoView();
            FoundationRenderingTests.CaptureReviewFrame(window, $"automotive-cards-{brightness}".ToLowerInvariant());
            var looks = GaugeLook.Radial.Where(look => look.AutomotiveAccent is not null).ToArray();
            Assert.Equal(2, looks.Length);
            foreach (var look in looks)
            {
                var card = Assert.IsType<ListBoxItem>(picker.ContainerFromItem(look));
                var thumbnail = Assert.Single(card.GetVisualDescendants().OfType<LookPreview>());
                var preview = Assert.Single(thumbnail.GetVisualDescendants().OfType<RadialGauge>());
                Assert.Equal(RadialGaugeValueStyle.Sector, preview.ValueStyle);
                Assert.Equal(look.Value, preview.Value);
                card.BringIntoView();
                using var scrolled = window.CaptureRenderedFrame();
                var point = thumbnail.TranslatePoint(new Point(thumbnail.Bounds.Width / 2, thumbnail.Bounds.Height / 2), window)!.Value;
                window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
                window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
                using var selected = window.CaptureRenderedFrame();
                Assert.Same(look, window.ViewModel.SelectedGaugeLook);
                Assert.Equal(RadialGaugeValueStyle.Sector, live.ValueStyle);
                Assert.Equal(look.Value, live.Value);
                Assert.Equal(Color.Parse(look.AutomotiveAccent!), Assert.IsAssignableFrom<ISolidColorBrush>(live.ValueBrush).Color);
                Assert.Equal(Assert.IsAssignableFrom<ISolidColorBrush>(live.ValueBrush).Color,
                    Assert.IsAssignableFrom<ISolidColorBrush>(preview.ValueBrush).Color);
                Assert.Equal(Assert.IsAssignableFrom<ISolidColorBrush>(live.Background).Color,
                    Assert.IsAssignableFrom<ISolidColorBrush>(preview.Background).Color);
                if (look == GaugeLook.RoadSpeed)
                {
                    Assert.Equal(Colors.Transparent, Assert.IsAssignableFrom<ISolidColorBrush>(live.Background).Color);
                    Assert.Equal(Assert.IsAssignableFrom<ISolidColorBrush>(live.TickBrush).Color,
                        Assert.IsAssignableFrom<ISolidColorBrush>(preview.TickBrush).Color);
                }
                else
                {
                    Assert.Equal(Colors.Transparent, Assert.IsAssignableFrom<ISolidColorBrush>(live.Background).Color);
                }
                page.UpdateXaml();
                var source = window.ViewModel.ExampleSource;
                Assert.Contains("ValueStyle=\"Sector\"", source, StringComparison.Ordinal);
                var root = (UserControl)AvaloniaRuntimeXamlLoader.Load(
                    "<UserControl xmlns=\"https://github.com/avaloniaui\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" "
                    + "xmlns:controls=\"using:Dialarium.Avalonia.Controls\" xmlns:collections=\"using:Avalonia.Collections\">"
                    + source + "</UserControl>");
                var loaded = Assert.IsType<RadialGauge>(root.Content);
                Assert.Equal(live.ValueStyle, loaded.ValueStyle);
                Assert.Equal(Assert.IsAssignableFrom<ISolidColorBrush>(live.Background).Color,
                    Assert.IsAssignableFrom<ISolidColorBrush>(loaded.Background).Color);
                Assert.Equal(Assert.IsAssignableFrom<ISolidColorBrush>(live.ValueBrush).Color,
                    Assert.IsAssignableFrom<ISolidColorBrush>(loaded.ValueBrush).Color);
                Assert.Equal(Assert.IsAssignableFrom<ISolidColorBrush>(live.TrackBrush).Color,
                    Assert.IsAssignableFrom<ISolidColorBrush>(loaded.TrackBrush).Color);
                FoundationRenderingTests.CaptureReviewFrame(window, $"automotive-selected-cards-{brightness}".ToLowerInvariant());
                Required<ScrollViewer>(window, "PageScroll").Offset = default;
                FoundationRenderingTests.CaptureReviewFrame(window, $"automotive-{look.Name.Replace(' ', '-')}-{brightness}".ToLowerInvariant());
            }

            Required<TabControl>(page, "InspectorTabs").SelectedIndex = 2;
            using var styleTab = window.CaptureRenderedFrame();
            Required<ComboBox>(page, "GaugeValueStyleEditor").SelectedItem = RadialGaugeValueStyle.Arc;
            Assert.Equal(RadialGaugeValueStyle.Arc, live.ValueStyle);
            window.ViewModel.ResetGauge();
            Assert.Equal(RadialGaugeValueStyle.Sector, live.ValueStyle);
            window.ViewModel.SelectedGaugeLook = GaugeLook.All[0];
            using var shared = window.CaptureRenderedFrame();
            Assert.Equal(RadialGaugeValueStyle.Halo, live.ValueStyle);
            Assert.Equal(Colors.Transparent, Assert.IsAssignableFrom<ISolidColorBrush>(live.Background).Color);
            window.ViewModel.SelectedGaugeLook = looks[0];
            using var selectedAgain = window.CaptureRenderedFrame();
            Assert.Equal(RadialGaugeValueStyle.Sector, live.ValueStyle);
            window.ViewModel.Section = GallerySection.LinearGauge;
            using var linear = window.CaptureRenderedFrame();
            Assert.Contains(window.ViewModel.SelectedGaugeLook, GaugeLook.Linear);
            window.ViewModel.Section = GallerySection.RadialGauge;
            using var restored = window.CaptureRenderedFrame();
            Assert.Equal(RadialGaugeValueStyle.Halo, live.ValueStyle);
            Assert.Equal(Colors.Transparent, Assert.IsAssignableFrom<ISolidColorBrush>(live.Background).Color);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void NarrowLayoutKeepsNavigationAndInspectorReachable()
    {
        var window = new MainWindow { Width = 720 };
        window.Show();
        try
        {
            window.UpdateLayout();
            Assert.False(Required<Border>(window, "Sidebar").IsVisible);
            Assert.False(Required<StackPanel>(window, "Breadcrumbs").IsVisible);
            var navigation = Required<ComboBox>(window, "CompactNavigation");
            Assert.True(navigation.IsVisible);
            Assert.Equal(1, Grid.GetRow(Required<RadialGauge>(window, "HeroGauge")));

            navigation.SelectedItem = window.ViewModel.CompactNavigationItems.First(entry => entry.Section == GallerySection.RadialGauge);
            using var compactFrame = window.CaptureRenderedFrame();
            Assert.Equal(GallerySection.RadialGauge, window.ViewModel.Section);
            Assert.Equal(1, Grid.GetRow(Required<Border>(Required<RadialGaugePage>(window, "RadialPage"), "GaugeInspector")));
            var selection = Assert.Single(navigation.GetVisualDescendants().OfType<ContentControl>(),
                control => control.Name == "ContentPresenter");
            var selectedText = Assert.Single(selection.GetVisualDescendants().OfType<TextBlock>(),
                block => block.Text == "RadialGauge");
            using var textLayout = new TextLayout(selectedText.Text,
                new Typeface(selectedText.FontFamily, selectedText.FontStyle, selectedText.FontWeight, selectedText.FontStretch),
                selectedText.FontSize, selectedText.Foreground);
            Assert.True(textLayout.Width <= selectedText.Bounds.Width + 1);
            var textOrigin = selectedText.TranslatePoint(default, selection)!.Value;
            Assert.InRange(textOrigin.X, 0, selection.Bounds.Width - selectedText.Bounds.Width);

            window.Width = 1280;
            using var frame = window.CaptureRenderedFrame();
            Assert.Equal(1280, window.Bounds.Width);
            Assert.True(Required<Border>(window, "Sidebar").IsVisible);
            Assert.True(Required<StackPanel>(window, "Breadcrumbs").IsVisible);
            Assert.False(navigation.IsVisible);
            Assert.Equal(0, Grid.GetRow(Required<RadialGauge>(window, "HeroGauge")));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void RadialPresetsPreserveSpecialValuesAndPlaybackStopsOutsideItsPage()
    {
        var window = new MainWindow();
        window.ViewModel.SelectedGaugeLook = GaugeLook.All[0];
        window.Show();
        try
        {
            window.ViewModel.Section = GallerySection.RadialGauge;
            using var frame = window.CaptureRenderedFrame();
            var page = Required<RadialGaugePage>(window, "RadialPage");
            var gauge = Assert.IsType<RadialGauge>(page.FindControl<RadialGauge>("LiveGauge"));
            window.ViewModel.GaugeScenario = GaugeScenario.AboveRange;
            Assert.Equal(125, gauge.Value);
            Assert.Equal(100, gauge.EffectiveValue);
            window.ViewModel.GaugeScenario = GaugeScenario.Missing;
            Assert.True(double.IsNaN(gauge.Value));
            window.ViewModel.GaugeScenario = GaugeScenario.Bad;
            Assert.Equal(MeasurementQuality.Bad, gauge.Quality);
            Assert.False(gauge.HasUsableReading);
            window.ViewModel.GaugeValue = 55;
            Assert.Equal(55, gauge.Value);
            window.ViewModel.ResetGauge();
            window.ViewModel.AdvanceGauge();
            var first = gauge.Value;
            window.ViewModel.ResetGauge();
            window.ViewModel.AdvanceGauge();
            Assert.Equal(first, gauge.Value);
            Assert.Contains("controls:RadialGauge", window.ViewModel.ExampleSource, StringComparison.Ordinal);
            window.ViewModel.IsGaugePlaying = true;
            Assert.True(window.IsSimulationActive);
            window.ViewModel.Section = GallerySection.Overview;
            Assert.False(window.IsSimulationActive);
            window.ViewModel.Section = GallerySection.RadialGauge;
            Assert.True(window.IsSimulationActive);
            window.Close();
            Assert.False(window.IsSimulationActive);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void LinearPlaygroundEditsBothOrientationsCopiesRoundTrippableXamlAndResetsLocalOverrides()
    {
        var window = new MainWindow();
        window.ViewModel.NavigationFilter = "linear";
        Assert.True(window.ViewModel.OpenFirstNavigationResult());
        Assert.Equal(GallerySection.LinearGauge, window.ViewModel.Section);
        window.Show();
        try
        {
            using var initial = window.CaptureRenderedFrame();
            var page = Required<LinearGaugePage>(window, "LinearPage");
            var gauge = Required<LinearGauge>(page, "LiveGauge");
            Required<TabControl>(page, "InspectorTabs").SelectedIndex = 1;
            using var scale = window.CaptureRenderedFrame();
            Required<ComboBox>(page, "GaugeOrientationEditor").SelectedItem = Orientation.Vertical;
            Required<CheckBox>(page, "GaugeDirectionEditor").IsChecked = true;
            Assert.Equal(Orientation.Vertical, gauge.Orientation);
            Assert.True(gauge.IsDirectionReversed);
            Required<ComboBox>(page, "GaugeMovementModeEditor").SelectedItem = LinearGaugeMovementMode.MovingScale;
            Assert.Equal(LinearGaugeMovementMode.MovingScale, gauge.MovementMode);
            Assert.Equal(LinearGaugePointerStyle.Line, gauge.ResolvedPointerStyle);
            Required<TabControl>(page, "InspectorTabs").SelectedIndex = 2;
            using var style = window.CaptureRenderedFrame();
            Required<ComboBox>(page, "GaugePointerStyleEditor").SelectedItem = LinearGaugePointerStyle.Triangle;
            Assert.Equal(LinearGaugePointerStyle.Triangle, gauge.PointerStyle);
            window.ViewModel.GaugeAnimate = false;
            window.ViewModel.GaugeValue = 150;
            Assert.Equal(150, gauge.Value);
            Assert.Equal(100, gauge.EffectiveValue);
            gauge.TrackThickness = 9;
            window.ViewModel.GaugeRanges[0].Label = "Edited range";
            Dispatcher.UIThread.RunJobs();
            var source = window.ViewModel.ExampleSource;
            Assert.Contains("controls:LinearGauge.Ranges", source, StringComparison.Ordinal);
            Assert.Contains("Orientation=\"Vertical\"", source, StringComparison.Ordinal);
            Assert.Contains("IsDirectionReversed=\"True\"", source, StringComparison.Ordinal);
            Assert.Contains("TrackThickness=\"9\"", source, StringComparison.Ordinal);
            Assert.Contains("MovementMode=\"MovingScale\"", source, StringComparison.Ordinal);
            Assert.Contains("PointerStyle=\"Triangle\"", source, StringComparison.Ordinal);
            Assert.DoesNotContain("StartAngle", source, StringComparison.Ordinal);
            Assert.DoesNotContain("RadialGauge", source, StringComparison.Ordinal);
            var root = (UserControl)AvaloniaRuntimeXamlLoader.Load(
                "<UserControl xmlns=\"https://github.com/avaloniaui\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" "
                + "xmlns:controls=\"using:Dialarium.Avalonia.Controls\" xmlns:collections=\"using:Avalonia.Collections\">"
                + source + "</UserControl>");
            var loaded = Assert.IsType<LinearGauge>(root.Content);
            Assert.Equal(150, loaded.Value);
            Assert.Equal(Orientation.Vertical, loaded.Orientation);
            Assert.True(loaded.IsDirectionReversed);
            Assert.Equal(9, loaded.TrackThickness);
            Assert.Equal(LinearGaugeMovementMode.MovingScale, loaded.MovementMode);
            Assert.Equal(LinearGaugePointerStyle.Triangle, loaded.PointerStyle);
            Assert.Equal("Edited range", Assert.Single(loaded.Ranges!, range => range.From == 0).Label);
            window.ViewModel.IsGaugePlaying = true;
            Assert.True(window.IsSimulationActive);
            window.ViewModel.ResetGauge();
            using var reset = window.CaptureRenderedFrame();
            Assert.Equal(Orientation.Horizontal, gauge.Orientation);
            Assert.False(gauge.IsDirectionReversed);
            Assert.Equal(LinearGaugeMovementMode.MovingPointer, gauge.MovementMode);
            Assert.Equal(LinearGaugePointerStyle.Auto, gauge.PointerStyle);
            Assert.Equal(5, gauge.TrackThickness);
            Assert.False(window.IsSimulationActive);
            foreach (var look in GaugeLook.All)
            {
                window.ViewModel.SelectedGaugeLook = look;
                using var frame = window.CaptureRenderedFrame();
                Assert.Equal(look.Palette, window.ViewModel.Palette);
                Assert.Equal(look.Minimum, gauge.Minimum);
                Assert.Equal(look.Maximum, gauge.Maximum);
                Assert.Equal(look.Value, gauge.Value);
                Assert.Equal(look.Ranges.Count, gauge.Ranges!.Count());
            }

            window.ViewModel.Section = GallerySection.RadialGauge;
            Dispatcher.UIThread.RunJobs();
            Assert.Contains("controls:RadialGauge", window.ViewModel.ExampleSource, StringComparison.Ordinal);
            window.ViewModel.Section = GallerySection.LinearGauge;
            Dispatcher.UIThread.RunJobs();
            Assert.Contains("controls:LinearGauge", window.ViewModel.ExampleSource, StringComparison.Ordinal);
            window.ViewModel.Section = GallerySection.Overview;
            Assert.False(window.IsSimulationActive);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void LinearLookCardsRenderTheirOwnPalettesSelectByThumbnailAndRemainReachableWhenNarrow()
    {
        var window = new MainWindow();
        window.ViewModel.Section = GallerySection.LinearGauge;
        window.Show();
        try
        {
            FoundationRenderingTests.CaptureReviewFrame(window, "modern-dark-lineargauge-preview");
            var page = Required<LinearGaugePage>(window, "LinearPage");
            var picker = Required<ListBox>(page, "GaugeLookPicker");
            Assert.Equal(GaugeLook.Linear.Count, picker.ItemCount);
            Assert.DoesNotContain(page.GetVisualDescendants().OfType<ComboBox>(), box => box.Name == "GaugeLookPicker");
            Activate(window, Required<Button>(page, "LookBadge"));
            FoundationRenderingTests.CaptureReviewFrame(window, "modern-dark-lineargauge-looks");
            Assert.True(Required<ScrollViewer>(window, "PageScroll").Offset.Y > 0);
            foreach (var look in GaugeLook.Linear)
            {
                var card = Assert.IsType<ListBoxItem>(picker.ContainerFromItem(look));
                var thumbnail = Assert.Single(card.GetVisualDescendants().OfType<LookPreview>());
                var preview = Assert.Single(thumbnail.GetVisualDescendants().OfType<LinearGauge>());
                Assert.Equal(look.Value, preview.Value);
                Assert.Equal(look.Minimum, preview.Minimum);
                Assert.Equal(look.Maximum, preview.Maximum);
                Assert.Equal(look.ValueColoring, preview.ValueColoring);
                Assert.Equal(look.LinearOrientation, preview.Orientation);
                Assert.Equal(look.IsCyclic, preview.IsCyclic);
                Assert.Equal(look.LinearDirectionReversed, preview.IsDirectionReversed);
                Assert.Equal(look.LinearMovementMode, preview.MovementMode);
                Assert.Equal(look.LinearPointerStyle, preview.PointerStyle);
                Assert.False(preview.IsAnimationEnabled);
                Assert.True(preview.TryFindResource("Dialarium.ControlTheme.LinearGauge", out var theme));
                Assert.Same(theme, preview.Theme);
                card.BringIntoView();
                using var scrolled = window.CaptureRenderedFrame();
                var point = thumbnail.TranslatePoint(new Point(thumbnail.Bounds.Width / 2, thumbnail.Bounds.Height / 2), window)!.Value;
                window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
                window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
                using var selected = window.CaptureRenderedFrame();
                Assert.Same(look, window.ViewModel.SelectedGaugeLook);
                Assert.Equal(look.Palette, window.ViewModel.Palette);
                var live = Required<LinearGauge>(page, "LiveGauge");
                Assert.Equal(look.Value, live.Value);
                Assert.Equal(look.LinearOrientation, live.Orientation);
                Assert.Equal(look.IsCyclic, live.IsCyclic);
                Assert.Equal(look.LinearDirectionReversed, live.IsDirectionReversed);
                Assert.Equal(look.LinearMovementMode, live.MovementMode);
                Assert.Equal(look.LinearPointerStyle, live.PointerStyle);
                var pill = Assert.Single(card.GetVisualDescendants().OfType<Border>(), border => border.Classes.Contains("active-pill"));
                Assert.True(pill.IsVisible);
                Assert.Contains(look.Name, Required<Button>(page, "LookBadge").GetVisualDescendants().OfType<TextBlock>()
                    .Select(block => block.Text ?? string.Empty).Aggregate(string.Concat), StringComparison.Ordinal);
                if (look.LinearOrientation == Orientation.Vertical)
                {
                    Required<ScrollViewer>(window, "PageScroll").Offset = default;
                    FoundationRenderingTests.CaptureReviewFrame(window, look.Name.Replace(' ', '-').ToLowerInvariant() + "-preview");
                }
                if (look.Name is "Airspeed tape" or "Battery charge" or "Tank depth" or "Servo position")
                {
                    Required<ScrollViewer>(window, "PageScroll").Offset = default;
                    FoundationRenderingTests.CaptureReviewFrame(window, "linear-" + look.Name.Replace(' ', '-').ToLowerInvariant());
                    page.UpdateXaml();
                    var root = (UserControl)AvaloniaRuntimeXamlLoader.Load(
                        "<UserControl xmlns=\"https://github.com/avaloniaui\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" "
                        + "xmlns:controls=\"using:Dialarium.Avalonia.Controls\" xmlns:collections=\"using:Avalonia.Collections\">"
                        + window.ViewModel.ExampleSource + "</UserControl>");
                    var loaded = Assert.IsType<LinearGauge>(root.Content);
                    Assert.Equal(live.Orientation, loaded.Orientation);
                    Assert.Equal(live.MovementMode, loaded.MovementMode);
                    Assert.Equal(live.IsDirectionReversed, loaded.IsDirectionReversed);
                    Assert.Equal(live.PointerStyle, loaded.PointerStyle);
                    Assert.Equal(live.Value, loaded.Value);
                    window.ViewModel.ResetGauge();
                    Assert.Equal(look.LinearMovementMode, live.MovementMode);
                    Assert.Equal(look.LinearDirectionReversed, live.IsDirectionReversed);
                }
            }

            window.ViewModel.SelectedGaugeLook = GaugeLook.All.First(look => look.Name == "Process plant");
            window.ViewModel.Brightness = GalleryBrightness.Light;
            Required<ScrollViewer>(window, "PageScroll").Offset = default;
            FoundationRenderingTests.CaptureReviewFrame(window, "industrial-light-lineargauge-preview");
            window.ViewModel.SelectedGaugeLook = GaugeLook.All[0];
            window.ViewModel.Brightness = GalleryBrightness.Dark;
            window.Width = 720;
            using var narrow = window.CaptureRenderedFrame();
            Assert.Equal(1, Grid.GetRow(Required<Border>(page, "GaugeInspector")));
            var panel = Assert.IsType<UniformGrid>(picker.ItemsPanelRoot);
            Assert.Equal(2, panel.Columns);
            Activate(window, Required<Button>(page, "LookBadge"));
            FoundationRenderingTests.CaptureReviewFrame(window, "modern-dark-lineargauge-looks-compact");
            var lastCard = Assert.IsType<ListBoxItem>(picker.ContainerFromItem(GaugeLook.Linear[^1]));
            lastCard.BringIntoView();
            using var last = window.CaptureRenderedFrame();
            FoundationRenderingTests.CaptureReviewFrame(window, "vertical-examples-looks-compact");
            var lastPoint = lastCard.TranslatePoint(new Point(lastCard.Bounds.Width / 2, lastCard.Bounds.Height / 2), window)!.Value;
            Assert.InRange(lastPoint.Y, 0, window.Bounds.Height);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("Navigation heading")]
    [InlineData("Vertical heading")]
    public void HeadingExamplesWrapThroughNorthExportTheirConfigurationAndReset(string name)
    {
        var window = new MainWindow();
        window.ViewModel.Section = GallerySection.LinearGauge;
        var look = Assert.Single(GaugeLook.Linear, look => look.Name == name);
        window.ViewModel.SelectedGaugeLook = look;
        window.ViewModel.GaugeAnimate = false;
        window.Show();
        try
        {
            var page = Required<LinearGaugePage>(window, "LinearPage");
            var gauge = Required<LinearGauge>(page, "LiveGauge");
            Required<TabControl>(page, "InspectorTabs").SelectedIndex = 1;
            FoundationRenderingTests.CaptureReviewFrame(window, name.Replace(' ', '-').ToLowerInvariant());
            Assert.True(Required<CheckBox>(page, "GaugeCyclicEditor").IsChecked);
            Assert.Equal(look.LinearOrientation, gauge.Orientation);
            Assert.Equal(LinearGaugeMovementMode.MovingScale, gauge.MovementMode);
            Assert.Equal(LinearGaugePointerStyle.Line, gauge.ResolvedPointerStyle);
            Assert.Equal(2, gauge.MinorTickCount);
            Assert.Equal("000", gauge.TickLabelFormat);
            Assert.Equal(0, gauge.RangeThickness);
            Assert.Contains("heading-deck", Required<Border>(page, "InstrumentDeck").Classes);
            Assert.Equal("N / NORTH", Required<TextBlock>(page, "HeadingCompassPoint").Text);
            foreach (var brightness in new[] { GalleryBrightness.Light, GalleryBrightness.Dark })
            {
                window.ViewModel.Brightness = brightness;
                FoundationRenderingTests.CaptureReviewFrame(window, name.Replace(' ', '-').ToLowerInvariant() + "-" + brightness);
                Assert.Same(gauge.ValueBrush, gauge.NeedleBrush);
            }

            var presenter = Assert.Single(gauge.GetVisualDescendants().OfType<LinearGaugePresenter>());
            var marker = presenter.Marker;
            var source = window.ViewModel.ExampleSource;
            Assert.Contains("IsCyclic=\"True\"", source, StringComparison.Ordinal);
            var root = (UserControl)AvaloniaRuntimeXamlLoader.Load(
                "<UserControl xmlns=\"https://github.com/avaloniaui\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" "
                + "xmlns:controls=\"using:Dialarium.Avalonia.Controls\" xmlns:collections=\"using:Avalonia.Collections\">"
                + source + "</UserControl>");
            var loaded = Assert.IsType<LinearGauge>(root.Content);
            Assert.True(loaded.IsCyclic);
            Assert.Equal(look.LinearOrientation, loaded.Orientation);
            Assert.Equal(LinearGaugeMovementMode.MovingScale, loaded.MovementMode);
            Assert.Equal(gauge.MinorTickCount, loaded.MinorTickCount);
            Assert.Equal(gauge.TickLabelFormat, loaded.TickLabelFormat);
            Assert.Equal(gauge.TrackThickness, loaded.TrackThickness);
            Assert.Equal(gauge.NeedleBrush?.ToString(), loaded.NeedleBrush?.ToString());

            for (var index = 0; index < 3; index++)
            {
                window.ViewModel.AdvanceGauge();
            }

            Assert.Equal(1, gauge.Value, 9);
            Assert.Equal("001", gauge.FormattedValue);
            using var wrapped = window.CaptureRenderedFrame();
            Assert.Equal(marker, presenter.Marker);
            window.ViewModel.GaugeValue = 720;
            Assert.Equal(720, gauge.Value);
            Assert.Equal(0, gauge.EffectiveValue);
            Assert.Equal("000", gauge.FormattedValue);
            window.ViewModel.GaugeValue = 90;
            Assert.Equal("E / EAST", Required<TextBlock>(page, "HeadingCompassPoint").Text);
            window.ViewModel.GaugeScenario = GaugeScenario.Missing;
            Assert.Equal("--", Required<TextBlock>(page, "HeadingCompassPoint").Text);
            window.ViewModel.GaugeValue = 720;
            Required<CheckBox>(page, "GaugeCyclicEditor").IsChecked = false;
            Assert.Equal(ReadingState.AboveRange, gauge.ReadingState);
            window.ViewModel.LinearOrientation = Orientation.Horizontal;
            window.ViewModel.IsGaugePlaying = true;
            Assert.True(window.IsSimulationActive);
            window.ViewModel.ResetGauge();
            using var reset = window.CaptureRenderedFrame();
            Assert.False(window.IsSimulationActive);
            Assert.True(gauge.IsCyclic);
            Assert.Equal(look.LinearOrientation, gauge.Orientation);
            Assert.Equal(355, gauge.Value);
            window.ViewModel.Section = GallerySection.RadialGauge;
            Dispatcher.UIThread.RunJobs();
            Assert.Same(GaugeLook.Flagship, window.ViewModel.SelectedGaugeLook);
            Assert.DoesNotContain("IsCyclic", window.ViewModel.ExampleSource, StringComparison.Ordinal);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void MovingScaleGalleryKeepsThePointerCenteredAcrossThemesAndOrientations()
    {
        var window = new MainWindow();
        window.ViewModel.Section = GallerySection.LinearGauge;
        window.ViewModel.GaugeAnimate = false;
        window.ViewModel.LinearMovementMode = LinearGaugeMovementMode.MovingScale;
        window.Show();
        try
        {
            var page = Required<LinearGaugePage>(window, "LinearPage");
            var gauge = Required<LinearGauge>(page, "LiveGauge");
            Required<TabControl>(page, "InspectorTabs").SelectedIndex = 1;
            foreach (var palette in Enum.GetValues<DialariumPalette>())
            {
                window.ViewModel.Palette = palette;
                foreach (var brightness in new[] { GalleryBrightness.Light, GalleryBrightness.Dark })
                {
                    window.ViewModel.Brightness = brightness;
                    window.ViewModel.GaugeValue = 40;
                    FoundationRenderingTests.CaptureReviewFrame(window, $"{palette}-{brightness}-moving-scale");
                    var presenter = Assert.Single(gauge.GetVisualDescendants().OfType<LinearGaugePresenter>());
                    var marker = presenter.Marker;
                    window.ViewModel.GaugeValue = 70;
                    using var moved = window.CaptureRenderedFrame();
                    Assert.Equal(marker, presenter.Marker);
                    Assert.True(presenter.ScaleOffset.X < 0);
                    Assert.NotEmpty(presenter.LabelBounds);
                    Assert.Equal(LinearGaugePointerStyle.Line, gauge.ResolvedPointerStyle);
                }
            }

            window.ViewModel.Palette = DialariumPalette.Modern;
            window.ViewModel.LinearOrientation = Orientation.Vertical;
            window.ViewModel.GaugeValue = 60;
            FoundationRenderingTests.CaptureReviewFrame(window, "modern-dark-moving-scale-vertical");
            window.ViewModel.LinearDirectionReversed = true;
            FoundationRenderingTests.CaptureReviewFrame(window, "modern-dark-moving-scale-vertical-reversed");
            window.ViewModel.LinearPointerStyle = LinearGaugePointerStyle.Triangle;
            FoundationRenderingTests.CaptureReviewFrame(window, "modern-dark-moving-scale-triangle");
            Assert.Equal(LinearGaugePointerStyle.Triangle, gauge.ResolvedPointerStyle);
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

    private static void AssertTextCentered(TextBox textBox)
    {
        var presenter = Assert.Single(textBox.GetVisualDescendants().OfType<TextPresenter>());
        Assert.False(string.IsNullOrEmpty(presenter.Text));
        var glyphs = Assert.Single(presenter.TextLayout.HitTestTextRange(0, presenter.Text.Length));
        var center = presenter.TranslatePoint(glyphs.Center, textBox)!.Value;
        Assert.InRange(Math.Abs(center.X - (textBox.Bounds.Width / 2)), 0, 1.5);
        Assert.InRange(Math.Abs(center.Y - (textBox.Bounds.Height / 2)), 0, 1.5);
    }

    private static Color BrushColor(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;

    private static T Required<T>(Control root, string name) where T : Control =>
        Assert.IsType<T>(root.FindControl<T>(name));
}
