using Avalonia.Data.Converters;
using Avalonia.Media;

namespace Dialarium.Gallery.Views;

public static class GalleryConverters
{
    private static readonly Geometry Play = Geometry.Parse("M 0,0 L 10,6 L 0,12 Z");
    private static readonly Geometry Pause = Geometry.Parse("M 0,0 L 0,12 M 6,0 L 6,12");

    /// <summary>A play triangle while paused, pause bars while playing.</summary>
    public static FuncValueConverter<bool, Geometry> PlayGlyph { get; } = new(playing => playing ? Pause : Play);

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
