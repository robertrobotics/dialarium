using Avalonia.Data.Converters;
using Avalonia.Media;

namespace Dialarium.Gallery.Views;

public static class GalleryConverters
{
    private static readonly Dictionary<string, Geometry> Geometries = new(StringComparer.Ordinal);

    /// <summary>Parses icon path markup once and reuses the immutable geometry across templates.</summary>
    public static FuncValueConverter<string?, Geometry?> PathData { get; } = new(data =>
    {
        if (string.IsNullOrEmpty(data))
        {
            return null;
        }

        if (!Geometries.TryGetValue(data, out var geometry))
        {
            geometry = Geometry.Parse(data);
            Geometries.Add(data, geometry);
        }

        return geometry;
    });
}
