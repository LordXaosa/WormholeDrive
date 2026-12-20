using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

/// <summary>The camera goes back to straight ahead whenever its mode changes, so on a trip and after it, it must not.</summary>
public class ModeHoldTests
{
    [Fact]
    public void A_seat_keeps_its_mode_while_the_gyros_are_off()
    {
        var hold = new ModeHold(true);
        object seat = new();
        Assert.True(hold.Steady(seat, true, held: false));
        Assert.True(hold.Steady(seat, false, held: true));   // in the tunnel
        Assert.True(hold.Steady(seat, true, held: true));    // out of it
        Assert.True(hold.Steady(seat, true, held: false));   // and the hold is over
        Assert.False(hold.Steady(seat, false, held: false)); // gyros really gone
    }

    /// <summary>Got up in the tunnel and sat down again: the game makes the seat's parts anew, with the gyros off.</summary>
    [Fact]
    public void Sitting_down_on_the_way_changes_nothing_when_the_trip_is_over()
    {
        ModeHold seats = new(true), views = new(null);
        object before = new(), seat = new(), view = new();
        seats.Steady(before, true, held: false);
        bool steers = seats.Steady(seat, false, held: true);
        Assert.True(steers);
        Assert.False(views.Steady(view, false, held: true)); // (asked before the seat has said anything)
        Assert.True(views.Steady(view, steers, held: true)); // from here on it must stay as it is
        foreach ((bool gyros, bool held) in new[] { (false, true), (true, true), (true, false), (true, false) })
            Assert.True(views.Steady(view, seats.Steady(seat, gyros, held), held));
    }

    [Fact]
    public void A_seat_that_never_steers_by_the_mouse_is_left_alone()
    {
        ModeHold seats = new(true), views = new(null);
        object bench = new();
        foreach (bool held in new[] { true, true, false })
            Assert.False(views.Steady(bench, false, held));
        seats.Steady(new object(), false, held: false);         // a ship without gyros
        Assert.False(seats.Steady(new object(), false, held: true));
    }
}
