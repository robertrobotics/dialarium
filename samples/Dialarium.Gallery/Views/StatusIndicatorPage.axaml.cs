using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Dialarium.Avalonia.Controls;
using Dialarium.Gallery.Examples;

namespace Dialarium.Gallery.Views;

/// <summary>Scenarios for the live overview. Each one is a complete, deterministic set of equipment states.</summary>
public enum VesselScenario
{
    Underway,
    Degraded,
    Emergency,
    NetworkLost,
}

/// <summary>
/// The StatusIndicator page: a vessel overview whose scenarios raise and clear states, every state in every
/// appearance, a playground, and copyable XAML. The page plays the host: it decides states and acknowledgement.
/// </summary>
public sealed partial class StatusIndicatorPage : UserControl
{
    private static readonly IReadOnlyList<(VesselScenario Scenario, string Name)> Scenarios =
    [
        (VesselScenario.Underway, "Underway"),
        (VesselScenario.Degraded, "Degraded"),
        (VesselScenario.Emergency, "Emergency"),
        (VesselScenario.NetworkLost, "Network lost"),
    ];

    private static readonly IReadOnlyList<SystemDefinition> Tiles =
    [
        new("Main engine",
            [Up(StatusState.Normal, "Running", "1,480 rpm · 72 % load"), Up(StatusState.Normal, "Running", "1,320 rpm · derated"),
             Up(StatusState.Error, "Shutdown", "Lube oil pressure low"), NoData("No data from engine control")]),
        new("Generator 2",
            [Up(StatusState.Normal, "Online", "412 kW · 50.0 Hz"), Up(StatusState.Warning, "Overload", "96 % · load shedding armed"),
             Up(StatusState.Normal, "Online", "Feeding the emergency bus"), NoData("No data from power management")]),
        new("Steering gear",
            [Up(StatusState.Normal, "Ready", "Pump 1 in service"), Up(StatusState.Warning, null, "Hydraulic oil temperature high"),
             Up(StatusState.Warning, null, "Pump 1 failed · pump 2 running"), NoData("No data from steering control")]),
        new("Fire detection",
            [Up(StatusState.Normal, "Armed", "36 loops healthy"), Up(StatusState.Normal, "Armed", "36 loops healthy"),
             Up(StatusState.Error, "Fire", "Engine room aft · zone 4"), NoData("Panel not reporting")]),
        new("Bilge level",
            [Up(StatusState.Normal, "Dry", "All wells below alarm level"), Up(StatusState.Normal, "Dry", "All wells below alarm level"),
             Up(StatusState.Warning, "High level", "Engine room well · pump started"), NoData("No data from bilge alarm unit")]),
        new("Shore power",
            [Up(StatusState.Disabled, "Off", "Not connected"), Up(StatusState.Disabled, "Off", "Not connected"),
             Up(StatusState.Disabled, "Off", "Not connected"), Up(StatusState.Disabled, "Off", "Not connected")]),
    ];

    private static readonly IReadOnlyList<SystemDefinition> Lamps =
    [
        new("Fuel pump A", [Up(StatusState.Normal), Up(StatusState.Normal), Up(StatusState.Normal), NoData()]),
        new("Fuel pump B", [Up(StatusState.Normal), Up(StatusState.Error, "Tripped"), Up(StatusState.Error, "Tripped"), NoData()]),
        new("Lube oil pump", [Up(StatusState.Normal), Up(StatusState.Normal), Up(StatusState.Error, "Low pressure"), NoData()]),
        new("Cooling water pump", [Up(StatusState.Normal), Up(StatusState.Warning, "Low flow"), Up(StatusState.Warning, "Low flow"), NoData()]),
        new("Purifier", [Up(StatusState.Disabled, "Standby"), Up(StatusState.Disabled, "Standby"), Up(StatusState.Disabled, "Standby"), NoData()]),
        new("Air compressor", [Up(StatusState.Normal), Up(StatusState.Normal), Up(StatusState.Normal), NoData()]),
        new("Boiler", [Up(StatusState.Disabled, "Off"), Up(StatusState.Disabled, "Off"), Up(StatusState.Disabled, "Off"), NoData()]),
        new("Ventilation fan", [Up(StatusState.Normal), Up(StatusState.Normal), Up(StatusState.Warning, "Fire damper closed"), NoData()]),
    ];

