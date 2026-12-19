using Keen.VRage.Core;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Physics.Data;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Server;

/// <summary>
/// Keeps whoever isn't seated where they are aboard while their ship is moved and flown: anyone thrown about by it is back
/// in their place before the next step, with the ship's own speed.
/// </summary>
internal sealed class Crew(Travellers group)
{
    private readonly Dictionary<Entity, (Vector3D At, Quaternion Turn)> _stood = new();
    private double _movedAt = double.NegativeInfinity;

    public Travellers Group { get; } = group;
    /// <summary>For the log: how often someone was put back, and the furthest anyone had got.</summary>
    public int PutBack { get; private set; }
    public double Furthest { get; private set; }

    /// <summary>The ship has just been moved, everyone with it: this is where they belong.</summary>
    public void Moved(double now)
    {
        _movedAt = now;
        _stood.Clear();
        Keep(now, 0);
    }

    /// <summary>After each step of the world.</summary>
    public void Keep(double now, double seconds)
    {
        Entity ship = Group.Root;
        if (ship.Gone() || ship.TryGet<Keen.Game2.Simulation.WorldObjects.CubeGrids.CubeGridComponent>() == null || !ship.Data.TryGet<WorldTransform>(out WorldTransform at))
            return; // (someone on their own is their own ship)
        Quaternion back = Quaternion.Inverse(at.Orientation);
        RigidBodyData moves = ship.Data.TryGet<RigidBodyData>(out RigidBodyData body) ? body : default;
        double since = now - _movedAt;
        foreach (Entity person in Group.People.ToList())
        {
            if (person.Data.Has<EntityParentData>() || Group.Afloat.Contains(person) || !person.Data.TryGet<WorldTransform>(out WorldTransform here))
            {
                _stood.Remove(person); // seated, part of the ship; or flying about, as they please
                continue;
            }
            Vector3D spot = Vector3D.Transform(here.Position - at.Position, back);
            if (!_stood.TryGetValue(person, out var was))
            {
                _stood[person] = (spot, back * here.Orientation);
                continue;
            }
            Vector3 along = moves.LinearVelocity + Vector3.Cross(moves.AngularVelocity, (Vector3)(here.Position - at.Position));
            if (Footing.Thrown(was.At, spot, seconds, since))
            {
                PutBack++;
                Furthest = Math.Max(Furthest, (spot - was.At).Length());
                person.Data.Teleport(new WorldTransform(at.Position + Vector3D.Transform(was.At, at.Orientation), since < Footing.Shaken ? Quaternion.Normalize(at.Orientation * was.Turn) : here.Orientation));
                person.Data.TryWrite(new RigidBodyData(along, Vector3.Zero));
                continue;
            }
            if (person.Data.TryGet<RigidBodyData>(out RigidBodyData own) && Footing.Flung(own.LinearVelocity - along, since))
                person.Data.TryWrite(new RigidBodyData(along, Vector3.Zero));
            _stood[person] = (spot, back * here.Orientation);
        }
    }
}
