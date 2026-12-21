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
        k = k * k * (3 - 2 * k); // eased in and out: no edge where it starts, no knee at the horizon
        return Math.Clamp(most, 0, 0.95) * k * Math.Clamp(open, 0, 1);
    }

    /// <summary>The same as how many stops darker the eye is set.</summary>
    public static double Stops(double share) => share <= 0 ? 0 : -Math.Log2(1 - Math.Clamp(share, 0, 0.95));
}
