using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Interactivity;
using Avalonia;
using Avalonia.Media;
using Avalonia.Markup.Xaml;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Dialarium.Avalonia.Controls;
using Dialarium.Gallery.Examples;
using Dialarium.Gallery.ViewModels;
using System.ComponentModel;

namespace Dialarium.Gallery.Views;

public sealed partial class RadialGaugePage : UserControl
{
    public static FuncValueConverter<GaugeScenario, string> ScenarioLabel { get; } = new(scenario => scenario switch
    {
        GaugeScenario.Custom => "Custom / manual input",
        GaugeScenario.Normal => "Normal operation",
        GaugeScenario.Warning => "Warning threshold",
        GaugeScenario.Critical => "Critical threshold",
        GaugeScenario.Missing => "Missing reading",
        GaugeScenario.Uncertain => "Uncertain quality",
        GaugeScenario.Stale => "Stale reading",
        GaugeScenario.Bad => "Bad / unusable quality",
        GaugeScenario.BelowRange => "Below scale minimum",
        GaugeScenario.AboveRange => "Above scale maximum",
        GaugeScenario.Invalid => "Invalid / infinite value",
        _ => throw new InvalidOperationException("Unknown reading scenario."),
    });

    private bool? _compact;
    private int _lookColumns;
    private GalleryViewModel? _subscribed;
    private bool _xamlPending;

    public RadialGaugePage()
    {
        AvaloniaXamlLoader.Load(this);
        SizeChanged += OnSizeChanged;
        DataContextChanged += OnDataContextChanged;
        Require<RadialGauge>("LiveGauge").PropertyChanged += OnLiveGaugeChanged;
    }

    private GalleryViewModel ViewModel => DataContext as GalleryViewModel
        ?? throw new InvalidOperationException("The radial gallery requires its typed view model.");

