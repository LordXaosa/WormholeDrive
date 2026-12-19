using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>
/// The space a ship keeps to itself in the tunnel: a smooth skin drawn close round its blocks, like a shield. How far the
/// hull reaches from its middle, in a fixed set of directions all round, the dents between them rounded off, and a little room.
/// Light: a few hundred numbers whatever the ship, worked out once as it goes in.
/// </summary>
public sealed class Bubble
{
    private const int Count = 256;
    private static readonly Vector3D[] Directions = Around();
    private static readonly int[][] Near = Neighbours();
    private readonly double[] _reach;

    /// <summary>The farthest it reaches from the middle of the ship.</summary>
    public double Farthest { get; }

    private Bubble(double[] reach) => (_reach, Farthest) = (reach, reach.Max());

    /// <param name="boxes">The middle of each block and half its longest diagonal, from the middle of the ship. The axes are the tunnel's: z the way of travel.</param>
    /// <param name="room">Kept free round it, in metres, on top of a tenth of its size.</param>
    public static Bubble Round(IEnumerable<(Vector3D At, double Half)> boxes, double room = 4)
    {
        var reach = new double[Count];
        foreach ((Vector3D at, double half) in boxes)
        {
            double far = at.Length();
            if (far < half + 1e-6)
            {
                for (int i = 0; i < Count; i++)
                    reach[i] = Math.Max(reach[i], Vector3D.Dot(Directions[i], at) + half);
                continue;
            }
            // A block is a ball: a direction that meets it reaches to its far side.
            Vector3D way = at / far;
            double cosEdge = Math.Sqrt(Math.Max(0, 1 - half * half / (far * far)));
            for (int i = 0; i < Count; i++)
            {
                double cos = Vector3D.Dot(Directions[i], way);
                // (Or passes it by less than the gap between two directions: no block may slip through the net.)
                if (cos > cosEdge - Spread)
                    reach[i] = Math.Max(reach[i], cos >= cosEdge ? far * cos + Math.Sqrt(Math.Max(0, half * half - far * far * (1 - cos * cos))) : far);
            }
        }
        double size = Math.Max(reach.Max(), 0.5);
        // A skin stretched over the hull: no direction far below those beside it.
        for (int pass = 0; pass < 3; pass++)
            reach = reach.Select((r, i) => Math.Max(r, 0.82 * Near[i].Max(n => reach[n]))).ToArray();
        return new Bubble(reach.Select(r => r + room + 0.1 * size).ToArray());
    }

    /// <summary>How far it reaches this way.</summary>
    public double Reach(Vector3D way)
    {
        double length = way.Length();
        if (length < 1e-9)
            return Farthest;
        // Blended from the nearest directions, so it is smooth.
        double sum = 0, weight = 0;
        for (int i = 0; i < Count; i++)
        {
            double cos = Vector3D.Dot(Directions[i], way) / length;
            if (cos < Blend)
                continue;
            double w = (cos - Blend) * (cos - Blend);
            (sum, weight) = (sum + w * _reach[i], weight + w);
        }
        return weight > 0 ? sum / weight : Farthest;
    }

    /// <summary>Whether two touch, the other's middle this far from this one's.</summary>
    public bool Touches(Bubble other, Vector3D apart)
    {
        double distance = apart.Length();
        if (distance > Farthest + other.Farthest)
            return false;
        if (distance < Reach(apart))
            return true;
        for (int i = 0; i < Count; i++)
        {
            Vector3D mine = Directions[i] * _reach[i] - apart;
            if (mine.Length() < other.Reach(mine))
                return true;
            Vector3D theirs = Directions[i] * other._reach[i] + apart;
            if (theirs.Length() < Reach(theirs))
                return true;
        }
        return false;
    }

    /// <summary>How far behind this one the other must stay, straight behind it, so that they never touch.</summary>
    public double GapTo(Bubble behind)
    {
        double most = Farthest + behind.Farthest, step = most / 60, gap = most;
        while (gap - step > 0 && !Touches(behind, new Vector3D(0, 0, -(gap - step))))
            gap -= step;
        return gap;
    }

    private const double Spread = 0.012, Blend = 0.955;

    private static Vector3D[] Around()
    {
        var all = new Vector3D[Count];
        double golden = Math.PI * (3 - Math.Sqrt(5));
        for (int i = 0; i < Count; i++)
        {
            double z = 1 - 2 * (i + 0.5) / Count, r = Math.Sqrt(1 - z * z);
            all[i] = new Vector3D(Math.Cos(golden * i) * r, Math.Sin(golden * i) * r, z);
        }
        return all;
    }

    private static int[][] Neighbours() => Directions.Select(d => Enumerable.Range(0, Count).Where(j => Vector3D.Dot(d, Directions[j]) is > 0.96 and < 0.999999).ToArray()).ToArray();
}
