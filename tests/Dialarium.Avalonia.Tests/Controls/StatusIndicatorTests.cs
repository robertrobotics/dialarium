using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Primitives;
using Dialarium.Avalonia.Themes;

namespace Dialarium.Avalonia.Tests.Controls;

public sealed class StatusIndicatorTests
{
    [AvaloniaFact]
    public void DefaultsDescribeAnUnknownDotThatIsNotATabStop()
    {
        var indicator = new StatusIndicator();
        Assert.Equal(StatusState.Unknown, indicator.State);
        Assert.Equal(StatusState.Unknown, indicator.EffectiveState);
        Assert.Equal(StatusIndicatorAppearance.Dot, indicator.Appearance);
        Assert.True(indicator.ShowLabel);
        Assert.False(indicator.RequiresAttention);
        Assert.False(indicator.IsAnimationEnabled);
        Assert.Equal(14, indicator.IndicatorSize);
        Assert.False(indicator.Focusable);
        Assert.Equal("Unknown", indicator.EffectiveStateText);
        Assert.Equal("Unknown", indicator.Caption);
        Assert.Equal("Unknown", indicator.Description);
        Assert.False(indicator.HasLabel);
        Assert.False(indicator.HasDetail);
        Assert.Contains(":dot", indicator.Classes);
        Assert.Contains(":status-unknown", indicator.Classes);
        Assert.DoesNotContain(":attention", indicator.Classes);
    }

