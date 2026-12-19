using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>How the test escorts fly: keeping a place by a ship, and threading an opening. Speeds only; the server makes them so.</summary>
public static class Formation
{
    private const double Harder = 25; // m/s², as a ship might

    /// <summary>The speed to go to a place that itself moves at <paramref name="with"/>.</summary>
    public static Vector3D Keep(Vector3D off, Vector3D with)
    {
        double far = off.Length();
        return far < 0.05 ? with : with + off * Math.Min(1.0, (far > 150 ? 90 : 35) / far);
    }

    /// <summary>The speed to go in by: first level with the middle of the opening, then straight through.</summary>
    /// <param name="from">Where its middle is, from the opening's.</param>
    /// <param name="halfLength">Half its own length.</param>
    public static Vector3D Thread(Vector3D from, Vector3D axis, double halfLength, double speed)
    {
        double depth = Vector3D.Dot(from, axis);
        Vector3D aside = from - axis * depth;
        double off = aside.Length(), room = -depth - halfLength - 8; // metres left before its nose is at the opening
        double lined = 1 - Math.Clamp((off - 2) / 25, 0, 1);
        double ahead = speed * Math.Max(lined, room > 60 ? 0.6 : 0);
        if (lined < 0.5 && room < 5)
            ahead = Math.Min(ahead, Math.Max(-10, room)); // too near to swing in: back off a little
        return axis * ahead + (off > 0.05 ? aside * -Math.Min(1.2, 40 / off) : Vector3D.Zero);
    }

    /// <summary>The speed of a ship's origin so that its middle goes at <paramref name="middle"/> while it turns.</summary>
    /// <param name="origin">Where the origin is, from the middle.</param>
    public static Vector3D AtOrigin(Vector3D middle, Vector3 turning, Vector3D origin) => middle + Vector3D.Cross((Vector3D)turning, origin);

    /// <summary>From one speed towards another, no harder than a ship can.</summary>
    public static Vector3D Towards(Vector3D now, Vector3D wanted, double seconds)
    {
        Vector3D change = wanted - now;
        double most = Harder * seconds, length = change.Length();
        return length <= most ? wanted : now + change * (most / length);
    }
}
