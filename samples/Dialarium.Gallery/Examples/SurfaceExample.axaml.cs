using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Dialarium.Gallery.Examples;

public sealed partial class SurfaceExample : UserControl
{
    public SurfaceExample() => AvaloniaXamlLoader.Load(this);

    public static string ReadSource() => ExampleSource.Read(nameof(SurfaceExample));
}
