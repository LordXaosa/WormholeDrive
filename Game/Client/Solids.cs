using Keen.Game2.Simulation.WorldObjects.Characters;
using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;
using Keen.VRage.Game.Client.Render;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Physics.Components;
using Keen.VRage.Physics.Data;
using Keen.VRage.Voxels.Client.Components;
using Keen.VRage.Voxels.Components;
using SE2Core;

namespace WormholeDrive.Game.Client;

/// <summary>What a solid thing is, as far as wormholes care.</summary>
internal enum SolidKind
{
    /// <summary>An asteroid.</summary>
    Rock,
    Planet,
    /// <summary>A grid that is fixed, or joined to one that is: it never moves.</summary>
    Station,
    Ship,
    Person,
    /// <summary>Anything else this game draws by itself: what floats about, wreckage.</summary>
    Thing,
}

/// <summary>Something solid this game draws, and the box it fits in: its middle and its three half edges, in the world.</summary>
/// <param name="Top">What it belongs to: itself, or the ship it sits in.</param>
/// <param name="Round">A planet is a ball, not a box: its radius.</param>
internal sealed record Solid(Entity Entity, SolidKind Kind, Entity Top, Vector3D Middle, Vector3D HalfX, Vector3D HalfY, Vector3D HalfZ, double? Round = null)
{
    /// <summary>The radius of a ball it fits in.</summary>
    public double Reach => Round ?? Math.Sqrt(HalfX.LengthSquared() + HalfY.LengthSquared() + HalfZ.LengthSquared());
}

/// <summary>
/// Everything solid this player's game draws, counted four times a second: what stands behind an opening, and what may be left out of
/// the picture there, is looked for among these. Things near a wormhole move little in that time, and the mask has room for it
/// (<see cref="Backdrop"/>). Whatever can't be read is left out, and said once in the log.
/// </summary>
internal sealed class Solids(Session session)
{
    private const double StationsAgain = 2; // seconds: whether a grid is part of a station is asked again this often
    private const double Again = 0.25;      // seconds: how often everything is counted again

    private List<Solid> _all = [];
    private double _countedAt = double.NegativeInfinity;
    private readonly Dictionary<Entity, (bool Station, double At)> _stations = new();
    private readonly HashSet<string> _told = new();

    /// <summary>Whether everything could be counted last time: where something couldn't, nothing may be taken to be clear.</summary>
    public bool Complete { get; private set; } = true;

    /// <summary>All of it, as it is now.</summary>
    public IReadOnlyList<Solid> All(double now)
    {
        if (now >= _countedAt && now - _countedAt < Again)
            return _all;
        _countedAt = now;
        Complete = true;
        var all = new List<Solid>(_all.Count + 8);
        var seen = new HashSet<Entity>();
        Count("asteroids", () => Rocks(session.GetEntitiesOfType<VoxelRenderComponent>().Concat(session.GetEntitiesOfType<DynamicVoxelRenderComponent>()), all, seen));
        Count("planets", () => Planets(all, seen));
        Count("grids", () => Grids(all, seen, now));
        Count("people", () => Drawn(session.GetEntitiesOfType<CharacterComponent>(), SolidKind.Person, all, seen));
        Count("other things", () => Drawn(session.GetEntitiesOfType<RootEntityRenderComponent>(), SolidKind.Thing, all, seen));
        foreach (Entity gone in _stations.Keys.Where(e => e.Gone()).ToList())
            _stations.Remove(gone);
        _all = all;
        return _all;
    }

    /// <summary>Whether a grid is part of a station: fixed, or joined to a grid that is. Such a one never goes through anything.</summary>
    public bool IsStation(Entity grid, double now)
    {
        if (_stations.TryGetValue(grid, out var known) && now - known.At < StationsAgain)
            return known.Station;
        bool station = false;
        try
        {
            station = Fixed(grid) || grid.TryGet<CubeGridComponent>() is { } joined && joined.GetAllGridsInShip().Any(Fixed);
        }
        catch (Exception ex)
        {
            // (Then it is taken for a ship, as every grid always was.)
            if (_told.Add("stations"))
                Log.Write($"View: whether a grid is part of a station can't be told in this game, so stations behind a wormhole are seen as before: {ex.Message}");
        }
        _stations[grid] = (station, now);
        return station;
    }

