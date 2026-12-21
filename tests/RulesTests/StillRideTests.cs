using Keen.VRage.Library.Mathematics;
using WormholeDrive.Game.Client;
using WormholeDrive.Game.Effects;
using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

/// <summary>
/// Ships held steady in their lane (the ShipsSway setting off): the server flies them straight down it at the lane's steady speed, with
/// no sway and no lean, and the player's game sways and leans the tunnel round them instead, so that what they see is what they saw when the ship did. (In one collection with
/// <see cref="RideTests"/>: it reads the tunnel the ride last made.)
/// </summary>
[Collection("Ride")]
public class StillRideTests
{
    private const double Dt = 1 / 60.0;
    private static readonly Vector3D Way = new(0, 0, -1), Up = new(0, 1, 0), Right = new(1, 0, 0);
    private static readonly Course Swaying = new(-150, 480, 20, 84, 40, 11) { SpeedIn = -20, SpeedOut = -30 };

    private static void Near(Vector3D expected, Vector3D actual, double within, string what) =>
        Assert.True((expected - actual).Length() < within, $"{what}: {expected} against {actual}");

    /// <summary>The angle between two ways of facing: from the turn between them, which stays exact for the smallest of angles.</summary>
    private static double Degrees(Quaternion a, Quaternion b)
    {
        Quaternion d = Quaternion.Normalize(a) * Quaternion.Inverse(Quaternion.Normalize(b));
        return 2 * Math.Atan2(Math.Sqrt((double)d.X * d.X + (double)d.Y * d.Y + (double)d.Z * d.Z), Math.Abs(d.W)) * 180 / Math.PI;
    }

    [Fact]
    public void The_tilt_goes_both_ways()
    {
        Quaternion way = Flying.Frame(new Vector3D(0.3, -0.2, -1));
        Tilt tilt = Tilt.Of(Swaying, 7.3, way);
        Assert.False(tilt.IsNone);
        Assert.True(Tilt.Of(Swaying, 0, way).IsNone);                   // it goes in straight
        Assert.True(Tilt.Of(Swaying, Swaying.Seconds, way).IsNone);     // and comes out straight
        Vector3D pivot = new(1e6, -3e5, 2e5), spot = pivot + new Vector3D(12, -40, 7);
        Near(spot, tilt.Still(pivot, tilt.Swayed(pivot, spot)), 1e-6, "there and back");
        Near(new Vector3D(0, 0, -1), Vector3D.Transform(tilt.StillWay(new Vector3D(0, 0, -1)), tilt.Turn), 1e-6, "a way there and back");
        Assert.True(Degrees(Quaternion.Identity, tilt.Turn * tilt.Still(Quaternion.Identity)) < 1e-3);
        Assert.Equal(Tilt.Of(Swaying, 4, way), Tilt.Between(Tilt.None, Tilt.Of(Swaying, 4, way), 1));
    }

    /// <summary>
    /// A swaying ship sways and leans in a tunnel that stands still; the steady ship glides straight in a tunnel that sways and leans the other way
    /// round. Seen from aboard, every part of the tunnel is in the same place and faces the same way, all the trip long.
    /// </summary>
    [Fact]
    public void The_tunnel_stands_to_a_still_ship_as_it_did_to_one_that_swayed()
    {
        Quaternion way = Flying.Frame(new Vector3D(0.2, 0.1, -1));
        Vector3D lane = TransitLanes.PositionOf(3);
        var ship = new Pose(new Vector3D(4, -2, 30), Flying.Frame(new Vector3D(0.2, 0.1, -1)));   // the leading ship's root, from the middle
        Vector3D[] tunnel = [lane + Vector3D.Transform(new Vector3D(84, 0, -300), way), lane + Vector3D.Transform(new Vector3D(-20, 60, 900), way)];
        for (double t = 0; t <= Swaying.Seconds; t += 0.25)
        {
            double along = Swaying.Along(t, false);
            Pose swayed = Flying.At(Swaying, t, along, way, ship), still = Flying.At(Swaying, t, along, way, ship, still: true);
            Assert.Equal(Quaternion.Normalize(ship.Turn), Quaternion.Normalize(still.Turn));   // the steady ship never turns
            Vector3D middle = Vector3D.Transform(new Vector3D(0, 0, -along), way);              // nor sways off the lane's line
            Near(middle + ship.At, still.At, 1e-6, "the steady ship");
            Tilt tilt = Tilt.Of(Swaying, t, way);
            foreach (Vector3D spot in tunnel)
            {
                Vector3D seenThen = Vector3D.Transform(spot - lane - swayed.At, Quaternion.Inverse(swayed.Turn));
                Vector3D seenNow = Vector3D.Transform(tilt.Still(lane + middle, spot) - lane - still.At, Quaternion.Inverse(still.Turn));
                Near(seenThen, seenNow, 1e-3, $"a spot on the tunnel {t:0.00} s in");
            }
            Quaternion facedThen = Quaternion.Inverse(swayed.Turn) * way, facedNow = Quaternion.Inverse(still.Turn) * tilt.Still(way);
            Assert.True(Degrees(facedThen, facedNow) < 0.01, $"the tunnel faces another way {t:0.00} s in");
        }
    }

