using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>
/// Whether a station's shield stands between the viewer and a wormhole. The game doesn't sort what is see-through, it averages
/// it, and a wormhole counts for what it covers however far it is: so it would show through a shield in front of it as if the
/// shield weren't there. Behind one, it is told so and counts for its real distance, and the shield shows over it.
/// </summary>
public static class ShieldCover
{
    /// <param name="eye">Where the view is.</param>
    /// <param name="centre">The middle of the opening.</param>
    /// <param name="radius">How wide the opening is: part of it behind a shield is enough.</param>
    /// <param name="shields">Each shield's middle and radius.</param>
    public static bool InFront(Vector3D eye, Vector3D centre, double radius, IReadOnlyList<(Vector3D Centre, double Radius)> shields)
    {
        Vector3D toMouth = centre - eye;
        double far = toMouth.Length();
        if (far < 1e-6)
            return false;
        Vector3D way = toMouth / far;
        foreach ((Vector3D middle, double size) in shields)
        {
            bool eyeIn = (eye - middle).Length() < size, mouthIn = (centre - middle).Length() < size;
            if (eyeIn != mouthIn)
                return true;    // one inside the bubble and the other out: its wall is between them
            if (eyeIn)
                continue;       // both inside: nothing of it between
            Vector3D toShield = middle - eye;
            double along = Vector3D.Dot(toShield, way);
            if (along <= 0 || along - size >= far)
                continue;       // behind the viewer, or wholly beyond the opening
            double aside = Math.Sqrt(Math.Max(0, toShield.LengthSquared() - along * along));
            if (aside < size + radius * along / far)
                return true;    // it covers some of the opening, from here
        }
        return false;
    }
}
