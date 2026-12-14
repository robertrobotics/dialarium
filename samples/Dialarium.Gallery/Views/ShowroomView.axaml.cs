using System.Text;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Themes;
using Dialarium.Gallery.Examples;
using Dialarium.Gallery.ViewModels;

namespace Dialarium.Gallery.Views;

/// <summary>
/// The gallery's front page: an industry console of live instruments, each fed by a deterministic signal, with
/// scenarios that show how the instruments stay calm, drift, and raise alarms.
/// </summary>
public sealed partial class ShowroomView : UserControl
{
    private static readonly IReadOnlyList<(DemoMood Mood, string Name, string Description)> Moods =
    [
        (DemoMood.Steady, "Steady", "Normal operation: calm, neutral instruments"),
        (DemoMood.Drift, "Drifting", "Readings creep toward their limits"),
        (DemoMood.Alarm, "Alarm", "Limits are crossed: colour, shape and words appear"),
    ];

    private readonly DialariumTheme _sceneTheme = new();
    private readonly DemoDriver _driver;
    private bool _compact;

    public ShowroomView()
    {
        InitializeComponent();
        _driver = new DemoDriver(this);
        Require<Grid>("SceneConsole").Styles.Add(_sceneTheme);
        var scenes = Require<ListBox>("ScenePicker");
        scenes.ItemsSource = ShowroomScene.All;
        var moods = Require<ListBox>("MoodPicker");
        moods.ItemsSource = Moods.Select(mood => mood.Name).ToArray();
        moods.SelectedIndex = 0;
        scenes.SelectedIndex = 0;
    }

    private GalleryViewModel ViewModel => DataContext as GalleryViewModel
        ?? throw new InvalidOperationException("The showroom requires a gallery view model.");

    public ShowroomScene Scene { get; private set; } = ShowroomScene.All[0];

    /// <summary>Gets the live instruments of the current scene, in console order.</summary>
    internal IReadOnlyList<InstrumentGaugeBase> Instruments { get; private set; } = [];

    internal DemoDriver Driver => _driver;

