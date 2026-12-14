using System.ComponentModel;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Dialarium.Avalonia.Controls;
using Dialarium.Gallery.Examples;
using Dialarium.Gallery.ViewModels;

namespace Dialarium.Gallery.Views;

public sealed partial class LinearGaugePage : UserControl
{
    /// <summary>Two-way: NaN (none) shows as an empty number box, and clearing the box writes NaN back.</summary>
    public static IValueConverter OptionalNumber { get; } = new OptionalNumberConverter();

    public static FuncValueConverter<Orientation, double> DeckWidth { get; } =
        new(orientation => orientation == Orientation.Vertical ? 280 : double.PositiveInfinity);
    public static FuncValueConverter<LinearGaugeMovementMode, bool> IsMovingScale { get; } =
        new(mode => mode == LinearGaugeMovementMode.MovingScale);
    public static FuncValueConverter<double?, string> CompassPoint { get; } = new(value =>
    {
        if (value is not { } bearing)
        {
            return "--";
        }

        return ((int)Math.Floor(((bearing % 360 + 360) % 360 + 22.5) / 45) % 8) switch
        {
            0 => "N / NORTH",
            1 => "NE / NORTH EAST",
            2 => "E / EAST",
            3 => "SE / SOUTH EAST",
            4 => "S / SOUTH",
            5 => "SW / SOUTH WEST",
            6 => "W / WEST",
            7 => "NW / NORTH WEST",
            _ => throw new InvalidOperationException("Invalid compass sector."),
        };
    });

    public static FuncValueConverter<LinearGaugeMovementMode, string> MovementLabel { get; } = new(mode => mode switch
    {
        LinearGaugeMovementMode.MovingPointer => "Moving pointer",
        LinearGaugeMovementMode.MovingScale => "Moving scale / fixed pointer",
        _ => throw new ArgumentOutOfRangeException(nameof(mode)),
    });
    public static FuncValueConverter<LinearGaugePointerStyle, string> PointerLabel { get; } = new(style => style switch
    {
        LinearGaugePointerStyle.Auto => "Auto / match movement",
        LinearGaugePointerStyle.Triangle => "Triangle and hairline",
        LinearGaugePointerStyle.Line => "Line",
        _ => throw new ArgumentOutOfRangeException(nameof(style)),
    });

    private GalleryViewModel? _subscribed;
    private bool _xamlPending;
    private bool? _compact;
    private int _lookColumns;

    public LinearGaugePage()
    {
        AvaloniaXamlLoader.Load(this);
        DataContextChanged += OnDataContextChanged;
        SizeChanged += OnSizeChanged;
        Require<LinearGauge>("LiveGauge").PropertyChanged += OnLiveGaugeChanged;
        Require<ListBox>("ScenarioChips").ItemsSource = RadialGaugePage.QuickScenarios;
        Require<ListBox>("InspectorMode").SelectedIndex = 0;
    }

    private GalleryViewModel ViewModel => DataContext as GalleryViewModel
        ?? throw new InvalidOperationException("The linear gallery requires its typed view model.");

