using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Dialarium.Avalonia.Controls;
using Dialarium.Gallery.ViewModels;
using Dialarium.Measurements;

namespace Dialarium.Gallery.Views;

/// <summary>The short, ordered setup shown by default in the Studio: name, scale, zones, and what the gauge shows.</summary>
public sealed partial class QuickSetup : UserControl
{
    public QuickSetup() => AvaloniaXamlLoader.Load(this);

    private GalleryViewModel ViewModel => DataContext as GalleryViewModel
        ?? throw new InvalidOperationException("Quick setup requires the gallery view model.");

    private void OnAddZone(object? sender, RoutedEventArgs e) => ViewModel.AddGaugeRange();

    private void OnCycleSeverity(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: GaugeRange range })
        {
            range.Severity = range.Severity switch
            {
                ThresholdSeverity.Normal => ThresholdSeverity.Warning,
                ThresholdSeverity.Warning => ThresholdSeverity.Critical,
                _ => ThresholdSeverity.Normal,
            };
        }
    }

    private void OnRemoveZone(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: GaugeRange range })
        {
            ViewModel.RemoveGaugeRange(range);
        }
    }
}
