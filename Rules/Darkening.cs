namespace WormholeDrive.Rules;

/// <summary>
/// Near a wormhole the world darkens, as if its light were drawn into it: not at all from so many radii out (<c>DarkenFrom</c>),
/// deepest at its horizon (<c>DarkenMost</c>, a share of the light gone), by where the player is, not where the camera is. Only as
/// much as the mouth stands open; the wormhole itself keeps its light (ScreenTone).
/// </summary>
public static class Darkening
{
    /// <summary>The share of the light gone (0..most) this far from the opening's horizon, in metres.</summary>
    /// <param name="open">How far the mouth stands open, 0..1.</param>
    public static double Share(double fromHorizon, double radius, double fromRadii, double most, double open)
    {
        double begins = Math.Max(1, fromRadii * Math.Max(1, radius));
        double k = Math.Clamp(1 - Math.Max(0, fromHorizon) / begins, 0, 1);
        k = k * k * k * (k * (6 * k - 15) + 10); // eased in and out, softly: no edge where it starts, no knee at the horizon
        return Math.Clamp(most, 0, 0.95) * k * Math.Clamp(open, 0, 1);
    }

    /// <summary>
    /// How the darkening on screen follows what it should be (<paramref name="target"/>, in stops): eased, never a jump nor a sudden
    /// stop, like a spring that just doesn't overshoot, settling in about <paramref name="seconds"/>. <paramref name="speed"/> is
    /// carried from one frame to the next.
    /// </summary>
    public static double Ease(double now, double target, ref double speed, double dt, double seconds = 1.2)
    {
        double w = 2 / Math.Max(0.05, seconds), x = w * Math.Max(0, dt);
        double fall = 1 / (1 + x + 0.48 * x * x + 0.235 * x * x * x); // (the closed form of a critically damped spring, held stable)
        double gap = now - target, carried = (speed + w * gap) * dt;
        speed = (speed - w * carried) * fall;
        double next = target + (gap + carried) * fall;
        if (gap != 0 && (target - now > 0) == (next > target))
        {
            // (Never past it: there, and still.)
            speed = 0;
            return target;
        }
        return next;
    }

    /// <summary>The same as how many stops darker the eye is set.</summary>
    public static double Stops(double share) => share <= 0 ? 0 : -Math.Log2(1 - Math.Clamp(share, 0, 0.95));
}