    private T Require<T>(string name) where T : Control =>
        this.FindControl<T>(name) ?? throw new InvalidOperationException($"The radial gallery part '{name}' is missing.");

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_subscribed is not null)
        {
            _subscribed.GaugeLookApplied -= OnGaugeLookApplied;
            _subscribed.PropertyChanged -= OnViewModelChanged;
        }

        _subscribed = DataContext as GalleryViewModel;
        if (_subscribed is not null)
        {
            _subscribed.GaugeLookApplied += OnGaugeLookApplied;
            _subscribed.PropertyChanged += OnViewModelChanged;
            OnGaugeLookApplied(this, EventArgs.Empty);
            ScheduleXaml();
        }
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(GalleryViewModel.Palette) or nameof(GalleryViewModel.IsGaugePlaying) or nameof(GalleryViewModel.Section))
        {
            ScheduleXaml();
        }
    }

    private void OnLiveGaugeChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        // Playback changes the reading 20 times a second; the snippet catches up when playback stops.
        if (GaugeXaml.Affects(e.Property) && !(e.Property == GaugeBase.ValueProperty && _subscribed?.IsGaugePlaying == true))
        {
            ScheduleXaml();
        }
    }

    /// <summary>Coalesces a burst of edits (such as applying a look) into one regeneration.</summary>
    private void ScheduleXaml()
    {
        if (_xamlPending)
        {
            return;
        }

        _xamlPending = true;
        Dispatcher.UIThread.Post(UpdateXaml, DispatcherPriority.Background);
    }

    internal void UpdateXaml()
    {
        _xamlPending = false;
        if (_subscribed is { IsLinearGauge: false } viewModel)
        {
            viewModel.ExampleSource = GaugeXaml.Write(Require<RadialGauge>("LiveGauge"), viewModel.Palette);
        }
    }

    private void OnGaugeLookApplied(object? sender, EventArgs e)
    {
        // A look is a complete starting point, so local fine-tuning from the inspector is discarded.
        var gauge = Require<RadialGauge>("LiveGauge");
        foreach (var property in GaugeEditing.EditedProperties)
        {
            gauge.ClearValue(property);
        }

        gauge.ClearValue(RadialGauge.ValueStyleProperty);
        gauge.ClearValue(RadialGauge.ForegroundProperty);
        gauge.Background = Brushes.Transparent;
        if (ViewModel.SelectedGaugeLook.AutomotiveAccent is not null)
        {
            GaugeEditing.ApplyAutomotiveAppearance(gauge, ViewModel.SelectedGaugeLook);
        }

        foreach (var editor in this.GetLogicalDescendants().OfType<TextBox>())
        {
            BindingOperations.GetBindingExpressionBase(editor, TextBox.TextProperty)?.UpdateTarget();
        }

        // A new look is a different signal: its trail, rate, and history start fresh. Then replay a recorded minute
        // so the trail, prediction, and history are visible the moment the look opens, not only after Play.
        // Seed once bindings have delivered the look's scale and options; a scale change would discard the samples.
        gauge.TimeProvider = _clock;
        var look = ViewModel.SelectedGaugeLook;
        Dispatcher.UIThread.Post(() =>
        {
            if (DataContext is GalleryViewModel { SelectedGaugeLook: var current, IsGaugePlaying: false } && current == look)
            {
                SeedHistory(gauge, look);
            }
        }, DispatcherPriority.Loaded);
    }

    private readonly WarmupClock _clock = new();

    private void SeedHistory(RadialGauge gauge, GaugeLook look)
    {
        const int samples = 600;
        var step = TimeSpan.FromMilliseconds(100);
        var span = look.Maximum - look.Minimum;
        _clock.Shift = -(step * samples);
        for (var index = 1; index <= samples; index++)
        {
            // A slow approach from below with a gentle swell: it ends exactly on the look's reading while still
            // rising, so the trail and the prediction chevron have something to show.
            var x = (double)index / samples;
            var value = look.Value - (span * 0.15 * (1 - x)) + (span * 0.02 * (Math.Sin(x * 6.5) - Math.Sin(6.5)));
            _clock.Shift += step;
            gauge.SetCurrentValue(GaugeBase.ValueProperty, index == samples ? look.Value : value);
        }

        _clock.Shift = TimeSpan.Zero;
        BindingOperations.GetBindingExpressionBase(gauge, GaugeBase.ValueProperty)?.UpdateTarget();
    }

    /// <summary>The system clock, shifted into the past while a warm-up minute is replayed.</summary>
    private sealed class WarmupClock : TimeProvider
    {
        public TimeSpan Shift { get; set; }

        public override DateTimeOffset GetUtcNow() => TimeProvider.System.GetUtcNow() + Shift;
    }

    private void OnSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        var width = e.NewSize.Width;
        var compact = width < 780;
        var resultsWidth = width - (compact ? 0 : 206);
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
        layout.ColumnDefinitions = new ColumnDefinitions(compact ? "*" : "*,328");
        layout.RowDefinitions = new RowDefinitions(compact ? "Auto,Auto" : "Auto");
        layout.RowSpacing = compact ? 20 : 0;
        Grid.SetColumn(inspector, compact ? 0 : 1);
        Grid.SetRow(inspector, compact ? 1 : 0);
    }

    private void OnPlay(object? sender, RoutedEventArgs e) => ViewModel.IsGaugePlaying = !ViewModel.IsGaugePlaying;
    private void OnLookSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ReferenceEquals(e.Source, sender) && sender is ListBox picker && _subscribed is { IsRadialGauge: true } viewModel)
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

    private void OnPreviewMotion(object? sender, RoutedEventArgs e) => ViewModel.PreviewGaugeMotion();
    private void OnStep(object? sender, RoutedEventArgs e)
    {
        ViewModel.IsGaugePlaying = false;
        ViewModel.AdvanceGauge();
    }

    private void OnReset(object? sender, RoutedEventArgs e) => ViewModel.ResetGauge();

    private void OnShowLooks(object? sender, RoutedEventArgs e) => Require<StackPanel>("LookSection").BringIntoView();

    private void OnAddRange(object? sender, RoutedEventArgs e)
    {
        var minimum = ViewModel.GaugeMinimum;
        var maximum = ViewModel.GaugeMaximum;
        ViewModel.GaugeRanges.Add(new GaugeRange
        {
            From = maximum,
            To = maximum + Math.Max(1, Math.Abs(maximum - minimum) * 0.2),
            Label = "New range",
        });
    }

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
}
