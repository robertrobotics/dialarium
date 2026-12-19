namespace Dialarium.Gallery.ViewModels;

/// <summary>A sidebar row: a group header, a live gallery page, or an instrument that is still in development.</summary>
public sealed record NavigationEntry(
    string Title,
    string Group,
    string Description,
    string Icon,
    GallerySection? Section,
    bool IsHeader = false)
{
    public bool IsAvailable => Section is not null && !IsHeader;
    public bool IsComingSoon => Section is null && !IsHeader;
    public bool IsInstrument => !IsHeader && Section != GallerySection.Overview;
    public string Status => IsAvailable ? "Live" : "Soon";

    public bool Matches(string query) =>
        Title.Contains(query, StringComparison.OrdinalIgnoreCase)
        || Group.Contains(query, StringComparison.OrdinalIgnoreCase)
        || Description.Contains(query, StringComparison.OrdinalIgnoreCase);

    public override string ToString() => Title;

    internal static IReadOnlyList<NavigationEntry> All { get; } =
    [
        new("Home", string.Empty, "Overview of the Dialarium instrument catalogue.",
            "M 3,11 L 12,4 L 21,11 M 6,9 L 6,20 L 18,20 L 18,9 M 10,20 L 10,14 L 14,14 L 14,20",
            GallerySection.Overview),
        new("Instrumentation", "Instrumentation", string.Empty, string.Empty, null, IsHeader: true),
        new("RadialGauge", "Instrumentation", "Circular scale with thresholds, needle, and a center reading.",
            "M 4.5,17.5 A 9,9 0 1 1 19.5,17.5 M 12,13 L 16.5,8.5 M 12,13 m -1.5,0 a 1.5,1.5 0 1 0 3,0 a 1.5,1.5 0 1 0 -3,0",
            GallerySection.RadialGauge),
        new("LinearGauge", "Instrumentation", "Horizontal or vertical scale with thresholds and a reading marker.",
            "M 3,9 L 21,9 L 21,15 L 3,15 Z M 3,12 L 14,12 M 16,6 L 16,18", GallerySection.LinearGauge),
        new("DigitalDisplay", "Instrumentation", "Precise numeric readout with units, quality, and overflow.",
            "M 3,6 L 21,6 L 21,18 L 3,18 Z M 7,10 L 7,14 M 10,10 L 12,10 L 12,14 L 10,14 Z M 15,10 L 17,10 L 17,14 L 15,14 Z",
            GallerySection.DigitalDisplay),
        new("Status", "Status", string.Empty, string.Empty, null, IsHeader: true),
        new("StatusIndicator", "Status", "Equipment state lamps, badges, and tiles with shape-coded states and attention.",
            "M 12,4 A 8,8 0 1 1 11.99,4 Z M 12,9 A 3,3 0 1 1 11.99,9 Z", GallerySection.StatusIndicator),
        new("ConnectionStatus", "Status", "Connected, connecting, disconnected, and error states.",
            "M 3.5,10 A 12,12 0 0 1 20.5,10 M 6.5,13.5 A 8,8 0 0 1 17.5,13.5 M 9.5,17 A 3.5,3.5 0 0 1 14.5,17", null),
        new("Input", "Input", string.Empty, string.Empty, null, IsHeader: true),
        new("NumericInput", "Input", "Bounded engineering values with units, steps, and validation.",
            "M 3,7 L 21,7 L 21,17 L 3,17 Z M 7,12 L 11,12 M 15,10.5 L 17,8.5 L 19,10.5 M 15,13.5 L 17,15.5 L 19,13.5", null),
    ];
}
