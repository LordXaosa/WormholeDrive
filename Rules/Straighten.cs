using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>
/// How a ship that went in at an angle (a knock on the way in) is righted in the tunnel: the side of it that points most nearly the
/// way it travels comes to point exactly that way, and its own up comes to be up. Which side that is has nothing to do with how its
/// grid was first laid down: a cockpit may look along any of the grid's sides.
/// </summary>
public static class Straighten
{
    private static readonly Vector3[] Sides = [Vector3.Forward, Vector3.Backward, Vector3.Left, Vector3.Right, Vector3.Up, Vector3.Down];

    /// <summary>How the ship is to be turned.</summary>
    /// <param name="entered">How its grid was turned as it went in.</param>
    /// <param name="way">The tunnel: its forward is the way of travel.</param>
    /// <param name="up">The ship's own up, as its pilot sits, in the grid's directions; null if it has no seat.</param>
    public static Quaternion Target(Quaternion entered, Quaternion way, Vector3? up)
    {
        Quaternion back = Quaternion.Inverse(entered);
        Vector3 travel = Vector3.Transform(Vector3.Transform(Vector3.Forward, way), back), level = Vector3.Transform(Vector3.Transform(Vector3.Up, way), back);
        Vector3 ahead = Sides.MaxBy(s => Vector3.Dot(s, travel));
        Vector3 top = Best(ahead, up is { } u && u.IsValid() && MathF.Abs(Vector3.Dot(Vector3.Normalize(u), ahead)) < 0.7f ? u : level);
        return Quaternion.Normalize(way * Quaternion.Inverse(Quaternion.CreateFromForwardUp(ahead, top)));
    }

    private static Vector3 Best(Vector3 ahead, Vector3 wanted) => Sides.Where(s => MathF.Abs(Vector3.Dot(s, ahead)) < 0.5f).MaxBy(s => Vector3.Dot(s, wanted));

    /// <summary>The turn from how it went in to how it ends up.</summary>
    public static Quaternion Turn(Quaternion entered, Quaternion target) => Quaternion.Normalize(target * Quaternion.Inverse(entered));
}
