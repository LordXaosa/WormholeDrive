using Keen.Game2.Simulation.WorldObjects.CubeBlocks;
using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Voxels.Components;
using Keen.VRage.Voxels.Storage;
using SE2Core;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Client;

/// <summary>
/// Finds out where rock begins behind each opening, from the voxels this player's game has anyway, and where a station begins, from
/// its blocks: a piece of the way in a frame, so that it is never felt. Openings, asteroids and stations stand still, so it is looked
/// at once, and again only when another asteroid or station has come into this player's world there, or a station's blocks changed.
/// </summary>
internal sealed class RockProbe(Session session, Solids solids)
{
    private const int Pieces = 4;                                  // of the way on each side
    private const double Piece = RockFace.Long / Pieces;           // radii
    private const int BlocksAFrame = 3000;                         // of a station's, looked at in a frame

    private sealed class Look(List<Entity> rocks, List<(Entity Grid, int Version)> stations, Vector3D way, double radius)
    {
        public List<Entity> Rocks => rocks;
        public List<(Entity Grid, int Version)> Stations => stations;
        public double At { get; set; }
        /// <summary>How many pieces of rock have been read.</summary>
        public int Next { get; set; }
        /// <summary>Which station is being read, and how many of its blocks have been.</summary>
        public int Station { get; set; }
        public int Block { get; set; }
        public RockFace Ahead { get; } = new(way, radius);
        public RockFace Back { get; } = new(-way, radius);
        /// <summary>What was known before this look, until it is done.</summary>
        public (RockFace Ahead, RockFace Back)? Before { get; init; }
        public bool RockDone => Next >= rocks.Count * 2 * Pieces;
        public bool Done => RockDone && Station >= stations.Count;
    }

    private readonly Dictionary<long, Look> _looks = new();
    private double _readAt = double.NegativeInfinity;
    private bool _told, _toldBlocks;

    /// <summary>What is known so far of the rock, and the stations, on either side of an opening.</summary>
    /// <param name="way">The way its tunnel runs (<see cref="Effects.MouthView.Inwards"/>).</param>
    public (RockFace Ahead, RockFace Back) Behind(long mouth, Vector3D opening, Vector3D way, double radius, double now)
    {
        if (!_looks.TryGetValue(mouth, out Look? look) || now - look.At > 1)
        {
            List<Entity> near = session.GetEntitiesOfType<VoxelStorageComponentBase>().Where(e => !e.Gone() && Near(e, opening, way, radius)).ToList();
            List<(Entity, int)> stations = solids.All(now).Where(s => s.Kind == SolidKind.Station && Near(s, opening, way, radius))
                .Select(s => (s.Entity, Version(s.Entity))).ToList();
            if (look == null || look.Rocks.Count != near.Count || near.Except(look.Rocks).Any() || !look.Stations.ToHashSet().SetEquals(stations))
                _looks[mouth] = look = new Look(near, stations, way, radius) { Before = look == null ? (new RockFace(way, radius), new RockFace(-way, radius)) : look.Done ? (look.Ahead, look.Back) : look.Before };
            look.At = now;
        }
        if (!look.Done && now != _readAt) // (one piece in a frame, of whichever mouth)
        {
            _readAt = now;
            if (!look.RockDone)
                ReadRock(look, opening, way, radius);
            else
                ReadStation(look, opening);
            if (look.Done && (look.Ahead.Clear ?? look.Back.Clear) != null && (look.Before is not { } was || Changed(was.Ahead, look.Ahead) || Changed(was.Back, look.Back)))
                Log.Write($"View: there is {(look.Stations.Count > 0 ? look.Rocks.Count > 0 ? "rock and a station" : "a station" : "rock")} near wormhole {mouth}: it is clear {(look.Ahead.Clear is { } a ? $"for {a * radius:0} m" : "all the way")} behind it and {(look.Back.Clear is { } b ? $"for {b * radius:0} m" : "all the way")} before it.");
        }
        return look.Done ? (look.Ahead, look.Back) : look.Before!.Value;
    }

    private void ReadRock(Look look, Vector3D opening, Vector3D way, double radius)
    {
        (int piece, int which) = Math.DivRem(look.Next++, look.Rocks.Count * 2); // the near end first
        bool back = which % 2 == 1;
        try
        {
            if (!look.Rocks[which / 2].Gone() && look.Rocks[which / 2].TryGet<VoxelStorageComponentBase>() is { Storage: not null } rock)
                Read(rock, opening, back ? -way : way, radius, piece * Piece, back ? look.Back : look.Ahead);
        }
        catch (Exception ex)
        {
            // (It may just have gone. Where it can't be read the wormhole is shown as if it weren't there.)
            if (!_told)
                Log.Write($"Rock behind a wormhole couldn't be looked at: {ex.Message}");
            _told = true;
        }
    }