    private static readonly IReadOnlyList<SystemDefinition> Links =
    [
        new("GPS", [Up(StatusState.Normal, "Fix"), Up(StatusState.Normal, "Fix"), Up(StatusState.Normal, "Fix"), Up(StatusState.Normal, "Fix")]),
        new("AIS", [Up(StatusState.Normal), Up(StatusState.Warning, "No signal"), Up(StatusState.Warning, "No signal"), Up(StatusState.Normal)]),
        new("Radar", [Up(StatusState.Normal), Up(StatusState.Normal), Up(StatusState.Normal), Up(StatusState.Normal)]),
        new("Autopilot", [Up(StatusState.Disabled, "Standby"), Up(StatusState.Disabled, "Standby"), Up(StatusState.Disabled, "Off"), Up(StatusState.Disabled, "Standby")]),
        new("ECDIS", [Up(StatusState.Normal), Up(StatusState.Normal), Up(StatusState.Warning, "Route alarm"), Up(StatusState.Warning, "Sensor lost")]),
    ];

    private static readonly IReadOnlyList<(StatusState State, string Shape, string Label, string Word, string Detail)> MatrixRows =
    [
        (StatusState.Normal, "Lit circle with a check", "Drive ready", "Ready", "Pump 1 in service"),
        (StatusState.Warning, "Lit triangle with an exclamation mark", "Filter differential", "High", "Clean within 24 h"),
        (StatusState.Error, "Lit octagon with a cross", "Emergency stop", "Pressed", "Bridge console"),
        (StatusState.Disabled, "Unlit ring with a slash", "Heater", "Off", "Out of service"),
        (StatusState.Unknown, "Unlit dashed ring with a question mark", "Door interlock", "No data", "PLC not reporting"),
    ];

    private readonly List<(StatusIndicator Indicator, SystemDefinition System)> _live = [];
    private VesselScenario _scenario = VesselScenario.Underway;
    private bool _compact;
    private bool _resetting;
    private bool _customSize;
    private string _playXaml = string.Empty;

    public StatusIndicatorPage()
    {
        AvaloniaXamlLoader.Load(this);
        var tiles = Require<UniformGrid>("TileGrid");
        foreach (var system in Tiles)
        {
            tiles.Children.Add(Track(new StatusIndicator { Appearance = StatusIndicatorAppearance.Tile, Label = system.Name }, system));
        }

        var lamps = Require<StackPanel>("LampColumn");
        foreach (var system in Lamps)
        {
            lamps.Children.Add(Track(new StatusIndicator { Label = system.Name }, system));
        }

        var links = Require<WrapPanel>("BadgeRow");
        foreach (var system in Links)
        {
            links.Children.Add(Track(new StatusIndicator { Appearance = StatusIndicatorAppearance.Badge, Label = system.Name }, system));
        }

        BuildMatrix();
        var picker = Require<ListBox>("ScenarioPicker");
        picker.ItemsSource = Scenarios.Select(scenario => scenario.Name).ToArray();
        ApplyScenario(VesselScenario.Underway, raiseAttention: false);
        picker.SelectedIndex = 0;
        Require<SelectableTextBlock>("StatusXamlText").Inlines = XamlHighlighter.Render(Source, Source);
        InitializePlayground();
    }

    /// <summary>Gets the compiled example's XAML shown in the code dock.</summary>
    internal static string Source { get; } = StatusIndicatorExample.ReadSource();

    /// <summary>Gets the indicators of the live overview, in reading order.</summary>
    internal IReadOnlyList<StatusIndicator> LiveIndicators => _live.Select(entry => entry.Indicator).ToArray();

    /// <summary>Gets the indicators of the state matrix.</summary>
    internal IReadOnlyList<StatusIndicator> MatrixIndicators { get; private set; } = [];

    /// <summary>Gets the playground's indicator, whose properties the inspector edits.</summary>
    internal StatusIndicator PlaygroundIndicator => Require<StatusIndicator>("PlayIndicator");

    /// <summary>Gets the XAML that reproduces the playground indicator as configured.</summary>
    internal string PlayXaml => _playXaml;

    /// <summary>Gets the scenario on display.</summary>
    internal VesselScenario Scenario => _scenario;

