using Keen.Game2.Simulation.WorldObjects.Characters;
using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Accessors;
using Keen.VRage.DCS.Components;
using Keen.VRage.Game.Client.Render;
using Keen.VRage.Library.Mathematics;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Client;

/// <summary>
/// Tells the ship that goes through an opening from whoever else is about on its far side. From outside only the ship is
/// hidden there; those who look in through the opening see only the ship, and nothing of who merely stands behind it: they
/// aren't in there.
/// </summary>
internal sealed class WhoPasses(Session session) : IDisposable
{
    private const double Deepest = 8, Widest = 1.2; // radii, as the shroud's box (FieldMesh.Shroud)

    /// <summary>All that was met at each mouth since the passing began, and whether it only stands behind it.</summary>
    private readonly Dictionary<long, Dictionary<Entity, bool>> _met = new();
    private readonly HashSet<Entity> _hidden = new(), _toHide = new();
    /// <summary>The way it was looked at, at each mouth: it goes in from the front or from behind, and what stands beyond is another each time.</summary>
    private readonly Dictionary<long, Vector3D> _ways = new();

    private readonly HashSet<DEntity> _flownThrough = new();

    /// <summary>Who merely stands behind the opening that the player's own ship goes through: it flies right through them, and the view from outside it is not to stop at them.</summary>
    public static IReadOnlySet<DEntity> FlownThrough { get; private set; } = new HashSet<DEntity>();

    /// <summary>The player's own ship and all that is joined to it, and the player: never taken for someone who only stands about.
    /// What of it has gone in is the shroud's to hide, bit by bit; it is never gone as a whole.</summary>
    public IReadOnlySet<Entity> Own { get; set; } = new HashSet<Entity>();

    /// <summary>How far into the mouth last asked about the player's own ship reaches, stern and bow, in metres; null if it isn't near. For the log.</summary>
    public (double Stern, double Bow)? OwnReach { get; private set; }

    /// <param name="way">From the opening to where the ship is hidden.</param>
    /// <param name="enters">It goes in here. (At an exit the ship itself is suddenly there, behind the opening.)</param>
    /// <returns>How deep and how wide the hidden room has to be, in radii; nothing of it while nobody is in there.</returns>
    public (double Deep, double Wide) Room(long mouth, Vector3D centre, Vector3D way, double radius, bool enters, Vector3D eye, bool aboard)
    {
        bool begins = !_met.TryGetValue(mouth, out Dictionary<Entity, bool>? met) || _ways.TryGetValue(mouth, out Vector3D was) && Vector3D.Dot(was, way) < 0;
        _ways[mouth] = way;
        if (begins)
            _met[mouth] = met = new Dictionary<Entity, bool>();
        double deep = 0, wide = 0;
        OwnReach = null;
        foreach (Entity e in session.GetEntitiesOfType<CubeGridComponent>().Concat(session.GetEntitiesOfType<CharacterComponent>()))
        {
            if (e.Gone() || !e.Data.TryGet<WorldTransform>(out WorldTransform at) || (at.Position - centre).LengthSquared() > 144 * radius * radius + 1e6)
                continue;
            (double low, double high, double side, Vector3D middle) = Span(e, at, centre, way);
            bool own = Own.Contains(e);
            if (own)
            {
                met![e] = false;
                OwnReach = OwnReach is { } r ? (Math.Min(r.Stern, low), Math.Max(r.Bow, high)) : (low, high);
            }
            if (!met!.TryGetValue(e, out bool stands))
                met[e] = stands = low > 0 && (begins || enters);
            if (stands)
            {
                if (aboard)
                    _flownThrough.Add(e.DEntity);
                if (Behind.SeenThrough(eye - centre, middle - centre, way, radius, aboard))
                    _toHide.Add(e);
                continue;
            }
            if (high <= 0.5 || side >= 1.6 * radius)
                continue;
            // All of it is in there: nobody outside sees it at all, from either side, but through the opening. (While part of it is
            // still, or already, out, the shroud hides the rest.)
            if (!aboard && !own && low > 0 && high < Deepest * radius && !Behind.SeenThrough(eye - centre, middle - centre, way, 1.2 * radius + (high - low) / 2, false))
                _toHide.Add(e);
            (deep, wide) = (Math.Max(deep, high / radius), Math.Max(wide, side / radius));
        }
        return (Math.Min(Deepest, deep + (deep > 0 ? 0.06 : 0)), Math.Min(Widest, wide + 0.04));
    }

    /// <summary>Those whose whole picture is off on this screen now, as of the last <see cref="Settle"/>.</summary>
    public IReadOnlySet<Entity> Hidden => _hidden;

    /// <summary>Who goes through a mouth, or is on the way to it: all that was met there but what merely stands behind it. After <see cref="Room"/> for it.</summary>
    public IEnumerable<Entity> Passers(long mouth) => _met.TryGetValue(mouth, out Dictionary<Entity, bool>? met) ? met.Where(m => !m.Value && !m.Key.Gone()).Select(m => m.Key) : [];

    /// <summary>Once a frame, after every mouth: shows and hides what has changed, and forgets mouths nobody passes any more.</summary>
    public void Settle(Func<long, bool> passing)
    {
        foreach (long id in _met.Keys.Where(id => !passing(id)).ToList())
        {
            _met.Remove(id);
            _ways.Remove(id);
        }
        if (_flownThrough.Count + FlownThrough.Count > 0)
            FlownThrough = _flownThrough.ToHashSet();
        _flownThrough.Clear();
        foreach (Entity e in _hidden.Where(e => !_toHide.Contains(e)).ToList())
        {
            _hidden.Remove(e);
            Show(e, true);
        }
        foreach (Entity e in _toHide)
            if (_hidden.Add(e))
                Show(e, false);
        _toHide.Clear();
    }

    /// <summary>The whole picture of a ship or a person, on this screen only: it goes on being there.</summary>
    private static void Show(Entity e, bool seen)
    {
        if (e.Gone())
            return;
        foreach (Component part in e.Components)
            if (part is RootEntityRenderComponent { RenderRootEntity: { IsValid: true } root })
                if (seen)
                    root.Activate();
                else
                    root.Deactivate();
    }

    public void Dispose()
    {
        _toHide.Clear();
        Settle(_ => false);
    }

    private static (double Low, double High, double Side, Vector3D Middle) Span(Entity e, in WorldTransform at, Vector3D centre, Vector3D way)
    {
        BoundingBox box = e.Data.TryGet<BoundingBoxData>(out var data) && data.BoundingBox.IsValid ? data.BoundingBox : BoundingBox.CreateFromHalfExtent(Vector3.Zero, 1f);
        Span<Vector3> corners = stackalloc Vector3[8];
        box.GetCorners(corners);
        double low = double.MaxValue, high = double.MinValue, side = 0;
        foreach (Vector3 corner in corners)
        {
            Vector3D from = at.Position + Vector3D.Transform((Vector3D)corner, at.Orientation) - centre;
            double along = Vector3D.Dot(from, way);
            (low, high, side) = (Math.Min(low, along), Math.Max(high, along), Math.Max(side, (from - way * along).Length()));
        }
        return (low, high, side, at.Position + Vector3D.Transform((Vector3D)box.Center, at.Orientation));
    }
}
