using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Themes;
using Dialarium.Gallery.Examples;
using Dialarium.Gallery.ViewModels;
using Dialarium.Measurements;
using Path = Avalonia.Controls.Shapes.Path;

namespace Dialarium.Gallery.Views;

/// <summary>The DigitalDisplay page: a live engine-room console, the quality and capacity states, and copyable XAML.</summary>
public sealed partial class DigitalDisplayPage : UserControl
{
    private static readonly IReadOnlyList<(DemoMood Mood, string Name)> Moods =
    [
        (DemoMood.Steady, "Steady"),
        (DemoMood.Drift, "Drifting"),
        (DemoMood.Alarm, "Alarm"),
    ];

    private static readonly GaugeLook PlayLook = Look("Coolant temperature", "°C", 40, 130, 92,
        new(105, 115, ThresholdSeverity.Warning, "Hot"), new(115, 130, ThresholdSeverity.Critical, "Overheat"));

    private readonly DemoDriver _driver;
    private bool _compact;
    private bool _resetting;
    private bool _customSize;
    private string _playXaml = string.Empty;

    public DigitalDisplayPage()
    {
        AvaloniaXamlLoader.Load(this);
        _driver = new DemoDriver(this);
        Feed("CoolantDisplay", Look("Coolant temperature", "°C", 40, 130, 92,
            new(105, 115, ThresholdSeverity.Warning, "Hot"), new(115, 130, ThresholdSeverity.Critical, "Overheat")), 0);
        Feed("SpeedDisplay", Look("Speed over ground", "kn", 0, 20, 13.8,
            new(17, 18.5, ThresholdSeverity.Warning, "Fast"), new(18.5, 20, ThresholdSeverity.Critical, "Overspeed")), 3);
        Feed("PressureDisplay", Look("Line pressure", "bar", 0, 16, 9,
            new(12, 14, ThresholdSeverity.Warning, "High"), new(14, 16, ThresholdSeverity.Critical, "Limit")), 7);
        Feed("EngineReadout", Look("Engine speed", "rpm", 0, 8000, 3900,
            new(6500, 7200, ThresholdSeverity.Warning, "Shift"), new(7200, 8000, ThresholdSeverity.Critical, "Redline")), 11);
        Feed("ChargeReadout", Look("State of charge", "%", 0, 100, 66,
            new(0, 10, ThresholdSeverity.Critical, "Empty"), new(10, 20, ThresholdSeverity.Warning, "Low")), 5);

        var bank = Require<StackPanel>("DisplayBank");
        foreach (var (label, phase) in new[] { ("Cylinder 1", 0.0), ("Cylinder 2", 2.5), ("Cylinder 3", 5.0), ("Cylinder 4", 7.5) })
        {
            var display = new DigitalDisplay { DisplayStyle = DigitalDisplayStyle.Compact, Label = label, Unit = "°C", FormatString = "F0" };
            bank.Children.Add(display);
            Feed(display, Look(label, "°C", 200, 560, 410,
                new(460, 500, ThresholdSeverity.Warning, "High"), new(500, 560, ThresholdSeverity.Critical, "Limit")), phase);
        }

        var turbo = new DigitalDisplay
        {
            DisplayStyle = DigitalDisplayStyle.Compact,
            Label = "Turbo speed",
            Unit = "rpm",
            FormatString = "N0",
            OverflowBehavior = DigitalDisplayOverflow.Scientific,
        };
        bank.Children.Add(turbo);
        Feed(turbo, Look("Turbo speed", "rpm", 0, 40000, 28400,
            new(34000, 37000, ThresholdSeverity.Warning, "High"), new(37000, 40000, ThresholdSeverity.Critical, "Overspeed")), 9);

        var moods = Require<ListBox>("DisplayMoodPicker");
        moods.ItemsSource = Moods.Select(mood => mood.Name).ToArray();
        moods.SelectedIndex = 0;
        Require<SelectableTextBlock>("DisplayXamlText").Inlines = XamlHighlighter.Render(Source, Source);
        InitializePlayground();
        _driver.Warmup();
    }

    /// <summary>Gets the compiled example's XAML shown in the code dock.</summary>
    internal static string Source { get; } = DigitalDisplayExample.ReadSource();

    internal DemoDriver Driver => _driver;

    /// <summary>Gets the live displays of the console, in reading order.</summary>
    internal IReadOnlyList<DigitalDisplay> Displays { get; private set; } = [];

    /// <summary>Gets the playground's display, whose properties the inspector edits.</summary>
    internal DigitalDisplay PlaygroundDisplay => Require<DigitalDisplay>("PlayDisplay");

    /// <summary>Gets the XAML that reproduces the playground display as configured.</summary>
    internal string PlayXaml => _playXaml;

