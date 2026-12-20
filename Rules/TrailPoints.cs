using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>
/// Where a ship's trails hang: on the four blocks furthest out at its back, one for each corner as seen from behind. Chosen
/// once and kept, for as the ship leans in the tunnel what is furthest back changes from one moment to the next.
/// </summary>
public static class TrailPoints
{
    /// <summary>How much being far back counts against being far out to a corner.</summary>
    private const double Back = 1.5;

    /// <param name="blocks">Every block's box, in the ship's own directions.</param>
    /// <param name="ahead">The way it travels, likewise.</param>
    /// <returns>For each corner the block and the middle of its rear face. Fewer only where there are fewer blocks.</returns>
    public static IReadOnlyList<(int Block, Vector3D At)> Pick(IReadOnlyList<BoundingBox> blocks, Vector3D ahead)
    {
        if (blocks.Count == 0)
            return [];
        ahead = Straight(ahead);
        Vector3D across = Vector3D.Normalize(Vector3D.Cross(ahead, Math.Abs(ahead.Y) < 0.9 ? new Vector3D(0, 1, 0) : new Vector3D(1, 0, 0)));
        Vector3D up = Vector3D.Cross(across, ahead);
        var seen = blocks.Select(b =>
        {
            Vector3D middle = (Vector3D)(b.Min + b.Max) / 2, half = (Vector3D)(b.Max - b.Min) / 2;
            double reach = Reach(half, ahead);
            return (Middle: middle, Reach: reach, X: Vector3D.Dot(middle, across), Y: Vector3D.Dot(middle, up), Behind: reach - Vector3D.Dot(middle, ahead));
        }).ToArray();
        (double low, double high) x = (seen.Min(s => s.X), seen.Max(s => s.X)), y = (seen.Min(s => s.Y), seen.Max(s => s.Y)), z = (seen.Min(s => s.Behind), seen.Max(s => s.Behind));
        static double Share(double at, (double Low, double High) range) => range.High - range.Low < 1e-6 ? 0 : (at - range.Low) / (range.High - range.Low) * 2 - 1;

        var picked = new List<(int, Vector3D)>();
        var taken = new HashSet<int>();
        foreach ((int side, int top) in new[] { (-1, 1), (1, 1), (-1, -1), (1, -1) })
        {
            int best = -1;
            double most = double.NegativeInfinity;
            for (int i = 0; i < seen.Length; i++)
            {
                if (taken.Contains(i))
                    continue;
                double score = side * Share(seen[i].X, x) + top * Share(seen[i].Y, y) + Back * Share(seen[i].Behind, z);
                if (score > most + 1e-9)
                    (best, most) = (i, score);
            }
            if (best < 0)
                break;
            taken.Add(best);
            picked.Add((best, seen[best].Middle - ahead * seen[best].Reach));
        }
        return picked;
    }

    /// <summary>The ship's own axis nearest to the way it goes, where there is one: it leans a little as it flies, its corners don't.</summary>
    private static Vector3D Straight(Vector3D way)
    {
        way = Vector3D.Normalize(way);
        foreach (Vector3D axis in new[] { new Vector3D(1, 0, 0), new Vector3D(0, 1, 0), new Vector3D(0, 0, 1) })
            if (Math.Abs(Vector3D.Dot(way, axis)) > 0.8)
                return axis * Math.Sign(Vector3D.Dot(way, axis));
        return way;
    }

    private static double Reach(Vector3D half, Vector3D way) => Math.Abs(half.X * way.X) + Math.Abs(half.Y * way.Y) + Math.Abs(half.Z * way.Z);
}
