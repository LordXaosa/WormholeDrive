using System.Reflection;
using HarmonyLib;
using Keen.VRage.Core;
using Keen.VRage.DCS.Components;
using Keen.VRage.Game.Client.Render;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Library.Utils;
using Keen.VRage.Render.Contracts;
using Keen.VRage.Voxels.Client.Components;
using SE2Core;

namespace WormholeDrive.Game.Client;

/// <summary>
/// What is left out of the picture on this player's screen, and only there: the game goes on with all of it, and so does everyone
/// else's. Whatever wants something hidden asks for it again every frame; once a frame, whatever nobody asks for any more is shown
/// again. So two that hide the same thing never show it while the other still wants it gone.
/// </summary>
internal sealed class Unseen : IDisposable
{
    // An asteroid or a planet is drawn as hundreds of pieces that come and go as the view moves, all of them hung on a few roots, one
    // to every 1000 m, and once more, coarsely, for the light that bounces off it. A root that is off hides all that hangs on it or
    // ever will. (A planet's trees and bushes hang on the same roots.)
    private static readonly PropertyInfo? Fine = AccessTools.Property(typeof(VoxelRenderComponent), "Clipmap"), Coarse = AccessTools.Property(typeof(VoxelRenderComponent), "LowResClipmap");
    private static readonly FieldInfo? Holder = Fine == null ? null : AccessTools.Field(Fine.PropertyType, "RootEntityProvider");
    private static readonly FieldInfo? Kept = Holder == null ? null : Typed(AccessTools.Field(Holder.FieldType, "_rootEntities"), typeof(Dictionary<Vector3I, RootEntity>));
    // A planet's sea has a root of its own.
    private static readonly FieldInfo? Sea = Typed(AccessTools.Field(typeof(WaterPlanetRenderComponent), "_rootEntity"), typeof(RootEntity));
    private static bool _toldRock, _toldSea, _toldFailed;

    /// <summary>A field found by its name, only while it is still of the type it is read as: else nothing would be found in it, and that taken for hidden.</summary>
    private static FieldInfo? Typed(FieldInfo? field, Type type) => field?.FieldType == type ? field : null;

    private readonly HashSet<Entity> _asked = new();
    /// <summary>What was asked for and couldn't all go, as of the last <see cref="Settle"/>: it may still be partly in the picture.</summary>
    private readonly HashSet<Entity> _refused = new();
    /// <summary>What is hidden now, and the roots that were switched off for it.</summary>
    private readonly Dictionary<Entity, Dictionary<RenderId, RootEntity>> _hidden = new();

    /// <summary>To be left out of the picture this frame.</summary>
    public void Hide(Entity e) => _asked.Add(e);

    /// <summary>Whether it is out of the picture now (as of the last <see cref="Settle"/>).</summary>
    public bool Hides(Entity e) => _hidden.ContainsKey(e) && !_refused.Contains(e);

    /// <summary>Whether something has asked for it to go this frame already: it goes at the end of the frame.</summary>
    public bool Asked(Entity e) => _asked.Contains(e);

    /// <summary>How many things are out of the picture now.</summary>
    public int Count => _hidden.Count;

    /// <summary>What is wholly out of the picture now, as of the last <see cref="Settle"/>: all that burns on it goes too (PassingEffects).</summary>
    public IReadOnlySet<Entity> Out { get; private set; } = new HashSet<Entity>();

    /// <summary>Whether this game lets it be left out of the picture at all: some kinds of things it keeps where a plugin can't reach.</summary>
    public static bool CanHide(Entity e)
    {
        if (e.TryGet<VoxelRenderComponent>() != null || e.TryGet<VoxelPlanetRenderComponent>() != null || e.TryGet<DynamicVoxelRenderComponent>() != null)
        {
            if (Kept == null && !_toldRock)
            {
                _toldRock = true;
                Log.Write("View: this game keeps its asteroids' and planets' picture another way: they can't be left out of the picture round a wormhole.");
            }
            if (e.TryGet<WaterPlanetRenderComponent>() != null && Sea == null && !_toldSea)
            {
                _toldSea = true;
                Log.Write("View: this game keeps its planets' seas another way: a planet with a sea can't be left out of the picture round a wormhole.");
            }
            return Kept != null && (Sea != null || e.TryGet<WaterPlanetRenderComponent>() == null);
        }
        return true;
    }

    /// <summary>Once a frame, after everything has asked: shows what nobody hides any more, and hides what is new.</summary>
    public void Settle()
    {
        foreach ((Entity e, Dictionary<RenderId, RootEntity> roots) in _hidden.Where(h => !_asked.Contains(h.Key)).ToList())
        {
            _hidden.Remove(e);
            Guarded(() =>
            {
                if (e.Gone())
                    return;
                // Only roots that are still there: the rest went with their pieces, and the renderer doesn't know them any more.
                HashSet<RenderId> now = Roots(e).Select(r => r.Id).ToHashSet();
                foreach ((RenderId id, RootEntity root) in roots)
                    if (now.Contains(id))
                        root.Activate();
            });
        }
        _refused.Clear();
        foreach (Entity e in _asked)
        {
            if (e.Gone())
                continue;
            if (!_hidden.TryGetValue(e, out Dictionary<RenderId, RootEntity>? off))
                _hidden[e] = off = new Dictionary<RenderId, RootEntity>(); // (kept even if it fails half way: what did go comes back)
            // (Asked again every frame: an asteroid's pieces come and go, and each new root has to go off as it comes. What this game
            // keeps where it can't be reached is refused, whoever asked: finding none of its roots is not having hidden it.)
            if (!CanHide(e) || !Guarded(() =>
                {
                    foreach (RootEntity root in Roots(e))
                        if (off.TryAdd(root.Id, root))
                            root.Deactivate();
                }))
                _refused.Add(e);
        }
        _asked.Clear();
        Out = _hidden.Keys.Where(e => !_refused.Contains(e)).ToHashSet();
    }

    public void Dispose()
    {
        _asked.Clear();
        Settle();
    }

    /// <summary>Does one thing's part; where the game won't have it, it is left as it is, and that is said once.</summary>
    private static bool Guarded(Action work)
    {
        try
        {
            work();
            return true;
        }
        catch (Exception ex)
        {
            if (!_toldFailed)
                Log.Write($"View: something round a wormhole couldn't be left out of the picture, or put back in it: {ex.Message}");
            _toldFailed = true;
            return false;
        }
    }

    /// <summary>Every root that what it is hangs on: an asteroid's or a planet's many, a ship's or a person's own.</summary>
    private static List<RootEntity> Roots(Entity e)
    {
        var all = new List<RootEntity>();
        foreach (Component part in e.Components)
        {
            if (part is VoxelRenderComponent drawn)
            {
                if (Kept != null)
                    foreach (PropertyInfo? map in new[] { Fine, Coarse }) // (the same one twice where there is no coarse one)
                        if (map?.GetValue(drawn) is { } clipmap && Kept.GetValue(Holder!.GetValue(clipmap)) is Dictionary<Vector3I, RootEntity> roots)
                            lock (roots) // the game adds to it from other threads, and locks it just so
                                all.AddRange(roots.Values.Where(r => r.IsValid));
            }
            else if (part is WaterPlanetRenderComponent sea)
            {
                if (Sea?.GetValue(sea) is RootEntity { IsValid: true } root)
                    all.Add(root);
            }
            else if (part is RootEntityRenderComponent { RenderRootEntity: { IsValid: true } own })
                all.Add(own);
        }
        return all;
    }
}
