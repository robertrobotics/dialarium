using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Dialarium.Measurements;

namespace Dialarium.Avalonia.Primitives;

/// <summary>
/// A compact alert pill that encodes severity three ways at once: color, shape (triangle for warning, octagon for
/// critical), and a word. Any one of the three is enough, so the badge remains readable without color vision.
/// </summary>
public sealed class GaugeAlertBadge : Control
{
    /// <summary>Defines <see cref="Severity"/>.</summary>
    public static readonly StyledProperty<ThresholdSeverity> SeverityProperty =
        AvaloniaProperty.Register<GaugeAlertBadge, ThresholdSeverity>(nameof(Severity));
    /// <summary>Defines <see cref="Text"/>.</summary>
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<GaugeAlertBadge, string?>(nameof(Text));
    /// <summary>Defines <see cref="Background"/>.</summary>
    public static readonly StyledProperty<IBrush?> BackgroundProperty =
        AvaloniaProperty.Register<GaugeAlertBadge, IBrush?>(nameof(Background));
    /// <summary>Defines <see cref="Foreground"/>.</summary>
    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<GaugeAlertBadge>();
    /// <summary>Defines <see cref="FontFamily"/>.</summary>
    public static readonly StyledProperty<FontFamily> FontFamilyProperty =
        TextElement.FontFamilyProperty.AddOwner<GaugeAlertBadge>();
    /// <summary>Defines <see cref="FontSize"/>.</summary>
    public static readonly StyledProperty<double> FontSizeProperty =
        AvaloniaProperty.Register<GaugeAlertBadge, double>(nameof(FontSize), 11, validate: value => double.IsFinite(value) && value > 0);

    private TextLayout? _layout;

    static GaugeAlertBadge()
    {
        AffectsMeasure<GaugeAlertBadge>(TextProperty, FontFamilyProperty, FontSizeProperty, SeverityProperty,
            BackgroundProperty, ForegroundProperty);
    }

    /// <summary>Gets or sets the severity, which selects the icon shape; Normal draws nothing.</summary>
    public ThresholdSeverity Severity { get => GetValue(SeverityProperty); set => SetValue(SeverityProperty, value); }
    /// <summary>Gets or sets the alert word.</summary>
    public string? Text { get => GetValue(TextProperty); set => SetValue(TextProperty, value); }
    /// <summary>Gets or sets the pill fill, normally the severity brush.</summary>
    public IBrush? Background { get => GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }
    /// <summary>
    /// Gets or sets the text and icon brush. When it is unset, transparent, or below 4.5:1 contrast with a solid
    /// <see cref="Background"/>, the badge uses near-black or white, whichever reads better on the fill.
    /// </summary>
    public IBrush? Foreground { get => GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }
    /// <summary>Gets or sets the font family.</summary>
    public FontFamily FontFamily { get => GetValue(FontFamilyProperty); set => SetValue(FontFamilyProperty, value); }
    /// <summary>Gets or sets the font size.</summary>
    public double FontSize { get => GetValue(FontSizeProperty); set => SetValue(FontSizeProperty, value); }

    /// <summary>Returns the foreground if it is legible on the fill, otherwise near-black or white.</summary>
    internal IBrush ResolveInk()
    {
        if (Background is not ISolidColorBrush { Color: var fill })
        {
            return Foreground ?? Brushes.White;
        }

        var fillLuminance = Luminance(fill);
        if (Foreground is ISolidColorBrush { Color: var ink } foreground && ink.A > 200
            && Contrast(Luminance(ink), fillLuminance) >= 4.5)
        {
            return foreground;
        }

        return Contrast(0.0056, fillLuminance) >= Contrast(1, fillLuminance) ? DarkInk : Brushes.White;
    }

    private static readonly IBrush DarkInk = new global::Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.FromRgb(0x10, 0x14, 0x18));

    private static double Contrast(double first, double second) =>
        (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);

    private static double Luminance(Color color)
    {
        static double Channel(byte value)
        {
            var c = value / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(color.R)) + (0.7152 * Channel(color.G)) + (0.0722 * Channel(color.B));
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        _layout?.Dispose();
        _layout = null;
        if (Severity == ThresholdSeverity.Normal || string.IsNullOrEmpty(Text))
        {
            return default;
        }

        var typeface = new Typeface(FontFamily, FontStyle.Normal, FontWeight.Bold);
        var ink = ResolveInk();
        _layout = new TextLayout(Text, typeface, FontSize, ink);
        var height = Math.Ceiling(_layout.Height + (FontSize * 0.5));
        var width = _layout.Width + (height * 1.8);
        if (double.IsFinite(availableSize.Width) && width > availableSize.Width && availableSize.Width > 0)
        {
            // Shrink rather than clip in small dials, down to a legible floor.
            var size = Math.Max(8, FontSize * availableSize.Width / width);
            _layout.Dispose();
            _layout = new TextLayout(Text, typeface, size, ink);
            height = Math.Ceiling(_layout.Height + (size * 0.5));
            width = _layout.Width + (height * 1.8);
        }

        return new Size(Math.Ceiling(width), height);
    }

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        if (_layout is null || Severity == ThresholdSeverity.Normal)
        {
            return;
        }

        var bounds = new Rect(Bounds.Size);
        var height = DesiredSize.Height - Margin.Top - Margin.Bottom;
        var width = DesiredSize.Width - Margin.Left - Margin.Right;
        var pill = new Rect((bounds.Width - width) / 2, (bounds.Height - height) / 2, width, height);
        context.DrawRectangle(Background, null, pill, height / 2, height / 2);
        var size = height * 0.62;
        var iconCenter = new Point(pill.X + (height * 0.55) + (size / 2) - (height * 0.1), pill.Center.Y);
        var glyph = new Pen(Background, Math.Max(1.2, size * 0.16), lineCap: PenLineCap.Round);
        var icon = new StreamGeometry();
        using (var path = icon.Open())
        {
            if (Severity == ThresholdSeverity.Critical)
            {
                var radius = size / 2;
                for (var index = 0; index < 8; index++)
                {
                    var angle = (22.5 + (45 * index)) * (Math.PI / 180);
                    var point = iconCenter + new Vector(radius * Math.Cos(angle), radius * Math.Sin(angle));
                    if (index == 0)
                    {
                        path.BeginFigure(point, true);
                    }
                    else
                    {
                        path.LineTo(point);
                    }
                }
            }
            else
            {
                path.BeginFigure(iconCenter + new Vector(0, -size * 0.52), true);
                path.LineTo(iconCenter + new Vector(size * 0.55, size * 0.45));
                path.LineTo(iconCenter + new Vector(-size * 0.55, size * 0.45));
            }

            path.EndFigure(true);
        }

        context.DrawGeometry(ResolveInk(), null, icon);
        var offset = Severity == ThresholdSeverity.Critical ? 0 : size * 0.08;
        context.DrawLine(glyph, iconCenter + new Vector(0, (-size * 0.2) + offset), iconCenter + new Vector(0, (size * 0.06) + offset));
        context.DrawLine(glyph, iconCenter + new Vector(0, (size * 0.24) + offset), iconCenter + new Vector(0, (size * 0.25) + offset));
        _layout.Draw(context, new Point(iconCenter.X + (size / 2) + (height * 0.25), pill.Center.Y - (_layout.Height / 2)));
    }
}
