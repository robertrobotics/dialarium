using Dialarium.Avalonia.Themes;

namespace Dialarium.Gallery.ViewModels;

/// <summary>Where an instrument sits in a showroom scene.</summary>
public enum SceneSlot
{
    /// <summary>A large instrument on the left of the console.</summary>
    Primary,

    /// <summary>A compact instrument in the centre column.</summary>
    Centre,

    /// <summary>A large instrument on the right of the console.</summary>
    Secondary,
}

public sealed record SceneInstrument(GaugeLook Look, SceneSlot Slot, bool IsLinear = false, double Phase = 0)
{
    public DemoSignal Signal { get; } = new(Look, Phase);
}

/// <summary>An industry console: several live instruments that share one palette and one story.</summary>
public sealed record ShowroomScene(
    string Name,
    string Title,
    string Story,
    DialariumPalette Palette,
    IReadOnlyList<SceneInstrument> Instruments)
{
    public override string ToString() => Name;

    private static GaugeLook Radial(string name) => GaugeLook.Radial.First(look => look.Name == name);

    private static GaugeLook Linear(string name) => GaugeLook.Linear.First(look => look.Name == name);

    internal static IReadOnlyList<ShowroomScene> All { get; } =
    [
        new("Automotive", "Driver cluster",
            "A calm cluster that stays grey until the limit is near. The speed halo aligns to the posted limit, the power bar grows from zero for drive and regeneration, and the tachometer predicts the shift point.",
            DialariumPalette.Modern,
            [
                new(Radial("Touring speed"), SceneSlot.Primary),
                new(Linear("Drive power"), SceneSlot.Centre, IsLinear: true, Phase: 3),
                new(Radial("Halo insight"), SceneSlot.Centre, Phase: 7),
                new(Radial("Sport tachometer"), SceneSlot.Secondary, Phase: 1.5),
            ]),
        new("Robotics", "Robot work cell",
            "A collaborative arm and its mobile base: joint torque around zero, axis position on a moving tape, a joint that remembers the range it used this cycle, and cell temperature.",
            DialariumPalette.Modern,
            [
                new(Radial("Robotics"), SceneSlot.Primary),
                new(Linear("Servo position"), SceneSlot.Centre, IsLinear: true, Phase: 2),
                new(Linear("Joint with memory"), SceneSlot.Centre, IsLinear: true, Phase: 5),
                new(Radial("Halo insight"), SceneSlot.Secondary, Phase: 4),
            ]),
        new("Process", "Control room",
            "High-contrast Industrial surfaces for a plant operator: a deviation dial centred on the setpoint, a loop bar whose length is the error, vessel pressure with a hard trip zone, and tank level.",
            DialariumPalette.Industrial,
            [
                new(Radial("Setpoint control"), SceneSlot.Primary),
                new(Linear("Loop deviation"), SceneSlot.Centre, IsLinear: true, Phase: 1),
                new(Linear("Vertical level"), SceneSlot.Centre, IsLinear: true, Phase: 6),
                new(Radial("Process plant"), SceneSlot.Secondary, Phase: 2.5),
            ]),
        new("Energy", "Battery storage",
            "Every insight on: setpoint window, motion trail, ten-second prediction and a minute of history, next to grid frequency and charge.",
            DialariumPalette.Modern,
            [
                new(Radial("Halo insight"), SceneSlot.Primary),
                new(Linear("Battery charge"), SceneSlot.Centre, IsLinear: true, Phase: 4),
                new(Radial("Power grid"), SceneSlot.Secondary, Phase: 1),
            ]),
        new("Laboratory", "Bench instruments",
            "Framed Classic dials for bench work: a symmetric pH scale, supply air within its comfort band, and bench gas line pressure.",
            DialariumPalette.Classic,
            [
                new(Radial("Laboratory"), SceneSlot.Primary),
                new(Radial("Building climate"), SceneSlot.Centre, Phase: 3),
                new(Radial("Essential"), SceneSlot.Secondary, Phase: 5),
            ]),
    ];
}
