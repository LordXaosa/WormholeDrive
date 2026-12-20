using WormholeDrive.Rules;

namespace WormholeDrive.Game.Server;

/// <summary>One mouth of a wormhole, as the server keeps it.</summary>
internal sealed class Mouth(long id, Doorway door, MouthCycle cycle, MouthKind kind, double openedAt, Wormhole hole)
{
    public long Id { get; } = id;
    public Doorway Door { get; } = door;
    public MouthCycle Cycle { get; } = cycle;
    public MouthKind Kind { get; } = kind;
    public double OpenedAt { get; } = openedAt;
    public Wormhole Hole { get; } = hole;
    public double Age(double now) => now - OpenedAt;
    public bool Enterable => Kind != MouthKind.Exit || Dark;

    /// <summary>The back of another mouth (the same id, its own way in), leading into the dark.</summary>
    public bool Dark { get; init; }
    /// <summary>Tells a mouth from its back.</summary>
    public long Key => Dark ? ~Id : Id;
    /// <summary>Its back (a ship's wormhole, or a station gate's far face), which leads into the dark.</summary>
    public Mouth? Back { get; private set; }

    public Mouth AddBack() => Back ??= new Mouth(Id, new Doorway(Door.Centre, Kind == MouthKind.Exit ? Door.Axis : -Door.Axis), Cycle, MouthKind.Entrance, OpenedAt, Hole) { Dark = true };

    public MouthNews News(double now) => new(Id, Door.Centre, Door.Axis, Cycle.Radius, Kind, Age(now), Cycle.ClosesAt, Cycle.Seed) { Dark = Kind == MouthKind.Exit && Hole.DarkSeconds != null };
}
