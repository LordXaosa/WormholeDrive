using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>
/// The sky beyond a tunnel's exit, as the tunnel shows it before the ship is out. A sky is the same from everywhere, so the one the
/// ship will see once it is let out can be drawn in the exit long before: only turned the way the view will be turned then
/// (<see cref="Flying.Out"/>). WormholePixel.hlsl draws it with the turn worked out here, which the tunnel's material carries.
/// </summary>
public static class FarSky
{
    /// <summary>
    /// How the sky beyond the exit stands to the tunnel, in the tunnel's own directions (<see cref="Flying.Frame"/>): a line of sight
    /// that runs along some way in the tunnel finds, once the ship is out, the sky that lies along that way turned by this. Told in
    /// the tunnel's own directions, not the world's, so it needs nothing but the tunnel to be drawn by. No turn where the server
    /// turns nothing either (<see cref="Flying.Turns"/>).
    /// </summary>
    /// <param name="entered">The way of travel in the tunnel: the way the ship went in.</param>
    /// <param name="leaves">The way out of the exit.</param>
    public static Quaternion Turn(Vector3D entered, Vector3D leaves) =>
        Flying.Turns(entered, leaves) ? Quaternion.Normalize(Quaternion.Inverse(Flying.Frame(entered)) * Flying.Frame(leaves)) : Quaternion.Identity;

    /// <summary>
    /// The turn in three numbers, as the shader takes it: x, y and z, with w never below 0 (a turn and its negative are the same
    /// turn), so the shader works w out again.
    /// </summary>
    public static (float X, float Y, float Z) Packed(Quaternion turn)
    {
        Quaternion q = Quaternion.Normalize(turn);
        return q.W < 0 ? (-q.X, -q.Y, -q.Z) : (q.X, q.Y, q.Z);
    }
}
