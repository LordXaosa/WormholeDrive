using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.GameSystems.Queries;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Library.Utils;
using Keen.VRage.Physics;
using Keen.VRage.Physics.Colliders;
using Keen.VRage.Physics.Data;
using Keen.VRage.Physics.Queries;
using Keen.VRage.Voxels.Components;
using SE2Core;
using WormholeDrive.Rules;

namespace WormholeDrive.Game;

/// <summary>
/// Whoever goes through an opening still stands, unseen, in the space behind it until they are moved. So that nothing there is
/// in their way they touch nothing meanwhile: no ship, no rock, nobody. Those who go together do go on touching each other: the
/// crew stands on its floor, a rover on the deck it is parked on, and whatever the game keeps apart (wheels and hull) stays apart.
/// </summary>
/// <param name="people">Whether someone who floats about where a ship comes out counts as in its way. Only on the server: there the crew passes with its ship and isn't
/// found. A player's own game lets nobody through but the player and the ship, and would take the rest of the crew for someone in the way.</param>
internal sealed class Untouched(Session session, bool people = false)
{
    /// <param name="Was">The layer the game had it in.</param>
    /// <param name="Spoken">When it was last said to be going through: the same moment for all of a party.</param>
    /// <param name="Held">Whether it was this one that was found inside something last.</param>
    private readonly record struct Mark(StringId Was, StringId Is, double Until, double Spoken, bool Held = false);

    private const double Hold = 0.1; // s after they were last spoken for (not longer: who turns back before an opening stands on a floor)
    private const double Longest = 60; // s that whoever is inside something then has to get out of it
    private const float Sunk = 0.5f; // m that something may have sunk into that floor meanwhile: that isn't being inside it
    private readonly Dictionary<Entity, Mark> _marked = new();

    /// <summary>All that touch nothing now.</summary>
    public IReadOnlyCollection<Entity> All => _marked.Keys;

    /// <summary>For a moment longer these touch nothing but each other.</summary>
    /// <param name="opening">Which one they go through.</param>
    /// <param name="party">Everyone and everything that goes: ships, their wheels, people.</param>
    public void Let(long opening, IEnumerable<Entity> party, double now)
    {
        IPhysics physics = session.Get<IPhysics>();
        // (Who sits in a seat has no body of their own: they are the ship's.)
        List<Entity> all = party.Distinct().Where(e => !e.Gone() && physics.HasBody(e.DEntity)).ToList();
        if (all.Count == 0)
            return;
        // (Who comes aboard meanwhile, or goes straight from one opening into the next: as those they are with.)
        StringId layer = all.Where(_marked.ContainsKey).Select(e => (StringId?)_marked[e].Is).FirstOrDefault() ?? PassLayers.Of(opening, _marked.Values.Select(m => m.Is));
        int before = _marked.Count;
        foreach (Entity one in all)
        {
            if (!physics.TryGetEntityLayer(one.DEntity, out StringId has))
                continue;
            _marked[one] = new Mark(_marked.TryGetValue(one, out Mark had) ? had.Was : has, layer, now + Hold, now);
            if (has != layer)
                physics.SetEntityLayer(one.DEntity, layer);
        }
        if (_marked.Count > before)
            Log.Write($"Passing: {_marked.Count - before} more touch nothing now ({layer}).");
    }

    /// <summary>Once a frame: whoever is no longer spoken for is solid to all again.</summary>
    public void Tick(double now)
    {
        foreach (Entity gone in _marked.Keys.Where(e => e.Gone()).ToList())
            _marked.Remove(gone);
        // All of a party at once, or the crew would fall through a deck that isn't solid yet. And not inside rock, or someone who
        // waits before the exit: that would throw them about. They may get out of it first.
        foreach (var party in _marked.Where(m => m.Value.Until < now).GroupBy(m => (m.Value.Is, m.Value.Spoken)).ToList())
        {
            double since = now - party.Key.Spoken;
            // (Whoever was inside something last comes first: while they still are, none of the others has to be looked at.)
            Entity? held = since < Longest ? party.OrderByDescending(m => m.Value.Held).Select(m => m.Key).FirstOrDefault(Inside) : null;
            bool stuck = held != null;
            foreach ((Entity body, Mark mark) in party)
                if (stuck)
                    _marked[body] = mark with { Until = now + Hold, Held = body == held };
                else
                    Release(body, mark);
            if (!stuck || since < 2 * Hold)
                Log.Write($"Passing: {party.Count()} {(stuck ? "still inside rock or another ship: untouched until they are out of it" : "solid again")}.");
        }
    }

    private void Release(Entity body, Mark mark)
    {
        _marked.Remove(body);
        session.Get<IPhysics>().SetEntityLayer(body.DEntity, mark.Was);
        // It may have lost or gained blocks meanwhile: the game sorts ships into light and heavy ones as their mass changes.
        if (body.TryGet<CubeGridComponent>() != null && body.Data.TryGet(out RigidBodyMassProperties mass))
            body.Data.Set(mass);
    }

    /// <summary>Whether rock, or a ship or station that isn't one of them, reaches into the outline of something, or rock is all round it.</summary>
    private bool Inside(Entity body)
    {
        if (!body.Data.TryGet<WorldTransform>(out WorldTransform at))
            return false;
        BoundingBox box = body.Data.TryGet<BoundingBoxData>(out var data) && data.BoundingBox.IsValid ? data.BoundingBox : BoundingBox.CreateFromHalfExtent(Vector3.Zero, 0.6f);
        box = BoundingBox.CreateFromHalfExtent(box.Center, Vector3.Max(box.HalfExtents - new Vector3(Sunk), box.HalfExtents / 2));
        IPhysics physics = session.Get<IPhysics>();
        using IPhysicsCollider outline = physics.AllocateCollider(new BoxColliderArgs(box.Center, box.HalfExtents));
        using var hits = Keen.VRage.Library.Memory.Buffer.Inline1<NearestQueryHit>("Wormhole.Untouched");
        // (Neither it itself nor its party is in any of these layers; another party that stands in it is.)
        List<StringId> solid = [StringId.Get("Voxels"), StringId.Get("Grids"), StringId.Get("HeavyGrids"), .. PassLayers.Others(_marked[body].Is)];
        if (people && body.TryGet<CubeGridComponent>() != null && TransitLanes.LaneAt(at.Position) < 0) // (in a tunnel whoever is in its outline is aboard)
            solid.Add(StringId.Get("Characters"));
        physics.QueryCollider(hits, new ColliderQueryArgs { Collider = outline, Transform = at, EntityFilter = EntityLayerFilter.CreateIncludingLayers(PassLayers.Configuration, solid.ToArray()) }, CollisionPreset.Any);
        return hits.Count > 0 // (of rock only the surface is there to be met; deep inside there is none)
            || session.GetEntitiesOfType<VoxelStorageComponentBase>().Any(rock => !rock.Gone() && rock.Get<VoxelStorageComponentBase>().Intersect(box, in at) == ContainmentType.Contains);
    }
}
