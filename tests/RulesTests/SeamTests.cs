using Keen.VRage.Library.Mathematics;
using WormholeDrive.Game.Client;
using WormholeDrive.Game.Effects;
using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

/// <summary>
/// The two frames a ship is moved, into its lane and back out into the world, frame by frame through the plugin's own ride code:
/// nothing the player hears or sees may jump, stop dead or come from nowhere there. (In one collection with <see cref="RideTests"/>:
/// both read the tunnel the ride last made.)
/// </summary>
[Collection("Ride")]
public class SeamTests
{
    private const double Dt = 1 / 60.0;
    private static readonly Vector3D Way = new(0, 0, -1), Up = new(0, 1, 0), Right = new(1, 0, 0);

    /// <summary>One frame of a trip: where the eye is, what the ride drew, and where the trip's two mouths are heard from.</summary>
    private sealed record Frame(int Index, bool InLane, Vector3D Eye, Vector3D HeardIn, Vector3D HeardOut, bool Tunnel, bool Tinted, long? Hidden, double ExitDepth, double PastEnd);

    /// <param name="along">Where the eye is on the ship: ahead of its middle, in metres.</param>
    /// <param name="stage">How far the entrance has got as the ship goes in: below 1 while it still tears.</param>
    /// <param name="further">How much further back the server puts the ship at the exit than the trip's sums have it, in metres.</param>
    private static List<Frame> Trip(double along, double up, double half, double radius, double speed, double seconds = 8, double stage = 1, double further = 0)
    {
        var entrance = new MouthView(new Vector3D(1e6, 2e5, -3e5), Way, radius) { Stage = stage };
        var exit = new MouthView(new Vector3D(1e6, 2e5, -3e5 - 1e6), Way, radius);
        MouthView? Mouths(long id) => id == 1 ? entrance : id == 2 ? exit : null;
        var ride = new RideView(new FieldMaterial(), new SoundBoard(), null, 1f);
        TunnelView tunnel = TunnelView.Last!;
        double deep = Doorway.Deep(radius), ahead = half + deep;
        Vector3D ship = entrance.Stands + Right * 2 - Way * (half + speed * 2);
        bool inLane = false, isOut = false, boarded = false;
        double takenIn = 0;
        var frames = new List<Frame>();
        for (int i = 0; i < 60 * (seconds + 20); i++)
        {
            double time = 100 + i * Dt;
            // The server's part, as TripRunner does it.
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
                    ride.Begin(new RideNews(9, 7, Way, 1, 2, entrance.Stands - ship, ahead, radius, radius, speed, speed, 1000, seconds, 0) { Middle = new Spot(0, 0, 0) });
                    (inLane, takenIn, ship) = (true, time, TransitLanes.PositionOf(7));
                }
            }
            else if (inLane && time - takenIn >= seconds)
                (inLane, isOut, ship) = (false, true, exit.Stands - Way * (ahead + further));
            else if (isOut)
                ship += Way * speed * Dt;
            ride.Emerging = isOut && Vector3D.Dot(ship - exit.Stands, Way) < half;
            // The player's.
            Vector3D eye = ship + Way * along + Up * up;
            bool alive = ride.Tick(time, eye, Mouths, out RideFrame f);
            bool tinted = tunnel.Shown && (BitConverter.SingleToUInt32Bits(tunnel.Size) & 0x22FC) == 0x200; // (as WormholePixel.hlsl tells it)
            double pastEnd = tunnel.Shown && tunnel.Anchor == TunnelAnchor.Exit ? Vector3D.Dot(eye - tunnel.At, tunnel.Axis) : double.NaN; // (how far the eye is past the end it is drawn)
            frames.Add(new Frame(i, inLane, eye, ride.HeardAt(1) ?? entrance.Stands, ride.HeardAt(2) ?? exit.Stands, tunnel.Shown, tinted, f.Hidden, Vector3D.Dot(eye - exit.Stands, Way), pastEnd));
            if (!alive)
                break;
        }
        return frames;
    }

    public static IEnumerable<object[]> Ships() =>
        from s in new[] { (Half: 5.0, Radius: 6.25), (Half: 20.0, Radius: 25.0), (Half: 60.0, Radius: 75.0) }
        from v in new[] { (Along: 0.8, Up: 1.5), (Along: 0.0, Up: 2.0), (Along: -0.9, Up: 1.0), (Along: -2.5, Up: 5.0) } // (bow, middle, stern, and from behind it, in half lengths)
        from speed in new[] { 50.0, 100, 300 }
        select new object[] { s.Half, s.Radius, v.Along * s.Half, v.Up * s.Radius / 6.25, speed };

    /// <summary>The trip's mouths are heard from where their ends are: as the ship is moved, neither hum jumps across the world.</summary>
    [Theory, MemberData(nameof(Ships))]
    public void The_mouths_are_heard_where_they_were_as_the_ship_is_moved(double half, double radius, double along, double up, double speed)
    {
        List<Frame> trip = Trip(along, up, half, radius, speed);
        int @in = trip.FindIndex(f => f.InLane), @out = trip.FindIndex(@in, f => !f.InLane);
        Assert.True(@in > 0 && @out > @in, "the trip is flown");
        double reach = Math.Clamp(radius * 25, 1500, 6000); // (as WormholeClient has a hum: past that it is silent)
        bool Heard(Vector3D at, Vector3D eye) => (at - eye).Length() < reach;
        foreach (int moved in new[] { @in, @out })
            for (int i = moved - 3; i <= moved + 3; i++)
            {
                Frame a = trip[i - 1], b = trip[i];
                double inJump = ((b.HeardIn - b.Eye) - (a.HeardIn - a.Eye)).Length(), outJump = ((b.HeardOut - b.Eye) - (a.HeardOut - a.Eye)).Length();
                double allowed = 2.5 * speed * Dt + 1;
                // (Only where it can be heard, before or after: deep in the lane the exit races up from kilometres off, and the real one is a world away.)
                Assert.True(inJump < allowed || !Heard(a.HeardIn, a.Eye) && !Heard(b.HeardIn, b.Eye), $"the entrance's hum jumped {inJump:0.0} m at frame {i - moved} of the {(moved == @in ? "move in" : "move out")}");
                Assert.True(outJump < allowed || !Heard(a.HeardOut, a.Eye) && !Heard(b.HeardOut, b.Eye), $"the exit's hum jumped {outJump:0.0} m at frame {i - moved} of the {(moved == @in ? "move in" : "move out")}");
            }
        Assert.True(Heard(trip[@in].HeardIn, trip[@in].Eye) && Heard(trip[@out].HeardOut, trip[@out].Eye), "both are within hearing as the ship is moved");
        // And in the lane the entrance falls away behind and the exit comes up ahead, as they are drawn.
        Assert.True((trip[@in + 120].HeardIn - trip[@in + 120].Eye).Length() > (trip[@in].HeardIn - trip[@in].Eye).Length());
        Assert.True((trip[@out - 1].HeardOut - trip[@out - 1].Eye).Length() < (trip[@out - 120].HeardOut - trip[@out - 120].Eye).Length());
    }

    /// <summary>Out of the lane, and for any other mouth, there is nothing to hear from elsewhere.</summary>
    [Fact]
    public void Only_the_trips_own_mouths_and_only_in_the_lane_are_heard_from_its_ends()
    {
        var ride = new RideView(new FieldMaterial(), new SoundBoard(), null, 1f);
        var exit = new MouthView(new Vector3D(0, 0, -1e6), Way, 60);
        ride.Begin(new RideNews(4, 12, Way, 1, 2, new Spot(0, 0, 50), 110, 60, 60, 100, 100, 1000, 10, 0));
        ride.Tick(50, TransitLanes.PositionOf(12), id => id == 2 ? exit : null, out _);
        Assert.NotNull(ride.HeardAt(1));
        Assert.NotNull(ride.HeardAt(2));
        Assert.Null(ride.HeardAt(3));
        ride.Tick(61, exit.Stands - Way * 100, id => id == 2 ? exit : null, out _);
        Assert.Null(ride.HeardAt(1));
        Assert.Null(ride.HeardAt(2));
        // Nor the far end of the dark passage, which nobody comes out of.
        var dark = new RideView(new FieldMaterial(), new SoundBoard(), null, 1f, new FieldMaterial());
        dark.Begin(new RideNews(5, 13, Way, 1, 2, new Spot(0, 0, 50), 110, 60, 60, 15, 50, 1000, 40, 0) { Dark = true });
        dark.Tick(50, TransitLanes.PositionOf(13), _ => null, out _);
        Assert.Null(dark.HeardAt(2));
    }

    /// <summary>
    /// Going in while the opening still tears (or already fails), the tunnel begins in its colours: they are gone before the ship is
    /// taken into its lane, where they can't go along, so it never turns blue from one frame to the next.
    /// </summary>
    [Theory]
    [InlineData(5, 6.25, 4, 50, 0.6)]
    [InlineData(5, 6.25, 4, 100, 0.8)]
    [InlineData(5, 6.25, -4, 300, 0.8)]
    [InlineData(5, 6.25, 0, 100, 1.4)]     // racing through as it closes
    [InlineData(20, 25, 18, 100, 0.8)]
    [InlineData(60, 75, 55, 50, 0.7)]
    public void The_colours_of_a_tearing_opening_are_gone_before_the_ship_is_moved(double half, double radius, double along, double speed, double stage)
    {
        List<Frame> trip = Trip(along, 1, half, radius, speed, stage: stage);
        int @in = trip.FindIndex(f => f.InLane);
        Assert.Contains(trip.Take(@in), f => f.Tinted);   // it does begin in them
        Assert.False(trip[@in - 1].Tinted, "still in the opening's colours on the last frame before the move");
        Assert.DoesNotContain(trip.Skip(@in), f => f.Tinted);
    }

    /// <summary>
    /// The ship comes out a few metres further back than its trip had it, small and fast, so the view is through within the moment the
    /// drawn exit takes to settle: until it is past the real opening it stays in the tunnel, and never has the exit's own back before it.
    /// </summary>
    [Theory]
    [InlineData(5, 6.25, 4, 100, 3)]
    [InlineData(5, 6.25, 4, 300, 8)]
    [InlineData(5, 6.25, -4, 50, 2)]
    [InlineData(20, 25, 18, 300, 5)]
    [InlineData(20, 25, 18, 100, -5)]   // (and a little further forward)
    public void Behind_the_real_exit_it_is_always_the_tunnel(double half, double radius, double along, double speed, double further)
    {
        List<Frame> trip = Trip(along, 1, half, radius, speed, further: further);
        int @out = trip.FindIndex(trip.FindIndex(f => f.InLane), f => !f.InLane);
        foreach (Frame f in trip.Skip(@out).Where(f => f.ExitDepth < 0))
            Assert.True(f.Tunnel && f.Hidden == 2, $"{-f.ExitDepth:0.00} m behind the exit with {(f.Tunnel ? "" : "no tunnel and ")}the exit {(f.Hidden == 2 ? "hidden" : "shown from behind")}, frame {f.Index - @out} out");
        // And never from past the end it is drawn: from there the shader draws the tunnel from the inside, all over the screen.
        foreach (Frame f in trip.Skip(@out).Where(f => !double.IsNaN(f.PastEnd)))
            Assert.True(f.PastEnd < 0, $"the view is {f.PastEnd:0.00} m past the exit's end as it is drawn, {-f.ExitDepth:0.00} m behind the real one, frame {f.Index - @out} out");
        Assert.Contains(trip.Skip(@out), f => f.ExitDepth > 0 && !f.Tunnel);   // and it does come out
    }
}
