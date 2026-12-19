using WormholeDrive.Rules;
using Xunit;

public class ArcStormTests
{
    private static int Count(double stage, double seconds, int seed = 1)
    {
        var storm = new ArcStorm(new Random(seed));
        int strikes = 0;
        for (double t = 0; t < seconds; t += 1 / 60.0)
            if (storm.Advance(stage, 1 / 60.0))
                strikes++;
        return strikes;
    }

    [Fact]
    public void Bolts_are_rare_while_it_holds_and_frequent_as_it_gives_way()
    {
        int holding = Count(1, 200), failing = Count(1.9, 200);
        Assert.InRange(holding, 5, 35);       // about one every twelve seconds
        Assert.True(failing > 3 * holding);
    }

    [Fact]
    public void Space_ripping_always_strikes()
    {
        var storm = new ArcStorm(new Random(3));
        storm.Advance(0.37, 0.016);
        Assert.True(storm.Advance(0.39, 0.016));
        Assert.NotNull(storm.Current);
    }

    [Fact]
    public void A_bolt_lives_a_moment()
    {
        var storm = new ArcStorm(new Random(5));
        storm.Advance(0.37, 0.016);
        storm.Advance(0.39, 0.016);
        for (int i = 0; i < 40; i++)
            storm.Advance(1, 1 / 60.0);
        Assert.Null(storm.Current);
    }
}
