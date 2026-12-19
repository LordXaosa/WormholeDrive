using Keen.Game2.Simulation.WorldObjects.CubeBlocks;
using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.GameSystems.Queries;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Accessors;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Physics;
using SE2Core;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Server;

/// <summary>
/// What a closing mouth does to a ship in its way: where its edge touches the hull a small warhead's blast goes off, and what is
/// still half way through as it shuts is cut in two there. Stations are left alone.
/// </summary>
internal sealed class ClosingEdge(Session session, Func<WormholeConfig> config, Blasts blasts)
{
    private sealed class Ring
    {
        public double Stage = 1, LookedAt = double.NegativeInfinity;
        public int Blasts;
        public bool Cut;
        public readonly double[] RestsUntil = new double[ClosingRing.Sectors];
    }

    private const int Shattered = 24; // so many blocks of a cut fly apart; the rest are simply gone
    private readonly Dictionary<long, Ring> _rings = new();
    private readonly Random _chance = new();

    /// <summary>A mouth is about to cut these grids: last call to note what there is besides them.</summary>
    public event Action<Mouth, IReadOnlyList<Entity>>? Severing;

    /// <param name="mouths">All there are, without their backs.</param>
    public void Tick(IReadOnlyList<Mouth> mouths, double now)
    {
        WormholeConfig rules = config();
        foreach (Mouth mouth in mouths)
        {
            double stage = mouth.Cycle.Stage(mouth.Age(now));
            if (stage is <= 1 or >= 2)
                continue;
            if (!_rings.TryGetValue(mouth.Id, out Ring? ring))
                _rings[mouth.Id] = ring = new Ring();
            bool cuts = stage >= ClosingRing.CutsAt && !ring.Cut;
            if (!cuts && now - ring.LookedAt < ClosingRing.BetweenBlasts)
                continue;
            if (!cuts && rules.RingBlast > 0 && ring.Blasts < ClosingRing.Most)
                Touch(mouth, ring, stage, now, rules.RingBlast);
            (ring.Stage, ring.LookedAt) = (stage, now);
            if (!cuts)
                continue;
            ring.Cut = true;
            if (rules.RingCuts)
                Cut(mouth, rules.RingBlast);
        }
        foreach (long over in _rings.Keys.Where(id => mouths.All(m => m.Id != id)).ToList())
            _rings.Remove(over);
    }

    private readonly record struct Piece(CubeBlockComponent Block, Vector3D At, double Depth, double Gap, double Out, double Half, double Angle);

    /// <summary>Every block of a grid, seen from the opening.</summary>
    private static List<Piece> Blocks(Entity grid, Mouth mouth)
    {
        WorldTransform at = grid.Data.GetWorldTransform();
        Quaternion back = Quaternion.Inverse(at.Orientation);
        // (Turned as its picture is: right and up as seen by whoever looks into it.)
        Quaternion frame = Flying.Frame(mouth.Kind == MouthKind.Exit ? -mouth.Door.Axis : mouth.Door.Axis);
        Vector3D centre = Vector3D.Transform(mouth.Door.Centre - at.Position, back), axis = Vector3D.Transform(mouth.Door.Axis, back),
            right = Vector3D.Transform(Vector3D.Transform(Vector3D.Right, frame), back), up = Vector3D.Transform(Vector3D.Transform(Vector3D.Up, frame), back);
        var all = new List<Piece>();
        foreach (CubeBlockComponent? block in grid.Get<CubeGridComponent>().CubeBlockStorage.GetAllCubeBlocks())
        {
            if (block == null || block.Entity.Gone())
                continue;
            BoundingBoxI box = block.AABB;
            var low = new Vector3D(box.Min.X, box.Min.Y, box.Min.Z) * 0.25;
            var high = new Vector3D(box.Max.X + 1, box.Max.Y + 1, box.Max.Z + 1) * 0.25;
            Vector3D half = (high - low) / 2, middle = (low + high) / 2, from = middle - centre;
            double depth = Vector3D.Dot(from, axis), x = Vector3D.Dot(from, right), y = Vector3D.Dot(from, up);
            all.Add(new Piece(block, at.Position + Vector3D.Transform(middle, at.Orientation), depth, ClosingRing.Gap(depth, axis, half), Math.Sqrt(x * x + y * y), half.Length(), Math.Atan2(y, x)));
        }
        return all;
    }

