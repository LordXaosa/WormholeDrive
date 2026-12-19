using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>How something is moved out of the space a ship is coming through: sideways, away from the axis, and not towards the opening.</summary>
public static class Sidestep
{
    private const double Aside = 45, Harder = 90; // m/s, and how fast it gets there (m/s²): more than a ship's own thrusters

    /// <param name="from">Where its middle is, from the opening's.</param>
    /// <param name="way">From the opening to where the ship will stand.</param>
    /// <param name="size">Half its own length.</param>
    public static bool InTheWay(Vector3D from, Vector3D way, double radius, double length, double size)
    {
        double deep = Vector3D.Dot(from, way);
        return deep > 0 && deep - size < length && (from - way * deep).Length() - size < radius;
    }

    /// <summary>The change of speed to give it this moment.</summary>
    public static Vector3D Push(Vector3D from, Vector3D velocity, Vector3D way, double seconds)
    {
        Vector3D out1 = from - way * Vector3D.Dot(from, way);
        Vector3D aside = out1.Length() > 0.5 ? Vector3D.Normalize(out1) : Vector3D.Normalize(Vector3D.Cross(way, Math.Abs(way.Y) < 0.9 ? Vector3D.Up : Vector3D.Right));
        double most = Harder * seconds;
        return aside * Math.Clamp(Aside - Vector3D.Dot(velocity, aside), 0, most) + way * Math.Clamp(-Vector3D.Dot(velocity, way), 0, most);
    }
}