    /// <summary>A few thousand of a station's blocks, each a box of rock to the faces on both sides.</summary>
    private void ReadStation(Look look, Vector3D opening)
    {
        (Entity grid, int version) = look.Stations[look.Station];
        bool finished = true;
        try
        {
            if (!grid.Gone() && grid.TryGet<CubeGridComponent>() is { CubeBlockStorage: { } storage } && storage.Version == version && grid.Data.TryGet<WorldTransform>(out WorldTransform at))
            {
                // (Changed since it was listed: the next look, a moment from now, sees it again whole.)
                Span<CubeBlockComponent?> blocks = storage.GetAllCubeBlocks();
                int to = Math.Min(blocks.Length, look.Block + BlocksAFrame);
                for (int i = look.Block; i < to; i++)
                {
                    if (blocks[i] is not { } block)
                        continue;
                    BoundingBox box = CubeGridCoords.GridToLocal(block.AABB);
                    Vector3D half = (Vector3D)box.HalfExtents, middle = WorldTransform.Transform((Vector3D)box.Center, in at) - opening;
                    Vector3D hx = Vector3D.Transform(new Vector3D(half.X, 0, 0), at.Orientation), hy = Vector3D.Transform(new Vector3D(0, half.Y, 0), at.Orientation), hz = Vector3D.Transform(new Vector3D(0, 0, half.Z), at.Orientation);
                    look.Ahead.AddBox(middle, hx, hy, hz);
                    look.Back.AddBox(middle, hx, hy, hz);
                }
                finished = to >= blocks.Length;
                look.Block = to;
            }
        }
        catch (Exception ex)
        {
            // (Where its blocks can't be read, the wormhole is shown as if it weren't there, as it always was.)
            if (!_toldBlocks)
                Log.Write($"A station behind a wormhole couldn't be looked at: {ex.Message}");
            _toldBlocks = true;
        }
        if (finished)
            (look.Station, look.Block) = (look.Station + 1, 0);
    }

    /// <summary>Whether a look found what wasn't known before: a station being built on, block by block, is told of once, not every time.</summary>
    private static bool Changed(RockFace was, RockFace now) =>
        was.Clear.HasValue != now.Clear.HasValue || Math.Abs((was.Clear ?? 0) - (now.Clear ?? 0)) > 0.05 || Math.Abs((was.Closed ?? 9) - (now.Closed ?? 9)) > 0.05;

    private static int Version(Entity grid)
    {
        try
        {
            return grid.TryGet<CubeGridComponent>()?.CubeBlockStorage?.Version ?? 0;
        }
        catch (Exception)
        {
            return 0;
        }
    }

    /// <summary>Once a frame: forgets the mouths that are gone.</summary>
    public void Settle(Func<long, bool> stands)
    {
        foreach (long id in _looks.Keys.Where(id => !stands(id)).ToList())
            _looks.Remove(id);
    }

    private static bool Near(Entity e, Vector3D opening, Vector3D way, double radius)
    {
        if (e.TryGet<VoxelPlanetComponent>() != null || e.TryGet<VoxelStorageComponentBase>() is not { Storage: { } storage } rock)
            return false;
        Vector3D size = (Vector3D)storage.Size * rock.VoxelSize, middle = WorldTransform.Transform(size / 2, rock.ComputeCenteredTransform()) - opening;
        double far = RockFace.Long * radius;
        return (middle - way * Math.Clamp(Vector3D.Dot(middle, way), -far, far)).Length() < size.Length() / 2 + 2 * radius;
    }

    private static bool Near(Solid station, Vector3D opening, Vector3D way, double radius)
    {
        Vector3D middle = station.Middle - opening;
        double far = RockFace.Long * radius;
        return (middle - way * Math.Clamp(Vector3D.Dot(middle, way), -far, far)).Length() < station.Reach + 2 * radius;
    }

    /// <param name="from">Where this piece of the way begins, in radii.</param>
    private static void Read(VoxelStorageComponentBase rock, Vector3D opening, Vector3D way, double radius, double from, RockFace face)
    {
        // A sample to every sixth of the radius or finer. The game keeps each asteroid in halves of its size, as it does for what is far off.
        int lod = Math.Clamp((int)Math.Log2(Math.Max(1, radius / 6 / rock.VoxelSize)), 0, 8);
        double grain = (1 << lod) * rock.VoxelSize;
        WorldTransform corner = rock.ComputeCenteredTransform();
        Vector3D along = WorldTransform.TransformDirectionInv(way, corner), middle = WorldTransform.TransformInv(opening + way * ((from + Piece / 2) * radius), corner) / grain;
        // The box round this piece of the way, as the asteroid's samples lie.
        double half = Piece / 2 * radius / grain, wide = RockFace.Wide * radius / grain + 1;
        double Of(double part) => Math.Abs(part) * half + wide * Math.Sqrt(Math.Max(0, 1 - part * part));
        var reach = new Vector3D(Of(along.X), Of(along.Y), Of(along.Z));
        Vector3I low = Vector3I.Max(Vector3D.FloorToInt(middle - reach), Vector3I.Zero), high = Vector3I.Min(Vector3D.CeilToInt(middle + reach), (rock.Storage.Size >> lod) - 1);
        if (low.X > high.X || low.Y > high.Y || low.Z > high.Z || rock.Intersect(new BoundingBoxI(low << lod, (high + 1) << lod)) == ContainmentType.Disjoint)
            return;
        var spots = new StorageData(high - low + 1, StorageDataTypeFlags.Content);
        try
        {
            rock.ReadRange(ref spots, StorageDataTypeFlags.Content, lod, low, high);
            for (int z = low.Z; z <= high.Z; z++)
                for (int y = low.Y; y <= high.Y; y++)
                    for (int x = low.X; x <= high.X; x++)
                        if (spots.Content(x - low.X, y - low.Y, z - low.Z) > VoxelDataConstants.ISO_LEVEL)
                            face.Add(WorldTransform.Transform(new Vector3D(x, y, z) * grain, in corner) - opening, grain);
        }
        finally
        {
            spots.Dispose();
        }
    }
}
