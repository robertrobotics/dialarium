using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Dialarium.Gallery.ViewModels;

namespace Dialarium.Gallery.Views;

public sealed partial class LookCategoryPicker : UserControl
{
    public static readonly StyledProperty<bool> IsCompactProperty =
        AvaloniaProperty.Register<LookCategoryPicker, bool>(nameof(IsCompact));

    public LookCategoryPicker() => AvaloniaXamlLoader.Load(this);

    public bool IsCompact
    {
        get => GetValue(IsCompactProperty);
        set => SetValue(IsCompactProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsCompactProperty && this.FindControl<ListBox>("Categories") is { } picker)
        {
            picker.ItemsPanel = new FuncTemplate<Panel?>(() => new StackPanel
            {
                Orientation = IsCompact ? Orientation.Horizontal : Orientation.Vertical,
            });
        }
    }

    private void OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ReferenceEquals(e.Source, sender) && sender is ListBox picker && DataContext is GalleryViewModel viewModel)
        {
            if (picker.SelectedItem is LookCategory category)
            {
                viewModel.SelectedLookCategory = category.Category;
            }
            else if (viewModel.SelectedCategoryItem is { } selected && picker.Items.Contains(selected))
            {
                picker.SetCurrentValue(SelectingItemsControl.SelectedItemProperty, selected);
            }
        }
    }
}
