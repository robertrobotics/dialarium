namespace Dialarium.Avalonia.Themes;

/// <summary>Selects a design family independently of the light or dark theme variant.</summary>
public enum DialariumPalette
{
    /// <summary>Spacious surfaces, subtle depth, and a contemporary instrument aesthetic.</summary>
    Modern,

    /// <summary>Dense surfaces, strong boundaries, and restrained decoration.</summary>
    Industrial,

    /// <summary>Framed surfaces and a restrained desktop instrument aesthetic.</summary>
    Classic,

    /// <summary>
    /// Red-shifted, low-luminance surfaces for night operation on bridges, flight decks, and control rooms.
    /// It looks the same in light and dark variants so that it never flashes bright.
    /// </summary>
    Night,
}
