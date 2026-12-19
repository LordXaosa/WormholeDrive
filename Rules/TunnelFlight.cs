using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>
/// The ship flying the tunnel for real (the server's TunnelFlight setting). Without it the ship goes straight down its lane
/// and the shader only turns the view, as if it flew. With it the server turns and leans the ship itself, and moves it about
/// in the tunnel: over and under bridges, into the bends, wandering a little, as a hand on the stick would. The tunnel is then
/// drawn with its bends running right up to the ship and the view left alone (WormholeField.hlsli, look.flies), so the
/// ship is seen to fly them, the same by everyone, aboard or watching.
/// The sums are the shader's own (Axis, PlanRoute, Steer), ported here: what one draws, the other flies.
/// </summary>
public sealed class TunnelFlight
{
    /// <summary>How far ahead the "pilot" looks, in radii (LOOK_AHEAD in the shader).</summary>
    public const double LookAhead = 9;
    /// <summary>How long the tunnel's own sums run, in seconds: what <see cref="TunnelRoute.Pack"/> can say of how far along.</summary>
    public const double Longest = TunnelRoute.LongestPath / TunnelRoute.Speed;
    /// <summary>Over the last this many seconds before <see cref="Longest"/> it settles to flying straight.</summary>
    public const double Settles = 10;

    private readonly Flight _flight;
    private readonly double _radiusIn, _radiusOut, _room;
    private readonly int _route, _cells;

    /// <param name="room">How far the ship may stray from the middle and still keep inside, as a share of what it does at most (0-1).</param>
    public TunnelFlight(Flight flight, double radiusIn, double radiusOut, int route, double room = 1)
    {
        _flight = flight;
        _radiusIn = Math.Max(1, radiusIn);
        _radiusOut = Math.Max(1, radiusOut);
        _route = route & 15;
        _cells = TunnelRoute.Stretches(flight.Seconds);
        _room = Math.Clamp(double.IsFinite(room) ? room : 1, 0, 1);
    }

    /// <summary>Whether a trip this long winds at all: one with nothing along it is too short to be flown (the shader can't tell where it is).</summary>
    public static bool Flies(double seconds) => TunnelRoute.Stretches(seconds) > 0;

    /// <summary>The ship may stray this far from the middle and keep inside a tunnel of this radius, as a share of what it does at most.</summary>
    public static double Room(double radius, double halfWidth) =>
        Math.Clamp((Math.Max(1, radius) * 0.9 - Math.Max(0, halfWidth)) / (Math.Max(1, radius) * 0.6), 0, 1);

    /// <summary>The tunnel's radius as the player's game has it at a moment: the entrance's, then the exit's from half way.</summary>
    public double Radius(double t)
    {
        double k = Math.Clamp((t - (_flight.Seconds / 2 - 1)) / 2, 0, 1);
        return _radiusIn + (_radiusOut - _radiusIn) * k * k * (3 - 2 * k);
    }

    /// <summary>How much the tunnel winds: 1 far from its mouths, 0 (straight) near one (look.bend), and less as the sums run out.</summary>
    public double Bend(double t)
    {
        double r = Radius(t), near = Math.Min(-_flight.Entrance(t), _flight.Exit(t)) / r;
        return Smooth(16, 90, near) * Lasting(t * TunnelRoute.Speed);
    }

    /// <summary>
    /// Where the ship is at a moment of the trip, off its lane's line (across and up, in metres), and how it is turned, about
    /// the tunnel's own directions (x across, y up, -z ahead, as <see cref="Flying.Frame"/>).
    /// </summary>
    public (double Across, double Up, Quaternion Turn) At(double t)
    {
        double bend = Bend(t), r = Radius(t), path = t * TunnelRoute.Speed;
        (Vec2 drift, Vec2 soon) = Drift(path, _route, _cells);
        Vec2 wander = Wander(t, _route) * (bend * _room), wanderSoon = Wander(t + LookAhead / TunnelRoute.Speed, _route) * (bend * _room);
        // Back on the lane's line as it goes in and comes out, whatever bridge it passed last.
        double ends = Smooth(0, 1.5, t) * Smooth(0.3, 2.8, _flight.Seconds - t);
        drift *= _room * ends;
        soon *= _room * ends;
        (double lean, double yaw, double pitch) = Steer(t, path, bend, drift + wander, soon + wanderSoon);
        Vec2 off = (drift + wander) * r;
        return (off.X, off.Y, Turned(lean, yaw, pitch));
    }

    /// <summary>How much the shader winds the tunnel (look.bend), from where its box says the end in sight is (<see cref="TunnelShape.Held"/>).</summary>
    public static double ShaderBend(double held)
    {
        double away = Math.Abs(double.IsFinite(held) ? held : 0);
        return Math.Round(away * 160) >= (1 << 14) - 1 ? 1 : Smooth(16, 90, away);
    }

