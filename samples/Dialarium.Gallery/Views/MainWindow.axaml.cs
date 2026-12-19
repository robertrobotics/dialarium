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

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        FitToScreen();
    }

    /// <summary>Shrinks the default window to the screen's working area so the content never starts cut off.</summary>
    private void FitToScreen()
    {
        if (WindowState != WindowState.Normal || Screens.ScreenFromWindow(this) is not { } screen)
        {
            return;
        }

        var area = screen.WorkingArea;
        var available = area.Size.ToSize(screen.Scaling);
        var width = Math.Max(MinWidth, Math.Min(Width, available.Width * 0.94));
        var height = Math.Max(MinHeight, Math.Min(Height, available.Height * 0.94));
        if (width >= Width && height >= Height)
        {
            return;
        }

        Width = width;
        Height = height;
        Position = new PixelPoint(
            area.X + (int)((area.Width - width * screen.Scaling) / 2),
            area.Y + (int)((area.Height - height * screen.Scaling) / 2));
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
            or nameof(GalleryViewModel.Brightness))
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
        RequestedThemeVariant = ViewModel.IsDark ? ThemeVariant.Dark : ThemeVariant.Light;
    }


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
        Require<ShowroomView>("Showroom").IsCompact = compact;
        Require<DigitalDisplayPage>("DisplayPage").IsCompact = compact;
        Require<StatusIndicatorPage>("StatusPage").IsCompact = compact;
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