    private List<Entity> InTheWay(Mouth mouth)
    {
        var found = new List<Entity>();
        using var hits = Keen.VRage.Library.Memory.Buffer.Inline8<DEntity>("Wormhole.ClosingEdge");
        var query = new AABBQueryArgs(BoundingBoxD.CreateFromHalfExtent(mouth.Door.Centre, mouth.Cycle.Radius));
        session.Get<IPhysics>().QueryAABB(hits, in query, CollisionPreset.Bodies);
        foreach (DEntity hit in hits)
            if (Entity.TryGetFromDataEntity((Scene: session.Scene, Entity: hit)) is { } body && !body.Gone() && !found.Contains(body) && body.TryGet<CubeGridComponent>() != null
                && !Travellers.IsStatic(body) && body.Data.TryGet<WorldTransform>(out _))
                found.Add(body);
        return found;
    }

    private void Touch(Mouth mouth, Ring ring, double stage, double now, double size)
    {
        var shape = new ClosingRing(mouth.Cycle.Radius, mouth.Cycle.Seed);
        var touched = new List<Piece>();
        foreach (Entity grid in InTheWay(mouth))
            touched.AddRange(Blocks(grid, mouth).Where(b => b.Gap < 0.5 && now >= ring.RestsUntil[ClosingRing.Sector(b.Angle)] && shape.Meets(ring.Stage, stage, b.Angle, b.Out, b.Half)));
        if (touched.Count == 0)
            return;
        Piece one = touched[_chance.Next(touched.Count)];
        ring.RestsUntil[ClosingRing.Sector(one.Angle)] = now + ClosingRing.SectorRests;
        if (ring.Blasts++ == 0)
            Log.Write($"Wormhole {mouth.Hole.Id} closes on a ship: its edge is touching the hull.");
        blasts.Small(one.At, size);
    }

    /// <summary>Takes a thin slice out of everything that stands through the opening. The game itself then makes two ships of it.</summary>
    private void Cut(Mouth mouth, double blast)
    {
        var cuts = new List<(Entity Grid, List<Piece> Seam)>();
        foreach (Entity grid in InTheWay(mouth))
        {
            List<Piece> near = Blocks(grid, mouth).Where(b => b.Out < mouth.Cycle.Radius * 1.1).ToList(), seam = near.Where(b => b.Gap <= ClosingRing.Kerf).ToList();
            if (seam.Count > 0 && near.Any(b => b.Depth > 0 && b.Gap > ClosingRing.Kerf) && near.Any(b => b.Depth < 0 && b.Gap > ClosingRing.Kerf))
                cuts.Add((grid, seam)); // (else it stands beside it, or only just touches it)
        }
        if (cuts.Count == 0)
            return;
        Severing?.Invoke(mouth, cuts.Select(c => c.Grid).ToList());
        var breaks = new CubeBlockComponent.CubeBlockDestroyer();
        foreach ((Entity grid, List<Piece> seam) in cuts)
        {
            CubeGridComponent ship = grid.Get<CubeGridComponent>();
            string name = ship.DisplayName.EvaluateText();
            double share = (double)Shattered / seam.Count;
            foreach (Piece b in seam)
            {
                if (b.Block.Entity.Gone())
                    continue;
                if (_chance.NextDouble() < share)
                    breaks.Destroy(b.Block, null, spawnFractures: true);
                else
                    ship.RemoveBlock(b.Block);
            }
            if (blast > 0)
                blasts.Small(seam[_chance.Next(seam.Count)].At, 0.5 * blast);
            Log.Write($"Wormhole {mouth.Hole.Id} shut on {name} and cut it in two: {seam.Count} of its blocks were in the way.");
        }
    }
}
