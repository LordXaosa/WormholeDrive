using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>
/// How a ship moves in the tunnel it shares with others: its place in the line, the way it comes up to it out of the mist
/// behind, how it runs on ahead as it leaves, and the sway and lean of flying all the while. The server moves the ship so, and
/// the players' games know it from the ship itself. Metres along the way of travel, from the middle of the lane.
/// </summary>
/// <param name="Home">Its place in the line.</param>
/// <param name="Behind">How far behind that it starts; 0 for a ship with nobody ahead.</param>
/// <param name="Seconds">How long its trip is.</param>
/// <param name="Wide">The tunnel's radius: how much room there is to sway in.</param>
/// <param name="Size">Half its length: a big ship moves more slowly.</param>
/// <param name="Seed">So that no two sway alike.</param>
public readonly record struct Course(double Home, double Behind, double Seconds, double Wide, double Size, int Seed)
{
    /// <summary>Beyond this the mist hides a ship (WormholePixel.hlsl, Veil): ships come from there, and go to there.</summary>
    public static double Mist(double radius) => Math.Max(350, 5 * radius);

    /// <summary>Never faster than this against the others, in m/s: with the cruise on top it stays under what the game allows a ship.</summary>
    private const double Fastest = 180;
    private const double Catching = 9, Steepest = 16 / 9.0; // the glide's top speed against its average
    /// <summary>A ship that leaves runs on ahead for this long, if there is anyone behind to see it go.</summary>
    public double Running => Math.Min(4, 0.5 * Seconds);

    /// <summary>How much faster than the tunnel it goes in, in m/s, and comes out. It is never set down at another speed than it
    /// has: whoever stands aboard would be thrown against a wall.</summary>
    public double SpeedIn { get; init; }
    public double SpeedOut { get; init; }
    private double Easing => Math.Min(1.5, 0.25 * Seconds);
    /// <summary>How far the change of speed as it leaves moves it towards the others.</summary>
    private double Slack => Math.Abs(SpeedOut) * Easing / 3;

    /// <summary>How long it takes to come up to its place.</summary>
    public double Gliding => Behind > 0 ? CatchingUp(Seconds) : 0;

    private static double CatchingUp(double seconds) => Math.Min(Catching, 0.8 * seconds);

    /// <summary>Where along the tunnel it is. <paramref name="free"/>: nobody is ahead of it any more, so it may run on as it leaves.</summary>
    public double Along(double t, bool free)
    {
        double u = Math.Clamp(t / CatchingUp(Seconds), 0, 1);                  // gathers speed, then closes up more and more gently
        double z = Home - Behind * (1 - u * u * (6 - 8 * u + 3 * u * u));
        double ease = Easing, begun = 1 - Math.Clamp(t / ease, 0, 1), ending = Math.Clamp((t - (Seconds - ease)) / ease, 0, 1);
        z += ease / 3 * (SpeedOut * ending * ending * ending - SpeedIn * begun * begun * begun);
        double away = free ? Math.Clamp((t - (Seconds - Running)) / Running, 0, 1) : 0;
        return z + Fastest * Running / 1.5 * away * away * (3 - 2 * away);
    }

    /// <summary>How far it has swayed, across and up, in metres.</summary>
    public (double Across, double Up) Sway(double t)
    {
        double k = Steady(t) * Math.Min(0.07 * Wide, 6), w = Pace;
        return (k * (0.7 * Math.Sin(w * t + Seed) + 0.3 * Math.Sin(1.7 * w * t + 2.1 * Seed)), 0.8 * k * (0.6 * Math.Sin(0.8 * w * t + 1.3 + Seed) + 0.4 * Math.Sin(1.9 * w * t + 0.7 * Seed)));
    }

    /// <summary>How it leans: radians round its length (roll), its nose up (pitch) and aside (yaw), as if it flew that sway.</summary>
    public (double Roll, double Pitch, double Yaw) Lean(double t)
    {
        double k = Steady(t), w = Pace, big = 1 / (1 + Size / 60);
        return (k * (0.05 + 0.09 * big) * (0.75 * Math.Sin(w * t + Seed + 0.6) + 0.25 * Math.Sin(2.3 * w * t + Seed)),
                k * (0.012 + 0.03 * big) * Math.Sin(0.8 * w * t + 2.2 + Seed), k * (0.015 + 0.035 * big) * Math.Sin(w * t + 1.1 + Seed));
    }

    private double Pace => 1.15 / (1 + Size / 120);

    /// <summary>It goes in and comes out dead straight.</summary>
    private double Steady(double t)
    {
        double a = Math.Clamp(t / 1.5, 0, 1), b = Math.Clamp((Seconds - t - 0.3) / 1.5, 0, 1), k = Math.Min(a, b);
        return k * k * (3 - 2 * k);
    }

    /// <summary>The place in the line for a newcomer: behind everyone there, far enough that no two bubbles meet, however they sway.</summary>
    public static Course Join(IReadOnlyCollection<(Course Course, Bubble Bubble)> line, Bubble mine, double seconds, double radius, double halfLength, int seed, double speedIn = 0, double speedOut = 0)
    {
        if (line.Count == 0)
            return new Course(0, 0, seconds, radius, halfLength, seed) { SpeedIn = speedIn, SpeedOut = speedOut };
        double home = line.Min(o => o.Course.Home - 1.1 * o.Bubble.GapTo(mine) - o.Course.Slack - 0.5 * Math.Abs(speedOut) - 0.5 * Math.Max(0, -speedIn)) - 5;
        // No shorter a way to glide than any of them had: one that went in a moment ago may still be gliding, and would be caught up with.
        double behind = Math.Max(Mist(radius) + halfLength, line.Max(o => o.Course.Behind));
        return new Course(home, Math.Min(behind, Fastest * CatchingUp(seconds) / Steepest), seconds, radius, halfLength, seed) { SpeedIn = speedIn, SpeedOut = speedOut };
    }
}

