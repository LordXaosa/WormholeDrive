using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Keen.VRage.Core;
using Keen.VRage.Game.Client.Effects.Components;

namespace WormholeDrive.Game.Client;

/// <summary>
/// Where on a ship or a person each lasting effect the game hangs on it is: an engine's flame, a damaged block's fire and smoke, a
/// jetpack's flame. The game hands that to its renderer as it starts one and keeps no copy it can be asked for, so a hook notes it
/// as it goes by (Hooks.AfterEffectStarted), on whichever thread starts it. An effect that is gone is forgotten by itself.
/// Short bursts (the sparks of a hit, a block's explosion) are left out: shown again, one would start over, and they are gone in a
/// moment anyway. So is what hangs on nothing (an explosion where a block was): it belongs to no ship.
/// </summary>
internal static class EffectPlaces
{
    /// <summary>Where one hangs, against what it hangs on (its owner: <see cref="ParticleEffectHandle.RootEntity"/>), and whether it
    /// keeps its own way up whichever way that is turned.</summary>
    public sealed record Place(RelativeTransform OnIt, bool Upright);

    private static readonly ConditionalWeakTable<ParticleEffectHandle, Place> Known = new();
    private static readonly FieldInfo? Unturned = AccessTools.Field(typeof(ParticleEffectHandle), "_ignoreRootOrientation");

    /// <summary>As the game starts an effect that hangs on something.</summary>
    /// <param name="onIt">Where on it, as the game hands that to its renderer.</param>
    public static void Note(ParticleEffectHandle effect, RelativeTransform onIt)
    {
        if (effect.RootEntity != null && effect.ResolvedDefinition.IsLooping)
            Known.AddOrUpdate(effect, new Place(onIt, Unturned?.GetValue(effect) is true));
    }

    /// <summary>All that are known and not yet gone. Read from one thread while others add to it, which it allows.</summary>
    public static IEnumerable<KeyValuePair<ParticleEffectHandle, Place>> All => Known;
}
