using System.ComponentModel;
using Avalonia;
using Avalonia.Automation;
using Path = Avalonia.Controls.Shapes.Path;
using Avalonia.Media;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using Dialarium.Avalonia.Themes;
using Dialarium.Gallery.ViewModels;

namespace Dialarium.Gallery.Views;

public sealed partial class MainWindow : Window
{
    public static FuncValueConverter<DialariumPalette, Geometry> PaletteIcon { get; } = new(palette => Geometry.Parse(palette switch
    {
        DialariumPalette.Modern => "M 3,16 A 9,9 0 1 1 21,16 M 12,12 L 17,7 M 10,18 L 14,18",
        DialariumPalette.Industrial => "M 3,4 L 21,4 L 21,20 L 3,20 Z M 7,8 L 17,8 M 7,12 L 14,12 M 7,16 L 17,16",
        DialariumPalette.Classic => "M 12,3 A 9,9 0 1 1 11.99,3 Z M 12,6 L 12,8 M 6,12 L 8,12 M 16,12 L 18,12 M 12,12 L 16,8",
        DialariumPalette.Night => "M 15,3 A 9,9 0 1 0 21,15 A 7,7 0 1 1 15,3 Z",
        _ => throw new ArgumentOutOfRangeException(nameof(palette)),
    }));
    public static FuncValueConverter<GalleryBrightness, Geometry> BrightnessIcon { get; } = new(brightness => Geometry.Parse(brightness switch
    {
        GalleryBrightness.System => "M 3,4 L 21,4 L 21,17 L 3,17 Z M 9,21 L 15,21 M 12,17 L 12,21",
        GalleryBrightness.Light => "M 12,8 A 4,4 0 1 1 11.99,8 Z M 12,2 L 12,4 M 12,20 L 12,22 M 2,12 L 4,12 M 20,12 L 22,12 M 5,5 L 6.5,6.5 M 17.5,17.5 L 19,19 M 19,5 L 17.5,6.5 M 6.5,17.5 L 5,19",
        GalleryBrightness.Dark => "M 19,15 A 8,8 0 0 1 9,5 A 8,8 0 1 0 19,15 Z",
        _ => throw new ArgumentOutOfRangeException(nameof(brightness)),
    }));

    private readonly DialariumTheme _theme = new();
    private bool? _compact;
    private readonly DispatcherTimer _simulationTimer = new() { Interval = TimeSpan.FromMilliseconds(50) };

    public MainWindow()
    {
        AvaloniaXamlLoader.Load(this);
        Styles.Add(_theme);
        DataContext = ViewModel;
        ViewModel.PropertyChanged += OnViewModelChanged;
        SizeChanged += OnWindowSizeChanged;
        _simulationTimer.Tick += OnSimulationTick;
        Require<TextBlock>("SearchShortcutText").Text = OperatingSystem.IsMacOS() ? "⌘ K" : "Ctrl K";
        // macOS keeps its native traffic lights over the content; other platforms use the gallery's own buttons.
        Require<StackPanel>("WindowButtons").IsVisible = !OperatingSystem.IsMacOS();
        if (OperatingSystem.IsMacOS())
        {
            Require<Grid>("SidebarContent").Margin = new Thickness(16, 48, 16, 20);
            Require<Border>("SidebarDragArea").Margin = new Thickness(-16, -48, -16, 0);
        }

        ApplyAppearance();
        ApplyLayout(Width);
    }

    public GalleryViewModel ViewModel { get; } = new();
    internal bool IsSimulationActive => _simulationTimer.IsEnabled;

    /// <summary>Lets tests drive playback one sample at a time without the wall-clock timer adding samples.</summary>
    internal TimeSpan SimulationInterval
    {
        get => _simulationTimer.Interval;
        set => _simulationTimer.Interval = value;
    }

    protected override void OnClosed(EventArgs e)
    {
        _simulationTimer.Stop();
        _simulationTimer.Tick -= OnSimulationTick;
        ViewModel.PropertyChanged -= OnViewModelChanged;
        SizeChanged -= OnWindowSizeChanged;
        base.OnClosed(e);
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(GalleryViewModel.Palette)
            or nameof(GalleryViewModel.Brightness)
            or nameof(GalleryViewModel.ReducedMotion))
        {
            ApplyAppearance();
        }

        if (e.PropertyName is nameof(GalleryViewModel.Section) or nameof(GalleryViewModel.IsGaugePlaying))
        {
            _simulationTimer.IsEnabled = (ViewModel.IsRadialGauge || ViewModel.IsLinearGauge) && ViewModel.IsGaugePlaying;
        }