    [AvaloniaTheory]
    [InlineData(StatusState.Unknown, "Unknown", "Dialarium.State.Unknown")]
    [InlineData(StatusState.Normal, "Normal", "Dialarium.State.Normal")]
    [InlineData(StatusState.Warning, "Warning", "Dialarium.State.Warning")]
    [InlineData(StatusState.Error, "Error", "Dialarium.State.Critical")]
    [InlineData(StatusState.Disabled, "Disabled", "Dialarium.State.Disabled")]
    public void EachStateHasItsOwnWordBrushPseudoClassAndLamp(StatusState state, string word, string brushKey)
    {
        var indicator = new StatusIndicator { State = state, Label = "Pump" };
        var window = CreateWindow(indicator);
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            Assert.Equal(word, indicator.EffectiveStateText);
            Assert.True(window.TryFindResource(brushKey, window.ActualThemeVariant, out var expected));
            Assert.Equal(((ISolidColorBrush)expected!).Color, Assert.IsAssignableFrom<ISolidColorBrush>(indicator.EffectiveBrush).Color);
            var pseudo = $":status-{state.ToString().ToLowerInvariant()}";
            Assert.Contains(pseudo, indicator.Classes);
            Assert.Single(indicator.Classes, name => name.StartsWith(":status-", StringComparison.Ordinal));
            var glyph = DigitalDisplayTests.Part<StatusGlyph>(indicator, "PART_StatusGlyph");
            Assert.Equal(state, glyph.State);
            Assert.Same(indicator.EffectiveBrush, glyph.Brush);
            Assert.Equal(state is StatusState.Normal or StatusState.Warning or StatusState.Error, StatusGlyph.IsLit(state));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void CaptionDetailAndDescriptionFollowTheLabelRules()
    {
        var indicator = new StatusIndicator { State = StatusState.Warning };
        Assert.Equal("Warning", indicator.Caption);

        indicator.Label = "Bilge pump 2";
        Assert.True(indicator.HasLabel);
        Assert.Equal("Bilge pump 2", indicator.Caption);
        Assert.Equal("Bilge pump 2 · Warning", indicator.Description);

        indicator.Detail = "High level";
        indicator.RequiresAttention = true;
        Assert.True(indicator.HasDetail);
        Assert.Contains(":has-detail", indicator.Classes);
        Assert.Contains(":attention", indicator.Classes);
        Assert.Equal("Bilge pump 2 · Warning · Needs attention · High level", indicator.Description);

        // Hiding the label leaves the lamp alone, but the tooltip and assistive technology keep everything.
        indicator.ShowLabel = false;
        Assert.False(indicator.HasLabel);
        Assert.Equal(string.Empty, indicator.Caption);
        Assert.Equal("Bilge pump 2 · Warning · Needs attention · High level", indicator.Description);

        indicator.ShowLabel = true;
        indicator.Label = "   ";
        Assert.False(indicator.HasLabel);
        Assert.Equal("Warning", indicator.Caption);
        indicator.Detail = " ";
        Assert.False(indicator.HasDetail);
    }

    [AvaloniaFact]
    public void StateTextAndStringsLocalizeTheWordWithoutChangingTheState()
    {
        var indicator = new StatusIndicator { State = StatusState.Normal, StateText = "Running" };
        Assert.Equal("Running", indicator.EffectiveStateText);
        Assert.Equal(StatusState.Normal, indicator.EffectiveState);

        indicator.StateText = string.Empty;
        Assert.Equal("Normal", indicator.EffectiveStateText);

        indicator.Strings = StatusStrings.Default with { Normal = "Normalbetrieb", Attention = "Quittierung erforderlich" };
        indicator.RequiresAttention = true;
        Assert.Equal("Normalbetrieb", indicator.EffectiveStateText);
        Assert.Equal("Normalbetrieb · Quittierung erforderlich", indicator.Description);
        Assert.Equal("Unknown", StatusStrings.Default.For((StatusState)42));
    }

    [AvaloniaFact]
    public void PerStateBrushesOverrideTheTheme()
    {
        var calm = new SolidColorBrush(Colors.SlateGray);
        var indicator = new StatusIndicator { State = StatusState.Normal, NormalBrush = calm };
        var window = CreateWindow(indicator);
        window.Show();
        try
        {
            Assert.Same(calm, indicator.EffectiveBrush);
            indicator.State = StatusState.Error;
            Assert.NotSame(calm, indicator.EffectiveBrush);
            indicator.ErrorBrush = Brushes.Magenta;
            Assert.Same(Brushes.Magenta, indicator.EffectiveBrush);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void InvalidValuesAreRejectedAndABadBindingNeverLeavesTheOldState()
    {
        var indicator = new StatusIndicator { State = StatusState.Normal };
        Assert.Throws<ArgumentException>(() => indicator.State = (StatusState)42);
        Assert.Throws<ArgumentException>(() => indicator.Appearance = (StatusIndicatorAppearance)42);
        Assert.Throws<ArgumentException>(() => indicator.IndicatorSize = double.NaN);
        Assert.Throws<ArgumentException>(() => indicator.IndicatorSize = 2);
        Assert.Throws<ArgumentException>(() => indicator.IndicatorSize = 300);
        Assert.Equal(StatusState.Normal, indicator.State);

        var source = new StateSource { State = StatusState.Normal };
        using var binding = indicator.Bind(StatusIndicator.StateProperty, new Binding(nameof(StateSource.State)) { Source = source });
        Assert.Equal(StatusState.Normal, indicator.EffectiveState);
        source.State = (StatusState)42;
        Assert.Equal(StatusState.Unknown, indicator.EffectiveState);
        Assert.Equal(StatusStrings.Default.InvalidConfiguration, indicator.EffectiveStateText);
        Assert.Contains(":status-unknown", indicator.Classes);
        Assert.DoesNotContain(":status-normal", indicator.Classes);

        source.State = StatusState.Error;
        Assert.False(DataValidationErrors.GetHasErrors(indicator));
        Assert.Equal(StatusState.Error, indicator.EffectiveState);
        Assert.Equal("Error", indicator.EffectiveStateText);

        // A bound lamp size that cannot be drawn is a configuration error too, and the lamp falls back to a safe size.
        var size = new SizeSource { Size = 20 };
        using var sizeBinding = indicator.Bind(StatusIndicator.IndicatorSizeProperty, new Binding(nameof(SizeSource.Size)) { Source = size });
        var window = CreateWindow(indicator);
        window.Show();
        try
        {
            size.Size = double.NaN;
            using var frame = window.CaptureRenderedFrame();
            Assert.Equal(StatusState.Unknown, indicator.EffectiveState);
            Assert.Equal(StatusStrings.Default.InvalidConfiguration, indicator.EffectiveStateText);
            Assert.True(DigitalDisplayTests.Part<StatusGlyph>(indicator, "PART_StatusGlyph").Bounds.Width > 0);
            size.Size = 16;
            Assert.Equal(StatusState.Error, indicator.EffectiveState);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void DisablingTheControlIsNotEquipmentState()
    {
        var indicator = new StatusIndicator { State = StatusState.Normal, Label = "Drive ready" };
        var window = CreateWindow(indicator);
        window.Show();
        try
        {
            var brush = indicator.EffectiveBrush;
            indicator.IsEnabled = false;
            using var frame = window.CaptureRenderedFrame();
            Assert.Equal(StatusState.Normal, indicator.EffectiveState);
            Assert.Same(brush, indicator.EffectiveBrush);
            Assert.Contains(":status-normal", indicator.Classes);
            Assert.Equal("Normal", indicator.EffectiveStateText);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void AutomationReadsOneTextElementWithStateAttentionAndDetail()
    {
        var indicator = new StatusIndicator { State = StatusState.Warning, Label = "Steering gear", Detail = "Oil temperature high" };
        var window = CreateWindow(indicator);
        window.Show();
        try
        {
            var peer = ControlAutomationPeer.CreatePeerForElement(indicator);
            Assert.Equal(AutomationControlType.Text, peer.GetAutomationControlType());
            Assert.Equal("Steering gear", peer.GetName());
            Assert.Equal("Warning", peer.GetItemStatus());
            Assert.Equal("Oil temperature high", peer.GetHelpText());
            Assert.Empty(peer.GetChildren());
            Assert.False(peer.IsKeyboardFocusable());
            var value = peer.GetProvider<IValueProvider>()!;
            Assert.True(value.IsReadOnly);
            Assert.Equal("Warning", value.Value);
            Assert.Throws<InvalidOperationException>(() => value.SetValue("Normal"));

            var changes = new List<AutomationProperty>();
            peer.PropertyChanged += (_, e) => changes.Add(e.Property);
            indicator.RequiresAttention = true;
            Assert.Equal("Warning, Needs attention", peer.GetItemStatus());
            Assert.Contains(AutomationElementIdentifiers.ItemStatusProperty, changes);
            Assert.Contains(ValuePatternIdentifiers.ValueProperty, changes);

            changes.Clear();
            indicator.Label = "Steering gear 2";
            Assert.Contains(AutomationElementIdentifiers.NameProperty, changes);
            indicator.Detail = null;
            Assert.Contains(AutomationElementIdentifiers.HelpTextProperty, changes);

            // Without a label the state word names the element; an explicit automation name wins over both.
            indicator.Label = null;
            Assert.Equal("Warning", peer.GetName());
            AutomationProperties.SetName(indicator, "Rudder");
            Assert.Equal("Rudder", peer.GetName());
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(StatusIndicatorAppearance.Dot)]
    [InlineData(StatusIndicatorAppearance.Badge)]
    [InlineData(StatusIndicatorAppearance.Tile)]
    public void AttentionNeverMovesLayout(StatusIndicatorAppearance appearance)
    {
        var indicator = new StatusIndicator { Appearance = appearance, State = StatusState.Error, Label = "Fire loop", Detail = "Open circuit" };
        var window = CreateWindow(indicator);
        window.Show();
        try
        {
            using var before = window.CaptureRenderedFrame();
            var size = indicator.Bounds.Size;
            var glyph = DigitalDisplayTests.Part<StatusGlyph>(indicator, "PART_StatusGlyph");
            var glyphBounds = glyph.Bounds;
            indicator.RequiresAttention = true;
            using var after = window.CaptureRenderedFrame();
            Assert.Equal(size, indicator.Bounds.Size);
            Assert.Equal(glyphBounds, glyph.Bounds);
            Assert.Equal(appearance != StatusIndicatorAppearance.Badge, glyph.ShowHalo);
            if (appearance == StatusIndicatorAppearance.Badge)
            {
                Assert.True(DigitalDisplayTests.Part<Border>(indicator, "PART_StatusHalo").IsVisible);
            }
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void AppearancesSwapTemplatesAndTilesRingOnlyAbnormalStates()
    {
        var indicator = new StatusIndicator { State = StatusState.Normal, Label = "Main engine", Appearance = StatusIndicatorAppearance.Tile };
        var window = CreateWindow(indicator);
        window.Show();
        try
        {
            using var frame = window.CaptureRenderedFrame();
            Assert.Contains(":tile", indicator.Classes);
            Assert.Equal(26, indicator.IndicatorSize);
            var ring = DigitalDisplayTests.Part<Border>(indicator, "PART_StatusRing");
            Assert.False(ring.IsVisible);
            Assert.True(DigitalDisplayTests.Part<TextBlock>(indicator, "PART_StatusText").IsVisible);
            indicator.State = StatusState.Warning;
            Assert.True(ring.IsVisible);
            indicator.State = StatusState.Error;
            Assert.True(ring.IsVisible);
            indicator.State = StatusState.Disabled;
            Assert.False(ring.IsVisible);

            indicator.Appearance = StatusIndicatorAppearance.Badge;
            window.UpdateLayout();
            Assert.Contains(":badge", indicator.Classes);
            Assert.Equal(12, indicator.IndicatorSize);
            Assert.Equal("Disabled", DigitalDisplayTests.Part<TextBlock>(indicator, "PART_StatusText").Text);
            Assert.False(DigitalDisplayTests.Part<Border>(indicator, "PART_StatusHalo").IsVisible);

            // A size set on the control wins over the theme's size for every appearance.
            indicator.IndicatorSize = 18;
            indicator.Appearance = StatusIndicatorAppearance.Dot;
            window.UpdateLayout();
            Assert.Equal(18, DigitalDisplayTests.Part<StatusGlyph>(indicator, "PART_StatusGlyph").Size);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task ThePulseRunsOnlyWhenAnimationIsOnAndMotionIsNotReduced()
    {
        var indicator = new StatusIndicator { State = StatusState.Error, Label = "Fire loop", RequiresAttention = true };
        var window = CreateWindow(indicator);
        window.Show();
        try
        {
            var glyph = DigitalDisplayTests.Part<StatusGlyph>(indicator, "PART_StatusGlyph");
            Assert.DoesNotContain(":animated", indicator.Classes);
            await Tick(6);
            Assert.Equal(0, glyph.PulseProgress);

            indicator.IsAnimationEnabled = true;
            Assert.Contains(":animated", indicator.Classes);
            await Tick(12);
            Assert.InRange(glyph.PulseProgress, 0.001, 1);
            using var pulsing = window.CaptureRenderedFrame();

            indicator.ReducedMotion = true;
            Assert.DoesNotContain(":animated", indicator.Classes);
            await Tick(3);
            Assert.Equal(0, glyph.PulseProgress);

            indicator.ReducedMotion = false;
            indicator.RequiresAttention = false;
            Assert.DoesNotContain(":animated", indicator.Classes);
        }
        finally
        {
            window.Close();
        }

        static async Task Tick(int count)
        {
            for (var index = 0; index < count; index++)
            {
                await Task.Delay(16);
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            }
        }
    }

    [AvaloniaFact]
    public void ThemeChangesRecolourTheLampAndTheGlyphKeepsItsShapeBelowTheMarkThreshold()
    {
        var theme = new DialariumTheme();
        var indicator = new StatusIndicator { State = StatusState.Normal, IndicatorSize = 8, ShowLabel = false };
        var window = new Window { Width = 200, Height = 100, Content = indicator, RequestedThemeVariant = ThemeVariant.Dark };
        window.Styles.Add(theme);
        window.Show();
        try
        {
            using var modern = window.CaptureRenderedFrame();
            var before = Assert.IsAssignableFrom<ISolidColorBrush>(indicator.EffectiveBrush).Color;
            theme.Palette = DialariumPalette.Night;
            using var night = window.CaptureRenderedFrame();
            Assert.NotEqual(before, Assert.IsAssignableFrom<ISolidColorBrush>(indicator.EffectiveBrush).Color);
            var glyph = DigitalDisplayTests.Part<StatusGlyph>(indicator, "PART_StatusGlyph");
            Assert.True(glyph.Size < StatusGlyph.MarkThreshold);
            // The glyph reserves its halo's room: the lamp plus gap and ring on every side.
            Assert.Equal(Math.Ceiling(StatusGlyph.Extent(8) * 2), glyph.Bounds.Width);
            Assert.Equal(0, glyph.GlowOpacity);
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void BooleanConverterMapsEveryInputExplicitly()
    {
        var converter = new BooleanToStatusConverter();
        var culture = CultureInfo.InvariantCulture;
        Assert.Equal(StatusState.Normal, converter.Convert(true, typeof(StatusState), null, culture));
        Assert.Equal(StatusState.Disabled, converter.Convert(false, typeof(StatusState), null, culture));
        Assert.Equal(StatusState.Unknown, converter.Convert(null, typeof(StatusState), null, culture));
        // Anything that is not a flag is not known, never healthy.
        Assert.Equal(StatusState.Unknown, converter.Convert("True", typeof(StatusState), null, culture));
        Assert.Equal(StatusState.Unknown, converter.Convert(AvaloniaProperty.UnsetValue, typeof(StatusState), null, culture));

        var alarm = new BooleanToStatusConverter { TrueState = StatusState.Error, FalseState = StatusState.Normal, NullState = StatusState.Warning };
        Assert.Equal(StatusState.Error, alarm.Convert(true, typeof(StatusState), null, culture));
        Assert.Equal(StatusState.Normal, alarm.Convert(false, typeof(StatusState), null, culture));
        Assert.Equal(StatusState.Warning, alarm.Convert((bool?)null, typeof(StatusState), null, culture));
        Assert.Equal(true, alarm.ConvertBack(StatusState.Error, typeof(bool?), null, culture));
        Assert.Equal(false, alarm.ConvertBack(StatusState.Normal, typeof(bool?), null, culture));
        Assert.Null(alarm.ConvertBack(StatusState.Disabled, typeof(bool?), null, culture));
        Assert.Null(alarm.ConvertBack("Error", typeof(bool?), null, culture));
        Assert.Null(new BooleanToStatusConverter { FalseState = StatusState.Normal }.ConvertBack(StatusState.Normal, typeof(bool?), null, culture));

        Assert.Throws<ArgumentOutOfRangeException>(() => converter.TrueState = (StatusState)42);
        Assert.Throws<ArgumentOutOfRangeException>(() => converter.FalseState = (StatusState)42);
        Assert.Throws<ArgumentOutOfRangeException>(() => converter.NullState = (StatusState)42);
        Assert.Equal(StatusState.Normal, BooleanToStatusConverter.Default.TrueState);
    }

    [AvaloniaFact]
    public void BooleanBindingDrivesTheStateThroughTheConverter()
    {
        var source = new FlagSource { IsRunning = true };
        var indicator = new StatusIndicator();
        using var binding = indicator.Bind(StatusIndicator.StateProperty,
            new Binding(nameof(FlagSource.IsRunning)) { Source = source, Converter = BooleanToStatusConverter.Default });
        Assert.Equal(StatusState.Normal, indicator.State);
        source.IsRunning = false;
        Assert.Equal(StatusState.Disabled, indicator.State);
        source.IsRunning = null;
        Assert.Equal(StatusState.Unknown, indicator.State);
    }

    internal static Window CreateWindow(Control content, DialariumTheme? theme = null)
    {
        var window = new Window { Width = 420, Height = 160, Content = content };
        window.Styles.Add(theme ?? new DialariumTheme());
        return window;
    }

    private sealed class StateSource : AvaloniaObject
    {
        public static readonly StyledProperty<StatusState> StateProperty =
            AvaloniaProperty.Register<StateSource, StatusState>(nameof(State));

        public StatusState State { get => GetValue(StateProperty); set => SetValue(StateProperty, value); }
    }

    private sealed class SizeSource : AvaloniaObject
    {
        public static readonly StyledProperty<double> SizeProperty =
            AvaloniaProperty.Register<SizeSource, double>(nameof(Size));

        public double Size { get => GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    }

    private sealed class FlagSource : AvaloniaObject
    {
        public static readonly StyledProperty<bool?> IsRunningProperty =
            AvaloniaProperty.Register<FlagSource, bool?>(nameof(IsRunning));

        public bool? IsRunning { get => GetValue(IsRunningProperty); set => SetValue(IsRunningProperty, value); }
    }
}
