using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>Who looks at something that stands behind an opening, and whether they look at it through the opening.</summary>
public static class Behind
{
    /// <param name="eye">From the middle of the opening.</param>
    /// <param name="thing">Likewise; it stands on the far side.</param>
    /// <param name="way">From the opening to its far side.</param>
    /// <param name="aboard">The eye belongs to the ship going through: once past the opening it is in the tunnel, not behind it.</param>
    /// <returns>True: there the tunnel is, and the thing isn't. False: it is seen past the edge, or from behind as well.</returns>
    public static bool SeenThrough(Vector3D eye, Vector3D thing, Vector3D way, double radius, bool aboard)
    {
        double from = Vector3D.Dot(eye, way), to = Vector3D.Dot(thing, way);
        if (from >= 0)
            return aboard;
        if (to <= 0)
            return false;
        Vector3D crossing = eye + (thing - eye) * (-from / (to - from));
        return crossing.Length() < radius;
    }
}
