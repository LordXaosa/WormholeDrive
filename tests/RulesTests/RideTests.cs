using Keen.VRage.Library.Mathematics;
using WormholeDrive.Game.Client;
using WormholeDrive.Game.Effects;
using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

/// <summary>
/// Flies whole trips through the plugin's own ride code, frame by frame, for views in every place on and round a ship, and
/// checks what the player would see: never open space in a lane, and never a jump where there should be none.
/// (In one collection with <see cref="SeamTests"/>: both read the tunnel the ride last made.)
/// </summary>
[Collection("Ride")]
public class RideTests
{
    private const double Dt = 1 / 60.0;
    private static readonly Vector3D Way = new(0, 0, -1), Up = new(0, 1, 0), Right = new(1, 0, 0);

    private sealed record Seen(double Time, bool InLane, bool Tunnel, long? Ghost, bool Crossed, bool Cut, double? ToEntrance, double? ToExit, double Off, double Radius, bool Alive);

    /// <param name="along">Where the view is on the ship: ahead of its middle, in metres.</param>
    /// <param name="late">How many frames the server's word about the trip comes after the ship has moved (or before it, below 0).</param>
    private static List<Seen> Fly(double along, double up, double half = 60, double radius = 60, double speed = 100, double seconds = 10, double off = 6, int late = -1, bool gate = false, double heldUp = 0, Course? course = null)
    {
        var entrance = new MouthView(new Vector3D(1e6, 2e5, -3e5), Way, radius);
        var exit = new MouthView(new Vector3D(1e6, 2e5, -3e5 - 1e6), Way, radius);
        MouthView? Mouths(long id) => id == 1 ? entrance : id == 2 ? exit : null;
        var ride = new RideView(new FieldMaterial(), new SoundBoard(), null, 1f);
        TunnelView tunnel = TunnelView.Last!;
        Vector3D Eye(Vector3D middle) => middle + Way * along + Up * up;
        double deep = Doorway.Deep(radius), ahead = gate ? -(half + 10) : half + deep;

        var seen = new List<Seen>();
        Vector3D ship = entrance.Stands + Right * off - Way * (half + speed * 2);
        bool inLane = false, isOut = false, told = false, boarded = false;
        double takenIn = 0, time = 100;
        RideNews? news = null;
        int sinceLane = 0;
        for (; time < 100 + 3 + seconds + 90; time += Dt)
        {
            // The server's part.
            if (!inLane && !isOut)
            {
                ship += Way * speed * Dt;
                double depth = Vector3D.Dot(ship - entrance.Stands, Way);
                if (!boarded && depth + half > -(speed + 25))
                {
                    boarded = true;
                    ride.Board(new BoardingNews(1, half, true));
                }
                if (depth >= half + deep)
                {
                    news = new RideNews(9, 7, Way, 1, 2, entrance.Stands - ship, ahead, radius, radius, speed, speed, 1000, seconds, 0)
                        { Start = course?.Along(0, false) ?? 0, Middle = new Spot(0, 0, 3) };
                    (inLane, takenIn, ship) = (true, time, TransitLanes.PositionOf(7) + Way * (course?.Along(0, false) ?? 0));
                }
            }
            else if (inLane && time - takenIn >= seconds + heldUp)
                (inLane, isOut, ship) = (false, true, exit.Stands - Way * ahead);
            else if (inLane && course is { } c)
            {
                // The whole lane flies on, the ship comes up to its place in it, and sways.
                double t = Math.Min(time - takenIn, seconds);
                (double x, double y) = c.Sway(t);
                ship = TransitLanes.PositionOf(7) + Way * (100 * (time - takenIn) + c.Along(t, true)) + Right * x + Up * y;
            }
            else if (isOut)
                ship += Way * speed * Dt;
            if (news != null && !told && (inLane && sinceLane++ >= late))
            {
                told = true;
                ride.Begin(news);
            }
            // The player's.
            Vector3D eye = Eye(ship);
            bool alive = ride.Tick(time, eye, Mouths, out RideFrame f, course == null ? null : new Pose(ship + Way * 3, Quaternion.Identity));
            seen.Add(Look(time, inLane, tunnel, f, eye, entrance, exit, alive));
            if (!alive)
                break;
        }
        return seen;
    }