/// <summary>The sums of flying a ship along its course.</summary>
public static class Flying
{
    /// <summary>The directions of a tunnel, the same for every ship in it: the way of travel is its forward.</summary>
    public static Quaternion Frame(Vector3D axis)
    {
        Vector3 forward = Vector3.Normalize((Vector3)axis);
        return Quaternion.CreateFromForwardUp(forward, MathF.Abs(forward.Y) < 0.9f ? Vector3.Up : Vector3.Right);
    }

    /// <summary>
    /// How a ship is turned as it leaves a tunnel whose exit faces another way than its entrance did: as the tunnel itself is,
    /// so against the ring, the clouds and its own tunnel it stands exactly as it did.
    /// </summary>
    /// <param name="turned">How it, or anything that goes with it, was turned in the tunnel.</param>
    public static Quaternion Out(Vector3D entered, Vector3D leaves, Quaternion turned) =>
        Quaternion.Normalize(Frame(leaves) * Quaternion.Inverse(Frame(entered)) * turned);

    /// <summary>
    /// Where a pilot aims once their ship has been moved: the same way off its nose as before, and level with the ship. The tunnel
    /// rights a ship that went in tilted, but not the pilot's aim, and a ship rolls to its aim as soon as its gyros are back.
    /// </summary>
    /// <param name="turn">How the move turned the ship.</param>
    /// <param name="ship">How the ship is turned now.</param>
    public static Quaternion Aim(Quaternion aim, Quaternion turn, Quaternion ship)
    {
        Quaternion carried = Quaternion.Normalize(turn * aim);
        Vector3 ahead = Vector3.Transform(Vector3.Forward, carried), up = Vector3.Transform(Vector3.Up, ship);
        return MathF.Abs(Vector3.Dot(ahead, up)) > 0.95f ? carried : Quaternion.Normalize(Quaternion.CreateFromForwardUp(ahead, Vector3.Normalize(up - ahead * Vector3.Dot(up, ahead))));
    }

    /// <summary>Where a ship is at a moment, from the middle of its lane, and how it is turned.</summary>
    /// <param name="along">How far along the lane.</param>
    /// <param name="ship">Where its leading part is from the middle of it all, and how it was turned as it went in.</param>
    /// <param name="flown">Where the ship flies the tunnel itself (<see cref="TunnelFlight.At"/>), in place of its sway and lean.</param>
    public static Pose At(Course course, double t, double along, Quaternion way, Pose ship, (double Across, double Up, Quaternion Turn)? flown = null)
    {
        (double across, double up) = flown is { } f ? (f.Across, f.Up) : course.Sway(t);
        (double roll, double pitch, double yaw) = course.Lean(t);
        Quaternion turn = flown?.Turn ?? Quaternion.CreateFromYawPitchRoll((float)yaw, (float)pitch, (float)roll);
        // (Turned about the tunnel's own directions, not the ship's: it may have gone in sideways.)
        Quaternion lean = Quaternion.Normalize(way * turn * Quaternion.Inverse(way));
        return new Pose(Vector3D.Transform(new Vector3D(across, up, -along), way) + Vector3D.Transform(ship.At, lean), Quaternion.Normalize(lean * ship.Turn));
    }

    /// <summary>The turn from one way of facing to another: an axis in the world, as long as its angle.</summary>
    public static Vector3 Turn(Quaternion from, Quaternion to)
    {
        Quaternion d = Quaternion.Normalize(to * Quaternion.Inverse(from));
        if (d.W < 0)
            d = new Quaternion(-d.X, -d.Y, -d.Z, -d.W);
        var axis = new Vector3(d.X, d.Y, d.Z);
        float sin = axis.Length();
        return sin < 1e-6f ? Vector3.Zero : axis * (2f * MathF.Atan2(sin, d.W) / sin);
    }
}
