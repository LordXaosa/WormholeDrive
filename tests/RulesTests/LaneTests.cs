using Keen.VRage.Library.Mathematics;
using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class LaneTests
{
    /// <summary>A gate so busy that its tunnel never empties, for a day: every ship stays in the lane it is in, whichever way the tunnel runs.</summary>
    [Theory]
    [InlineData(20, 100), InlineData(480, 110), InlineData(1200, 100), InlineData(14_400, 110)]
    public void No_ship_ever_flies_out_of_its_lane(double seconds, double wanted)
    {
        double dug = double.NaN, cruise = 0;
        int tunnels = 0;
        for (double now = 0; now < 86_400; now += Math.Min(seconds / 3, 60))
        {
            if (double.IsNaN(dug) || !TransitLanes.MayJoin(cruise, now - dug, seconds))
            {
                (dug, cruise) = (now, TransitLanes.Cruise(wanted, seconds));
                tunnels++;
            }
            double furthest = cruise * (now - dug + seconds);
            foreach (Vector3D way in new[] { Vector3D.Right, Vector3D.Up, Vector3D.Forward })
                Assert.Equal(10, TransitLanes.LaneAt(TransitLanes.PositionOf(10) + way * (furthest + 5000)));
        }
        Assert.InRange(tunnels, 1, 86_400 / seconds * 10 + 1);
        Assert.True(TransitLanes.MayJoin(TransitLanes.Cruise(wanted, seconds), 0, seconds), "not even the first ship may use it");
    }

    [Fact]
    public void An_ordinary_trip_flies_at_the_speed_the_rules_say() => Assert.Equal(100, TransitLanes.Cruise(100, 480));
    [Fact]
    public void Every_lane_is_found_where_it_is_and_nowhere_else()
    {
        var seen = new HashSet<Vector3D>();
        for (int lane = 0; lane < TransitLanes.Capacity; lane++)
        {
            Vector3D middle = TransitLanes.PositionOf(lane);
            Assert.True(seen.Add(middle));
            Assert.Equal(lane, TransitLanes.LaneAt(middle));
            Assert.Equal(lane, TransitLanes.LaneAt(middle + new Vector3D(TransitLanes.Room, -TransitLanes.Room, TransitLanes.Room)));
        }
        Assert.Equal(-1, TransitLanes.LaneAt(Vector3D.Zero));
        Assert.Equal(-1, TransitLanes.LaneAt(TransitLanes.PositionOf(0) - new Vector3D(TransitLanes.Spacing)));
    }

    /// <summary>TeleportTest: a person's body is drawn right 10,000 km and 1 million km from the world's centre, and comes apart at 50 million km.</summary>
    [Fact]
    public void Every_lane_is_where_bodies_still_hold_together()
    {
        for (int lane = 0; lane < TransitLanes.Capacity; lane++)
            Assert.InRange(TransitLanes.PositionOf(lane).Length(), 1e7, 1e9);
        Assert.Equal(-1, TransitLanes.OldLaneAt(TransitLanes.PositionOf(5)));
    }

    /// <summary>The game's sectors reach 746 km out towards +Z (and nowhere else near): every lane, with all its room, stays thousands of km clear of them.</summary>
    [Fact]
    public void The_lanes_stand_well_away_from_every_sector()
    {
        Assert.True(TransitLanes.Block.Min.Z > 5e6, $"block begins at {TransitLanes.Block.Min.Z / 1000:0} km on Z");
        for (int lane = 0; lane < TransitLanes.Capacity; lane++)
            Assert.True(TransitLanes.PositionOf(lane).Z - TransitLanes.Spacing / 2 > 5e6);
    }

    [Fact]
    public void What_stood_in_an_old_lane_comes_to_the_same_place_in_the_same_lane()
    {
        Vector3D old = TransitLanes.OldOrigin + new Vector3D(TransitLanes.Spacing * 36 + 1234.5, -50, 77);
        Assert.Equal(36, TransitLanes.OldLaneAt(old));
        Assert.Equal(-1, TransitLanes.LaneAt(old));
        Vector3D now = TransitLanes.FromOldLane(old, 36);
        Assert.Equal(36, TransitLanes.LaneAt(now));
        Vector3D off = now - TransitLanes.PositionOf(36);
        Assert.Equal(1234.5, off.X, 3);
        Assert.Equal(-50, off.Y, 3);
        Assert.Equal(77, off.Z, 3);
    }

    [Fact]
    public void A_lane_with_something_in_it_is_passed_over_and_used_only_when_no_clear_one_is_near()
    {
        var lanes = new TransitLanes(10);
        Assert.Equal(12, lanes.Take(l => l != 10 && l != 11, out bool blocked));
        Assert.False(blocked);
        Assert.Equal(13, lanes.Take(_ => true, out _));
        Assert.Equal(14, lanes.Take(_ => false, out blocked)); // nothing clear: the first free one all the same
        Assert.True(blocked);
        lanes.Release(12);
        Assert.Equal(15, lanes.Take(_ => true, out _)); // handed out in turn: a lane comes round again only much later
    }
}
