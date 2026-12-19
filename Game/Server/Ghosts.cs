using Keen.VRage.Core;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;
using Keen.VRage.Physics;
using Keen.VRage.Physics.Data;

namespace WormholeDrive.Game.Server;

/// <summary>
/// Lets one set of ships pass through another without touching, while both go on touching everything else. The way the game
/// itself keeps a rover's wheels off its hull; a ship on wheels therefore can't take part, and says so.
/// </summary>
internal sealed class Ghosts(Session session)
{
    private const int Passing = 1, Standing = 2;
    private readonly Dictionary<Entity, (int Group, int Part, double Until)> _marked = new();
    private readonly Dictionary<long, (int Group, double Until)> _groups = new();

    /// <summary>For a moment longer these don't touch. False if they still do: one of the two can't be let through.</summary>
    /// <param name="place">Which opening it is about.</param>
    public bool Let(long place, IEnumerable<Entity> passing, Entity standing, double now)
    {
        int group = _groups.TryGetValue(place, out var had) ? had.Group : session.Get<IPhysics>().AllocateCollisionSystemGroupId();
        _groups[place] = (group, now + 30);
        bool all = Mark(standing, group, Standing, now);
        foreach (Entity one in passing)
            all &= Mark(one, group, Passing, now);
        return all;
    }

    private bool Mark(Entity body, int group, int part, double now)
    {
        if (body.Gone())
            return true;
        if (_marked.TryGetValue(body, out var mark))
        {
            if (mark.Group != group || mark.Part != part)
                return false; // busy at another opening
            _marked[body] = mark with { Until = now + 0.5 };
            return true;
        }
        if (body.Data.TryGet<GroupCollisionFilterData>(out _))
            return false;
        body.Data.Set(new GroupCollisionFilterData { SystemGroupId = group, SubsystemId = part, SubsystemNotToCollideWith = part == Passing ? Standing : Passing });
        _marked[body] = (group, part, now + 0.5);
        return true;
    }

    /// <summary>Whoever is no longer spoken for is solid to all again.</summary>
    public void Tick(double now)
    {
        foreach ((Entity body, var mark) in _marked.Where(m => m.Key.Gone() || m.Value.Until < now).ToList())
        {
            _marked.Remove(body);
            if (!body.Gone())
                body.Data.TryRemove<GroupCollisionFilterData>();
        }
        foreach (long over in _groups.Where(g => g.Value.Until < now).Select(g => g.Key).ToList())
            _groups.Remove(over);
    }
}
