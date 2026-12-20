using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Mathematics;
using SE2Core;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Client;

/// <summary>
/// Everything solid on the tunnel's side of an opening, left out of the picture while the player's eyes are in the tunnel out in the
/// world: going in, from crossing the entrance until the lane; coming out, from being put back until past the exit. Nothing of it
/// could be seen then but behind the tunnel's walls, and there the game's haze would lie over it, and over the mask that has to keep
/// it out of the picture: the tunnel looked washed out. With all of it gone the tunnel needs no mask on its own side
/// (WormholePixel.hlsl). Whatever goes through the opening stays, and so does whatever reaches out of it where it can be seen
/// through the tunnel's open end; for as long as such a thing stands there, the tunnel keeps its mask as it always had it.
/// </summary>
internal sealed class FarSide(Solids solids, Unseen unseen)
{
    /// <summary>One time the player's eyes are in the tunnel at a mouth, for the log.</summary>
    private sealed class Passage
    {
        public readonly Dictionary<SolidKind, HashSet<Entity>> Hidden = new();
        public readonly Dictionary<string, int> Kept = new();
        public int Frames, Masked;
        public bool Seen { get; set; }
    }

    private readonly Dictionary<long, Passage> _passages = new();
    /// <summary>What was asked to go this frame: only if all of it went is anything clear.</summary>
    private readonly List<Entity> _asked = new();
    private bool _clear = true, _wasClear, _toldRefused;

    /// <summary>
    /// Whether everything solid on the tunnel's side is out of the picture, as of the last <see cref="Settle"/>, so that only what is
    /// seen out of the tunnel's open end has to be masked. (The tunnel is drawn before this frame's is known, and told again after.)
    /// </summary>
    public bool AllClear => _wasClear;

    /// <summary>Called every frame the player's eyes are in the tunnel at this mouth, out in the world.</summary>
    /// <param name="way">From the opening into the tunnel: where the eyes are.</param>
    /// <param name="hole">How far out from its middle the tunnel's end is open.</param>
    /// <param name="goesThrough">Whether a thing goes through the opening, or sits in what does: it stays in the picture.</param>
    public void Hide(long mouth, Vector3D opening, Vector3D way, double hole, Vector3D eye, Func<Solid, bool> goesThrough, double now)
    {
        IReadOnlyList<Solid> all = solids.All(now);
        if (!_passages.TryGetValue(mouth, out Passage? passage))
            _passages[mouth] = passage = new Passage();
        passage.Seen = true;
        passage.Frames++;
        bool clear = true;
        // What travels with those that go through: whatever is inside one of them, a person or something loose in a hangar.
        List<Solid> going = all.Where(s => s.Kind is SolidKind.Ship or SolidKind.Station && goesThrough(s)).ToList();
        foreach (Solid s in all)
        {
            if (goesThrough(s) || going.Any(g => Inside(g, s.Middle)))
                continue;
            (double low, double high) = Sight.Along(s.Middle - opening, s.HalfX, s.HalfY, s.HalfZ, way);
            if (high <= 0)
                continue; // all of it outside: seen through the open end, as it is
            // (What is going already, for the rock's rules or because it only stands by, goes whole: it is no more behind the walls.)
            bool already = unseen.Asked(s.Entity);
            bool shows = !already && low <= 0 && Sight.ThroughTheHole(eye - opening, way, hole, s.Middle - opening, s.HalfX, s.HalfY, s.HalfZ);
            if (already || !shows && Unseen.CanHide(s.Entity))
            {
                unseen.Hide(s.Entity);
                _asked.Add(s.Entity);
                if (!passage.Hidden.TryGetValue(s.Kind, out HashSet<Entity>? kind))
                    passage.Hidden[s.Kind] = kind = new HashSet<Entity>();
                kind.Add(s.Entity);
                continue;
            }
            clear = false;
            string why = $"{Name(s)}{(shows ? ", which is seen out of the tunnel's end" : ", which this game doesn't let be hidden")}";
            passage.Kept[why] = passage.Kept.GetValueOrDefault(why) + 1;
        }
        if (!solids.Complete)
        {
            clear = false;
            passage.Kept["something this game wouldn't let be counted"] = passage.Kept.GetValueOrDefault("something this game wouldn't let be counted") + 1;
        }
        _clear &= clear;
        if (!clear)
            passage.Masked++;
    }