    /// <summary>
    /// On its own, a steady ship changes from its speed in to the lane's steady speed as before, glides on at exactly that speed, never turning,
    /// which nobody aboard can feel, and changes to its exit speed only at the end.
    /// </summary>
    [Theory]
    [InlineData(20, 80, 60), InlineData(6, 40, 120), InlineData(90, 150, 30)]
    public void A_ship_alone_glides_at_one_steady_speed_between_going_in_and_coming_out(double seconds, double speedIn, double speedOut)
    {
        const double cruise = 100;
        Bubble bubble = Bubble.Round([(new Vector3D(0, 0, 0), 20)]);
        Course course = Course.Join([], bubble, seconds, 60, 20, 5, speedIn - cruise, speedOut - cruise);
        double Along(double t) => cruise * t + course.Along(t, false);
        double ease = Math.Min(1.5, 0.25 * seconds);
        for (double t = ease; t <= seconds - ease - 0.1; t += 0.1)
            Assert.Equal(cruise, (Along(t + 0.1) - Along(t)) / 0.1, 6);
        Assert.Equal(speedIn, (Along(1e-4) - Along(0)) / 1e-4, 0);
        Assert.Equal(speedOut, (Along(seconds) - Along(seconds - 1e-4)) / 1e-4, 0);
        var ship = new Pose(new Vector3D(3, 1, 20), Quaternion.CreateFromYawPitchRoll(0.2f, 0, 0));
        for (double t = 0; t <= seconds; t += 0.5)
        {
            Pose p = Flying.At(course, t, Along(t), Quaternion.Identity, ship, still: true);
            Assert.Equal(ship.Turn, p.Turn);                                                    // never turns
            Near(new Vector3D(0, 0, -Along(t)) + ship.At, p.At, 1e-9, "straight down the lane"); // never sways
        }
    }

    /// <summary>Held steady, those who went in later still come up out of the mist to their places behind the others, and nobody ever touches.</summary>
    [Theory]
    [InlineData(8), InlineData(30), InlineData(80)]
    public void Followers_still_catch_up_and_never_touch(double seconds)
    {
        const double radius = 84;
        Bubble[] hulls = [Box(10, 10, 80), Box(10, 5, 15), Box(60, 30, 100), Box(80, 5, 20), Box(5, 5, 5)];
        double[] half = [40, 7.5, 50, 10, 2.5], starts = [0, 1.5, 3, 3.5, 5];
        var inside = new List<(double Start, Course Course, Bubble Bubble)>();
        int next = 0;
        for (double now = 0; now < 5 + seconds; now += 0.05)
        {
            inside.RemoveAll(s => now - s.Start >= seconds);
            while (next < hulls.Length && now >= starts[next])
            {
                Course course = Course.Join(inside.Select(s => (s.Course, s.Bubble)).ToList(), hulls[next], seconds, radius, half[next], next * 17, (next % 3) * 60 - 60, (next % 4) * 40 - 50);
                if (inside.Count > 0)
                {
                    Assert.True(inside[^1].Course.Home - course.Along(0, false) > 0.6 * Course.Mist(radius), "a newcomer starts in the mist");
                    Assert.Equal(course.Home, course.Along(course.Gliding, false), 0);   // and comes up to its place
                }
                inside.Add((now, course, hulls[next]));
                next++;
            }
            // (The lane's steady speed is the same for all of them: only their courses part them. Straight down the middle, no sway.)
            for (int i = 0; i < inside.Count; i++)
                for (int j = i + 1; j < inside.Count; j++)
                {
                    Vector3D a = new(0, 0, inside[i].Course.Along(now - inside[i].Start, i == 0)), b = new(0, 0, inside[j].Course.Along(now - inside[j].Start, false));
                    Assert.False(inside[i].Bubble.Touches(inside[j].Bubble, b - a), $"two ships touch at {now:0.00} s");
                }
        }
    }