    /// <summary>Where the ends are from the eye, by whatever is drawn: the mouth itself, or the tunnel's end.</summary>
    private static Seen Look(double time, bool inLane, TunnelView tunnel, RideFrame f, Vector3D eye, MouthView entrance, MouthView exit, bool alive)
    {
        double To(Vector3D at) => Vector3D.Dot(at - eye, Way);
        double? toIn = null, toOut = null;
        double off = 0, radius = 0;
        if (tunnel.Shown)
        {
            radius = tunnel.Size;
            Vector3D from = eye - tunnel.At;
            off = (from - Way * Vector3D.Dot(from, Way)).Length();
            double box = To(tunnel.At), end = tunnel.Anchor is TunnelAnchor.Entrance or TunnelAnchor.Exit ? box : box + tunnel.Held * radius;
            if (tunnel.Anchor is TunnelAnchor.Entrance or TunnelAnchor.ShipEntranceBehind) toIn = end; else toOut = end;
            Assert.True(Math.Abs(box) / radius < 31, $"the eye is out of the tunnel's box at {time:0.00}");
        }
        else
        {
            if (f.Moved is { } m)
                { if (m.Id == 1) toIn = To(m.Centre); else toOut = To(m.Centre); }
            else if (!inLane)
                (toIn, toOut) = (To(entrance.Stands), To(exit.Stands));
        }
        return new Seen(time, inLane, tunnel.Shown, f.Moved?.Id, f.Crossed, f.Cut, toIn, toOut, off, radius, alive);
    }

    /// <summary>The light in the exit clears from the moment the ship is back in the world, and never before: what shows through it must really be there.</summary>
    [Theory]
    [InlineData(20)]
    [InlineData(50)]
    public void The_exit_shows_where_it_leads_as_soon_as_the_ship_is_there(double speed)
    {
        const double radius = 50, half = 6, seconds = 12;
        MouthView entrance = new(new Vector3D(1e6, 2e5, -3e5), Way, radius), exit = new(new Vector3D(1e6, 2e5, -13e5), Way, radius);
        MouthView? Mouths(long id) => id == 1 ? entrance : id == 2 ? exit : null;
        var ride = new RideView(new FieldMaterial(), new SoundBoard(), null, 1f, exitFade: 1f);
        TunnelView tunnel = TunnelView.Last!;
        double deep = half + Doorway.Deep(radius), back = -20;
        Vector3D lane = TransitLanes.PositionOf(7);
        ride.Board(new BoardingNews(1, half, true));
        ride.Tick(99.9, entrance.Stands + Way * (deep + back), Mouths, out _);
        ride.Begin(new RideNews(9, 7, Way, 1, 2, -Way * deep, deep, radius, radius, speed, speed, 1000, seconds, 0));
        for (double t = 0; t < seconds; t += Dt)
        {
            ride.Tick(100 + t, lane + Way * back, Mouths, out _);
            Assert.True(tunnel.Cleared == null, $"{t:0.00} s into the trip");
        }
        for (double t = 0; t < 1.5; t += Dt)
        {
            ride.Tick(100 + seconds + t, exit.Stands + Way * (speed * t - deep + back), Mouths, out _);
            Assert.True(tunnel.Shown && ride.InTunnel);
            Assert.InRange(tunnel.Cleared!.Value - Math.Min(1, t), -0.01, 0.01);
        }
        ride.Tick(100 + seconds + 1.6, exit.Stands - Way, Mouths, out _);
        Assert.True(ride.InTunnel);   // a metre short of the opening
        ride.Tick(100 + seconds + 2.6, exit.Stands + Way, Mouths, out _);
        Assert.False(ride.InTunnel);  // and a metre past it: the markers are back
    }

