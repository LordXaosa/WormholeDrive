using Keen.VRage.Library.Mathematics;
using SE2Core;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Client;

/// <summary>
/// Whether anything solid stands behind an opening, in the view through it: only then is its mask drawn (WormholePixel.hlsl,
/// PASS_UNLIT), and then only behind the ship going through it. Over open sky there is nothing for the mask to keep out of the
/// picture, and the game's haze lies over the mask as over anything with a depth: the opening looked washed out. It comes and goes
/// over a few tenths of a second (<see cref="MaskFade"/>).
/// </summary>
internal sealed class Backdrop
{
    /// <summary>The opening covers all there is to see out to this far, in radii, with room for its torn edge.</summary>
    private const double Covers = 1.35;

    /// <summary>One mouth, and for the log what stood behind it while it was looked at.</summary>
    private sealed class Watched
    {
        public MaskFade Fade { get; } = new();
        public bool Begun { get; set; }
        public bool WasPassing { get; set; }
        public int Frames, Masked;
        public readonly HashSet<SolidKind> Behind = new();
        public int Mouths;
        public bool Shielded { get; set; }
        public bool Unsure { get; set; }
    }

    private readonly Dictionary<long, Watched> _mouths = new();

    /// <summary>Once a frame for each mouth seen from outside: whether its mask is drawn, and how much of it (<see cref="MaskFade.Level"/>).</summary>
    /// <param name="axis">The opening's axis.</param>
    /// <param name="counts">Whether a solid thing counts: it isn't out of the picture, nor going through the opening, where it is meant to be seen.</param>
    /// <param name="others">The other mouths, which have masks of their own that stand somewhere.</param>
    /// <param name="always">It has to be masked whatever stands behind it: a station's shield in front of it is drawn as a copy of what is behind it.</param>
    /// <param name="unsure">Not everything solid could be counted (<see cref="Solids.Complete"/>): nothing may be taken to be clear behind it.</param>
    public (bool On, int Level) Mask(long id, Vector3D eye, Vector3D centre, Vector3D axis, double radius, bool passing, IReadOnlyList<Solid> solids, Func<Solid, bool> counts,
        IEnumerable<(Vector3D Centre, double Radius)> others, bool always, bool unsure, double seconds)
    {
        if (!_mouths.TryGetValue(id, out Watched? watched))
            _mouths[id] = watched = new Watched();
        bool wanted = always || unsure;
        watched.Shielded |= always;
        watched.Unsure |= unsure;
        foreach (Solid s in solids)
            if (Sight.Behind(eye - centre, axis, Covers * radius, s.Middle - centre, s.Reach) && counts(s))
            {
                wanted = true;
                watched.Behind.Add(s.Kind);
            }
        foreach ((Vector3D at, double size) in others)
            if (Sight.Behind(eye - centre, axis, Covers * radius, at - centre, 1.5 * size))
            {
                wanted = true;
                watched.Mouths++;
            }
        if (!watched.Begun || always)
            watched.Fade.Set(wanted); // (just come into view: nothing to fade from; or behind a shield, which shows of it only what the mask has)
        else
            watched.Fade.Step(wanted, seconds);
        watched.Begun = true;
        watched.Frames++;
        watched.Masked += watched.Fade.On ? 1 : 0;
        if (watched.WasPassing && !passing)
            Tell(id, watched, "while a ship went through it");
        watched.WasPassing = passing;
        return (watched.Fade.On, watched.Fade.Level);
    }

    /// <summary>Once a frame: forgets mouths that are gone, or out of sight from outside, and says once how their masks went.</summary>
    public void Settle(Func<long, bool> seen)
    {
        foreach ((long id, Watched watched) in _mouths.Where(m => !seen(m.Key)).ToList())
        {
            _mouths.Remove(id);
            if (watched.Frames > 30)
                Tell(id, watched, "while it was seen from outside");
        }
    }

    private static void Tell(long id, Watched watched, string when)
    {
        IEnumerable<string> what = watched.Behind.OrderBy(k => k).Select(k => k.ToString().ToLowerInvariant())
            .Concat(watched.Mouths > 0 ? ["another wormhole"] : []).Concat(watched.Shielded ? ["a station's shield in front of it"] : [])
            .Concat(watched.Unsure ? ["something this game wouldn't let be counted"] : []);
        string behind = watched.Masked == 0 ? "nothing solid stood behind it, so it had no mask and no haze"
            : $"its mask was drawn {100.0 * watched.Masked / Math.Max(1, watched.Frames):0}% of the time, for {string.Join(", ", what)}";
        Log.Write($"View: wormhole {id}, {when}: {behind}.");
        (watched.Frames, watched.Masked, watched.Mouths, watched.Shielded, watched.Unsure) = (0, 0, 0, false, false);
        watched.Behind.Clear();
    }
}