    private static Bubble Box(double x, double y, double z)
    {
        var all = new List<(Vector3D, double)>();
        for (double a = -x / 2 + 1.25; a <= x / 2 - 1.2; a += 2.5)
            for (double b = -y / 2 + 1.25; b <= y / 2 - 1.2; b += 2.5)
                for (double c = -z / 2 + 1.25; c <= z / 2 - 1.2; c += 2.5)
                    all.Add((new Vector3D(a, b, c), 2.17));
        return Bubble.Round(all);
    }

    /// <summary>A steady ship's place in its lane tells how far it had come, as ever: it goes on from where a save caught it, held steady still.</summary>
    [Theory]
    [InlineData(1), InlineData(7), InlineData(14), InlineData(21), InlineData(27)]
    public void Steady_ships_go_on_from_where_a_save_caught_them(double saved)
    {
        static TripNote Note(double entered, double home, double behind) =>
            new(entered, 20, 100, home, behind, 105, 40, 3, -40, -24, false, new Spot(0, 0, 0), 105, 76, 2000, [], []) { Still = true };
        TripNote[] convoy = [Note(0, 0, 0), Note(4, -153, 560), Note(9, -440, 560)];
        TripNote[] found = convoy.Where(n => saved >= n.Entered && saved < n.Entered + n.Seconds).Reverse().ToArray();
        var match = Resume.Match(convoy, found.Select(n => n.Along(saved)).ToList());
        Assert.NotNull(match);
        for (int i = 0; i < found.Length; i++)
        {
            Assert.Same(found[i], match[i].Note);
            Assert.True(match[i].Note.Still);
            Assert.Equal(saved - found[i].Entered, match[i].Elapsed, 1);
        }
    }

    [Fact]
    public void The_journal_says_which_trips_were_held_steady_and_an_older_one_reads_as_before()
    {
        string file = Path.Combine(Path.GetTempPath(), $"wormhole-steady-{Guid.NewGuid():N}.json");
        try
        {
            var note = new TripNote(2, 20, 100, 0, 0, 105, 40, 3, -40, -24, false, new Spot(0, 0, 0), 105, 76, 2000, [], []);
            new TripJournal(file).Record(7, new TripEnd(new Spot(1, 2, 3), new Spot(0, 0, -1), 76) { Notes = [note with { Still = true }, note] }, 8);
            TripNote[] again = TripJournal.Read(file).EndOf(7)!.Notes!;
            Assert.True(again[0].Still);
            Assert.False(again[1].Still);
            // A note written before there was ShipsSway: it swayed.
            var old = new TripJournal("unused", eager: false);
            Assert.True(old.LoadFrom(File.ReadAllText(file).Replace(",\"Still\":true", "").Replace(",\"Still\":false", "")));
            Assert.All(old.EndOf(7)!.Notes!, n => Assert.False(n.Still));
        }
        finally { File.Delete(file); }
    }

    [Fact]
    public void The_course_travels_with_the_ride()
    {
        var ride = new RideNews(9, 7, new Spot(0, 0, -1), 1, 2, new Spot(0, 0, 50), 60, 60, 60, 80, 80, 1000, 20, 0) { Still = Swaying };
        RideNews back = News.Parse(new News { Ride = ride }.ToJson())!.Ride!;
        Assert.Equal(Swaying, back.Still);
        Assert.Null(News.Parse(new News { Ride = ride with { Still = null } }.ToJson())!.Ride!.Still);
        // A server older than 0.8.23 says nothing of it.
        Assert.Null(News.Parse("""{"V":11,"Ride":{"Id":9,"Lane":7,"Axis":{"X":0,"Y":0,"Z":-1},"Entrance":1,"Exit":2,"From":{"X":0,"Y":0,"Z":50},"Ahead":60,"Radius":60,"ExitRadius":60,"SpeedIn":80,"SpeedOut":80,"Kilometres":1000,"Seconds":20,"Age":0}}""")!.Ride!.Still);
    }

    /// <summary>One frame of a ride as the player sees it from aboard: the tunnel's box in the ship's own directions.</summary>
    private sealed record Aboard(bool Shown, Vector3D Box, Quaternion Faces, float Size, uint State, Vector3D Way);