    /// <summary>
    /// In the lane the tunnel is drawn with the sky beyond its exit turned in (Rules/FarSky.cs) as soon as that exit is known, made once
    /// for the ride; out in the world it keeps that material, for a change of it on the frame the ship is moved could show; and it is
    /// put away with the ride.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_tunnel_shows_the_sky_beyond_its_exit_from_the_lane_on(bool dark)
    {
        const double radius = 50, half = 6, seconds = 12, speed = 50;
        Vector3D leaves = Vector3D.Normalize(new Vector3D(0.6, 0.2, 0.5));
        MouthView entrance = new(new Vector3D(1e6, 2e5, -3e5), Way, radius), exit = new(new Vector3D(1e6, 2e5, -13e5), leaves, radius);
        bool open = false;
        MouthView? Mouths(long id) => id == 1 ? entrance : id == 2 && open ? exit : null;
        var made = new List<FieldMaterial>();
        FieldMaterial plain = new(), darkOne = new(dark: true);
        var ride = new RideView(plain, new SoundBoard(), null, 1f, darkOne, exitFade: 1f, farSky: (inDark, turn) => { var m = new FieldMaterial(inDark, turn); made.Add(m); return m; });
        double deep = half + Doorway.Deep(radius), back = -20;
        Vector3D lane = TransitLanes.PositionOf(7);
        ride.Board(new BoardingNews(1, half, true));
        ride.Begin(new RideNews(9, 7, Way, 1, 2, -Way * deep, deep, radius, radius, speed, speed, 1000, seconds, 0) { Dark = dark });
        TunnelView tunnel = TunnelView.Last!;
        for (double t = 0; t < seconds; t += Dt)
        {
            open = t > 2; // the exit opens on the way
            ride.Tick(100 + t, lane + Way * back, Mouths, out _);
            if (!open)
                Assert.Same(dark ? darkOne : plain, tunnel.Material);
            else
                Assert.Equal<Quaternion?>(FarSky.Turn(Way, leaves), tunnel.Material.FarSky);
        }
        Assert.Equal(dark, tunnel.Material.Dark);
        (FieldMaterial inLane, int changes) = (tunnel.Material, tunnel.Changes);
        for (double t = 0; t < 1.5; t += Dt)
        {
            ride.Tick(100 + seconds + t, exit.Stands + leaves * (speed * t - deep + back), Mouths, out _);
            Assert.True(tunnel.Shown);
            Assert.Same(inLane, tunnel.Material);
        }
        Assert.Equal(changes, tunnel.Changes);
        Assert.Single(made);
        ride.Dispose();
        Assert.True(made[0].Disposed);
        Assert.False(plain.Disposed || darkOne.Disposed); // (the game's own, shared by every ride)
    }

    /// <summary>Where it can't be made, the tunnel goes on with its own material, and the exit is as it always was.</summary>
    [Fact]
    public void Without_the_sky_beyond_the_exit_the_tunnel_goes_on_as_it_was()
    {
        MouthView entrance = new(new Vector3D(1e6, 2e5, -3e5), Way, 50), exit = new(new Vector3D(1e6, 2e5, -13e5), Right, 50);
        MouthView? Mouths(long id) => id == 1 ? entrance : id == 2 ? exit : null;
        int asked = 0;
        FieldMaterial plain = new();
        var ride = new RideView(plain, new SoundBoard(), null, 1f, farSky: (_, _) => { asked++; return null; });
        TunnelView tunnel = TunnelView.Last!;
        ride.Begin(new RideNews(9, 7, Way, 1, 2, -Way * 60, 60, 50, 50, 50, 50, 1000, 12, 0));
        for (double t = 0; t < 12; t += Dt)
        {
            ride.Tick(100 + t, TransitLanes.PositionOf(7), Mouths, out _);
            Assert.Same(plain, tunnel.Material);
        }
        Assert.Equal(1, asked); // asked once, not every frame
    }

    /// <summary>The ripple on the exit's surface is there as the view goes through it, whatever the ship, and runs on without starting over.</summary>
    [Theory]
    [InlineData(50, 6, 50, 20)]      // a fighter
    [InlineData(50, 6, 118, 20)]
    [InlineData(150, 120, 50, 150)]  // a great ship, slow, seen from behind it
    [InlineData(400, 300, 20, 350)]
    [InlineData(60, 60, 50, -58)]    // from its bow
    public void The_ripple_on_the_exit_lasts_until_the_view_is_through(double radius, double half, double speed, double behind)
    {
        const double seconds = 12;
        MouthView entrance = new(new Vector3D(1e6, 2e5, -3e5), Way, radius), exit = new(new Vector3D(1e6, 2e5, -13e5), Way, radius);
        MouthView? Mouths(long id) => id == 1 ? entrance : id == 2 ? exit : null;
        var ride = new RideView(new FieldMaterial(), new SoundBoard(), null, 1f);
        TunnelView tunnel = TunnelView.Last!;
        double deep = half + Doorway.Deep(radius);
        ride.Board(new BoardingNews(1, half, true));
        ride.Begin(new RideNews(9, 7, Way, 1, 2, -Way * deep, deep, radius, radius, speed, speed, 1000, seconds, 0));
        ride.Emerging = true;
        for (double t = 0; t < seconds; t += Dt)
            ride.Tick(100 + t, TransitLanes.PositionOf(7) - Way * behind, Mouths, out _);
        double through = (deep + behind) / speed, last = 0, seenFor = 0;
        for (double t = 0; t < Math.Min(through, 29) - Dt; t += Dt)
        {
            ride.Tick(100 + seconds + t, exit.Stands + Way * (speed * t - deep - behind), Mouths, out _);
            Assert.True(ride.InTunnel, $"{t:0.0} of {through:0.0} s");
            if (tunnel.Ripple is not { } age)
                continue;
            Assert.True(age >= last, $"it starts over {through - t:0.00} s before the view is through");
            (last, seenFor) = (age, seenFor + Dt);
        }
        Assert.InRange(last, 1.0, 3.6);              // well under way, and far from dying away (5 s)
        Assert.True(seenFor >= Math.Min(through - 0.1, Wake.Before - 0.1), $"seen for {seenFor:0.0} s");
    }

