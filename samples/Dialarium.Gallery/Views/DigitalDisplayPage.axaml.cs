using Avalonia;
using Avalonia.Controls;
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

    private readonly DemoDriver _driver;
    private bool _compact;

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
        _driver.Warmup();
    }

    /// <summary>Gets the compiled example's XAML shown in the code dock.</summary>
    internal static string Source { get; } = DigitalDisplayExample.ReadSource();

    internal DemoDriver Driver => _driver;

    /// <summary>Gets the live displays of the console, in reading order.</summary>
    internal IReadOnlyList<DigitalDisplay> Displays { get; private set; } = [];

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

    private T Require<T>(string name) where T : Control =>
        this.FindControl<T>(name) ?? throw new InvalidOperationException($"Gallery element '{name}' is missing.");
}
