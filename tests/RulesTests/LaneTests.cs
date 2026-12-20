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
}
