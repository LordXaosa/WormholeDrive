using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>
/// Whether something on a ship that goes through an opening (an engine's flame, a fire, a puff of smoke) has gone in with it and is
/// out of sight for one who looks: it is behind the opening, in the room the shroud hides there, and they don't look at it through
/// the opening. What the shroud does for the hull (WormholePixel.hlsl, GoneIn and the shroud), for a single point.
/// </summary>
public static class GoneIn
{
    /// <param name="eye">From the middle of the opening.</param>
    /// <param name="at">Where the thing is, likewise.</param>
    /// <param name="way">From the opening to where the ship is hidden.</param>
    /// <param name="deep">How deep the hidden room is, in radii: as deep as what goes through reaches (Wake.PackRoom).</param>
    /// <param name="wide">How wide it is, in radii.</param>
    /// <param name="aboard">The eye belongs to the ship going through: once past the opening it is in the tunnel, and sees all of it.</param>
    /// <param name="slack">How far, in metres, it may be out again before it counts as out: given for one that is hidden already, so that
    /// a ship that wavers right at the opening, or a look that grazes its edge, doesn't make it come and go.</param>
    /// <returns>True: there the tunnel is, and the thing isn't. False: it is still out, outside the room, or seen through the opening.</returns>
    public static bool Hidden(Vector3D eye, Vector3D at, Vector3D way, double radius, double deep, double wide, bool aboard, double slack = 0)
    {
        double along = Vector3D.Dot(at, way);
        if (along <= -slack || along >= deep * radius || (at - way * along).Length() >= wide * radius)
            return false;
        // (Just in front of the opening, as far as the slack goes, it is taken to be just behind it.)
        Vector3D thing = along > 0 ? at : at + way * (1e-3 - along);
        return !Behind.SeenThrough(eye, thing, way, radius - slack, aboard);
    }
}
