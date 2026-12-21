using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>
/// Where ships physically are while they travel: a block of empty space outside every sector, one lane per trip. Lanes are far
/// enough apart that each gets its own physics world and no one sees another. The block is near enough to the world's centre that
/// the game still handles people well there: 50 million km out, where the lanes were until 0.8.17, a character's body came apart
/// (TeleportTest: fine at 10,000 km and 1 million km, broken all the time at 50 million km). Lanes are handed out in turn and only
/// come round again after <see cref="Capacity"/> trips, so a lane named in an old save still means the trip it was saved in.
/// </summary>
public sealed class TransitLanes
{
    /// <summary>The middle of lane 0, one corner of the block (see <see cref="LanesPlace"/> for why there).</summary>
    public static readonly Vector3D Origin = LanesPlace.Corner;
    public const double Spacing = 250_000;
    /// <summary>Lanes along each side of the block: 16 x 16 x 16, 3,750 km from the first to the last along each side.</summary>
    public const int Side = 16;
    public const int Capacity = Side * Side * Side;

    /// <summary>Where the lanes were until 0.8.17, in one row: ships of a game saved then still stand there (<see cref="OldLaneAt"/>).</summary>
    public static readonly Vector3D OldOrigin = new(0, 5e10, 0);

    private readonly HashSet<int> _taken = new();
    private int _next;

    /// <summary>Ships never get further than this along their lane: well short of the next one, with everything that flies about them.</summary>
    public const double Room = 0.42 * Spacing;

    /// <summary>How fast a lane may fly on (m/s), so that a trip this long stays in it.</summary>
    public static double Cruise(double wanted, double seconds) => Math.Min(wanted, 0.9 * Room / Math.Max(1, seconds));

    /// <summary>Whether a trip this long may still join a tunnel dug so long ago: it flies on as long as anyone is in it, and one that never empties would run out of its lane.</summary>
    public static bool MayJoin(double cruise, double sinceDug, double seconds) => cruise * (Math.Max(0, sinceDug) + seconds) <= Room;

    public TransitLanes(int next = 0) => _next = ((next % Capacity) + Capacity) % Capacity;

    public int Next => _next;

    public int Take() => Take(_ => true, out _);

    /// <summary>
    /// The next free lane that <paramref name="clear"/> finds nothing in (no rock, no stray ship). If none of the next
    /// <see cref="Looked"/> free ones is clear, the first free one all the same, with <paramref name="blocked"/> set: those in it then
    /// pass through whatever is there, touching and seeing none of it.
    /// </summary>
    public int Take(Func<int, bool> clear, out bool blocked)
    {
        int first = -1, looked = 0;
        for (int tries = 0; tries < Capacity && looked < Looked; tries++)
        {
            int lane = (_next + tries) % Capacity;
            if (_taken.Contains(lane))
                continue;
            looked++;
            first = first < 0 ? lane : first;
            if (!clear(lane))
                continue;
            blocked = false;
            return Took(lane);
        }
        if (first < 0)
            throw new InvalidOperationException("Every wormhole lane is in use.");
        blocked = true;
        return Took(first);
    }

    /// <summary>How many free lanes <see cref="Take(Func{int, bool}, out bool)"/> looks at before it settles for one that isn't clear.</summary>
    public const int Looked = 64;

    private int Took(int lane)
    {
        _taken.Add(lane);
        _next = (lane + 1) % Capacity;
        return lane;
    }

    /// <summary>The passage that those in a lane with something in it pass through, touching none of it (Untouched): one of its own for every lane, apart from every opening's.</summary>
    public static long PassageOf(int lane) => -(lane + 1L);

    public bool TryTake(int lane) => lane is >= 0 and < Capacity && _taken.Add(lane);
    public void Release(int lane) => _taken.Remove(lane);
    public bool Taken(int lane) => _taken.Contains(lane);

    public static Vector3D PositionOf(int lane) => Origin + Spacing * new Vector3D(lane % Side, lane / Side % Side, lane / (Side * Side));

    /// <summary>The lane a world position is in, or -1. Finds ships left there by a crash or a save.</summary>
    public static int LaneAt(Vector3D position)
    {
        Vector3D local = (position - Origin) / Spacing;
        int x = Step(local.X), y = Step(local.Y), z = Step(local.Z);
        return x < 0 || y < 0 || z < 0 ? -1 : x + Side * (y + Side * z);
    }

    /// <summary>The lane number along one side of the block, or -1 outside it or between two lanes' halves.</summary>
    private static int Step(double along)
    {
        double nearest = Math.Round(along);
        return nearest is >= 0 and < Side && Math.Abs(along - nearest) < 0.5 ? (int)nearest : -1;
    }

    /// <summary>The old lane (until 0.8.17) a world position is in, or -1.</summary>
    public static int OldLaneAt(Vector3D position)
    {
        Vector3D local = position - OldOrigin;
        if (Math.Abs(local.Y) >= Spacing / 2 || Math.Abs(local.Z) >= Spacing / 2)
            return -1;
        long lane = (long)Math.Round(local.X / Spacing);
        return lane is >= 0 and < Capacity && Math.Abs(local.X - lane * Spacing) < Spacing / 2 ? (int)lane : -1;
    }

    /// <summary>Where something in an old lane stands in the same lane now: as far from its middle, the same way.</summary>
    public static Vector3D FromOldLane(Vector3D position, int lane) => position - (OldOrigin + new Vector3D(Spacing * lane, 0, 0)) + PositionOf(lane);

    /// <summary>The block's own bounds, with the room every lane has round its middle.</summary>
    public static BoundingBoxD Block => new(Origin - new Vector3D(Spacing / 2), Origin + new Vector3D((Side - 0.5) * Spacing));
}
