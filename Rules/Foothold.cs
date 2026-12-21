using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>What is done with someone aboard after a step of the world.</summary>
public enum Footfall
{
    /// <summary>Where they are is right.</summary>
    Stay,
    /// <summary>Put back in place, written as it is, so the player's game corrects smoothly.</summary>
    Nudge,
    /// <summary>Put back from metres away, marked as a teleport (which makes the player's game start over).</summary>
    Teleport,
}

/// <summary>
/// Keeps one person who stands or walks aboard in their place on the ship, seen from the ship itself, through a move and the
/// seconds after it. A move takes everyone aboard exactly along with the ship, but in the step after it the game's walking
/// still goes by the floor as it was before (the way it went, the way it faced): they slide across the deck, or are set a little
/// ahead; and while a ship flies fast someone standing may creep a little over the deck by themselves. So for a few seconds after
/// a move whoever stands still is put back exactly where they stood, and whoever walks keeps only what their own legs did.
/// Whoever is in the air or flies is not held: only a throw is undone, as ever, and so for everyone once the seconds are over.
/// The slide is over within a few steps of the move: anyone who has to be put back step after step after that is being moved
/// by something else (their own legs, if the game didn't say they walk; a floor that isn't the one they are seen from) and is
/// let go, as after the seconds: held fast every step, their body would be snapped back each step while their legs walk (#86).
/// </summary>
public sealed class Foothold
{
    /// <summary>Nearer than this to their place, in metres, is in it.</summary>
    public const double Exact = 0.01;
    /// <summary>For this long after a move, in seconds, whoever stands is held in their place (as long as those just out are looked after).</summary>
    public const double Holding = 4;

    /// <summary>After this many put-backs one step after another (outside the first steps after the move) they are let go.</summary>
    public const int MostInARow = 3;

    private readonly double _movedAt;
    private Vector3D _place, _last;
    private double _teleportedAt = double.NegativeInfinity;
    private int _inARow;   // put back on as many steps one after another
    private bool _letGo;    // moved by something else step after step: no longer held

    /// <param name="place">Where they are as the ship is moved, seen from the ship.</param>
    /// <param name="movedAt">When the ship was moved.</param>
    public Foothold(Vector3D place, double movedAt)
    {
        _place = _last = place;
        _movedAt = movedAt;
    }

    /// <summary>Where they belong now, seen from the ship.</summary>
    public Vector3D Place => _place;

    /// <summary>Whether whoever stands is still held in their place: in the seconds after the move, unless they were let go.</summary>
    public bool Watching(double now) => !_letGo && now - _movedAt < Holding;

    /// <summary>After a step of the world: what to do with them, and where to (seen from the ship).</summary>
    /// <param name="spot">Where they are now, seen from the ship.</param>
    /// <param name="seconds">How long the step was.</param>
    /// <param name="footed">They stood on their feet as the ship was moved, and still do: only then are they held.</param>
    /// <param name="walking">They walk or run by themselves.</param>
    /// <param name="shipSpeed">How fast the ship flies, in m/s (<see cref="Footing.Thrown"/>).</param>
    public (Footfall What, Vector3D To) Step(Vector3D spot, double now, double seconds, bool footed, bool walking, double shipSpeed = 0)
    {
        double since = now - _movedAt, off = (spot - _place).Length();
        if (now - _teleportedAt < Footing.Settle && off < Footing.NudgeMetres)
            return (Footfall.Stay, spot); // just teleported: their game is still taking it in, and correcting again would start it over
        if (footed && Watching(now))
        {
            if (walking)
            {
                // (Just after the move nobody walks faster than they get going from a standstill: the move took their own speed,
                // and what more they go in those steps is the slide, the game's walking going by the floor as it was.)
                if ((spot - _last).Length() <= (since < Footing.FirstSteps ? Footing.OwnStep(seconds, since) : Footing.WalkStep(seconds)))
                    return Stays(spot, walked: true);
                return Held(spot, now, since); // more than anyone walks in a step: the floor slipped away under them
            }
            if (off <= Exact)
                return Stays(spot, walked: false);
            return Held(spot, now, since);
        }
        if (Footing.Thrown(_last, spot, seconds, since, shipSpeed))
            return Back(spot, _last, now);
        _place = _last = spot;
        return (Footfall.Stay, spot);
    }

    private (Footfall, Vector3D) Stays(Vector3D spot, bool walked)
    {
        _inARow = 0;
        _last = spot;
        if (walked)
            _place = spot;
        return (Footfall.Stay, spot);
    }

    /// <summary>Put back into their place; or, when they would be put back yet again, step after step, let go where they are.</summary>
    private (Footfall, Vector3D) Held(Vector3D spot, double now, double since)
    {
        if (_inARow >= MostInARow && since >= Footing.FirstSteps)
        {
            _letGo = true;
            _inARow = 0;
            _place = _last = spot;
            return (Footfall.Stay, spot);
        }
        _inARow++;
        return Back(spot, _place, now);
    }

    private (Footfall, Vector3D) Back(Vector3D spot, Vector3D to, double now)
    {
        _last = _place = to;
        if ((spot - to).Length() < Footing.NudgeMetres)
            return (Footfall.Nudge, to);
        _teleportedAt = now;
        return (Footfall.Teleport, to);
    }
}
