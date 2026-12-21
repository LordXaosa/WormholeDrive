using Keen.VRage.Core.Game.GameSystems.ProceduralGeneration;
using Keen.VRage.Core.Game.GameSystems.ProceduralGeneration.SpawnPrevention;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.Library.Mathematics;
using SE2Core;
using WormholeDrive.Rules;

namespace WormholeDrive.Game;

/// <summary>
/// Has the game spawn no asteroids and no encounters in the block of wormhole lanes. It spawns them round anything that moves,
/// anywhere in space: out in the old lanes it did, round the TeleportTest's ship. The server keeps the area in the save, so it is
/// added only once to a world there; a player's game spawns its own asteroids from the same seed and is told too, every game.
/// </summary>
internal static class LaneSpawns
{
    private const double Margin = 20_000; // m past the block's own room that nothing spawns in either

    public static BoundingBoxD Area
    {
        get
        {
            BoundingBoxD block = TransitLanes.Block;
            return new BoundingBoxD(block.Min - new Vector3D(Margin), block.Max + new Vector3D(Margin));
        }
    }

    /// <param name="server">The world's own copy, which keeps it in the save.</param>
    public static void Prevent(Session session, bool server)
    {
        BoundingBoxD area = Area;
        var components = session.SessionComponents?.Components;
        if (components?.OfType<ProceduralGeneratorSessionComponent>().FirstOrDefault() is not { } generator)
        {
            if (server)
                Log.Write("This world spawns no asteroids by itself (no procedural generator): the wormhole lanes need no spawn-free area.");
            return;
        }
        if (server && components.OfType<ProceduralGenerationDataSessionComponent>().FirstOrDefault() is { } data
            && data.SpawnPreventionAreas.Any(a => a is SpawnPreventionAreaBox && a.Bounds.Min.Equals(area.Min) && a.Bounds.Max.Equals(area.Max)))
            return;
        generator.RegisterSpawnPreventionShape(new SpawnPreventionAreaBox(area));
        if (server)
            Log.Write($"The game spawns no asteroids or encounters where the wormhole lanes are any more (added once to this world: {area.Min / 1000:0} to {area.Max / 1000:0} km).");
    }
}