    /// <summary>The middle of the tunnel at z radii ahead (look.flies): its bends run up to the ship, which flies them.</summary>
    public static Vec2 Axis(double z, double t, double bend)
    {
        double k = 0.15, a = t * k * TunnelRoute.Speed;
        return new Vec2(Math.Sin(z * k + a) - Math.Sin(a), Math.Cos(z * k * 0.8 + a * 0.7) - Math.Cos(a * 0.7)) * (0.80 * bend);
    }

    /// <summary>Where the ship strays from the middle of the tunnel, in radii, before the bend and room are counted: slow, never twice alike.</summary>
    public static Vec2 Wander(double t, int route)
    {
        double s = 1.7 * route + 0.4;
        return new Vec2(0.11 * Math.Sin(0.37 * t + s) + 0.06 * Math.Sin(0.83 * t + 2.3 * s),
                        0.08 * Math.Sin(0.29 * t + 1.1 + s) + 0.05 * Math.Sin(0.71 * t + 0.5 + 1.9 * s));
    }

    /// <summary>Where the ship goes aside for the bridges near it (route.drift), and where it will a moment on (route.driftSoon), in radii.</summary>
    public static (Vec2 Now, Vec2 Soon) Drift(double path, int route, int cells)
    {
        Vec2 now = default, soon = default;
        int here = (int)Math.Floor(path / TunnelRoute.Stretch);
        for (int k = -1; k <= 1; k++)
        {
            int i = here + k;
            if (i >= cells || TunnelRoute.WhatLies(i, route) is not (Landmark.Bridge or Landmark.Crossed))
                continue;
            double tilt = (MouthCycle.KnotHash(route, i, 203) - 0.5) * 0.7, side = MouthCycle.KnotHash(route, i, 201) < 0.5 ? -1 : 1;
            double z = (i + 0.5) * TunnelRoute.Stretch - path;
            var aside = new Vec2(-Math.Sin(tilt), Math.Cos(tilt)) * (side * 0.44);
            now += aside * Math.Exp(-z * z / 72);
            soon += aside * Math.Exp(-(z - LookAhead) * (z - LookAhead) / 72);
        }
        return (now, soon);
    }

    /// <summary>The shader's Steer: it looks to where the way leads a moment ahead, brings its nose round to it and leans into the turn.</summary>
    public static (double Lean, double Yaw, double Pitch) Steer(double t, double path, double bend, Vec2 drift, Vec2 soon)
    {
        Vec2 way = Axis(LookAhead, t, bend) * 0.95 + (soon - drift) * 2.4;
        double yaw = way.X / LookAhead + bend * 0.010 * (Math.Sin(t * 0.83) + 0.6 * Math.Sin(t * 1.37 + 1.0));
        double pitch = way.Y / LookAhead + bend * 0.010 * (Math.Sin(t * 0.71 + 2.0) + 0.5 * Math.Sin(t * 1.53));
        double lean = bend * 0.022 * (Math.Sin(t * 0.59 + 0.7) + 0.5 * Math.Sin(t * 1.13)) + yaw * 2.3 + (soon.X - drift.X) * 0.25;
        lean = 0.42 * lean / Math.Sqrt(0.42 * 0.42 + lean * lean);   // never past some 24 degrees
        return (lean, yaw, pitch);
    }

    /// <summary>
    /// The ship turned as the shader turned the view: leaned, then its nose brought round (yaw), then up or down (pitch).
    /// In the tunnel's own directions: x across, y up, z behind.
    /// </summary>
    public static Quaternion Turned(double lean, double yaw, double pitch) =>
        Quaternion.Normalize(Quaternion.CreateFromAxisAngle(Vector3.UnitX, (float)pitch)
            * Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-yaw)
            * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, (float)-lean));

    /// <summary>1 while the shader can say how far along it is; down to 0 over the last <see cref="Settles"/> seconds of that.</summary>
    public static double Lasting(double path) => 1 - Smooth(TunnelRoute.LongestPath - Settles * TunnelRoute.Speed, TunnelRoute.LongestPath, path);

    private static double Smooth(double from, double to, double x)
    {
        double k = Math.Clamp((x - from) / (to - from), 0, 1);
        return k * k * (3 - 2 * k);
    }
}

/// <summary>Two numbers across the tunnel: x across, y up.</summary>
public readonly record struct Vec2(double X, double Y)
{
    public static Vec2 operator +(Vec2 a, Vec2 b) => new(a.X + b.X, a.Y + b.Y);
    public static Vec2 operator -(Vec2 a, Vec2 b) => new(a.X - b.X, a.Y - b.Y);
    public static Vec2 operator *(Vec2 a, double k) => new(a.X * k, a.Y * k);
}