    public static IEnumerable<object[]> Views() =>
        from v in new[] { (Name: "bow", Along: 50.0, Up: 4.0), ("middle", 0, 4), ("stern", -50, 4), ("chase", -110, 25), ("far chase", -200, 40), ("from ahead", 120, 20), ("far ahead", 160, 20) }
        from late in new[] { -1, 0, 6 }
        from speed in new[] { 20.0, 100, 300 }
        from seconds in new[] { 6.0, 10, 20 }
        select new object[] { v.Item1, v.Item2, v.Item3, late, speed, seconds };

    [Theory, MemberData(nameof(Views))]
    public void No_open_space_in_a_lane_and_no_jumps(string view, double along, double up, int late, double speed, double seconds)
    {
        List<Seen> seen = Fly(along, up, speed: speed, seconds: seconds, late: late);
        _ = view;
        Assert.Contains(seen, s => s.InLane);
        Assert.All(seen.Where(s => s.InLane), s => Assert.True(s.Tunnel || s.Ghost != null, $"open space at {s.Time - 100:0.00} s"));
        Assert.All(seen.Where(s => s.Tunnel), s => Assert.True(s.Off < s.Radius * 0.96, $"the view is outside the tunnel at {s.Time - 100:0.00} s"));
        Assert.DoesNotContain(seen, s => s.Cut);
        for (int i = 1; i < seen.Count; i++)
        {
            Seen a = seen[i - 1], b = seen[i];
            // An end seen from one frame to the next moves on as it did before, whichever way it is drawn, and never backwards.
            // (On the frame the server lets it out it may stand still. Going in not even then: the tunnel goes on from where it was.)
            if (i < 2)
                continue;
            foreach ((double? before, double? was, double? now, string what) in new[] { (seen[i - 2].ToEntrance, a.ToEntrance, b.ToEntrance, "entrance"), (seen[i - 2].ToExit, a.ToExit, b.ToExit, "exit") })
                if (before is { } w && was is { } x && now is { } y && Math.Abs(x) < 600)
                    Assert.True(y - x < 0.2 && Math.Abs(y - x - (x - w)) < speed * Dt * (what == "entrance" ? 0.25 : 1.1) + (what == "entrance" ? 0.15 : 0.4) + Math.Abs(x - w) * 0.35, $"the {what} jumped {y - x:0.0} m after {x - w:0.0} m, at {x:0} m, {b.Time - 100:0.00} s");
            // The tunnel begins and ends exactly as an end goes past the eye.
            if (!a.Tunnel && b.Tunnel)
                Assert.True(a.ToEntrance >= -0.01 && b.ToEntrance <= 0.01, $"the tunnel began between {a.ToEntrance:0.0} and {b.ToEntrance:0.0} m from the entrance");
            if (a.Tunnel && !b.Tunnel)
                Assert.True(a.ToExit >= -0.01 && b.ToExit <= 0.01, $"the tunnel ended between {a.ToExit:0.0} and {b.ToExit:0.0} m from the exit");
        }
        Assert.Equal(1, seen.Count(s => s.Tunnel) > 0 ? Runs(seen) : 0);
        Assert.False(seen[^1].Alive); // and it ends by itself
    }