    /// <summary>Once a frame, after every mouth and after <see cref="Unseen.Settle"/>: what is clear now, and the log of each passage that is over.</summary>
    public void Settle()
    {
        // (Something that was asked to go but is still in the picture: the game wouldn't let it. Then the mask stays, as before.)
        bool refused = _asked.Any(e => !e.Gone() && !unseen.Hides(e));
        if (refused && !_toldRefused)
        {
            _toldRefused = true;
            Log.Write("View: something on a tunnel's far side couldn't be left out of the picture: the tunnel keeps its mask there, as before.");
        }
        _wasClear = _clear && !refused && _passages.Values.Any(p => p.Seen);
        _clear = true;
        _asked.Clear();
        foreach ((long id, Passage passage) in _passages.Where(p => !p.Value.Seen).ToList())
        {
            _passages.Remove(id);
            string hidden = passage.Hidden.Count == 0 ? "nothing solid stood on its far side" :
                "left out of the picture on its far side: " + string.Join(", ", passage.Hidden.OrderBy(h => h.Key).Select(h => $"{h.Value.Count} {Plural(h.Key, h.Value.Count)}"));
            string mask = passage.Masked == 0 ? "the tunnel's own side needed no mask, so no haze"
                : $"the tunnel kept its mask, as before, {100.0 * passage.Masked / Math.Max(1, passage.Frames):0}% of the time, for {string.Join("; ", passage.Kept.OrderByDescending(k => k.Value).Take(4).Select(k => k.Key))}";
            Log.Write($"View: in the tunnel at wormhole {id}, out in the world: {hidden}; {mask}.");
        }
        foreach (Passage passage in _passages.Values)
            passage.Seen = false;
    }

    private static bool Inside(Solid ship, Vector3D spot)
    {
        Vector3D d = spot - ship.Middle;
        bool Within(Vector3D half) => half.LengthSquared() > 1e-9 && Math.Abs(Vector3D.Dot(d, half)) <= half.LengthSquared() + 2 * half.Length();
        return Within(ship.HalfX) && Within(ship.HalfY) && Within(ship.HalfZ);
    }

    private static string Name(Solid s) => s.Kind switch
    {
        SolidKind.Rock => "an asteroid",
        SolidKind.Planet => "a planet",
        SolidKind.Station => s.Entity.TryGet<CubeGridComponent>() is { } grid ? $"the station {Display(grid)}" : "a station",
        SolidKind.Ship => s.Entity.TryGet<CubeGridComponent>() is { } ship ? $"the ship {Display(ship)}" : "a ship",
        SolidKind.Person => "someone",
        _ => "something",
    };

    private static string Display(CubeGridComponent grid)
    {
        try
        {
            return $"\"{grid.DisplayName.EvaluateText()}\"";
        }
        catch (Exception)
        {
            return "(no name)";
        }
    }

    private static string Plural(SolidKind kind, int count) => (kind, count == 1) switch
    {
        (SolidKind.Rock, true) => "asteroid", (SolidKind.Rock, false) => "asteroids",
        (SolidKind.Planet, true) => "planet", (SolidKind.Planet, false) => "planets",
        (SolidKind.Station, true) => "station grid", (SolidKind.Station, false) => "station grids",
        (SolidKind.Ship, true) => "ship grid", (SolidKind.Ship, false) => "ship grids",
        (SolidKind.Person, true) => "person", (SolidKind.Person, false) => "people",
        (_, true) => "other thing", _ => "other things",
    };
}
