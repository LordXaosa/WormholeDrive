using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>No two openings stand in each other: a ship could be taken in by the wrong one, or come out into another's mouth.</summary>
public static class Apart
{
    private const double Room = 1.15, Gap = 20;

    public static bool Clear(Vector3D centre, double radius, IEnumerable<(Vector3D Centre, double Radius)> others) =>
        others.All(o => (o.Centre - centre).Length() > (o.Radius + radius) * Room + Gap);

    /// <summary>The nearest clear spot from a place on along a way, within <paramref name="within"/> metres.</summary>
    public static Vector3D? Further(Vector3D centre, Vector3D way, double radius, IReadOnlyCollection<(Vector3D Centre, double Radius)> others, double within)
    {
        double step = Math.Max(20, radius / 2);
        for (double far = 0; far <= within; far += step)
            if (Clear(centre + way * far, radius, others))
                return centre + way * far;
        return null;
    }
}
