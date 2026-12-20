using System.Reflection;
using HarmonyLib;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Library.Utils;
using Keen.VRage.Render.Contracts;
using Keen.VRage.Voxels.Client.Components;
using Keen.VRage.Voxels.Components;
using SE2Core;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Client;

/// <summary>
/// Rock behind an opening. A ship that has gone in is still flown through the space behind the opening, and through whatever stands
/// there. For those aboard an asteroid is left out of the picture as soon as the opening is all they see: whole, for nothing but the
/// tunnel is seen from then on, and on their screen only. For everyone else it stays, and the opening shows its tunnel from where
/// the rock begins (<see cref="RockProbe"/>).
/// </summary>
internal sealed class Rocks(Session session) : IDisposable
{
    // An asteroid is drawn as hundreds of pieces that come and go as the view moves, all of them hung on a few roots, one to every
    // 1000 m, and once more, coarsely, for the light that bounces off it. A root that is off hides all that hangs on it or ever will.
    private static readonly PropertyInfo? Fine = AccessTools.Property(typeof(VoxelRenderComponent), "Clipmap"), Coarse = AccessTools.Property(typeof(VoxelRenderComponent), "LowResClipmap");
    private static readonly FieldInfo? Holder = Fine == null ? null : AccessTools.Field(Fine.PropertyType, "RootEntityProvider");
    private static readonly FieldInfo? Kept = Holder == null ? null : AccessTools.Field(Holder.FieldType, "_rootEntities");
    private static bool _told;
    private static long _through = long.MinValue;

    /// <summary>Called every frame the player's own ship goes through an opening that has rock behind it, or they are in the tunnel there.</summary>
    public static void GoThrough() => _through = Environment.TickCount64 + 500;

    /// <summary>
    /// The view from outside a ship looks for rock inside the ship and behind it, and jumps into the seat when it finds any. Going
    /// through rock it is not to look.
    /// </summary>
    public static bool Through => Environment.TickCount64 <= _through;

    private readonly Dictionary<RenderId, (Entity Rock, RootEntity Root)> _hidden = new();
    private readonly HashSet<Entity> _toHide = new();
    private (long Mouth, double At, List<Entity> Rocks) _reaching = (-1, double.NegativeInfinity, []);

    /// <summary>Called every frame this player sees nothing but this opening, or the tunnel behind it, and their ship isn't in its lane.</summary>
    /// <param name="way">From the opening into the tunnel.</param>
    public void Hide(long mouth, Vector3D opening, Vector3D way, double radius, double now)
    {
        if (_reaching.Mouth != mouth || now - _reaching.At > 0.5)
            _reaching = (mouth, now, session.GetEntitiesOfType<VoxelRenderComponent>().Where(e => !e.Gone() && Reaches(e, opening, way, radius)).ToList());
        _toHide.UnionWith(_reaching.Rocks);
    }

    /// <summary>Once a frame, after every mouth: shows and hides what has changed.</summary>
    public void Settle()
    {
        foreach ((RenderId id, (Entity rock, RootEntity root)) in _hidden.Where(h => !_toHide.Contains(h.Value.Rock)).ToList())
        {
            _hidden.Remove(id);
            if (Roots(rock).Any(r => r.Id.Equals(id))) // (else it went with its asteroid: the renderer doesn't know it any more)
                root.Activate();
        }
        foreach (Entity rock in _toHide)
            foreach (RootEntity root in Roots(rock))
                if (_hidden.TryAdd(root.Id, (rock, root)))
                    root.Deactivate();
        _toHide.Clear();
    }

    public void Dispose()
    {
        _toHide.Clear();
        Settle();
    }

    /// <summary>Whether it reaches into the tunnel as far in as anyone aboard can see there. (The game's own test: in doubt it says yes.)</summary>
    private static bool Reaches(Entity e, Vector3D opening, Vector3D way, double radius)
    {
        if (e.TryGet<VoxelPlanetComponent>() != null || e.TryGet<VoxelStorageComponentBase>() is not { Storage: { } storage } rock)
            return false; // (no opening stands in a planet's gravity)
        double wide = 1.5 * radius, far = Doorway.Deep(radius) + 800; // the tunnel's box; a long ship's bow, and what is seen from there
        WorldTransform corner = rock.ComputeCenteredTransform();
        Vector3D size = (Vector3D)storage.Size * rock.VoxelSize, middle = WorldTransform.Transform(size / 2, in corner) - opening;
        if ((middle - way * Math.Clamp(Vector3D.Dot(middle, way), 0, far)).Length() > 2 * wide + size.Length() / 2)
            return false;
        for (double at = wide; at < far + wide; at += 2 * wide)
        {
            Vector3D spot = WorldTransform.TransformInv(opening + way * at, corner);
            if (rock.Intersect(new BoundingBoxI(Vector3D.FloorToInt((spot - new Vector3D(wide)) / rock.VoxelSize), Vector3D.CeilToInt((spot + new Vector3D(wide)) / rock.VoxelSize))) != ContainmentType.Disjoint)
                return true;
        }
        return false;
    }

    private static List<RootEntity> Roots(Entity rock)
    {
        var all = new List<RootEntity>();
        if (Kept == null && !_told)
        {
            _told = true;
            Log.Write("This game keeps its asteroids' picture another way: rock behind a wormhole is seen by those who fly through it.");
        }
        if (Kept == null || rock.Gone() || rock.TryGet<VoxelRenderComponent>() is not { } drawn)
            return all;
        foreach (PropertyInfo? map in new[] { Fine, Coarse }) // (the same one twice where there is no coarse one)
            if (map?.GetValue(drawn) is { } clipmap && Kept.GetValue(Holder!.GetValue(clipmap)) is Dictionary<Vector3I, RootEntity> roots)
                lock (roots) // the game adds to it from other threads, and locks it just so
                    all.AddRange(roots.Values.Where(r => r.IsValid));
        return all;
    }
}
