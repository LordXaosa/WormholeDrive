using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>A planet as the jump rules see it: where it is and how far its gravity reaches.</summary>
public readonly record struct PlanetReach(string Name, Vector3D Centre, double GravityRadius);

/// <summary>
/// Decides whether a wormhole may exist: no part of it, its mouths included, may touch a planet's gravity.
/// The planet itself is always inside its own gravity, so "a planet in the way" is the same test.
/// </summary>
public static class PlanetBlockade
{
    /// <summary>The first planet along the path whose gravity the wormhole would touch, or null when it is clear.</summary>
    public static PlanetReach? FindBlocker(in JumpPath path, double mouthRadius, double margin, IEnumerable<PlanetReach> planets)
    {
        PlanetReach? first = null;
        double firstAlong = double.MaxValue;
        foreach (PlanetReach planet in planets)
        {
            double clearance = path.ClosestApproach(planet.Centre, out double along);
            if (clearance > planet.GravityRadius + mouthRadius + margin || along >= firstAlong)
                continue;
            first = planet;
            firstAlong = along;
        }
        return first;
    }
}