    /// <summary>The same with other ships in there: this one comes up from 400 m behind, flies on at 100 m/s, sways, and runs ahead at the end.</summary>
    [Theory]
    [InlineData(50, 4, 10), InlineData(0, 4, 20), InlineData(-110, 25, 10), InlineData(-110, 25, 20), InlineData(-200, 40, 20), InlineData(120, 20, 10), InlineData(0, 4, 6)]
    public void Flying_up_to_others_in_the_tunnel_is_as_smooth(double along, double up, double seconds)
    {
        List<Seen> seen = Fly(along, up, speed: 60, seconds: seconds, off: 1, course: new Course(-150, 180 * Math.Min(9, 0.8 * seconds) / 3, seconds, 60, 60, 9));
        Assert.All(seen.Where(s => s.InLane), s => Assert.True(s.Tunnel || s.Ghost != null, $"open space at {s.Time - 100:0.00} s"));
        Assert.All(seen.Where(s => s.Tunnel), s => Assert.True(s.Off < s.Radius * 0.96, "outside the tunnel"));
        Assert.DoesNotContain(seen, s => s.Cut);
        for (int i = 2; i < seen.Count; i++)
            foreach ((double? w, double? x, double? y, string what) in new[] { (seen[i - 2].ToEntrance, seen[i - 1].ToEntrance, seen[i].ToEntrance, "entrance"), (seen[i - 2].ToExit, seen[i - 1].ToExit, seen[i].ToExit, "exit") })
                if (w is { } a && x is { } b && y is { } c && Math.Abs(b) < 600)
                    Assert.True(c - b < 0.3 && Math.Abs(c - b - (b - a)) < 2 + Math.Abs(b - a) * 0.35, $"the {what} jumped {c - b:0.0} m after {b - a:0.0} m, at {b:0} m, {seen[i].Time - 100:0.00} s");
        Assert.Equal(1, Runs(seen));
        Assert.False(seen[^1].Alive);
    }

    private static int Runs(List<Seen> seen) => seen.Zip(seen.Skip(1)).Count(p => !p.First.Tunnel && p.Second.Tunnel) + (seen[0].Tunnel ? 1 : 0);

    [Theory]
    [InlineData(50, 4), InlineData(-110, 25), InlineData(0, 0)]
    public void Out_of_a_station_gate_is_as_smooth(double along, double up)
    {
        List<Seen> seen = Fly(along, up, half: 10, radius: 12.5, speed: 30, gate: true, off: 1);
        Assert.All(seen.Where(s => s.InLane), s => Assert.True(s.Tunnel || s.Ghost != null));
        Assert.DoesNotContain(seen, s => s.Cut);
    }

    [Theory]
    [InlineData(0), InlineData(3)]
    public void A_server_that_takes_its_time_at_the_exit_leaves_no_gap(double heldUp)
    {
        List<Seen> seen = Fly(-110, 25, heldUp: heldUp);
        Assert.All(seen.Where(s => s.InLane), s => Assert.True(s.Tunnel || s.Ghost == 1));
        Assert.DoesNotContain(seen, s => s.Cut);
    }

    [Fact]
    public void Whoever_comes_to_in_a_lane_gets_a_tunnel_at_once_and_asks()
    {
        var ride = new RideView(new FieldMaterial(), new SoundBoard(), null, 1f);
        TunnelView tunnel = TunnelView.Last!;
        Vector3D eye = TransitLanes.PositionOf(12) + new Vector3D(3, 2, 8);
        int? asked = null;
        for (int i = 0; i < 60; i++)
        {
            Assert.True(ride.Tick(50 + i * Dt, eye, _ => null, out _));
            Assert.True(tunnel.Shown);
            asked ??= ride.Asking;
        }
        Assert.Equal(12, asked);
        ride.Begin(new RideNews(4, 12, Way, 1, 2, new Spot(0, 0, 50), 57, 60, 60, 100, 100, 2000, 20, 11));
        Assert.True(ride.Tick(51, eye, _ => null, out _));
        Assert.True(tunnel.Shown);
        Assert.Equal(TunnelAnchor.ShipExitAhead, tunnel.Anchor);
        Assert.Null(ride.Asking);
    }

