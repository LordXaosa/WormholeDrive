using Keen.Game2.Simulation.WorldObjects.CubeBlocks.MechanicalBlocks;
using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.VRage.DCS.Components;

namespace WormholeDrive.Game.Server;

/// <summary>
/// Landing gear and magnetic plates that are set to lock by themselves would catch hold of the rock, or the station, that their
/// ship is let through, and hold it there. While it is, they wait, as they do for a moment after they were unlocked.
/// </summary>
internal sealed class GearLocks
{
    private readonly Dictionary<Entity, List<MagneticBlockComponent>> _gear = new();

    /// <summary>Once a frame: the gear of these locks on to nothing by itself.</summary>
    public void Hold(IReadOnlyCollection<Entity> passing)
    {
        foreach (Entity past in _gear.Keys.Where(s => !passing.Contains(s)).ToList())
            _gear.Remove(past);
        foreach (Entity ship in passing)
        {
            if (!_gear.TryGetValue(ship, out List<MagneticBlockComponent>? gear))
            {
                _gear[ship] = gear = [];
                ship.TryGet<CubeGridComponent>()?.VisitAllBlocksWithComponent<MagneticBlockComponent>(gear.Add, includeSubgrids: false);
            }
            foreach (MagneticBlockComponent one in gear)
                if (!one.Entity.Gone() && one is { AutoLock: true, IsLocked: false } && one.AutoLockCooldown.IsCooldownFinished)
                    one.AutoLockCooldown.StartCooldown();
        }
    }
}
