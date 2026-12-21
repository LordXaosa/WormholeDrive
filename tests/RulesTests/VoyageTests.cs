using Keen.VRage.Library.Mathematics;
using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class VoyageTests
{
    private static Voyage Trip(double km = 1000, double start = 500) =>
        new(new JumpPath(default, new Vector3D(0, 0, -1), km * 1000), start, 100_000, 2, graceSeconds: 3, inputHoldSeconds: 0.25);

    [Fact]
    public void A_thousand_kilometres_take_ten_seconds()
    {
        Voyage trip = Trip();
        Assert.Equal(10, trip.Seconds, 9);
        Assert.Equal(VoyageEnd.None, trip.Step(509.99, false));
        Assert.Equal(VoyageEnd.Arrived, trip.Step(510, false));
        Assert.Equal(-500_000, trip.PositionAt(505).Z, 3);
    }

    [Fact]
    public void A_short_hop_still_takes_the_minimum() => Assert.Equal(2, Trip(km: 5).Seconds);

    [Fact]
    public void Holding_the_stick_while_flying_in_is_forgiven_if_let_go_in_time()
    {
        Voyage trip = Trip();
        for (double t = 500; t < 502.9; t += 1 / 60.0) Assert.Equal(VoyageEnd.None, trip.Step(t, true));
        for (double t = 502.9; t < 509.9; t += 1 / 60.0) Assert.Equal(VoyageEnd.None, trip.Step(t, false));
    }

    [Fact]
    public void A_throttle_held_all_the_way_in_never_takes_it_out()
    {
        Voyage trip = Trip();
        for (double t = 500; t < 509.99; t += 1 / 60.0) Assert.Equal(VoyageEnd.None, trip.Step(t, true));
    }

    [Fact]
    public void Let_go_and_then_held_on_purpose_it_leaves_the_wormhole_there()
    {
        Voyage trip = Trip();
        Assert.Equal(VoyageEnd.None, trip.Step(503, false));
        double t = 504;
        while (trip.Step(t, true) == VoyageEnd.None) t += 1 / 60.0;
        Assert.InRange(t, 504.25, 504.3);
        Assert.Equal(-(t - 500) * 100_000, trip.PositionAt(t).Z, 3);
    }

    [Fact]
    public void Reaching_for_the_throttle_just_before_the_exit_changes_nothing()
    {
        Voyage trip = Trip();
        trip.Step(503, false);
        for (double t = 507.01; t < 509.99; t += 1 / 60.0) Assert.Equal(VoyageEnd.None, trip.Step(t, true));
    }

    [Fact]
    public void A_bumped_key_does_not_count()
    {
        Voyage trip = Trip();
        Assert.Equal(VoyageEnd.None, trip.Step(505, true));
        Assert.Equal(VoyageEnd.None, trip.Step(505.2, true));
        Assert.Equal(VoyageEnd.None, trip.Step(505.21, false));
        Assert.Equal(VoyageEnd.None, trip.Step(505.4, true));
        Assert.Equal(VoyageEnd.LeftEarly, trip.Step(505.65, true));
    }

    [Fact]
    public void Arriving_wins_over_steering() => Assert.Equal(VoyageEnd.Arrived, Trip().Step(510, true));

    [Fact]
    public void Lanes_are_handed_out_in_turn_and_found_again()
    {
        var lanes = new TransitLanes(4094);
        Assert.Equal((4094, 4095, 0), (lanes.Take(), lanes.Take(), lanes.Take()));
        Assert.False(lanes.TryTake(0));
        lanes.Release(4094);
        Assert.Equal(1, lanes.Take());
        Assert.Equal(4095, TransitLanes.LaneAt(TransitLanes.PositionOf(4095) + new Vector3D(5000, -500, 20)));
        Assert.Equal(-1, TransitLanes.LaneAt(new Vector3D(4e6, 1e6, 0)));
        Assert.Equal(-1, TransitLanes.LaneAt(TransitLanes.PositionOf(10) - new Vector3D(0, TransitLanes.Spacing, 0))); // (below the block: lane 10 is in its bottom row)
        Assert.Equal(26, TransitLanes.LaneAt(TransitLanes.PositionOf(10) + new Vector3D(0, TransitLanes.Spacing, 0))); // (the next row up)
    }

    [Fact]
    public void A_journal_remembers_where_a_lane_comes_out()
    {
        string file = Path.Combine(Path.GetTempPath(), $"wormhole-journal-{Guid.NewGuid():N}.json");
        try
        {
            new TripJournal(file).Record(7, new TripEnd(new Spot(1, 2, 3), new Spot(0, 0, -1), 100), 8);
            var again = TripJournal.Read(file);
            Assert.Equal((new Spot(1, 2, 3), 8), (again.EndOf(7)!.Exit, again.NextLane));
            Assert.Null(again.EndOf(6));
            File.WriteAllText(file, "{ broken");
            Assert.Null(TripJournal.Read(file).EndOf(7));
        }
        finally { File.Delete(file); }
    }
}
