using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class ExitCueTests
{
    private const double Opening = MouthCycle.ShipOpeningSeconds;

    /// <summary>However short or long the trip, its exit has formed and stood steady before the first ship comes out, and opened no sooner than it had to.</summary>
    [Theory]
    [InlineData(1, 4), InlineData(6, 4), InlineData(13.9, 4), InlineData(14, 4), InlineData(20, 4), InlineData(480, 4), InlineData(6, 0), InlineData(30, 25)]
    public void The_exit_is_steady_before_the_first_ship_comes_out(double trip, double spare)
    {
        var cue = new ExitCue(Opening, spare);
        foreach (double boarding in new[] { 0.5, 3, 8, 40 }) // seconds from where a ship begins to go in until it is in the tunnel
        {
            double opens = cue.AtOnce(trip) ? 0 : double.PositiveInfinity;
            double inside = Math.Max(trip, cue.Least(opens == 0 ? boarding : -1)), arrives = boarding + inside;
            for (double now = boarding; now <= arrives && now < opens; now += 1 / 60.0)
                if (cue.Due(arrives - now))
                    opens = now;
            var exit = new MouthCycle(50, Opening, double.PositiveInfinity, 10);
            Assert.True(arrives - opens - Opening >= spare - 0.05, $"it had stood for {arrives - opens - Opening:0.0} s");
            Assert.Equal(MouthPhase.Open, exit.PhaseAt(arrives - opens + 0.05));
            Assert.True(inside == trip || trip < cue.Lead && inside <= cue.Lead, "longer in there than it had to be");
            if (trip >= cue.Lead)
                Assert.InRange(arrives - opens, cue.Lead - 0.05, cue.Lead + 0.05);
            // The next ship finds the exit ready, and is in there no longer than the trip is.
            Assert.Equal(trip, Math.Max(trip, cue.Least(cue.Lead + 5)));
        }
    }

    [Fact]
    public void It_waits_for_a_ship_unless_the_trip_is_too_short_for_that()
    {
        var cue = new ExitCue(10, 4);
        Assert.False(cue.AtOnce(20) || cue.AtOnce(14));
        Assert.True(cue.AtOnce(6));
        Assert.False(cue.Due(14.5));
        Assert.True(cue.Due(14));
    }
}