    /// <summary>Narrow windows stack the overview, the tiles, and the playground in one column.</summary>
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
            var console = Require<Grid>("StatusConsole");
            console.ColumnDefinitions = new ColumnDefinitions(value ? "*" : "*,280");
            console.RowDefinitions = new RowDefinitions(value ? "Auto,Auto,Auto" : "Auto,Auto");
            Place("LampCard", value ? (1, 0, 1) : (0, 1, 1));
            Place("LinkCard", value ? (2, 0, 1) : (1, 0, 2));
            Require<UniformGrid>("TileGrid").Columns = value ? 1 : 2;
            Require<Grid>("StatusStageHeader").ColumnDefinitions = new ColumnDefinitions(value ? "*" : "*,Auto");
            Require<Grid>("StatusStageHeader").RowDefinitions = new RowDefinitions(value ? "Auto,Auto" : "Auto");
            Place("StatusTransport", value ? (1, 0, 1) : (0, 1, 1));
            Require<StackPanel>("StatusTransport").HorizontalAlignment = value ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            Require<StackPanel>("TransportActions").HorizontalAlignment = value ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            Require<Grid>("StateMatrix").ColumnDefinitions = new ColumnDefinitions(value ? "120,*,*,1.4*" : "190,*,*,1.6*");
            var playground = Require<Grid>("PlaygroundGrid");
            playground.ColumnDefinitions = new ColumnDefinitions(value ? "*" : "*,340");
            playground.RowDefinitions = new RowDefinitions(value ? "Auto,Auto" : "Auto");
            Place("PlayInspector", value ? (1, 0, 1) : (0, 1, 1));
        }
    }

    /// <summary>Applies a scenario as a host would: states change, and every newly abnormal state needs attention.</summary>
    internal void ApplyScenario(VesselScenario scenario, bool raiseAttention = true)
    {
        _scenario = scenario;
        var pulse = Require<CheckBox>("PulseEditor").IsChecked == true;
        foreach (var (indicator, system) in _live)
        {
            var (state, word, detail) = system.States[(int)scenario];
            var changed = indicator.State != state || indicator.StateText != word;
            indicator.State = state;
            indicator.StateText = word;
            indicator.Detail = detail;
            indicator.IsAnimationEnabled = pulse;
            // A return to normal keeps an unacknowledged halo: the operator has not seen the alarm yet.
            if (raiseAttention && changed && state is StatusState.Warning or StatusState.Error)
            {
                indicator.RequiresAttention = true;
            }
        }

        UpdateSummary();
    }

    /// <summary>Clears every halo, as an operator acknowledging the alarms on display.</summary>
    internal void AcknowledgeAll()
    {
        foreach (var (indicator, _) in _live)
        {
            indicator.RequiresAttention = false;
        }

        UpdateSummary();
    }

    private StatusIndicator Track(StatusIndicator indicator, SystemDefinition system)
    {
        _live.Add((indicator, system));
        return indicator;
    }

    private void UpdateSummary()
    {
        var abnormal = _live.Count(entry => entry.Indicator.State is StatusState.Warning or StatusState.Error);
        var unknown = _live.Count(entry => entry.Indicator.State == StatusState.Unknown);
        var waiting = _live.Count(entry => entry.Indicator.RequiresAttention);
        var parts = new List<string>();
        parts.Add(abnormal == 0 ? "No abnormal states" : $"{abnormal} abnormal");
        if (unknown > 0)
        {
            parts.Add($"{unknown} unknown");
        }

        parts.Add(waiting == 0 ? "nothing to acknowledge" : $"{waiting} waiting for acknowledgement");
        Require<TextBlock>("AttentionSummary").Text = string.Join(" · ", parts);
        Require<Button>("AcknowledgeButton").IsEnabled = waiting > 0;
    }

    private void BuildMatrix()
    {
        var matrix = Require<Grid>("StateMatrix");
        matrix.RowDefinitions = new RowDefinitions(string.Join(',', Enumerable.Repeat("Auto", MatrixRows.Count + 1)));
        string[] headers = ["STATE", "DOT", "BADGE", "TILE"];
        for (var column = 0; column < headers.Length; column++)
        {
            var header = new TextBlock { Text = headers[column], Classes = { "eyebrow" } };
            Grid.SetColumn(header, column);
            matrix.Children.Add(header);
        }

        var indicators = new List<StatusIndicator>();
        for (var row = 0; row < MatrixRows.Count; row++)
        {
            var (state, shape, label, word, detail) = MatrixRows[row];
            var description = new StackPanel
            {
                Spacing = 2,
                VerticalAlignment = VerticalAlignment.Center,
                Children =
                {
                    new TextBlock { Text = state.ToString(), FontWeight = FontWeight.SemiBold },
                    new TextBlock { Text = shape, Classes = { "muted" }, FontSize = 11.5, TextWrapping = TextWrapping.Wrap },
                },
            };
            var dot = new StatusIndicator { State = state, Label = label, VerticalAlignment = VerticalAlignment.Center };
            var badge = new StatusIndicator { State = state, Appearance = StatusIndicatorAppearance.Badge, StateText = word, VerticalAlignment = VerticalAlignment.Center };
            var tile = new StatusIndicator { State = state, Appearance = StatusIndicatorAppearance.Tile, Label = label, StateText = word, Detail = detail };
            Control[] cells = [description, dot, badge, tile];
            for (var column = 0; column < cells.Length; column++)
            {
                Grid.SetRow(cells[column], row + 1);
                Grid.SetColumn(cells[column], column);
                matrix.Children.Add(cells[column]);
            }

            indicators.AddRange([dot, badge, tile]);
        }

        MatrixIndicators = indicators;
    }

    private void Place(string name, (int Row, int Column, int Span) cell)
    {
        var control = Require<Control>(name);
        Grid.SetRow(control, cell.Row);
        Grid.SetColumn(control, cell.Column);
        Grid.SetColumnSpan(control, cell.Span);
    }

    private void OnScenarioChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ReferenceEquals(e.Source, sender) && sender is ListBox { SelectedIndex: >= 0 and var index } && Scenarios[index].Scenario != _scenario)
        {
            ApplyScenario(Scenarios[index].Scenario);
        }
    }

    private void OnAcknowledge(object? sender, RoutedEventArgs e) => AcknowledgeAll();

    private void OnPulseChanged(object? sender, RoutedEventArgs e)
    {
        var pulse = Require<CheckBox>("PulseEditor").IsChecked == true;
        foreach (var (indicator, _) in _live)
        {
            indicator.IsAnimationEnabled = pulse;
        }
    }

    private async void OnCopy(object? sender, RoutedEventArgs e) =>
        Require<TextBlock>("StatusCopyStatus").Text = await ExampleSource.CopyAsync(this, Source);

    private void InitializePlayground()
    {
        Require<ComboBox>("PlayStateEditor").ItemsSource = Enum.GetValues<StatusState>();
        Require<ComboBox>("PlayAppearanceEditor").ItemsSource = Enum.GetValues<StatusIndicatorAppearance>();
        PlaygroundIndicator.PropertyChanged += OnPlaygroundChanged;
        ResetPlayground();
    }

    /// <summary>Restores the playground indicator and its editors to the page's defaults.</summary>
    internal void ResetPlayground()
    {
        _resetting = true;
        try
        {
            var indicator = PlaygroundIndicator;
            indicator.State = StatusState.Warning;
            indicator.Appearance = StatusIndicatorAppearance.Tile;
            indicator.Label = "Steering gear";
            indicator.StateText = null;
            indicator.Detail = "Hydraulic oil temperature high";
            indicator.ShowLabel = true;
            indicator.RequiresAttention = true;
            indicator.IsAnimationEnabled = false;
            indicator.ClearValue(StatusIndicator.IndicatorSizeProperty);
            indicator.ClearValue(StatusIndicator.NormalBrushProperty);
            _customSize = false;
            Require<ComboBox>("PlayStateEditor").SelectedItem = indicator.State;
            Require<ComboBox>("PlayAppearanceEditor").SelectedItem = indicator.Appearance;
            Require<CheckBox>("PlayCalmEditor").IsChecked = false;
        }
        finally
        {
            _resetting = false;
        }

        SyncSizeEditor();
        UpdatePlayXaml();
    }

    private void OnPlayReset(object? sender, RoutedEventArgs e) => ResetPlayground();

    private void OnPlayEnumChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_resetting || !ReferenceEquals(e.Source, sender) || sender is not ComboBox { SelectedItem: { } item })
        {
            return;
        }

        switch (item)
        {
            case StatusState state:
                PlaygroundIndicator.State = state;
                break;
            case StatusIndicatorAppearance appearance:
                PlaygroundIndicator.Appearance = appearance;
                break;
        }
    }

    private void SyncSizeEditor()
    {
        if (_customSize)
        {
            return;
        }

        var wasResetting = _resetting;
        _resetting = true;
        try
        {
            Require<Slider>("PlaySizeEditor").Value = PlaygroundIndicator.IndicatorSize;
        }
        finally
        {
            _resetting = wasResetting;
        }
    }

    private void OnPlaySizeChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        var size = Math.Round(e.NewValue);
        if (!_resetting && size != Math.Round(PlaygroundIndicator.IndicatorSize))
        {
            _customSize = true;
            PlaygroundIndicator.IndicatorSize = size;
        }
    }

    private void OnPlayCalmChanged(object? sender, RoutedEventArgs e)
    {
        if (_resetting)
        {
            return;
        }

        var indicator = PlaygroundIndicator;
        if (Require<CheckBox>("PlayCalmEditor").IsChecked == true)
        {
            indicator[!StatusIndicator.NormalBrushProperty] = indicator.GetResourceObservable("Dialarium.Text.Secondary").ToBinding();
        }
        else
        {
            indicator.ClearValue(StatusIndicator.NormalBrushProperty);
        }

        UpdatePlayXaml();
    }

    private void OnPlaygroundChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        // The theme sets a size per appearance once styles apply; the slider follows it until the user picks one.
        if (e.Property == StatusIndicator.IndicatorSizeProperty)
        {
            SyncSizeEditor();
        }

        if (!_resetting && e.Property.OwnerType.IsAssignableTo(typeof(StatusIndicator)))
        {
            UpdatePlayXaml();
        }
    }

    private void UpdatePlayXaml()
    {
        var indicator = PlaygroundIndicator;
        var attributes = new List<string>();
        void Add(string name, object value) =>
            attributes.Add(string.Create(CultureInfo.InvariantCulture, $"{name}=\"{value}\""));

        if (indicator.Appearance != StatusIndicatorAppearance.Dot)
        {
            Add("Appearance", indicator.Appearance);
        }

        if (!string.IsNullOrEmpty(indicator.Label))
        {
            Add("Label", indicator.Label);
        }

        Add("State", "{Binding SteeringState}");
        if (!string.IsNullOrEmpty(indicator.StateText))
        {
            Add("StateText", indicator.StateText);
        }

        if (!string.IsNullOrEmpty(indicator.Detail))
        {
            Add("Detail", "{Binding SteeringDetail}");
        }

        Add("RequiresAttention", "{Binding SteeringUnacknowledged}");
        if (!indicator.ShowLabel)
        {
            Add("ShowLabel", "False");
        }

        if (_customSize)
        {
            Add("IndicatorSize", Math.Round(indicator.IndicatorSize));
        }

        if (indicator.IsAnimationEnabled)
        {
            Add("IsAnimationEnabled", "True");
        }

        if (Require<CheckBox>("PlayCalmEditor").IsChecked == true)
        {
            Add("NormalBrush", "{DynamicResource Dialarium.Text.Secondary}");
        }

        var xaml = new StringBuilder("<d:StatusIndicator");
        foreach (var attribute in attributes)
        {
            xaml.Append("\n    ").Append(attribute);
        }

        xaml.Append(" />");
        var previous = _playXaml;
        _playXaml = xaml.ToString();
        if (previous != _playXaml)
        {
            Require<SelectableTextBlock>("PlayXamlText").Inlines = XamlHighlighter.Render(previous.Length == 0 ? _playXaml : previous, _playXaml);
        }
    }

    private async void OnPlayCopy(object? sender, RoutedEventArgs e) =>
        Require<TextBlock>("PlayCopyStatus").Text = await ExampleSource.CopyAsync(this, _playXaml);

    private static (StatusState State, string? Word, string? Detail) Up(StatusState state, string? word = null, string? detail = null) =>
        (state, word, detail);

    private static (StatusState State, string? Word, string? Detail) NoData(string? detail = null) =>
        (StatusState.Unknown, "No data", detail);

    private T Require<T>(string name) where T : Control =>
        this.FindControl<T>(name) ?? throw new InvalidOperationException($"Gallery element '{name}' is missing.");

    /// <summary>One piece of equipment and its state in each scenario, indexed by <see cref="VesselScenario"/>.</summary>
    private sealed record SystemDefinition(string Name, (StatusState State, string? Word, string? Detail)[] States);
}
