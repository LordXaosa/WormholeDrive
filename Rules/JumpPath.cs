using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>The straight line a wormhole spans: from its entrance, along one direction, for a distance in metres.</summary>
public readonly struct JumpPath
{
    public Vector3D Entrance { get; }
    public Vector3D Direction { get; }
    public double Distance { get; }

    public Vector3D Exit => Entrance + Direction * Distance;

    public JumpPath(Vector3D entrance, Vector3D direction, double distance)
    {
        double length = direction.Length();
        if (!(length > 1e-9))
            throw new ArgumentException("A jump needs a direction.", nameof(direction));
        if (!(distance > 0) || double.IsInfinity(distance))
            throw new ArgumentOutOfRangeException(nameof(distance));
        Entrance = entrance;
        Direction = direction / length;
        Distance = distance;
    }

    public static JumpPath Between(Vector3D from, Vector3D to) => new(from, to - from, (to - from).Length());

    /// <summary>The point <paramref name="metres"/> along the path, held inside its two ends.</summary>
    public Vector3D At(double metres) => Entrance + Direction * Math.Clamp(metres, 0, Distance);

    /// <summary>How close the path comes to a point, and how far along it that happens.</summary>
    public double ClosestApproach(Vector3D point, out double along)
    {
        along = Math.Clamp(Vector3D.Dot(point - Entrance, Direction), 0, Distance);
        return (point - At(along)).Length();
    }
}