    /// <summary>Narrow windows stack the console in one column.</summary>
    public bool IsCompact
    {
        get => _compact;
        set
        {
            if (_compact == value)
            {
                return;
            }

            _compact = value;
            var console = Require<Grid>("DisplayConsole");
            console.ColumnDefinitions = new ColumnDefinitions(value ? "*" : "*,*,*");
            console.RowDefinitions = new RowDefinitions(value ? "Auto,Auto,Auto,Auto,Auto" : "Auto,Auto");
            Place("CoolantDisplay", value ? (0, 0, 1) : (0, 0, 1));
            Place("SpeedDisplay", value ? (1, 0, 1) : (0, 1, 1));
            Place("PressureDisplay", value ? (2, 0, 1) : (0, 2, 1));
            Place("BankCard", value ? (3, 0, 1) : (1, 0, 2));
            Place("ClusterCard", value ? (4, 0, 1) : (1, 2, 1));
            var playground = Require<Grid>("PlaygroundGrid");
            playground.ColumnDefinitions = new ColumnDefinitions(value ? "*" : "*,340");
            playground.RowDefinitions = new RowDefinitions(value ? "Auto,Auto" : "Auto");
            Place("PlayInspector", value ? (1, 0, 1) : (0, 1, 1));
            Require<Grid>("StatesGrid").ColumnDefinitions = new ColumnDefinitions(value ? "*" : "*,*");
            var states = new[] { "GoodState", "UncertainState", "StaleState", "BadState", "MissingState", "ScientificState" };
            var grid = Require<Grid>("StatesGrid");
            grid.RowDefinitions = new RowDefinitions(string.Join(',', Enumerable.Repeat("Auto", value ? 6 : 3)));
            for (var index = 0; index < states.Length; index++)
            {
                Place(states[index], value ? (index, 0, 1) : (index / 2, index % 2, 1));
            }
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        UpdateActivity();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _driver.IsActive = false;
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsVisibleProperty)
        {
            UpdateActivity();
        }
    }

    private void UpdateActivity() => _driver.IsActive = IsVisible && VisualRoot is not null;

    private void Feed(string name, GaugeLook look, double phase) => Feed(Require<DigitalDisplay>(name), look, phase);

    private void Feed(DigitalDisplay display, GaugeLook look, double phase)
    {
        display.Ranges = look.CreateRanges();
        _driver.Add(display, new DemoSignal(look, phase));
        Displays = [.. Displays, display];
    }

    private static GaugeLook Look(string label, string unit, double minimum, double maximum, double value, params GaugeLookRange[] ranges) =>
        new()
        {
            Name = label,
            Industry = string.Empty,
            Summary = string.Empty,
            Palette = DialariumPalette.Modern,
            Label = label,
            Unit = unit,
            Minimum = minimum,
            Maximum = maximum,
            Value = value,
            Ranges = ranges,
        };

    private void Place(string name, (int Row, int Column, int Span) cell)
    {
        var control = Require<Control>(name);
        Grid.SetRow(control, cell.Row);
        Grid.SetColumn(control, cell.Column);
        Grid.SetColumnSpan(control, cell.Span);
    }

