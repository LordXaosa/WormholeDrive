using Keen.VRage.Library.Mathematics;
using WormholeDrive.Game.Drive;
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
    /// <summary>Where its back leads, once someone has gone in there.</summary>
    public Wormhole? Beyond { get; set; }
    /// <summary>Its back, for a mouth of a ship's wormhole.</summary>
    public Mouth? Back { get; private set; }

    public Mouth AddBack() => Back ??= new Mouth(Id, new Doorway(Door.Centre, Kind == MouthKind.Exit ? Door.Axis : -Door.Axis), Cycle, MouthKind.Entrance, OpenedAt, Hole) { Dark = true };

    public MouthNews News(double now) => new(Id, Door.Centre, Door.Axis, Cycle.Radius, Kind, Age(now), Cycle.ClosesAt, Cycle.Seed) { Dark = Kind == MouthKind.Exit && Hole.DarkSeconds != null };
}

/// <summary>
/// A wormhole: a ship's (one way, from its entrance to its exit) or a station gate (two linked mouths, each leading to the
/// other). Traffic always goes through a mouth along its axis, so arrivals never meet ships going in.
/// </summary>
internal sealed class Wormhole
{
    private readonly List<Mouth> _mouths = new();

    public long Id { get; }
    /// <summary>The drive that opened it. Null for one that stands again only to let out who was saved in it.</summary>
    public WormholeDriveComponent? Drive { get; }
    /// <summary>The other station's drive, for a gate.</summary>
    public WormholeDriveComponent? Partner { get; }
    /// <summary>A gate between two station drives (two linked mouths), or a prebuilt one the server stood with no drives.</summary>
    public bool IsGate => Partner != null || Standing;
    /// <summary>A prebuilt station gate: no drive, no power, stands until the world ends or the setting is turned off.</summary>
    public bool Standing { get; init; }
    public double Kilometres { get; }
    public double HoldKw { get; set; }
    /// <summary>Ships that went in and haven't come out yet. A wormhole stays until they all have.</summary>
    public int Riding { get; set; }
    /// <summary>Told to close (or collapsed). Its mouths shrink away; it is no longer what its drives hold.</summary>
    public bool Closing { get; set; }
    public IReadOnlyList<Mouth> Mouths => _mouths;

    public Wormhole(long id, WormholeDriveComponent? drive, WormholeDriveComponent? partner, double kilometres)
    {
        Id = id;
        Drive = drive;
        Partner = partner;
        Kilometres = kilometres;
    }

    public Mouth Add(long id, Vector3D centre, Vector3D axis, MouthCycle cycle, MouthKind kind, double now)
    {
        var mouth = new Mouth(id, new Doorway(centre, axis), cycle, kind, now, this);
        _mouths.Add(mouth);
        return mouth;
    }

    public static Wormhole Restored(long id, double kilometres, double? darkSeconds) => new(id, null, null, kilometres) { DarkSeconds = darkSeconds };

    /// <summary>Digs the dark passage: in by the back of one of another wormhole's mouths, out at an exit of its own.</summary>
    public static Wormhole Beneath(long id, Wormhole above, Mouth back, double kilometres, double seconds)
    {
        var hole = new Wormhole(id, above.Drive, null, kilometres) { DarkSeconds = seconds };
        hole._mouths.Add(new Mouth(back.Id, back.Door, back.Cycle, MouthKind.Entrance, back.OpenedAt, hole) { Dark = true });
        return hole;
    }

    /// <summary>How long the dark passage lasts; null for an ordinary wormhole.</summary>
    public double? DarkSeconds { get; private init; }

    /// <summary>Where a ship that went in through <paramref name="entrance"/> comes out.</summary>
    public Mouth OtherEnd(Mouth entrance) => _mouths.First(m => !ReferenceEquals(m, entrance));

    public bool Closed(double now) => _mouths.All(m => m.Cycle.PhaseAt(m.Age(now)) == MouthPhase.Closed);
}