    /// <summary>Flying over to another ship in the tunnel: the tunnel goes on as it was, and only its end is another.</summary>
    [Theory]
    [InlineData(8, 4), InlineData(8, 11), InlineData(12, 8)]
    public void Crossing_over_to_another_ship_changes_nothing_but_the_end(double at, double age)
    {
        var ride = new RideView(new FieldMaterial(), new SoundBoard(), null, 1f);
        TunnelView tunnel = TunnelView.Last!;
        Vector3D home = TransitLanes.PositionOf(12);
        RideNews first = new(5, 12, Way, 1, 2, new Spot(0, 0, 50), 57, 60, 60, 100, 100, 2000, 20, 0), second = first with { Id = 6, Age = age, Changed = true };
        ride.Board(new BoardingNews(1, 40, true));
        double lastPath = double.NaN, lastGas = double.NaN;
        uint route = 0;
        for (double t = 0; t < at + (20 - age) - 0.1; t += Dt)
        {
            if (t == 0)
                ride.Begin(first);
            if (t >= at && t - Dt < at)
                ride.Begin(second);
            Vector3D ship = home + Way * 100 * t - (t >= at ? Way * 140 : default), eye = home + Way * (100 * t - 70) + new Vector3D(3, 2, 0); // from one ship to one 140 m behind
            Assert.True(ride.Tick(50 + t, eye, _ => null, out _, new Pose(ship, Quaternion.Identity)));
            Assert.True(tunnel.Shown, $"no tunnel at {t:0.00}");
            uint bits = BitConverter.SingleToUInt32Bits(tunnel.Size);
            double path = (tunnel.State & 0x3FFFF) / TunnelRoute.PathSteps, gas = tunnel.Anchor is TunnelAnchor.ShipEntranceBehind or TunnelAnchor.ShipExitAhead ? Vector3D.Dot(eye - tunnel.At, Way) : double.NaN;
            if (t > 1 && tunnel.Stretches > 0)
            {
                route = route == 0 ? 1 + (bits >> 8 & 15) : route;
                Assert.Equal(route, 1 + (bits >> 8 & 15));
                Assert.True(double.IsNaN(lastPath) || Math.Abs(path - lastPath - 6 * Dt) < 0.05, $"what it flies past jumped {path - lastPath:0.00} at {t:0.00}");
                lastPath = path;
            }
            if (!double.IsNaN(gas) && !double.IsNaN(lastGas) && Math.Abs(t - at) < 3)
                Assert.True(Math.Abs(gas - lastGas) < 8, $"the gas jumped {gas - lastGas:0.0} m at {t:0.00}");
            lastGas = gas;
        }
        Assert.True(tunnel.Anchor is TunnelAnchor.Exit or TunnelAnchor.ShipExitAhead, "and it ends when the other ship's trip does");
        ride.Dispose();
    }

    [Fact]
    public void Taken_elsewhere_mid_trip_is_a_cut_and_the_end()
    {
        var ride = new RideView(new FieldMaterial(), new SoundBoard(), null, 1f);
        var exit = new MouthView(new Vector3D(0, 0, -1e6), Way, 60);
        ride.Begin(new RideNews(4, 12, Way, 1, 2, new Spot(0, 0, 50), 57, 60, 60, 100, 100, 1000, 10, 0));
        for (int i = 0; i < 120; i++)
            ride.Tick(50 + i * Dt, TransitLanes.PositionOf(12), id => id == 2 ? exit : null, out _);
        Assert.False(ride.Tick(52.1, new Vector3D(500, 600, 700), id => id == 2 ? exit : null, out RideFrame f)); // died, left early
        Assert.True(f.Cut);
    }

    [Theory]
    [InlineData(117, true), InlineData(-20, false)]
    public void A_ship_is_never_hidden_where_it_comes_out_of_a_station_gate(double ahead, bool inside)
    {
        var ride = new RideView(new FieldMaterial(), new SoundBoard(), null, 1f);
        ride.Begin(new RideNews(4, 12, Way, 1, 2, new Spot(0, 0, 50), ahead, 60, 60, 100, 100, 1000, 10, 0));
        Assert.True(ride.Uses(1));
        Assert.Equal(inside, ride.Uses(2));
        Assert.False(ride.Uses(3));
    }

