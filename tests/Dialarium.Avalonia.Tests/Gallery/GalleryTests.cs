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
using Avalonia.Media;
using Avalonia.Markup.Xaml;
using Avalonia.Media.TextFormatting;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Primitives;
using Dialarium.Avalonia.Tests.Themes;
using Dialarium.Avalonia.Themes;
using Dialarium.Gallery.ViewModels;
using Dialarium.Gallery.Views;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Tests.Gallery;

public sealed class GalleryTests
{
    [AvaloniaFact]
    public void GalleryWindowLoadsItsApplicationIcon()
    {
        var window = new MainWindow();
        Assert.NotNull(window.Icon);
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
            Required<ComboBox>(page, "GaugeEasingEditor").SelectedItem = GaugeAnimationEasing.EaseOut;
            Assert.Equal(GaugeAnimationEasing.EaseOut, gauge.AnimationEasing);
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
            var legend = Required<TextBlock>(page, "GaugeRangeLegend");
            Assert.Contains("New range", legend.Text, StringComparison.Ordinal);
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
                window.ViewModel.NavigationItems.First(entry => entry.Title == "LinearGauge")));
            Assert.False(upcoming.IsEffectivelyEnabled);
            var header = Assert.IsType<ListBoxItem>(navigation.ContainerFromItem(
                window.ViewModel.NavigationItems.First(entry => entry.IsHeader)));
            Assert.False(header.IsEffectivelyEnabled);
            window.ViewModel.SelectedNavigationEntry = window.ViewModel.NavigationItems.First(entry => entry.Title == "LinearGauge");
            Assert.Equal(GallerySection.Overview, window.ViewModel.Section);

            var catalogue = Required<ItemsControl>(window, "InstrumentCatalogue");
            var cards = catalogue.GetVisualDescendants().OfType<Button>().ToArray();
            Assert.Equal(NavigationEntry.All.Count(entry => entry.IsInstrument), cards.Length);
            Assert.Single(cards, card => card.IsEffectivelyEnabled);
            Activate(window, Assert.Single(cards, card => card.IsEffectivelyEnabled));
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

            Required<ComboBox>(window, "PalettePicker").SelectedItem = DialariumPalette.Industrial;
            Required<ComboBox>(window, "BrightnessPicker").SelectedItem = GalleryBrightness.Light;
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

    [AvaloniaFact]
    public void ExampleXamlFollowsLooksAndEditsAndLoadsIntoAnEquivalentGauge()
    {
        var window = new MainWindow();
        window.ViewModel.Section = GallerySection.RadialGauge;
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
            window.ViewModel.GaugeAnimationEasing = GaugeAnimationEasing.EaseOut;
            window.ViewModel.GaugeValue = 12.25;
            Dispatcher.UIThread.RunJobs();
            source = window.ViewModel.ExampleSource;
            Assert.Contains("TrackThickness=\"9\"", source, StringComparison.Ordinal);
            Assert.Contains("AnimationEasing=\"EaseOut\"", source, StringComparison.Ordinal);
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
            Assert.Equal(GaugeLook.All.Count, picker.ItemCount);
            Assert.Same(GaugeLook.All[0], picker.SelectedItem);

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
            window.ViewModel.GaugeAnimationEasing = GaugeAnimationEasing.EaseOut;
            Activate(window, Required<Button>(page, "GaugeResetButton"));
            Assert.Equal(robotics.Maximum, gauge.Maximum);
            Assert.Equal(robotics.Unit, gauge.Unit);
            Assert.Equal(GaugeAnimationEasing.Linear, gauge.AnimationEasing);
            Assert.Same(robotics, window.ViewModel.SelectedGaugeLook);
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
