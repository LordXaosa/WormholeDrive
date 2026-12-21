using Keen.Game2.Simulation.GameSystems.Explosions;
using Keen.Game2.Simulation.GameSystems.ProjectileSystems;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks;
using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;
using Keen.VRage.DCS.Definitions;
using Keen.VRage.Library.Definitions;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Library.Threading;
using Keen.VRage.Library.Utils;
using SE2Core;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Server;

/// <summary>
/// The storm a ship goes through in the dark passage: lightning out of the clouds and the game's own small warhead blasts, on
/// the hull and round it, until as much of it is gone as the rules say. On a larger ship they keep away from the people aboard.
/// </summary>
internal sealed class DarkPassage(Session session, ServerNews news)
{
    private static readonly Guid SmallWarhead = new("613fb81e-fe8d-40a7-9058-61c93c7cca4a"), ItsLook = new("84bbadcf-c97b-4a26-81b2-941d35e4dd3b");
    private const double BigEnough = 25;   // metres: in anything smaller nowhere is far from its pilot
    private readonly Random _chance = new();
    private ExplosionDefinition? _blast;
    private EntityCompositeDefinition? _look;
    private bool _looked;

    /// <summary>One ship's storm.</summary>
    internal sealed class Storm(Ordeal ordeal, double blocks)
    {
        public Ordeal Ordeal { get; } = ordeal;
        /// <summary>How many blocks it had, each for as much as it was whole.</summary>
        public double Whole { get; } = blocks;
        public int Next { get; set; }
        public double NextAt { get; set; } = double.NaN;
        public double Lost { get; set; }
        /// <summary>For a trip taken up again from a save: the share it had lost by then, by plan. What it may lose is counted on from there, of what is left.</summary>
        public double Before { get; set; }
        public double LookedAt { get; set; } = double.NegativeInfinity;
        public List<CubeBlockComponent> Hull { get; set; } = [];
        public int OnHull { get; set; }
    }

    public Storm Gather(Travellers group, double length, double seconds, double share)
    {
        List<CubeBlockComponent> hull = Blocks(group);
        return new Storm(new Ordeal(length, seconds, share).Scatter(_chance), Math.Max(1e-3, hull.Sum(b => (double)b.HealthIntegrity))) { Hull = hull };
    }

    private static List<CubeBlockComponent> Blocks(Travellers group)
    {
        var all = new List<CubeBlockComponent>();
        foreach (Entity grid in group.Grids)
            foreach (CubeBlockComponent? block in grid.Get<CubeGridComponent>().CubeBlockStorage.GetAllCubeBlocks())
                if (block != null && !block.Entity.Gone())
                    all.Add(block);
        return all;
    }

    /// <summary>Once a frame for each ship in the dark.</summary>
    /// <param name="t">Seconds since it went in.</param>
    public void Tick(Trip trip, Storm storm, double t, IEnumerable<Entity> everyone)
    {
        if (storm.Next >= storm.Ordeal.Blasts || !trip.Group.Alive)
            return;
        if (double.IsNaN(storm.NextAt))
            storm.NextAt = storm.Ordeal.When(storm.Next, _chance.NextDouble());
        if (t < storm.NextAt)
            return;
        storm.Next++;
        storm.NextAt = double.NaN;
        if (t - storm.LookedAt > 1)
        {
            storm.LookedAt = t;
            storm.Hull = Blocks(trip.Group);
            storm.Lost = 1 - storm.Hull.Sum(b => (double)b.HealthIntegrity) / storm.Whole;
        }
        if (!Find())
            return;
        double reach = _blast!.ExplosionRadius * storm.Ordeal.Reach, wave = reach * _blast.BlastWaveCoefficient;
        List<Vector3D> people = trip.Group.People.Select(p => p.Data.GetWorldTransform().Position).ToList();
        double may = storm.Before <= 0 ? storm.Ordeal.MayBeLost(t) : (storm.Ordeal.MayBeLost(t) - storm.Before) / Math.Max(1e-6, 1 - storm.Before);
        bool hit = storm.Lost < may && storm.Hull.Count > 0;
        Vector3D middle = trip.Group.Root.Data.GetWorldTransform().Position, at = default;
        if (hit)
        {
            hit = false;
            for (int tries = 0; tries < 14 && !hit; tries++)
            {
                CubeBlockComponent block = storm.Hull[_chance.Next(storm.Hull.Count)];
                if (block.Entity.Gone())
                    continue;
                at = block.Entity.Data.GetWorldTransform().Position;
                // On the skin of the ship more than in its heart, and now and then just off it.
                Vector3D out1 = at - middle;
                if (out1.LengthSquared() > 1)
                    at += Vector3D.Normalize(out1) * reach * _chance.NextDouble() * 0.6;
                hit = storm.Ordeal.Length < BigEnough || people.All(p => (p - at).Length() > wave * 0.8);
            }
        }
        if (!hit)
            at = Beside(trip, middle, wave);
        if (hit)
            storm.OnHull++;
        // The cloud wall it comes from: out past the ship, the way the blast lies from its middle.
        Vector3D away = at - middle;
        Vector3D from = at + Vector3D.Normalize(away.LengthSquared() > 1 ? away : new Vector3D(_chance.NextDouble() - 0.5, 1, 0.1)) * trip.TunnelRadius * 0.8;
        news.ToPeople(everyone, new News { Strike = new StrikeNews(from, at, storm.Ordeal.Force) });
        var blast = new ExplosionHit(_blast, at, damageScalar: (float)storm.Ordeal.Force, radiusScalar: (float)storm.Ordeal.Reach);
        if (hit)
            session.Get<IExplosions>().CreateExplosionAsync(blast, (Keen.VRage.Physics.Definitions.PhysicsMaterialDefinition)null!, applyDamage: true).SkipWait(); // (no look of its own without a material)
        if (_look != null)
            session.Get<IExplosionEffects>().CreateExplosionEffect(at, Vector3.Normalize((Vector3)(away + new Vector3D(0, 0.01, 0))), (float)reach, _look, null, false);
    }

    /// <summary>Beside the ship, so near that it rattles but out of reach.</summary>
    private Vector3D Beside(Trip trip, Vector3D middle, double wave)
    {
        double z = 2 * _chance.NextDouble() - 1, a = 2 * Math.PI * _chance.NextDouble(), r = Math.Sqrt(1 - z * z);
        var way = new Vector3D(r * Math.Cos(a), r * Math.Sin(a), z);
        Vector3D seen = Vector3D.Transform(way, Quaternion.Inverse(Flying.Frame(Vector3D.Transform(new Vector3D(0, 0, -1), trip.Frame))));
        double hull = trip.Bubble?.Reach(new Vector3D(seen.X, seen.Y, -seen.Z)) ?? trip.HalfLength;
        return middle + way * (hull + wave * (0.3 + 0.5 * _chance.NextDouble()));
    }

    private bool Find()
    {
        if (!_looked)
        {
            _looked = true;
            var all = Singleton<DefinitionManager>.Instance;
            all.TryGetDefinition<ExplosionDefinition>(SmallWarhead, out _blast);
            all.TryGetDefinition<EntityCompositeDefinition>(ItsLook, out _look);
            if (_blast == null)
                Log.Write("The game's small warhead isn't known by that name any more: the dark passage has no blasts.");
        }
        return _blast != null;
    }
}
