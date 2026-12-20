using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>
/// Where ships physically are while they travel: a stretch of space far outside every sector, where the game generates no
/// asteroids, one lane per trip. Lanes are far enough apart that each gets its own physics world and no one sees another.
/// Lanes are handed out in turn and only come round again after <see cref="Capacity"/> trips, so a lane named in an old save
/// still means the trip it was saved in.
/// </summary>
public sealed class TransitLanes
{
    /// <summary>50 million km above the system: 1% of the space the game's own triggers cover, and still exact to 0.01 mm.</summary>
    public static readonly Vector3D Origin = new(0, 5e10, 0);
    public const double Spacing = 250_000;
    public const int Capacity = 4096;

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

    public int Take()
    {
        for (int tries = 0; tries < Capacity; tries++)
        {
            int lane = _next;
            _next = (_next + 1) % Capacity;
            if (_taken.Add(lane))
                return lane;
        }
        throw new InvalidOperationException("Every wormhole lane is in use.");
    }

    public bool TryTake(int lane) => lane is >= 0 and < Capacity && _taken.Add(lane);
    public void Release(int lane) => _taken.Remove(lane);
    public static Vector3D PositionOf(int lane) => Origin + new Vector3D(Spacing * lane, 0, 0);

    /// <summary>The lane a world position is in, or -1. Finds ships left there by a crash or an old save.</summary>
    public static int LaneAt(Vector3D position)
    {
        Vector3D local = position - Origin;
        if (Math.Abs(local.Y) >= Spacing / 2 || Math.Abs(local.Z) >= Spacing / 2)
            return -1;
        long lane = (long)Math.Round(local.X / Spacing);
        return lane is >= 0 and < Capacity && Math.Abs(local.X - lane * Spacing) < Spacing / 2 ? (int)lane : -1;
    }
}
