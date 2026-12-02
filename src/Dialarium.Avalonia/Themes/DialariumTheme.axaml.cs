using Avalonia;
using Avalonia.Markup.Xaml;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
using Avalonia.Styling;

namespace Dialarium.Avalonia.Themes;

/// <summary>Provides Dialarium resources and opt-in styles without replacing the host theme.</summary>
public sealed partial class DialariumTheme : Styles
{
    private static readonly Uri BaseUri = new("avares://Dialarium.Avalonia/");
    private readonly int _paletteIndex;
    private DialariumPalette _palette;

    /// <summary>Creates a theme using the Modern palette.</summary>
    public DialariumTheme()
    {
        AvaloniaXamlLoader.Load(this);
        Resources.Add("Dialarium.FontFamily", FontFamily.Default);
        _paletteIndex = Resources.MergedDictionaries.Count;
        Resources.MergedDictionaries.Add(CreatePalette(_palette));
    }

    /// <summary>
    /// Gets or sets the design family. Change this on the owning UI thread.
    /// Light and dark appearance follow Avalonia's requested theme variant.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The palette is not defined.</exception>
    /// <exception cref="InvalidOperationException">An attached theme is changed from another thread.</exception>
    public DialariumPalette Palette
    {
        get => _palette;
        set
        {
            if (!Enum.IsDefined(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown Dialarium palette.");
            }

            if (Owner is AvaloniaObject owner)
            {
                owner.VerifyAccess();
            }

            if (_palette == value)
            {
                return;
            }

            var replacement = CreatePalette(value);
            Resources.MergedDictionaries[_paletteIndex] = replacement;
            _palette = value;
        }
    }

    private static ResourceInclude CreatePalette(DialariumPalette palette) =>
        new(BaseUri)
        {
            Source = new Uri($"avares://Dialarium.Avalonia/Themes/{palette}/{palette}.axaml"),
        };
}
