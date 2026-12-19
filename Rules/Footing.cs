using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>
/// Whoever stands or floats aboard is a body of their own. The game's walking holds on to the speed of the floor they stood on
/// for a moment, so when a ship is set down somewhere else they can be flung through a wall. This tells a step from a throw.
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

    /// <summary>A put-back this small is written in place; only a bigger one is a teleport (which makes the player's game start over).</summary>
    public const double NudgeMetres = 2.5;
    /// <summary>After someone on foot is teleported, they are left alone this long, unless they are further out than <see cref="NudgeMetres"/>.</summary>
    public const double Settle = 0.75;

    /// <summary>Whether a speed against the ship is one nobody has aboard by their own doing.</summary>
    public static bool Flung(Vector3 against, double since) => against.Length() > Fastest(since);
}