    private static bool Fixed(Entity grid) => grid.AsInterface<IPhysicsMotionProvider>() is { Motion: BodyArgs.Motion.Static };

    /// <summary>Counts one kind; where it can't be read, it is left out and that is said once.</summary>
    private void Count(string what, Action count)
    {
        try
        {
            count();
        }
        catch (Exception ex)
        {
            Complete = false;
            if (_told.Add(what))
                Log.Write($"View: the {what} round a wormhole can't be counted in this game, so they are never left out of the picture there, and the tunnel keeps its mask: {ex.Message}");
        }
    }

    private static void Rocks(IEnumerable<Entity> rocks, List<Solid> all, HashSet<Entity> seen)
    {
        foreach (Entity e in rocks)
        {
            if (e.Gone() || !seen.Add(e) || e.TryGet<VoxelPlanetComponent>() != null || e.TryGet<VoxelStorageComponentBase>() is not { Storage: { } storage } rock)
                continue;
            WorldTransform corner = rock.ComputeCenteredTransform();
            Vector3D size = (Vector3D)storage.Size * rock.VoxelSize;
            all.Add(new Solid(e, SolidKind.Rock, e, WorldTransform.Transform(size / 2, in corner),
                Turned(corner.Orientation, size.X / 2, 0, 0), Turned(corner.Orientation, 0, size.Y / 2, 0), Turned(corner.Orientation, 0, 0, size.Z / 2)));
        }
    }

    private void Planets(List<Solid> all, HashSet<Entity> seen)
    {
        foreach (Entity e in session.GetEntitiesOfType<VoxelPlanetRenderComponent>())
        {
            if (e.Gone() || !seen.Add(e) || e.TryGet<VoxelPlanetComponent>() is not { } planet)
                continue;
            double reach = planet.RadiusWithMaxHills * 1.02;
            Vector3D middle = planet.GetSphereOfInfluence(VoxelPlanetComponent.SphereOfInfluenceKind.Gravity).Center;
            all.Add(new Solid(e, SolidKind.Planet, e, middle, new Vector3D(reach, 0, 0), new Vector3D(0, reach, 0), new Vector3D(0, 0, reach), reach));
        }
    }

    private void Grids(List<Solid> all, HashSet<Entity> seen, double now)
    {
        foreach (Entity e in session.GetEntitiesOfType<CubeGridComponent>())
            if (!e.Gone() && seen.Add(e) && Box(e, 0.5) is { } box)
                all.Add(new Solid(e, IsStation(e, now) ? SolidKind.Station : SolidKind.Ship, Top(e), box.Middle, box.X, box.Y, box.Z));
    }

    private static void Drawn(IEnumerable<Entity> things, SolidKind kind, List<Solid> all, HashSet<Entity> seen)
    {
        foreach (Entity e in things)
            if (!e.Gone() && seen.Add(e) && Box(e, 1) is { } box)
                all.Add(new Solid(e, kind, Top(e), box.Middle, box.X, box.Y, box.Z));
    }

    private static Entity Top(Entity e)
    {
        try
        {
            return e.GetTopLevelParent();
        }
        catch (Exception)
        {
            return e;
        }
    }

    /// <summary>The box round something, a little roomier than its own; a metre round its middle if it has none.</summary>
    private static (Vector3D Middle, Vector3D X, Vector3D Y, Vector3D Z)? Box(Entity e, double room)
    {
        if (!e.Data.TryGet<WorldTransform>(out WorldTransform at))
            return null;
        BoundingBox box = e.Data.TryGet<BoundingBoxData>(out var data) && data.BoundingBox.IsValid ? data.BoundingBox : BoundingBox.CreateFromHalfExtent(Vector3.Zero, 1f);
        Vector3D half = (Vector3D)box.HalfExtents + new Vector3D(room);
        return (at.Position + Vector3D.Transform((Vector3D)box.Center, at.Orientation), Turned(at.Orientation, half.X, 0, 0), Turned(at.Orientation, 0, half.Y, 0), Turned(at.Orientation, 0, 0, half.Z));
    }

    private static Vector3D Turned(Quaternion turn, double x, double y, double z) => Vector3D.Transform(new Vector3D(x, y, z), turn);
}