    /// <summary>A whole trip through the plugin's own ride code, the ship swaying and leaning for real, or held steady and told its course.</summary>
    private static List<Aboard> Ride(bool still, Vector3D eyeAboard)
    {
        const double half = 40, radius = 84, speed = 80, seconds = 20;
        var entrance = new MouthView(new Vector3D(1e6, 2e5, -3e5), Way, radius);
        var exit = new MouthView(new Vector3D(1e6, 2e5, -3e5 - 1e6), Way, radius);
        MouthView? Mouths(long id) => id == 1 ? entrance : id == 2 ? exit : null;
        var view = new RideView(new FieldMaterial(), new SoundBoard(), null, 1f);
        TunnelView tunnel = TunnelView.Last!;
        Quaternion way = Flying.Frame(Way);
        Course course = Swaying with { Seconds = seconds };
        double deep = Doorway.Deep(radius);
        Vector3D middle = entrance.Stands + Right * 3 - Way * (half + speed * 2);
        Quaternion turn = Quaternion.Identity;
        bool inLane = false, isOut = false, boarded = false;
        double takenIn = 0;
        var seen = new List<Aboard>();
        for (double time = 100; time < 100 + 3 + seconds + 10; time += Dt)
        {
            if (!inLane && !isOut)
            {
                middle += Way * speed * Dt;
                double depth = Vector3D.Dot(middle - entrance.Stands, Way);
                if (!boarded && depth + half > -(speed + 25))
                {
                    boarded = true;
                    view.Board(new BoardingNews(1, half, true));
                }
                if (depth >= half + deep)
                {
                    var news = new RideNews(9, 7, Way, 1, 2, entrance.Stands - middle, half + deep, radius, radius, speed, speed, 1000, seconds, 0)
                        { Start = course.Along(0, false), Middle = new Spot(0, 0, 3), Still = still ? course : null };
                    (inLane, takenIn, middle) = (true, time, TransitLanes.PositionOf(7) + Way * course.Along(0, false));
                    view.Begin(news);
                }
            }
            else if (inLane && time - takenIn >= seconds)
                (inLane, isOut, middle, turn) = (false, true, exit.Stands - Way * (half + deep), Quaternion.Identity);
            else if (inLane)
            {
                double t = time - takenIn;
                Pose p = Flying.At(course, t, 100 * t + course.Along(t, false), way, new Pose(default, Quaternion.Identity), still: still);
                (middle, turn) = (TransitLanes.PositionOf(7) + p.At, p.Turn);
            }
            else
                middle += Way * speed * Dt;
            Vector3D eye = middle + Vector3D.Transform(eyeAboard, turn);
            var root = new Pose(middle + Vector3D.Transform(new Vector3D(0, 0, -3), turn), turn);   // (Middle is 3 m behind it, in its own directions)
            bool alive = view.Tick(time, eye, Mouths, out _, root);
            Quaternion back = Quaternion.Inverse(turn);
            seen.Add(new Aboard(tunnel.Shown, Vector3D.Transform(tunnel.At - eye, back), Quaternion.Normalize(back * tunnel.Turned * Flying.Frame(tunnel.Axis)), tunnel.Size, tunnel.State,
                Vector3D.Transform(view.Way, back)));
            if (!alive)
                break;
        }
        return seen;
    }

    [Theory]
    [InlineData(0, 2, 30), InlineData(15, -4, -20), InlineData(-30, 8, 60)]
    public void From_aboard_the_ride_looks_the_same_held_steady(double x, double y, double z)
    {
        var eye = new Vector3D(x, y, z);
        List<Aboard> then = Ride(still: false, eye), now = Ride(still: true, eye);
        Assert.Equal(then.Count, now.Count);
        int leaning = 0;
        for (int i = 0; i < then.Count; i++)
        {
            Aboard a = then[i], b = now[i];
            Assert.Equal(a.Shown, b.Shown);
            if (!a.Shown)
                continue;
            Assert.Equal((a.Size, a.State), (b.Size, b.State));
            Near(a.Box, b.Box, 0.02, $"the tunnel from aboard, frame {i}");
            Assert.True(Degrees(a.Faces, b.Faces) < 0.01, $"the tunnel faces another way from aboard, frame {i}");
            Near(a.Way, b.Way, 1e-4, $"the way of travel from aboard, frame {i}");
            leaning += Degrees(Quaternion.Identity, a.Faces * Quaternion.Inverse(Flying.Frame(Way))) > 1 ? 1 : 0;
        }
        Assert.True(leaning > 60, "the tunnel leant round the ship at all");
    }
}
