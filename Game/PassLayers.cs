using System.Collections.Immutable;
using System.Reflection;
using HarmonyLib;
using Keen.VRage.Core.Game.Definitions;
using Keen.VRage.Library.Collections.Readers;
using Keen.VRage.Library.Definitions;
using Keen.VRage.Library.Utils;

namespace WormholeDrive.Game;

/// <summary>
/// The game sorts everything that can be bumped into by layers (ships, rock, people...) and has a table of which layers touch. It
/// uses 16 of the 31 there can be; some of the rest are made ours as a world's physics starts. Whoever is put into one of them
/// touches those who are in the same one, and nothing else there is.
/// </summary>
internal static class PassLayers
{
    private const string Name = "WormholePassage";
    private const int Ours = 8, Most = 31; // (the game itself allows no more: HavokLayersValidation)
    private static readonly Lock Once = new();

    /// <summary>The list and the table can only be read from outside.</summary>
    private static readonly MethodInfo? SetLayers = AccessTools.PropertySetter(typeof(EntityLayerConfiguration), nameof(EntityLayerConfiguration.Layers)),
        SetTable = AccessTools.PropertySetter(typeof(EntityLayerConfiguration), nameof(EntityLayerConfiguration.LayerPairInteraction));

    public static bool Possible => SetLayers != null && SetTable != null;

    /// <summary>Just before a world's physics reads the table. (The two worlds of a game that is its own server share one: once is enough.)</summary>
    public static void Add(EntityLayerConfiguration configuration)
    {
        lock (Once)
        {
            ImmutableArray<StringId> theirs = configuration.Layers;
            if (!Possible || theirs.Any(IsOurs))
                return;
            ImmutableArray<StringId> all = theirs.AddRange(Enumerable.Range(1, Math.Clamp(Most - theirs.Length, 0, Ours)).Select(i => StringId.Get(Name + i)));
            var table = configuration.LayerPairInteraction.ToDictionary(p => p.Key, p => p.Value);
            foreach (StringId one in all.Where(IsOurs))
                foreach (StringId other in all.Where(other => other != one))
                    table[new EntityLayerPair { LayerA = one, LayerB = other }] = LayerInteractionType.None;
            SetTable!.Invoke(configuration, [(DictionaryReader<EntityLayerPair, LayerInteractionType>)table]);
            SetLayers!.Invoke(configuration, [all]);
        }
    }

    /// <summary>The layer for a party that goes through an opening: one that no other is in, so that two in the same opening don't touch either.</summary>
    /// <param name="taken">Those that others are in now. (When all are, two parties share one, and could only touch each other.)</param>
    public static StringId Of(long opening, IEnumerable<StringId> taken)
    {
        ImmutableArray<StringId> ours = [.. Configuration.Layers.Where(IsOurs)];
        // Without ours (a game build that has moved what they need) the game's own for limp bodies does: it passes ships, rock,
        // people and floating things, only not trees.
        return ours.Length > 0 ? ours.Except(taken).Append(ours[(int)((ulong)opening % (ulong)ours.Length)]).First() : StringId.Get("Ragdolls");
    }

    /// <summary>The layers that other parties may be in.</summary>
    public static IEnumerable<StringId> Others(StringId own) => Configuration.Layers.Where(l => IsOurs(l) && l != own);

    /// <summary>The game's own list, as this world has it.</summary>
    public static EntityLayerConfiguration Configuration => Singleton<DefinitionManager>.Instance.GetConfiguration<EntityLayerConfiguration>();

    private static bool IsOurs(StringId layer) => layer.ToString().StartsWith(Name, StringComparison.Ordinal);
}
