using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Voxels.Components;
using SE2Core;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Client;

/// <summary>
/// Rock behind an opening, and stations, which stand as still. A ship that has gone in is still flown through the space behind the
/// opening, and through whatever stands there. For those aboard an asteroid or a station is left out of the picture as soon as the
/// opening is all they see: whole, for nothing but the tunnel is seen from then on, and on their screen only (<see cref="Unseen"/>).
/// For everyone else it stays, and the opening shows its tunnel from where the rock or the station begins (<see cref="RockProbe"/>).
/// </summary>
internal sealed class Rocks(Solids solids, Unseen unseen)
{
    private static long _through = long.MinValue;

    /// <summary>Called every frame the player's own ship goes through an opening that has rock behind it, or they are in the tunnel there.</summary>
    public static void GoThrough() => _through = Environment.TickCount64 + 500;

    /// <summary>
    /// The view from outside a ship looks for rock inside the ship and behind it, and jumps into the seat when it finds any. Going
    /// through rock it is not to look.
    /// </summary>
    public static bool Through => Environment.TickCount64 <= _through;

    private (long Mouth, double At, List<Entity> Things) _reaching = (-1, double.NegativeInfinity, []);

    /// <summary>Called every frame this player sees nothing but this opening, or the tunnel behind it, and their ship isn't in its lane.</summary>
    /// <param name="way">From the opening into the tunnel.</param>
    public void Hide(long mouth, Vector3D opening, Vector3D way, double radius, double now)
    {
        if (_reaching.Mouth != mouth || now - _reaching.At > 0.5)
            _reaching = (mouth, now, Reaching(opening, way, radius, now));
        foreach (Entity e in _reaching.Things)
            unseen.Hide(e);
    }

    /// <summary>Every asteroid and every station that reaches into the tunnel; a station with all its grids, and whoever sits in them.</summary>
    private List<Entity> Reaching(Vector3D opening, Vector3D way, double radius, double now)
    {
        IReadOnlyList<Solid> all = solids.All(now);
        var found = new HashSet<Entity>();
        foreach (Solid s in all)
            if (s.Kind == SolidKind.Rock && Reaches(s.Entity, opening, way, radius))
                found.Add(s.Entity);
            else if (s.Kind == SolidKind.Station && !found.Contains(s.Entity) && ReachesBlocks(s, opening, way, radius) && s.Entity.TryGet<CubeGridComponent>() is { } grid)
                found.UnionWith(grid.GetAllGridsInShip().Append(s.Entity));
        foreach (Solid s in all)
            if (s.Top != s.Entity && found.Contains(s.Top))
                found.Add(s.Entity);
        return found.ToList();
    }

    /// <summary>The tunnel's box: as wide as this either way of its axis, and as long as a long ship's bow reaches, and what is seen from there.</summary>
    private static (double Wide, double Far) Box(double radius) => (1.5 * radius, Doorway.Deep(radius) + 800);

    /// <summary>Whether it reaches into the tunnel as far in as anyone aboard can see there. (The game's own test: in doubt it says yes.)</summary>
    private static bool Reaches(Entity e, Vector3D opening, Vector3D way, double radius)
    {
        if (e.TryGet<VoxelPlanetComponent>() != null || e.TryGet<VoxelStorageComponentBase>() is not { Storage: { } storage } rock)
            return false; // (no opening stands in a planet's gravity)
        (double wide, double far) = Box(radius);
        WorldTransform corner;
        try { corner = rock.ComputeCenteredTransform(); }
        catch (NullReferenceException) { return false; } // (a rock the game is taking away this frame has no place left to stand in)
        Vector3D size = (Vector3D)storage.Size * rock.VoxelSize, middle = WorldTransform.Transform(size / 2, in corner) - opening;
        if ((middle - way * Math.Clamp(Vector3D.Dot(middle, way), 0, far)).Length() > 2 * wide + size.Length() / 2)
            return false;
        for (double at = wide; at < far + wide; at += 2 * wide)
        {
            Vector3D spot = WorldTransform.TransformInv(opening + way * at, corner);
            if (rock.Intersect(new BoundingBoxI(Vector3D.FloorToInt((spot - new Vector3D(wide)) / rock.VoxelSize), Vector3D.CeilToInt((spot + new Vector3D(wide)) / rock.VoxelSize))) != ContainmentType.Disjoint)
                return true;
        }
        return false;
    }

    /// <summary>The same for a station's grid, by its blocks: a station built round the way, but open where the way goes, doesn't reach into it.</summary>
    private static bool ReachesBlocks(Solid station, Vector3D opening, Vector3D way, double radius)
    {
        (double wide, double far) = Box(radius);
        Vector3D middle = station.Middle - opening;
        if ((middle - way * Math.Clamp(Vector3D.Dot(middle, way), 0, far)).Length() > 2 * wide + station.Reach)
            return false;
        try
        {
            if (station.Entity.TryGet<CubeGridComponent>() is not { CubeBlockStorage: { } blocks } || !station.Entity.Data.TryGet<WorldTransform>(out WorldTransform at))
                return true; // (blocks that can't be read: it is in the way, by its outline)
            BoundingBoxI all = blocks.Boundary;
            for (double along = wide; along < far + wide; along += 2 * wide)
            {
                // A box round this piece of the way, wide each way, in the grid's own cells (each a quarter of a metre).
                Vector3D local = WorldTransform.TransformInv(opening + way * along, at);
                var cells = BoundingBoxI.Intersection(new BoundingBoxI(Vector3D.FloorToInt((local - new Vector3D(wide)) / 0.25), Vector3D.CeilToInt((local + new Vector3D(wide)) / 0.25)), all);
                if (cells.IsValid() && !blocks.IsAreaEmpty(cells))
                    return true;
            }
            return false;
        }
        catch (Exception ex)
        {
            if (!_toldBlocks)
                Log.Write($"View: a station's blocks can't be looked at in this game, so a station near a wormhole goes out of the picture by its outline: {ex.Message}");
            _toldBlocks = true;
            return true;
        }
    }

    private static bool _toldBlocks;
}
