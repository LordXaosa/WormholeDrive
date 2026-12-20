using Keen.VRage.Library.Mathematics;
using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

/// <summary>A flame or a fire on a ship that goes through an opening of 50 m, whose hidden room is 3 radii deep and 1.1 wide.</summary>
public class GoneInTests
{
    private static readonly Vector3D Way = new(0, 0, -1);
    private static readonly Vector3D Flame = new(0, 0, -30);
    private const double Radius = 50, Deep = 3, Wide = 1.1;

    private static bool Hidden(Vector3D eye, Vector3D at, bool aboard = false, double deep = Deep) => GoneIn.Hidden(eye, at, Way, Radius, deep, Wide, aboard);

    [Fact]
    public void Gone_in_and_seen_past_the_edge_it_is_hidden() => Assert.True(Hidden(new Vector3D(300, 0, 60), Flame));

    [Fact]
    public void Looked_at_through_the_opening_it_is_seen() => Assert.False(Hidden(new Vector3D(0, 0, 200), Flame));

    [Fact]
    public void From_behind_the_opening_it_is_hidden_as_the_hull_is() => Assert.True(Hidden(new Vector3D(0, 0, -400), Flame));

    [Fact]
    public void Those_aboard_with_their_eyes_in_the_tunnel_see_it() => Assert.False(Hidden(new Vector3D(0, 0, -20), Flame, aboard: true));

    [Fact]
    public void Those_aboard_who_look_from_outside_past_the_edge_do_not() => Assert.True(Hidden(new Vector3D(300, 0, 60), Flame, aboard: true));

    [Fact]
    public void Still_in_front_of_the_opening_it_is_seen() => Assert.False(Hidden(new Vector3D(300, 0, 60), new Vector3D(0, 0, 10)));

    [Fact]
    public void Outside_the_room_it_is_none_of_the_ship()
    {
        Assert.False(Hidden(new Vector3D(300, 0, 60), new Vector3D(0, 0, -200)));          // deeper than what goes through
        Assert.False(Hidden(new Vector3D(300, 0, 60), new Vector3D(70, 0, -30)));          // beside the opening, not in it
        Assert.False(Hidden(new Vector3D(300, 0, 60), Flame, deep: 0));                    // nobody has gone in yet
    }

    [Fact]
    public void One_that_is_hidden_already_stays_so_until_it_is_clearly_out()
    {
        // Seen from behind the opening it comes out through the plane: a metre's slack there.
        var behind = new Vector3D(300, 0, -100);
        var justOut = new Vector3D(0, 0, 0.5);
        Assert.False(Hidden(behind, justOut));
        Assert.True(GoneIn.Hidden(behind, justOut, Way, Radius, Deep, Wide, aboard: false, slack: 1));
        Assert.False(GoneIn.Hidden(behind, new Vector3D(0, 0, 2), Way, Radius, Deep, Wide, aboard: false, slack: 1));
        // Seen from the side it comes into sight through the opening as the look at it crosses the edge: the same there.
        var side = new Vector3D(300, 0, 60);
        var atTheEdge = new Vector3D(0, 0, -11.85);   // the look at it crosses the plane 49.5 m from the middle
        Assert.False(Hidden(side, atTheEdge));
        Assert.True(GoneIn.Hidden(side, atTheEdge, Way, Radius, Deep, Wide, aboard: false, slack: 1));
        Assert.False(GoneIn.Hidden(side, new Vector3D(0, 0, -11), Way, Radius, Deep, Wide, aboard: false, slack: 1));
    }

    [Fact]
    public void At_an_exit_what_is_still_behind_it_is_hidden_and_what_is_out_is_seen()
    {
        var back = new Vector3D(0, 0, 1);
        Assert.True(GoneIn.Hidden(new Vector3D(300, 0, -60), new Vector3D(0, 0, 30), back, Radius, Deep, Wide, aboard: false));
        Assert.False(GoneIn.Hidden(new Vector3D(300, 0, -60), new Vector3D(0, 0, -5), back, Radius, Deep, Wide, aboard: false));
    }
}
