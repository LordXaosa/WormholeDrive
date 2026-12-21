using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>
/// Whoever stands or floats aboard is a body of their own. The game's walking holds on to the speed of the floor they stood on
/// for a moment, so when a ship is set down somewhere else they can be flung through a wall. This tells a step from a throw,
/// and says how fast the floor goes where someone stands on it.
/// </summary>
public static class Footing
{
    /// <summary>For this long after the ship was moved nobody gets anywhere by themselves.</summary>
    public const double Shaken = 0.5;
    private const double Unsteady = 2.5;
    private const double Standing = 3, Running = 13, Flying = 45; // m/s against the ship

    /// <summary>The fastest anyone moves about by themselves: hardly at all just after a move, then at a run, then (on a jetpack) as they like.</summary>
    private static double Fastest(double since) => since < Shaken ? Standing : since < Unsteady ? Running : Flying;

    /// <param name="was">Where they were, seen from the ship, one step ago.</param>
    /// <param name="since">How long ago the ship was moved, in seconds.</param>
    /// <param name="shipSpeed">How fast the ship itself flies, m/s: the person and the ship may be read on different sides of a
    /// physics step, which looks like a step of the ship's whole flight. Allowed for, so that isn't taken for a throw.</param>
    public static bool Thrown(Vector3D was, Vector3D now, double seconds, double since, double shipSpeed = 0)
    {
        double step = Math.Clamp(seconds, 1 / 60.0, 0.25);
        return (now - was).Length() > (Fastest(since) + Math.Max(0, shipSpeed)) * step + 0.03;
    }

    /// <summary>The furthest someone walks or runs across a deck in a step of this long, in metres, whenever it is.</summary>
    public static double WalkStep(double seconds) => Running * Math.Clamp(seconds, 1 / 60.0, 0.25) + 0.03;

    /// <summary>
    /// For this long after a move, in seconds, the game's walking may still go by the floor as it was before (the speed the ship had
    /// in the lane, the way it went): on the bench, with the game's own character controller, that slide lasts 4 steps.
    /// </summary>
    public const double FirstSteps = 0.1;

    /// <summary>The furthest someone gets across a deck by themselves in a step of this long, <paramref name="since"/> seconds after a move.</summary>
    public static double OwnStep(double seconds, double since) => Fastest(since) * Math.Clamp(seconds, 1 / 60.0, 0.25) + 0.03;

    /// <summary>A put-back this small is written in place; only a bigger one is a teleport (which makes the player's game start over).</summary>
    public const double NudgeMetres = 2.5;
    /// <summary>After someone on foot is teleported, they are left alone this long, unless they are further out than <see cref="NudgeMetres"/>.</summary>
    public const double Settle = 0.75;

    /// <summary>Whether a speed against the ship is one nobody has aboard by their own doing.</summary>
    public static bool Flung(Vector3 against, double since) => against.Length() > Fastest(since);

    /// <summary>How fast a ship's floor goes at a point, in m/s: the speed of its centre of mass, and its turning round that.</summary>
    /// <param name="speed">The speed of its centre of mass (the game's own speed of a ship is that one).</param>
    /// <param name="turning">How it turns: an axis as long as the turn in radians a second.</param>
    /// <param name="centre">Where its centre of mass is.</param>
    public static Vector3D FloorSpeed(Vector3D speed, Vector3D turning, Vector3D centre, Vector3D at) => speed + Vector3D.Cross(turning, at - centre);

    /// <summary>
    /// The push that keeps someone going with the floor where they are, as their ship is given a new speed and turning: what the
    /// floor's own speed there changes by, and the pull towards the middle of the turn that a point of the floor gets over the next
    /// step and someone loose wouldn't. Whatever else they do by themselves (a walk, a jump) they keep.
    /// </summary>
    /// <param name="was">How fast the floor went there until now.</param>
    /// <param name="speed">The new speed of the ship's centre of mass.</param>
    /// <param name="turning">Its new turning.</param>
    /// <param name="centre">Where its centre of mass is.</param>
    /// <param name="at">Where they are (their own centre of mass).</param>
    /// <param name="seconds">One step of the world.</param>
    public static Vector3D Carry(Vector3D was, Vector3D speed, Vector3D turning, Vector3D centre, Vector3D at, double seconds) =>
        FloorSpeed(speed, turning, centre, at) + Vector3D.Cross(turning, Vector3D.Cross(turning, at - centre)) * seconds - was;
}
