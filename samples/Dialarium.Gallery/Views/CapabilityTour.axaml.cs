using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Dialarium.Avalonia.Controls;
using Dialarium.Gallery.Examples;
using Dialarium.Gallery.ViewModels;
using Dialarium.Measurements;

namespace Dialarium.Gallery.Views;

/// <summary>
/// Explains RadialGauge one capability at a time: the same live signal on two gauges, one without and one with the
/// capability, the plain-language reason it exists, and the XAML that turns it on.
/// </summary>
public sealed partial class CapabilityTour : UserControl
{
    private static readonly TimeSpan AutoPlayInterval = TimeSpan.FromSeconds(9);
    private readonly DemoDriver _driver;
    private readonly DispatcherTimer _autoPlay;
    private bool _compact;

    public CapabilityTour()
    {
        InitializeComponent();
        _driver = new DemoDriver(this);
        _driver.Advanced += (_, _) => UpdateLive();
        _autoPlay = new DispatcherTimer { Interval = AutoPlayInterval };
        _autoPlay.Tick += (_, _) => ShowNext();
        Require<TextBlock>("TourCount").Text = $"{Capability.All.Count} CAPABILITIES";
        var list = Require<ListBox>("CapabilityList");
        list.ItemsSource = Capability.All;
        list.SelectedIndex = 0;
    }

    public Capability Current { get; private set; } = Capability.All[0];

    internal DemoDriver Driver => _driver;

    /// <summary>Raised when the visitor asks to try the current capability in the Studio.</summary>
    public event EventHandler<Capability>? TryRequested;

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
            var layout = Require<Grid>("TourLayout");
            var detail = Require<Grid>("CapabilityDetail");
            layout.ColumnDefinitions = new ColumnDefinitions(value ? "*" : "272,*");
            layout.RowDefinitions = new RowDefinitions(value ? "Auto,Auto" : "Auto");
            layout.RowSpacing = value ? 24 : 0;
            Grid.SetColumn(detail, value ? 0 : 1);
            Grid.SetRow(detail, value ? 1 : 0);
            var comparison = Require<Grid>("Comparison");
            var with = Require<Border>("WithCard");
            comparison.ColumnDefinitions = new ColumnDefinitions(value ? "*" : "*,*");
            comparison.RowDefinitions = new RowDefinitions(value ? "Auto,Auto" : "Auto");
            Grid.SetColumn(with, value ? 0 : 1);
            Grid.SetRow(with, value ? 1 : 0);
        }
    }

    public void Show(Capability capability)
    {
        Require<ListBox>("CapabilityList").SelectedItem = capability;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        UpdateActivity();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _driver.IsActive = false;
        _autoPlay.Stop();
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

    private void UpdateActivity()
    {
        var active = IsVisible && VisualRoot is not null;
        _driver.IsActive = active && Current.IsLive;
        _autoPlay.IsEnabled = active && Require<ToggleSwitch>("AutoPlayToggle").IsChecked == true;
    }

    private void OnCapabilityChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ReferenceEquals(e.Source, sender) && sender is ListBox { SelectedItem: Capability capability })
        {
            Current = capability;
            Apply(capability);
        }
    }

    private void Apply(Capability capability)
    {
        Require<TextBlock>("CapabilityPosition").Text = capability.Position;
        Require<TextBlock>("CapabilityHeadline").Text = capability.Headline;
        Require<TextBlock>("CapabilityExplanation").Text = capability.Explanation;
        Require<TextBlock>("WithoutCaption").Text = capability.WithoutCaption;
        Require<TextBlock>("WithCaption").Text = capability.WithCaption;
        Require<TextBlock>("StepOne").Text = capability.Steps[0];
        Require<TextBlock>("StepTwo").Text = capability.Steps[1];
        Require<TextBlock>("StepThree").Text = capability.Steps[2];
        Require<SelectableTextBlock>("CapabilitySnippet").Text = capability.Snippet;

        var without = Require<RadialGauge>("WithoutGauge");
        var with = Require<RadialGauge>("WithGauge");
        _driver.Clear();
        foreach (var gauge in new[] { without, with })
        {
            Configure(gauge, capability);
        }

        (capability.Disable ?? (_ => { }))(without);
        capability.Enable(with);
        var signal = new DemoSignal(capability.Look);
        if (capability.IsLive)
        {
            _driver.Add(without, signal);
            _driver.Add(with, signal);
            _driver.Mood = capability.Mood;
            Dispatcher.UIThread.Post(() =>
            {
                if (ReferenceEquals(Current, capability))
                {
                    _driver.Warmup();
                }
            }, DispatcherPriority.Loaded);
        }
        else
        {
            var held = signal.Sample(0, capability.Mood);
            without.Value = held;
            with.Value = held;
        }

        UpdateActivity();
        UpdateLive();
    }

    private static void Configure(RadialGauge gauge, Capability capability)
    {
        GaugeEditing.ApplyLook(gauge, capability.Look);
        gauge.ClearValue(RadialGauge.ValueStyleProperty);
        gauge.ClearValue(InstrumentGaugeBase.ValueColoringProperty);
        gauge.Background = Brushes.Transparent;
        gauge.Resources["Dialarium.Surface.Shadow"] = default(BoxShadows);
        gauge.ShowTickLabels = true;
        gauge.Quality = MeasurementQuality.Good;
        // Every insight starts off, so each comparison isolates exactly one capability.
        gauge.ShowTrail = false;
        gauge.ShowPrediction = false;
        gauge.ShowHistory = false;
        gauge.Setpoint = double.NaN;
        gauge.IsSetpointAligned = false;
    }

    private void UpdateLive() =>
        Require<TextBlock>("CapabilityLive").Text = Current.Live(Require<RadialGauge>("WithGauge"));

    private void ShowNext()
    {
        var list = Require<ListBox>("CapabilityList");
        list.SelectedIndex = (list.SelectedIndex + 1) % Capability.All.Count;
    }

    private void OnAutoPlayChanged(object? sender, RoutedEventArgs e) => UpdateActivity();

    private async void OnCopySnippet(object? sender, RoutedEventArgs e)
    {
        var button = Require<Button>("CopySnippetButton");
        var status = await ExampleSource.CopyAsync(this, Current.Snippet);
        button.Content = status.StartsWith("Copied", StringComparison.Ordinal) ? "Copied" : "Copy";
    }

    private void OnTryInStudio(object? sender, RoutedEventArgs e) => TryRequested?.Invoke(this, Current);

    private T Require<T>(string name) where T : Control =>
        this.FindControl<T>(name) ?? throw new InvalidOperationException($"Capability tour element '{name}' is missing.");
}