        if (e.PropertyName == nameof(GalleryViewModel.Section))
        {
            Require<ScrollViewer>("PageScroll").Offset = default;
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == WindowStateProperty)
        {
            var maximized = WindowState == WindowState.Maximized;
            var button = Require<Button>("MaximizeButton");
            ToolTip.SetTip(button, maximized ? "Restore" : "Maximize");
            AutomationProperties.SetName(button, maximized ? "Restore window" : "Maximize window");
            Require<Path>("MaximizeGlyph").Data = Geometry.Parse(maximized
                ? "M 2.5,0.5 L 9.5,0.5 L 9.5,7.5 M 0.5,2.5 L 7.5,2.5 L 7.5,9.5 L 0.5,9.5 Z"
                : "M 0.5,0.5 L 9.5,0.5 L 9.5,9.5 L 0.5,9.5 Z");
        }
    }

    private void OnMinimizeWindow(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnToggleMaximizeWindow(object? sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnCloseWindow(object? sender, RoutedEventArgs e) => Close();

    private void OnSimulationTick(object? sender, EventArgs e) => ViewModel.AdvanceGauge();

    private void ApplyAppearance()
    {
        _theme.Palette = ViewModel.Palette;
        RequestedThemeVariant = ViewModel.Brightness switch
        {
            GalleryBrightness.Light => ThemeVariant.Light,
            GalleryBrightness.Dark => ThemeVariant.Dark,
            GalleryBrightness.System => ThemeVariant.Default,
            _ => throw new InvalidOperationException("Unknown brightness mode."),
        };
        Resources["Dialarium.Motion.Reduced"] = ViewModel.ReducedMotion;
    }

    private void OnOpenPlayground(object? sender, RoutedEventArgs e) =>
        ViewModel.Section = GallerySection.RadialGauge;

    private void OnOpenInstrument(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: NavigationEntry entry })
        {
            ViewModel.SelectedNavigationEntry = entry;
        }
    }

    private void OnNavigationContainerPrepared(object? sender, ContainerPreparedEventArgs e)
    {
        if (e.Container is ListBoxItem item && item.DataContext is NavigationEntry entry)
        {
            // Group headers and unreleased instruments stay visible but cannot be selected or focused.
            item.IsEnabled = entry.IsAvailable;
            item.Classes.Set("nav-header", entry.IsHeader);
            item.Classes.Set("nav-soon", entry.IsComingSoon);
        }
    }

    private void OnAppearanceContainerPrepared(object? sender, ContainerPreparedEventArgs e)
    {
        if (e.Container is ListBoxItem { DataContext: { } option } item)
        {
            var name = option.ToString() ?? throw new InvalidOperationException("Appearance option has no name.");
            AutomationProperties.SetName(item, name);
            ToolTip.SetTip(item, name);
        }
    }

    private void OnPaletteChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ReferenceEquals(e.Source, sender) && sender is ListBox picker && DataContext is GalleryViewModel viewModel)
        {
            if (picker.SelectedItem is DialariumPalette palette)
            {
                viewModel.Palette = palette;
            }
            else
            {
                picker.SetCurrentValue(SelectingItemsControl.SelectedItemProperty, viewModel.Palette);
            }
        }
    }

    private void OnBrightnessChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ReferenceEquals(e.Source, sender) && sender is ListBox picker && DataContext is GalleryViewModel viewModel)
        {
            if (picker.SelectedItem is GalleryBrightness brightness)
            {
                viewModel.Brightness = brightness;
            }
            else
            {
                picker.SetCurrentValue(SelectingItemsControl.SelectedItemProperty, viewModel.Brightness);
            }
        }
    }

    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = ViewModel.OpenFirstNavigationResult();
        }
        else if (e.Key == Key.Escape && ViewModel.NavigationFilter.Length > 0)
        {
            ViewModel.NavigationFilter = string.Empty;
            e.Handled = true;
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        var command = OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;
        if (e.Key == Key.K && e.KeyModifiers == command && _compact != true)
        {
            var search = Require<TextBox>("NavigationSearch");
            search.Focus(NavigationMethod.Tab);
            search.SelectAll();
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }

    private void OnWindowSizeChanged(object? sender, SizeChangedEventArgs e) =>
        ApplyLayout(e.NewSize.Width);

    private void ApplyLayout(double width)
    {
        var compact = width < 1080;
        if (_compact == compact)
        {
            return;
        }

        _compact = compact;
        Require<Grid>("Shell").ColumnDefinitions = new ColumnDefinitions(compact ? "0,*" : "248,*");
        Require<Border>("Sidebar").IsVisible = !compact;
        Require<ComboBox>("CompactNavigation").IsVisible = compact;
        Require<StackPanel>("Breadcrumbs").IsVisible = !compact;
        // Without the sidebar, the macOS traffic lights sit over the header instead.
        Require<Border>("TitleBar").Padding = new Thickness(compact && OperatingSystem.IsMacOS() ? 88 : 28, 14);
        var hero = Require<Grid>("HeroLayout");
        hero.ColumnDefinitions = new ColumnDefinitions(compact ? "*" : "*,*");
        hero.RowDefinitions = new RowDefinitions(compact ? "Auto,Auto" : "Auto");
        hero.RowSpacing = compact ? 12 : 0;
        var heroGauge = Require<Control>("HeroGauge");
        Grid.SetColumn(heroGauge, compact ? 0 : 1);
        Grid.SetRow(heroGauge, compact ? 1 : 0);
        var catalogue = Require<ItemsControl>("InstrumentCatalogue");
        catalogue.ItemsPanel = new FuncTemplate<Panel?>(() => new UniformGrid
        {
            Columns = compact ? 2 : 3,
            ColumnSpacing = 16,
            RowSpacing = 16,
        });
    }

    private T Require<T>(string name) where T : Control =>
        this.FindControl<T>(name) ?? throw new InvalidOperationException($"Gallery element '{name}' is missing.");
}
