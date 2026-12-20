using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>
/// What can be seen of a solid thing near an opening. Everything is measured from the middle of the opening, in metres; a thing is
/// a box (its middle and its three half edges) or a ball it fits in.
/// </summary>
public static class Sight
{
    /// <summary>
    /// Whether some of a thing stands behind an opening as seen from the eye, where the opening covers it: past its plane, on the
    /// other side from the eye, and within the view through it. Errs on the side of yes.
    /// </summary>
    /// <param name="eye">Where the view is.</param>
    /// <param name="axis">The opening's axis, either way.</param>
    /// <param name="radius">How far out from its middle the opening covers all there is, with room for its torn edge.</param>
    /// <param name="thing">The middle of the thing.</param>
    /// <param name="reach">The radius of a ball it fits in.</param>
    public static bool Behind(Vector3D eye, Vector3D axis, double radius, Vector3D thing, double reach)
    {
        Vector3D n = Vector3D.Normalize(axis);
        double e = Vector3D.Dot(eye, n), t = Vector3D.Dot(thing, n);
        if (Math.Abs(e) < 1e-6)
            return false; // seen exactly edge on: nothing is seen through it
        if (t * Math.Sign(e) >= reach)
            return false; // all of it on the eye's side
        Vector3D toThing = thing - eye;
        double far = toThing.Length(), toMiddle = eye.Length();
        if (far <= reach || toMiddle <= radius)
            return true;  // the eye is in it, or so close to the opening that it is all there is to see
        // The opening fits in a ball round its middle: the view through it is no wider than that ball seen from the eye.
        double between = Math.Acos(Math.Clamp(Vector3D.Dot(-eye, toThing) / (toMiddle * far), -1, 1));
        return between <= Math.Asin(radius / toMiddle) + Math.Asin(Math.Min(1, reach / far));
    }

    /// <summary>How far a box reaches along a way: its nearest and furthest point.</summary>
    public static (double Low, double High) Along(Vector3D middle, Vector3D halfX, Vector3D halfY, Vector3D halfZ, Vector3D way)
    {
        Vector3D w = Vector3D.Normalize(way);
        double at = Vector3D.Dot(middle, w), spread = Math.Abs(Vector3D.Dot(halfX, w)) + Math.Abs(Vector3D.Dot(halfY, w)) + Math.Abs(Vector3D.Dot(halfZ, w));
        return (at - spread, at + spread);
    }

    /// <summary>
    /// Whether any of a box that is outside an opening, before its plane, can be seen through the hole from an eye behind it, in
    /// the tunnel. What isn't before the plane is never seen from there, but in the tunnel itself or behind its walls.
    /// </summary>
    /// <param name="eye">Where the view is: on the tunnel's side, which <paramref name="way"/> points to.</param>
    /// <param name="way">From the opening into the tunnel.</param>
    /// <param name="hole">How far out from the middle the tunnel's end is open.</param>
    public static bool ThroughTheHole(Vector3D eye, Vector3D way, double hole, Vector3D middle, Vector3D halfX, Vector3D halfY, Vector3D halfZ)
    {
        Vector3D w = Vector3D.Normalize(way);
        double e = Vector3D.Dot(eye, w);
        if (e <= 1e-6)
            return true; // not in the tunnel at all: then anything may be seen
        Span<Vector3D> corners = stackalloc Vector3D[8];
        for (int i = 0; i < 8; i++)
            corners[i] = middle + ((i & 1) == 0 ? -halfX : halfX) + ((i & 2) == 0 ? -halfY : halfY) + ((i & 4) == 0 ? -halfZ : halfZ);
        // The part before the plane: its corners there, and where its edges cross the plane. Seen from the eye, each lies where the
        // line to it crosses the plane, and what is seen of the part is the outline round those.
        Vector3D across = Vector3D.Normalize(Vector3D.Cross(w, Math.Abs(w.Y) < 0.9 ? new Vector3D(0, 1, 0) : new Vector3D(1, 0, 0))), up = Vector3D.Cross(w, across);
        var seen = new List<(double U, double V)>(20);
        void See(Vector3D p)
        {
            double d = Math.Min(0, Vector3D.Dot(p, w));
            Vector3D on = eye + (p - eye) * (e / (e - d));
            seen.Add((Vector3D.Dot(on, across), Vector3D.Dot(on, up)));
        }
        for (int i = 0; i < 8; i++)
        {
            double di = Vector3D.Dot(corners[i], w);
            if (di <= 0)
                See(corners[i]);
            for (int bit = 1; bit < 8; bit <<= 1)
            {
                int j = i | bit;
                if (j == i)
                    continue;
                double dj = Vector3D.Dot(corners[j], w);
                if (di < 0 != dj < 0)
                    See(corners[i] + (corners[j] - corners[i]) * (di / (di - dj)));
            }
        }
        return seen.Count > 0 && Meets(Outline(seen), hole);
    }

    /// <summary>The convex outline round some points on a plane, counter-clockwise.</summary>
    private static List<(double U, double V)> Outline(List<(double U, double V)> points)
    {
        points.Sort((a, b) => a.U != b.U ? a.U.CompareTo(b.U) : a.V.CompareTo(b.V));
        var hull = new List<(double U, double V)>(points.Count + 1);
        static double Turn((double U, double V) o, (double U, double V) a, (double U, double V) b) => (a.U - o.U) * (b.V - o.V) - (a.V - o.V) * (b.U - o.U);
        for (int pass = 0; pass < 2; pass++)
        {
            int start = hull.Count;
            for (int k = 0; k < points.Count; k++)
            {
                (double U, double V) p = points[pass == 0 ? k : points.Count - 1 - k];
                while (hull.Count >= start + 2 && Turn(hull[^2], hull[^1], p) <= 0)
                    hull.RemoveAt(hull.Count - 1);
                hull.Add(p);
            }
            hull.RemoveAt(hull.Count - 1);
        }
        return hull.Count > 0 ? hull : [points[0]];
    }

    /// <summary>Whether a convex outline and the round hole about the middle of the plane overlap.</summary>
    private static bool Meets(List<(double U, double V)> outline, double hole)
    {
        bool inside = outline.Count >= 3;
        for (int k = 0; k < outline.Count; k++)
        {
            (double U, double V) a = outline[k], b = outline[(k + 1) % outline.Count];
            double du = b.U - a.U, dv = b.V - a.V, length = du * du + dv * dv;
            double t = length > 1e-12 ? Math.Clamp(-(a.U * du + a.V * dv) / length, 0, 1) : 0;
            double cu = a.U + du * t, cv = a.V + dv * t;
            if (cu * cu + cv * cv < hole * hole)
                return true; // an edge, or a corner, is in the hole
            inside &= du * -a.V - dv * -a.U >= 0; // (the middle of the hole on the inner side of every edge)
        }
        return inside;
    }
}
