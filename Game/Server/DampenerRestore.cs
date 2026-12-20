using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.Game2.Simulation.WorldObjects.Movement;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;
using SE2Core;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Server;

/// <summary>
/// After a world is loaded, switches back on the dampeners its save caught held off by a wormhole: of a ship being drawn in through an
/// opening, or of one just out and coasting clear of its exit. Neither was in a lane, so the trip journal can't put them right, and the
/// opening itself is not loaded again with the world. Left off, the ship would drift on for good at the speed it had.
/// </summary>
internal sealed class DampenerRestore(Session session, IReadOnlyList<HeldOff> held)
{
    private IReadOnlyList<HeldOff> _held = held;

    /// <summary>On the first update of the loaded world, once; after that it has nothing to do.</summary>
    public void Tick()
    {
        if (_held.Count == 0)
            return;
        IReadOnlyList<HeldOff> notes = _held;
        _held = [];
        List<Entity> grids = session.GetEntitiesOfType<CubeGridComponent>().Where(g => !g.Gone() && g.Data.TryGet<WorldTransform>(out _)).ToList();
        int?[] found = HeldOff.Match(notes, grids.Select(g => (Dampeners.Name(g), (Spot)g.Data.GetWorldTransform().Position)).ToList());
        int back = 0;
        foreach (int? index in found)
        {
            if (index is not { } i || grids[i].Data.Has<DampeningData>())
                continue;
            grids[i].Data.Set(default(DampeningData));
            back++;
        }
        int lost = found.Count(f => f == null);
        Log.Write($"The save caught {notes.Count} grids with their dampeners held off by a wormhole, going in or just out: {back} switched back on{(lost > 0 ? $", {lost} not found" : "")}.");
    }
}