    private void OnMoodChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ReferenceEquals(e.Source, sender) && sender is ListBox { SelectedIndex: >= 0 and var index })
        {
            _driver.Mood = Moods[index].Mood;
        }
    }

    private void OnTogglePlay(object? sender, RoutedEventArgs e)
    {
        _driver.IsPlaying = !_driver.IsPlaying;
        Require<Path>("DisplayPlayGlyph").Data = Geometry.Parse(_driver.IsPlaying ? "M 0,0 L 0,12 M 6,0 L 6,12" : "M 0,0 L 10,6 L 0,12 Z");
    }

    private async void OnCopy(object? sender, RoutedEventArgs e) =>
        Require<TextBlock>("DisplayCopyStatus").Text = await ExampleSource.CopyAsync(this, Source);

    private void InitializePlayground()
    {
        var display = PlaygroundDisplay;
        Feed(display, PlayLook, 1.5);
        Require<ComboBox>("PlayStyleEditor").ItemsSource = Enum.GetValues<DigitalDisplayStyle>();
        Require<ComboBox>("PlayQualityEditor").ItemsSource = Enum.GetValues<MeasurementQuality>();
        Require<ComboBox>("PlayColoringEditor").ItemsSource = Enum.GetValues<GaugeValueColoring>();
        Require<ComboBox>("PlayOverflowEditor").ItemsSource = Enum.GetValues<DigitalDisplayOverflow>();
        display.PropertyChanged += OnPlaygroundDisplayChanged;
        ResetPlayground();
    }

    /// <summary>Restores the playground display and its editors to the page's defaults.</summary>
    internal void ResetPlayground()
    {
        _resetting = true;
        try
        {
            var display = PlaygroundDisplay;
            display.DisplayStyle = DigitalDisplayStyle.Panel;
            display.Label = PlayLook.Label;
            display.Unit = PlayLook.Unit;
            display.FormatString = "F1";
            display.ClearValue(DigitalDisplay.ValueFontSizeProperty);
            _customSize = false;
            Require<Slider>("PlaySizeEditor").Value = display.ValueFontSize;
            display.ValueColoring = GaugeValueColoring.None;
            display.OverflowBehavior = DigitalDisplayOverflow.Indicator;
            display.Quality = MeasurementQuality.Good;
            display.Minimum = PlayLook.Minimum;
            display.Maximum = PlayLook.Maximum;
            display.Ranges = PlayLook.CreateRanges();
            display.Setpoint = double.NaN;
            display.ShowScale = false;
            display.ShowHistory = true;
            display.ShowPrediction = true;
            display.ShowQuality = true;
            display.ShowValue = true;
            display.IsEnabled = true;
            display.HistoryDuration = TimeSpan.FromSeconds(60);
            display.PredictionHorizon = TimeSpan.FromSeconds(10);

            Require<ComboBox>("PlayStyleEditor").SelectedItem = display.DisplayStyle;
            Require<ComboBox>("PlayQualityEditor").SelectedItem = display.Quality;
            Require<ComboBox>("PlayColoringEditor").SelectedItem = display.ValueColoring;
            Require<ComboBox>("PlayOverflowEditor").SelectedItem = display.OverflowBehavior;
            Require<CheckBox>("PlayLimitsEditor").IsChecked = true;
            Require<CheckBox>("PlaySetpointEditor").IsChecked = false;
            Require<Slider>("PlaySetpointValue").Value = 95;
            Require<Slider>("PlayHistoryLength").Value = 60;
            Require<Slider>("PlayHorizon").Value = 10;
            Require<CheckBox>("PlayLiveEditor").IsChecked = true;
        }
        finally
        {
            _resetting = false;
        }

        // Reconnect the live signal; Feed already listed the display when the page was built.
        _driver.Remove(PlaygroundDisplay);
        _driver.Add(PlaygroundDisplay, new DemoSignal(PlayLook, 1.5));
        UpdatePlayXaml();
    }

    private void OnPlayReset(object? sender, RoutedEventArgs e) => ResetPlayground();

    private void OnPlayEnumChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_resetting || !ReferenceEquals(e.Source, sender) || sender is not ComboBox { SelectedItem: { } item })
        {
            return;
        }

        var display = PlaygroundDisplay;
        switch (item)
        {
            case DigitalDisplayStyle style:
                display.DisplayStyle = style;
                break;
            case MeasurementQuality quality:
                display.Quality = quality;
                break;
            case GaugeValueColoring coloring:
                display.ValueColoring = coloring;
                break;
            case DigitalDisplayOverflow overflow:
                display.OverflowBehavior = overflow;
                break;
        }
    }

    private void OnPlayLiveChanged(object? sender, RoutedEventArgs e)
    {
        if (_resetting)
        {
            return;
        }

        var display = PlaygroundDisplay;
        _driver.Remove(display);
        if (Require<CheckBox>("PlayLiveEditor").IsChecked == true)
        {
            _driver.Add(display, new DemoSignal(PlayLook, 1.5));
        }
        else
        {
            Require<Slider>("PlayValueEditor").Value = double.IsFinite(display.Value) ? display.Value : PlayLook.Value;
            display.Value = Require<Slider>("PlayValueEditor").Value;
        }
    }

    private void OnPlayValueChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        if (!_resetting && Require<CheckBox>("PlayLiveEditor").IsChecked != true)
        {
            PlaygroundDisplay.Value = Math.Round(e.NewValue, 2);
        }
    }

    private void OnPlaySizeChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        // The slider echoes the theme's size when it is laid out; only a different size is the user's choice.
        var size = Math.Round(e.NewValue);
        if (!_resetting && size != Math.Round(PlaygroundDisplay.ValueFontSize))
        {
            _customSize = true;
            PlaygroundDisplay.ValueFontSize = size;
        }
    }

    private void OnPlayLimitsChanged(object? sender, RoutedEventArgs e)
    {
        if (!_resetting)
        {
            PlaygroundDisplay.Ranges = Require<CheckBox>("PlayLimitsEditor").IsChecked == true ? PlayLook.CreateRanges() : [];
            UpdatePlayXaml();
        }
    }

    private void OnPlaySetpointChanged(object? sender, RoutedEventArgs e) => ApplySetpoint();

    private void OnPlaySetpointMoved(object? sender, RangeBaseValueChangedEventArgs e) => ApplySetpoint();

    private void ApplySetpoint()
    {
        if (!_resetting)
        {
            PlaygroundDisplay.Setpoint = Require<CheckBox>("PlaySetpointEditor").IsChecked == true
                ? Math.Round(Require<Slider>("PlaySetpointValue").Value, 1)
                : double.NaN;
        }
    }

    private void OnPlayDurationChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        if (_resetting)
        {
            return;
        }

        var display = PlaygroundDisplay;
        display.HistoryDuration = TimeSpan.FromSeconds(Require<Slider>("PlayHistoryLength").Value);
        display.PredictionHorizon = TimeSpan.FromSeconds(Require<Slider>("PlayHorizon").Value);
    }

    private void OnPlaygroundDisplayChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        // The live value changes every tick; only configuration belongs in the snippet.
        if (!_resetting && e.Property != GaugeBase.ValueProperty && e.Property.OwnerType.IsAssignableTo(typeof(GaugeBase)))
        {
            UpdatePlayXaml();
        }
    }

    private void UpdatePlayXaml()
    {
        var display = PlaygroundDisplay;
        var attributes = new List<string>();
        void Add(string name, object value) =>
            attributes.Add(string.Create(CultureInfo.InvariantCulture, $"{name}=\"{value}\""));

        if (display.DisplayStyle != DigitalDisplayStyle.Panel)
        {
            Add("DisplayStyle", display.DisplayStyle);
        }

        Add("Label", display.Label ?? string.Empty);
        Add("Unit", display.Unit ?? string.Empty);
        Add("FormatString", display.FormatString);
        Add("Value", "{Binding Coolant}");
        if (display.Quality != MeasurementQuality.Good)
        {
            Add("Quality", display.Quality);
        }
        else
        {
            Add("Quality", "{Binding CoolantQuality}");
        }

        if (display.ShowScale)
        {
            Add("ShowScale", "True");
            Add("Minimum", display.Minimum);
            Add("Maximum", display.Maximum);
        }

        if (double.IsFinite(display.Setpoint))
        {
            Add("Setpoint", display.Setpoint);
        }

        if (_customSize)
        {
            Add("ValueFontSize", Math.Round(display.ValueFontSize));
        }

        if (display.ValueColoring != GaugeValueColoring.None)
        {
            Add("ValueColoring", display.ValueColoring);
        }

        if (display.OverflowBehavior != DigitalDisplayOverflow.Indicator)
        {
            Add("OverflowBehavior", display.OverflowBehavior);
        }

        AddFlag(attributes, "ShowHistory", display.ShowHistory, true);
        if (display.ShowHistory && display.HistoryDuration != TimeSpan.FromSeconds(60))
        {
            Add("HistoryDuration", display.HistoryDuration.ToString("c", CultureInfo.InvariantCulture));
        }

        AddFlag(attributes, "ShowPrediction", display.ShowPrediction, true);
        if (display.ShowPrediction && display.PredictionHorizon != TimeSpan.FromSeconds(10))
        {
            Add("PredictionHorizon", display.PredictionHorizon.ToString("c", CultureInfo.InvariantCulture));
        }

        AddFlag(attributes, "ShowQuality", display.ShowQuality, true);
        AddFlag(attributes, "ShowValue", display.ShowValue, true);
        AddFlag(attributes, "IsEnabled", display.IsEnabled, true);

        var xaml = new StringBuilder("<d:DigitalDisplay");
        foreach (var attribute in attributes)
        {
            xaml.Append("\n    ").Append(attribute);
        }

        var ranges = display.Ranges?.ToArray() ?? [];
        if (ranges.Length > 0)
        {
            xaml.Append(">\n  <d:DigitalDisplay.Ranges>");
            foreach (var range in ranges)
            {
                xaml.Append(string.Create(CultureInfo.InvariantCulture,
                    $"\n    <d:GaugeRange From=\"{range.From}\" To=\"{range.To}\" Severity=\"{range.Severity}\" Label=\"{range.Label}\" />"));
            }

            xaml.Append("\n  </d:DigitalDisplay.Ranges>\n</d:DigitalDisplay>");
        }
        else
        {
            xaml.Append(" />");
        }

        var previous = _playXaml;
        _playXaml = xaml.ToString();
        if (previous != _playXaml)
        {
            Require<SelectableTextBlock>("PlayXamlText").Inlines = XamlHighlighter.Render(previous.Length == 0 ? _playXaml : previous, _playXaml);
        }

        static void AddFlag(List<string> attributes, string name, bool value, bool defaultValue)
        {
            if (value != defaultValue)
            {
                attributes.Add($"{name}=\"{(value ? "True" : "False")}\"");
            }
        }
    }

    private async void OnPlayCopy(object? sender, RoutedEventArgs e) =>
        Require<TextBlock>("PlayCopyStatus").Text = await ExampleSource.CopyAsync(this, _playXaml);

    private T Require<T>(string name) where T : Control =>
        this.FindControl<T>(name) ?? throw new InvalidOperationException($"Gallery element '{name}' is missing.");
}