    /// <summary>In by the back of an entrance: the other way through the same plane.</summary>
    [Fact]
    public void Going_in_from_behind_the_tunnel_begins_on_the_other_side()
    {
        var ride = new RideView(new FieldMaterial(), new SoundBoard(), null, 1f, new FieldMaterial());
        var mouth = new MouthView(default, Way, 60);
        ride.Board(new BoardingNews(1, 30, true, -Way));
        Assert.True(ride.Dark);
        Assert.True(ride.Tick(1, Way * 40, _ => mouth, out _));
        Assert.False(TunnelView.Last!.Shown);
        Assert.True(ride.Tick(1.1, Way * -5, _ => mouth, out RideFrame f));
        Assert.True(TunnelView.Last!.Shown && f.Crossed && f.Hidden == 1);
        Assert.Equal(-Way, TunnelView.Last!.Axis);
        Assert.True(ride.Lit < 1);
    }

    [Fact]
    public void Turning_away_ends_it()
    {
        var ride = new RideView(new FieldMaterial(), new SoundBoard(), null, 1f);
        var mouth = new MouthView(default, Way, 60);
        ride.Board(new BoardingNews(1, 30, true));
        Assert.True(ride.Tick(1, new Vector3D(0, 0, 100), _ => mouth, out _));
        ride.Board(new BoardingNews(1, 30, false));
        Assert.False(ride.Tick(1.1, new Vector3D(0, 0, 100), _ => mouth, out _));
    }

    /// <summary>The operator's screenshot: third person, behind the exit, its dark back side and no tunnel.</summary>
    [Theory]
    [InlineData(40, 0), InlineData(150, 0), InlineData(-120, 0), InlineData(0, 6), InlineData(90, 12)]
    public void Behind_the_exit_it_stays_the_tunnel_whatever_the_camera_does(double zoomedBack, int frozen)
    {
        var ride = new RideView(new FieldMaterial(), new SoundBoard(), null, 1f);
        TunnelView tunnel = TunnelView.Last!;
        var exit = new MouthView(new Vector3D(1e6, 0, -1e6), Way, 84);
        const double speed = 67, half = 84;
        double inside = half + Doorway.Deep(84);
        ride.Begin(new RideNews(4, 12, Way, 1, 2, new Spot(0, 0, 144), inside, 84, 84, speed, speed, 1000, 10, 0));
        double t = 50;
        for (; t < 60; t += Dt)
            Assert.True(ride.Tick(t, TransitLanes.PositionOf(12) - Way * 180 + Up * 40, id => id == 2 ? exit : null, out _));
        bool wasIn = true;
        int changes = 0;
        for (int i = 0; i < 60 * 12; i++, t += Dt)
        {
            double flown = speed * Dt * Math.Max(0, i - frozen), depth = -inside + flown - 180 - zoomedBack;
            ride.Emerging = flown < inside + half;
            bool alive = ride.Tick(t, exit.Stands + Way * depth + Up * 40, id => id == 2 ? exit : null, out RideFrame f);
            Assert.False(f.Cut);
            if (depth < -60)
                Assert.True(alive && tunnel.Shown && f.Hidden == 2, $"the back of the exit shows, {-depth:0} m behind it");
            if (depth > 60)
                Assert.False(tunnel.Shown);
            if (tunnel.Shown != wasIn) changes++;
            wasIn = tunnel.Shown;
            if (!alive) break;
        }
        Assert.Equal(1, changes);
    }

    [Fact]
    public void Orbiting_from_ahead_of_the_exit_back_behind_it_is_the_tunnel_again()
    {
        var ride = new RideView(new FieldMaterial(), new SoundBoard(), null, 1f);
        TunnelView tunnel = TunnelView.Last!;
        var exit = new MouthView(new Vector3D(1e6, 0, -1e6), Way, 84);
        ride.Begin(new RideNews(4, 12, Way, 1, 2, new Spot(0, 0, 144), 144, 84, 84, 67, 67, 1000, 10, 0));
        for (double t = 50; t < 60; t += Dt)
            ride.Tick(t, TransitLanes.PositionOf(12), id => id == 2 ? exit : null, out _);
        ride.Emerging = true;
        bool At(double t, double depth) { Assert.True(ride.Tick(t, exit.Stands + Way * depth, id => id == 2 ? exit : null, out _)); return tunnel.Shown; }
        Assert.True(At(60.1, -137));
        Assert.False(At(62, 100));
        Assert.False(At(63.5, 100)); // still coming out: not over yet
        Assert.True(At(63.6, -80));
        ride.Emerging = false;
        Assert.False(At(64, 50));
        Assert.False(ride.Tick(65.2, exit.Stands + Way * 50, id => id == 2 ? exit : null, out _));
    }
}