    private T Require<T>(string name) where T : Control =>
        this.FindControl<T>(name) ?? throw new InvalidOperationException($"The linear gallery part '{name}' is missing.");

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_subscribed is not null)
        {
            _subscribed.PropertyChanged -= OnViewModelChanged;
            _subscribed.GaugeLookApplied -= OnGaugeLookApplied;
        }

        _subscribed = DataContext as GalleryViewModel;
        if (_subscribed is not null)
        {
            _subscribed.PropertyChanged += OnViewModelChanged;
            _subscribed.GaugeLookApplied += OnGaugeLookApplied;
            OnGaugeLookApplied(this, EventArgs.Empty);
            SyncScenarioChips();
            ScheduleXaml();
        }
    }

    private bool _syncingChips;

    private void SyncScenarioChips()
    {
        if (_subscribed is null)
        {
            return;
        }

        _syncingChips = true;
        try
        {
            Require<ListBox>("ScenarioChips").SelectedItem =
                RadialGaugePage.QuickScenarios.Contains(_subscribed.GaugeScenario) ? _subscribed.GaugeScenario : null;
        }
        finally
        {
            _syncingChips = false;
        }
    }

    private void OnScenarioChipChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (!_syncingChips && ReferenceEquals(e.Source, sender) && sender is ListBox { SelectedItem: GaugeScenario scenario }
            && _subscribed is not null)
        {
            _subscribed.IsGaugePlaying = false;
            _subscribed.GaugeScenario = scenario;
        }
    }

    private void OnInspectorModeChanged(object? sender, SelectionChangedEventArgs e) =>
        InspectorModes.Apply(this, sender);

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(GalleryViewModel.GaugeScenario))
        {
            SyncScenarioChips();
        }

        if (e.PropertyName is nameof(GalleryViewModel.Palette) or nameof(GalleryViewModel.Section)
            or nameof(GalleryViewModel.IsGaugePlaying))
        {
            ScheduleXaml();
        }
    }

    private void OnLiveGaugeChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == LinearGauge.OrientationProperty)
        {
            Require<LinearGauge>("LiveGauge").MaxWidth = ViewModel.LinearOrientation == Orientation.Vertical ? 220 : double.PositiveInfinity;
        }

        if (GaugeXaml.Affects(e.Property) && !(e.Property == GaugeBase.ValueProperty && _subscribed?.IsGaugePlaying == true))
        {
            ScheduleXaml();
        }
    }

    private void ScheduleXaml()
    {
        if (!_xamlPending)
        {
            _xamlPending = true;
            Dispatcher.UIThread.Post(UpdateXaml, DispatcherPriority.Background);
        }
    }

    internal void UpdateXaml()
    {
        _xamlPending = false;
        if (_subscribed is { IsLinearGauge: true } viewModel)
        {
            viewModel.ExampleSource = GaugeXaml.Write(Require<LinearGauge>("LiveGauge"), viewModel.Palette);
        }
    }

    private void OnGaugeLookApplied(object? sender, EventArgs e)
    {
        var gauge = Require<LinearGauge>("LiveGauge");
        foreach (var property in GaugeEditing.EditedProperties)
        {
            gauge.ClearValue(property);
        }

        if (ViewModel.SelectedGaugeLook.IsCyclic)
        {
            GaugeEditing.ApplyHeadingAppearance(gauge);
        }

        foreach (var editor in this.GetLogicalDescendants().OfType<TextBox>())
        {
            BindingOperations.GetBindingExpressionBase(editor, TextBox.TextProperty)?.UpdateTarget();
        }

        // A new look is a different signal: its trail, rate, and history start fresh, then a recorded minute is
        // replayed once bindings have delivered the look's scale, since a scale change would discard the samples.
        gauge.TimeProvider = _clock;
        var look = ViewModel.SelectedGaugeLook;
        Dispatcher.UIThread.Post(() =>
        {
            if (DataContext is GalleryViewModel { SelectedGaugeLook: var current, IsGaugePlaying: false } && current == look)
            {
                GaugeEditing.SeedHistory(gauge, look, _clock);
            }
        }, DispatcherPriority.Loaded);
    }

    private readonly GaugeEditing.WarmupClock _clock = new();

    private void OnSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        var compact = e.NewSize.Width < 780;
        var resultsWidth = e.NewSize.Width - (compact ? 0 : 206);
        var columns = resultsWidth >= 760 ? 3 : resultsWidth >= 460 ? 2 : 1;
        if (columns != _lookColumns)
        {
            _lookColumns = columns;
            Require<ListBox>("GaugeLookPicker").ItemsPanel =
                new FuncTemplate<Panel?>(() => new UniformGrid { Columns = columns, ColumnSpacing = 14, RowSpacing = 14 });
        }

        if (_compact == compact)
        {
            return;
        }

        _compact = compact;
        var browser = Require<Grid>("LookBrowser");
        var results = Require<StackPanel>("LookResults");
        browser.ColumnDefinitions = new ColumnDefinitions(compact ? "*" : "190,*");
        browser.RowDefinitions = new RowDefinitions(compact ? "Auto,Auto" : "Auto");
        browser.RowSpacing = compact ? 14 : 0;
        Grid.SetColumn(results, compact ? 0 : 1);
        Grid.SetRow(results, compact ? 1 : 0);
        Require<LookCategoryPicker>("LookCategories").IsCompact = compact;
        var layout = Require<Grid>("GaugeLayout");
        var inspector = Require<Border>("GaugeInspector");
        layout.ColumnDefinitions = new ColumnDefinitions(compact ? "*" : "*,356");
        layout.RowDefinitions = new RowDefinitions(compact ? "Auto,Auto" : "Auto");
        layout.RowSpacing = compact ? 20 : 0;
        Grid.SetColumn(inspector, compact ? 0 : 1);
        Grid.SetRow(inspector, compact ? 1 : 0);
    }

    private void OnPlay(object? sender, RoutedEventArgs e) => ViewModel.IsGaugePlaying = !ViewModel.IsGaugePlaying;
    private void OnLookSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ReferenceEquals(e.Source, sender) && sender is ListBox picker && _subscribed is { IsLinearGauge: true } viewModel)
        {
            if (picker.SelectedItem is GaugeLook look)
            {
                viewModel.SelectedGaugeLook = look;
            }
            else
            {
                if (picker.Items.Contains(viewModel.SelectedGaugeLook))
                {
                    picker.SetCurrentValue(SelectingItemsControl.SelectedItemProperty, viewModel.SelectedGaugeLook);
                }
            }
        }
    }

    private void OnStep(object? sender, RoutedEventArgs e)
    {
        ViewModel.IsGaugePlaying = false;
        ViewModel.AdvanceGauge();
    }

    private void OnReset(object? sender, RoutedEventArgs e) => ViewModel.ResetGauge();
    private void OnShowLooks(object? sender, RoutedEventArgs e) => Require<StackPanel>("LookSection").BringIntoView();

    private void OnAddRange(object? sender, RoutedEventArgs e) => ViewModel.GaugeRanges.Add(new GaugeRange
    {
        From = ViewModel.GaugeMaximum,
        To = ViewModel.GaugeMaximum + Math.Max(1, Math.Abs(ViewModel.GaugeMaximum - ViewModel.GaugeMinimum) * 0.2),
        Label = "New range",
    });

    private void OnRemoveRange(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: GaugeRange range })
        {
            throw new InvalidOperationException("A range removal requires its edited range.");
        }

        ViewModel.GaugeRanges.Remove(range);
    }

    private async void OnCopy(object? sender, RoutedEventArgs e) =>
        ViewModel.CopyStatus = await ExampleSource.CopyAsync(this, ViewModel.ExampleSource);

    private sealed class OptionalNumberConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            value is double number && double.IsFinite(number) ? (decimal)number : null;

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            value is decimal number ? (double)number : double.NaN;
    }
}
