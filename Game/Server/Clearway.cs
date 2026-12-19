using Keen.Game2.Simulation.WorldObjects.Characters;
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
using Keen.VRage.Voxels.Components;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Server;

/// <summary>
/// While a ship goes through an opening it still stands, unseen, in the space on the other side of it. Whoever waits there
/// can't see it and must not be rammed by it: it goes right through them. Whoever it can't go through (people, ships on wheels)
/// the wormhole pushes gently out of the way first.
/// </summary>
internal sealed class Clearway(Session session, Func<WormholeConfig> config)
{
    private readonly Ghosts _ghosts = new(session);

    /// <summary>Once a frame: whoever was let through and is done is solid again.</summary>
    public void Tick(double now) => _ghosts.Tick(now);

    /// <summary>Whether there is rock (an asteroid, a planet) within so many metres of a spot. Stations are gone right through; rock can't be.</summary>
    public bool Rock(Vector3D spot, double within)
    {
        using var hits = Keen.VRage.Library.Memory.Buffer.Inline8<DEntity>("Wormhole.Clearway");
        var query = new AABBQueryArgs(BoundingBoxD.CreateFromHalfExtent(spot, within));
        session.Get<IPhysics>().QueryAABB(hits, in query, CollisionPreset.Any);
        foreach (DEntity hit in hits)
            if (Entity.TryGetFromDataEntity((Scene: session.Scene, Entity: hit)) is { } body && !body.Gone() && body.TryGet<VoxelPhysicsComponent>() != null)
                return true;
        return false;
    }

    /// <summary>Whether anything that never moves (a station, an asteroid) is within so many metres of a spot.</summary>
    public bool Blocked(Vector3D spot, double within)
    {
        using var hits = Keen.VRage.Library.Memory.Buffer.Inline8<DEntity>("Wormhole.Clearway");
        var query = new AABBQueryArgs(BoundingBoxD.CreateFromHalfExtent(spot, within));
        session.Get<IPhysics>().QueryAABB(hits, in query, CollisionPreset.Any);
        foreach (DEntity hit in hits)
            if (Entity.TryGetFromDataEntity((Scene: session.Scene, Entity: hit)) is { } body && !body.Gone() && (body.TryGet<CubeGridComponent>() == null && body.TryGet<CharacterComponent>() == null || Travellers.IsStatic(body)))
                return true;
        return false;
    }

    /// <param name="mouth">Which opening.</param>
    /// <param name="way">From the opening to where the ship will stand.</param>
    /// <param name="length">How far it reaches in there.</param>
    /// <param name="leave">Those who belong there.</param>
    public void Clear(long mouth, Vector3D opening, Vector3D way, double radius, double length, IReadOnlyCollection<Entity> leave, double now, double seconds)
    {
        Vector3D middle = opening + way * length / 2;
        using var hits = Keen.VRage.Library.Memory.Buffer.Inline8<DEntity>("Wormhole.Clearway");
        var query = new AABBQueryArgs(BoundingBoxD.CreateFromHalfExtent(middle, length / 2 + radius));
        session.Get<IPhysics>().QueryAABB(hits, in query, CollisionPreset.Bodies);
        HashSet<Entity>? done = null;
        foreach (DEntity hit in hits)
        {
            Entity? body = Entity.TryGetFromDataEntity((Scene: session.Scene, Entity: hit));
            if (body == null || body.Gone() || leave.Contains(body) || done?.Contains(body) == true
                || body.TryGet<CubeGridComponent>() == null && (body.TryGet<CharacterComponent>() == null || body.Data.Has<EntityParentData>())
                || !body.Data.TryGet<WorldTransform>(out WorldTransform at))
                continue;
            double size = body.Data.TryGet<BoundingBoxData>(out var box) && box.BoundingBox.IsValid ? (box.BoundingBox.Max - box.BoundingBox.Min).Length() / 2 : 1;
            Vector3D centre = body.Data.TryGet<BoundingBoxData>(out var b) && b.BoundingBox.IsValid ? at.Position + Vector3D.Transform((Vector3D)b.BoundingBox.Center, at.Orientation) : at.Position;
            if (!Sidestep.InTheWay(centre - opening, way, radius, length, size))
                continue;
            if (body.TryGet<CubeGridComponent>() != null && config().PassThroughBystanders && _ghosts.Let(mouth, leave.Where(e => !e.Gone() && e.TryGet<CubeGridComponent>() != null), body, now))
                continue;
            if (Travellers.IsStatic(body))
                continue; // a station stays where it is
            Travellers all = Travellers.Gather(session, body);
            done ??= new HashSet<Entity>();
            done.UnionWith(all.Members);
            if (!all.HasStatic && !all.Members.Any(leave.Contains))
                all.Push((Vector3)Sidestep.Push(centre - opening, all.Velocity, way, seconds));
        }
    }
}
