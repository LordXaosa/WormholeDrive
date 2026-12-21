namespace WormholeDrive.Rules;

/// <summary>
/// The wave a wormhole sends out as it collapses, as WormholeField.hlsli draws it (ShockFront, SHOCK_SPAN): how far out its front
/// is, in the mouth's radii, at a stage past 2. Whoever it reaches feels it go by (ScreenEffects.Hit).
/// </summary>
public static class ShockWave
{
    /// <summary>Its life, in stage: 3.2 s after a 10 s closing.</summary>
    public const double Span = 0.32;

    /// <summary>The furthest its front gets, in radii.</summary>
    public const double Furthest = 0.25 + 6.3;

    /// <summary>Its front, in radii from the middle, or null while there is none (before the mouth is gone, or once it has died away).</summary>
    public static double? Front(double stage)
    {
        if (stage <= 2 || stage > 2 + Span)
            return null;
        double k = (stage - 2) / Span;
        return 0.25 + 6.3 * (1 - Math.Pow(1 - k, 2.2));
    }

    /// <summary>
    /// Whether the front went past someone this far from the middle (in radii) between two stages, and how hard it hits them then:
    /// 1 just outside the ring, fading to 0.2 where it dies away. Null if it didn't go past.
    /// </summary>
    public static double? Hits(double before, double now, double distance)
    {
        if (Front(now) is not { } front || distance > front || distance < 0)
            return null;
        if ((Front(before) ?? 0) >= distance)
            return null;
        return 1 - 0.8 * Math.Clamp((distance - 1) / (Furthest - 1), 0, 1);
    }
}
