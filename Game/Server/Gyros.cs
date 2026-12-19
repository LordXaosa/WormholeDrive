using Keen.Game2.Simulation.WorldObjects.CubeBlocks;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks.Movement;
using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Mathematics;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Server;

/// <summary>
/// The gyroscopes of everything that travels together: every ship, every subgrid on a hinge or rotor, every docked craft.
/// They are off for the length of a trip, so nothing can turn in the tunnel, and then go back to how each one was.
/// </summary>
internal static class Gyros
{
    /// <summary>Logs every gyro of a group as it is now. Switches nothing yet.</summary>
    public static SwitchLock<PowerableBlockComponent> Log(Travellers group) => Lock(group, (_, isOn) => isOn);

    /// <summary>For a ship found in a lane after a restart: every gyro was on but those written down as off.</summary>
    public static SwitchLock<PowerableBlockComponent> LogStranded(Travellers group, IReadOnlyCollection<string> offSpots) =>
        Lock(group, (spot, _) => !offSpots.Contains(spot));

    private static SwitchLock<PowerableBlockComponent> Lock(Travellers group, Func<string, bool, bool> wasOn)
    {
        var seen = new HashSet<PowerableBlockComponent>();
        var log = new List<(PowerableBlockComponent, string, bool)>();
        foreach (Entity grid in group.Grids)
            grid.Get<CubeGridComponent>().VisitAllBlocksWithComponent<GyroscopeComponent>(gyro =>
            {
                if (gyro.Entity.TryGet<PowerableBlockComponent>() is { } block && seen.Add(block))
                    log.Add((block, Spot(block), wasOn(Spot(block), block.Enabled)));
            });
        return new SwitchLock<PowerableBlockComponent>(log, b => !b.Entity.Gone(), b => b.Enabled, (b, on) => b.Enabled = on);
    }

    /// <summary>The grid's name and the block's place on it: the game gives blocks no name of their own that outlives a save.</summary>
    private static string Spot(PowerableBlockComponent block)
    {
        Vector3 at = block.Entity.Data.TryGet<RelativeTransform>(out RelativeTransform local) ? local.Position : Vector3.Zero;
        return FormattableString.Invariant($"{block.Grid.DisplayName.RawText}|{at.X:0.00}|{at.Y:0.00}|{at.Z:0.00}");
    }
}
