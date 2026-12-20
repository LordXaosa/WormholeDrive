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
/// Finds out where rock begins behind each opening, from the voxels this player's game has anyway: a piece of the way in a frame, so
/// that it is never felt. Openings and asteroids stand still, so it is looked at once, and again only when another asteroid has come
/// into this player's world there.
/// </summary>
internal sealed class RockProbe(Session session)
{
    private const int Pieces = 4;                                  // of the way on each side
    private const double Piece = RockFace.Long / Pieces;           // radii

    private sealed class Look(List<Entity> rocks, Vector3D way, double radius)
    {
        public List<Entity> Rocks => rocks;
        public double At { get; set; }
        public int Next { get; set; }
        public RockFace Ahead { get; } = new(way, radius);
        public RockFace Back { get; } = new(-way, radius);
        /// <summary>What was known before this look, until it is done.</summary>
        public (RockFace Ahead, RockFace Back)? Before { get; init; }
        public bool Done => Next >= rocks.Count * 2 * Pieces;
    }

    private readonly Dictionary<long, Look> _looks = new();
    private double _readAt = double.NegativeInfinity;
    private bool _told;

    /// <summary>What is known so far of the rock on either side of an opening.</summary>
    /// <param name="way">The way its tunnel runs (<see cref="Effects.MouthView.Inwards"/>).</param>
    public (RockFace Ahead, RockFace Back) Behind(long mouth, Vector3D opening, Vector3D way, double radius, double now)
    {
        if (!_looks.TryGetValue(mouth, out Look? look) || now - look.At > 1)
        {
            List<Entity> near = session.GetEntitiesOfType<VoxelStorageComponentBase>().Where(e => !e.Gone() && Near(e, opening, way, radius)).ToList();
            if (look == null || look.Rocks.Count != near.Count || near.Except(look.Rocks).Any())
                _looks[mouth] = look = new Look(near, way, radius) { Before = look == null ? (new RockFace(way, radius), new RockFace(-way, radius)) : look.Done ? (look.Ahead, look.Back) : look.Before };
            look.At = now;
        }
        if (!look.Done && now != _readAt) // (one piece in a frame, of whichever mouth)
        {
            _readAt = now;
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
            if (look.Done && (look.Ahead.Clear ?? look.Back.Clear) != null)
                Log.Write($"View: there is rock near wormhole {mouth}: it is clear {(look.Ahead.Clear is { } a ? $"for {a * radius:0} m" : "all the way")} behind it and {(look.Back.Clear is { } b ? $"for {b * radius:0} m" : "all the way")} before it.");
        }
        return look.Done ? (look.Ahead, look.Back) : look.Before!.Value;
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
