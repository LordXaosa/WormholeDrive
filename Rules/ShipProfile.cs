using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>
/// The outline of a ship (with everything docked to it) seen along its direction of flight: how wide a hole it needs,
/// and how far it reaches ahead of and behind its middle.
/// </summary>
public readonly struct ShipProfile
{
    /// <summary>The middle of the outline, half way between nose and tail.</summary>
    public Vector3D Centre { get; private init; }
    public Vector3D Forward { get; private init; }
    /// <summary>The widest distance across the outline.</summary>
    public double Width { get; private init; }
    public double HalfLength { get; private init; }

    public Vector3D Nose => Centre + Forward * HalfLength;

    /// <summary>Measures the outline from the corners of the boxes that make up the ship.</summary>
    public static ShipProfile Measure(Vector3D forward, IEnumerable<Vector3D> corners)
    {
        forward = Vector3D.Normalize(forward);
        Vector3D side = Vector3D.Normalize(Vector3D.Cross(forward, Math.Abs(forward.Y) < 0.9 ? new Vector3D(0, 1, 0) : new Vector3D(1, 0, 0)));
        Vector3D up = Vector3D.Cross(side, forward);

        // Relative to the first corner: world positions are far too large to keep centimetres in squared terms.
        Vector3D origin = default;
        var outline = new List<(double X, double Y)>();
        double near = double.MaxValue, far = double.MinValue;
        double minX = double.MaxValue, maxX = double.MinValue, minY = double.MaxValue, maxY = double.MinValue;
        foreach (Vector3D corner in corners)
        {
            if (outline.Count == 0)
                origin = corner;
            Vector3D local = corner - origin;
            double x = Vector3D.Dot(local, side), y = Vector3D.Dot(local, up), z = Vector3D.Dot(local, forward);
            outline.Add((x, y));
            near = Math.Min(near, z); far = Math.Max(far, z);
            minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
            minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
        }
        if (outline.Count == 0)
            throw new ArgumentException("A ship needs at least one box.", nameof(corners));

        // Twice the farthest reach from the middle: the circle every part of the ship fits in.
        double midX = (minX + maxX) / 2, midY = (minY + maxY) / 2, reach = 0;
        foreach ((double x, double y) in outline)
            reach = Math.Max(reach, Math.Sqrt((x - midX) * (x - midX) + (y - midY) * (y - midY)));

        return new ShipProfile
        {
            Centre = origin + side * midX + up * midY + forward * ((near + far) / 2),
            Forward = forward,
            Width = reach * 2,
            HalfLength = (far - near) / 2,
        };
    }
}