    /// <summary>Narrow windows stack the console vertically instead of left, centre, right.</summary>
    public bool IsCompact
    {
        get => _compact;
        set
        {
            if (_compact != value)
            {
                _compact = value;
                BuildConsole();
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

    private void OnSceneChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ReferenceEquals(e.Source, sender) && sender is ListBox { SelectedItem: ShowroomScene scene })
        {
            Scene = scene;
            Require<TextBlock>("SceneEyebrow").Text = $"SHOWROOM · {scene.Name.ToUpperInvariant()}";
            Require<TextBlock>("SceneTitle").Text = scene.Title;
            Require<TextBlock>("SceneStory").Text = scene.Story;
            Require<TextBlock>("SceneCopyStatus").IsVisible = false;
            _sceneTheme.Palette = scene.Palette;
            BuildConsole();
        }
    }

    private void OnMoodChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ReferenceEquals(e.Source, sender) && sender is ListBox { SelectedIndex: >= 0 and var index })
        {
            Require<TextBlock>("MoodDescription").Text = Moods[index].Description;
            _driver.Mood = Moods[index].Mood;
        }
    }

    private void OnTogglePlay(object? sender, RoutedEventArgs e)
    {
        _driver.IsPlaying = !_driver.IsPlaying;
        Require<global::Avalonia.Controls.Shapes.Path>("ScenePlayGlyph").Data = Geometry.Parse(_driver.IsPlaying ? "M 0,0 L 0,12 M 6,0 L 6,12" : "M 0,0 L 10,6 L 0,12 Z");
    }

    private void OnOpenPrimary(object? sender, RoutedEventArgs e) => Open(Scene.Instruments[0]);

    private void Open(SceneInstrument instrument)
    {
        var viewModel = ViewModel;
        viewModel.Section = instrument.IsLinear ? GallerySection.LinearGauge : GallerySection.RadialGauge;
        viewModel.SelectedGaugeLook = instrument.Look;
        viewModel.Palette = Scene.Palette;
        viewModel.PageMode = InstrumentPageMode.Studio;
    }

    private async void OnCopyScene(object? sender, RoutedEventArgs e)
    {
        var status = Require<TextBlock>("SceneCopyStatus");
        status.Text = await ExampleSource.CopyAsync(this, SceneXaml());
        status.IsVisible = true;
    }

    internal string SceneXaml()
    {
        var builder = new StringBuilder();
        builder.Append("<!-- ").Append(Scene.Title).Append(". Theme, once in App.axaml: <themes:DialariumTheme Palette=\"")
            .Append(Scene.Palette).Append("\" />\n")
            .Append("     On the root element: xmlns:controls=\"using:Dialarium.Avalonia.Controls\"\n")
            .Append("                          xmlns:collections=\"using:Avalonia.Collections\" -->\n");
        foreach (var gauge in Instruments)
        {
            // Each instrument repeats the theme and namespace notes; the scene states them once.
            var xaml = Comments().Replace(GaugeXaml.Write(gauge, Scene.Palette), string.Empty).Trim();
            builder.Append(xaml).Append("\n\n");
        }

        return builder.ToString().TrimEnd() + "\n";
    }

    [System.Text.RegularExpressions.GeneratedRegex("<!--.*?-->\\s*", System.Text.RegularExpressions.RegexOptions.Singleline)]
    private static partial System.Text.RegularExpressions.Regex Comments();

    private void BuildConsole()
    {
        var console = Require<Grid>("SceneConsole");
        console.Children.Clear();
        _driver.Clear();
        var instruments = new List<InstrumentGaugeBase>();
        var primary = Scene.Instruments.Where(item => item.Slot == SceneSlot.Primary).ToArray();
        var centre = Scene.Instruments.Where(item => item.Slot == SceneSlot.Centre).ToArray();
        var secondary = Scene.Instruments.Where(item => item.Slot == SceneSlot.Secondary).ToArray();

        var columns = new[] { primary, centre, secondary }.Where(slot => slot.Length > 0).ToArray();
        if (_compact)
        {
            console.ColumnDefinitions = new ColumnDefinitions("*");
            console.RowDefinitions = new RowDefinitions(string.Join(",", columns.Select(_ => "Auto")));
            console.RowSpacing = 24;
            console.ColumnSpacing = 0;
        }
        else
        {
            console.ColumnDefinitions = new ColumnDefinitions(string.Join(",", columns.Select(_ => "Auto")));
            console.RowDefinitions = new RowDefinitions("Auto");
            console.ColumnSpacing = 28;
            console.RowSpacing = 0;
        }

        for (var index = 0; index < columns.Length; index++)
        {
            var slot = columns[index];
            var isCentre = slot[0].Slot == SceneSlot.Centre;
            var column = new StackPanel
            {
                Spacing = isCentre ? 18 : 0,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            foreach (var item in slot)
            {
                var (tile, gauge) = CreateTile(item, isCentre);
                instruments.Add(gauge);
                column.Children.Add(tile);
            }

            if (_compact)
            {
                Grid.SetRow(column, index);
            }
            else
            {
                Grid.SetColumn(column, index);
            }

            console.Children.Add(column);
        }

        Instruments = instruments;
        // Configure first, then replay: bindings and theme resources must not reset the samples afterwards.
        Dispatcher.UIThread.Post(() =>
        {
            if (ReferenceEquals(Instruments, instruments))
            {
                _driver.Warmup();
            }
        }, DispatcherPriority.Loaded);
    }

    private (Control Tile, InstrumentGaugeBase Gauge) CreateTile(SceneInstrument item, bool compact)
    {
        InstrumentGaugeBase gauge = item.IsLinear ? new LinearGauge() : new RadialGauge();
        GaugeEditing.ApplyLook(gauge, item.Look);
        gauge.Padding = new Thickness(4);
        // The console provides the surface; every instrument sits directly on it.
        gauge.Background = Brushes.Transparent;
        gauge.BorderThickness = default;
        gauge.Resources["Dialarium.Surface.Shadow"] = default(BoxShadows);
        gauge.Focusable = false;
        AutomationProperties.SetName(gauge, item.Look.Label);
        if (gauge is RadialGauge radial)
        {
            var size = compact ? 230 : 380;
            radial.Width = size;
            radial.Height = size;
            radial.ShowTickLabels = !compact;
            if (compact)
            {
                radial.ValueFontSize = 34;
                radial.ShowHistory = false;
            }
        }
        else if (gauge is LinearGauge linear)
        {
            var vertical = linear.Orientation == Orientation.Vertical;
            linear.Width = vertical ? 150 : 260;
            linear.Height = vertical ? 300 : 150;
            linear.ShowTickLabels = true;
            linear.MinorTickCount = linear.IsCyclic ? 2 : 1;
        }

        _driver.Add(gauge, item.Signal);

        var open = new Button
        {
            Classes = { "tile-action" },
            Content = "Customize",
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            [ToolTip.TipProperty] = $"Open {item.Look.Name} in the Studio",
        };
        AutomationProperties.SetName(open, $"Customize {item.Look.Name}");
        open.Click += (_, _) => Open(item);
        var caption = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            ColumnSpacing = 12,
            Margin = new Thickness(6, 4, 2, 0),
        };
        caption.Children.Add(new StackPanel
        {
            Spacing = 1,
            Children =
            {
                new TextBlock { Text = item.Look.Name, FontWeight = FontWeight.SemiBold, FontSize = 12.5 },
                new TextBlock { Text = item.Look.Industry, Classes = { "muted" }, FontSize = 11 },
            },
        });
        Grid.SetColumn(open, 1);
        caption.Children.Add(open);
        var tile = new StackPanel
        {
            Classes = { "scene-tile" },
            Spacing = 4,
            Children = { gauge, caption },
        };
        if (compact || item.IsLinear)
        {
            return (new Border { Classes = { "scene-card" }, Child = tile }, gauge);
        }

        return (tile, gauge);
    }

    private T Require<T>(string name) where T : Control =>
        this.FindControl<T>(name) ?? throw new InvalidOperationException($"Showroom element '{name}' is missing.");
}
