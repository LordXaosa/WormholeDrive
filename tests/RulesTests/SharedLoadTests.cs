using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class SharedLoadTests
{
    private static readonly WormholeConfig Defaults = new();

    [Theory]
    [InlineData(100, 500, 500, 50, 50, 0)]   // both can: half each
    [InlineData(100, 20, 500, 20, 80, 0)]    // one runs low: the other takes over what it leaves
    [InlineData(100, 500, 0, 100, 0, 0)]     // one has stopped: the other carries it alone
    [InlineData(100, 30, 40, 30, 40, 30)]    // the two together can't
    [InlineData(0, 10, 10, 0, 0, 0)]
    [InlineData(100, -5, 500, 0, 100, 0)]
    public void Two_stations_carry_one_gate(double need, double a, double b, double fromA, double fromB, double missing) => Assert.Equal((fromA, fromB, missing), SharedLoad.Draw(need, a, b));

    [Fact]
    public void Nobody_ever_gives_more_than_they_have_or_than_it_takes()
    {
        var random = new Random(5);
        for (int i = 0; i < 5000; i++)
        {
            double need = random.NextDouble() * 100, a = random.NextDouble() * 100, b = random.NextDouble() * 100;
            (double fromA, double fromB, double missing) = SharedLoad.Draw(need, a, b);
            Assert.True(fromA <= a + 1e-9 && fromB <= b + 1e-9 && fromA >= 0 && fromB >= 0);
            Assert.Equal(need, fromA + fromB + missing, 6);
            Assert.True(missing < 1e-9 || a + b < need);
        }
        Assert.Equal((0.5, 1, 0, 0), (SharedLoad.Share(true, true), SharedLoad.Share(true, false), SharedLoad.Share(false, true), SharedLoad.Share(false, false)));
    }

    /// <summary>One has no coolant and the other then stops: the gate's heat is never nobody's, or it would stand for nothing and for good.</summary>
    [Fact]
    public void The_heat_of_a_gate_is_always_somebodys()
    {
        foreach (int i in Enumerable.Range(0, 16))
        {
            bool runs = (i & 1) != 0, cools = runs && (i & 2) != 0, otherRuns = (i & 4) != 0, otherCools = otherRuns && (i & 8) != 0;
            double both = SharedLoad.ShareOfHeat(cools, runs, otherCools, otherRuns) + SharedLoad.ShareOfHeat(otherCools, otherRuns, cools, runs);
            Assert.Equal(runs || otherRuns ? 1 : 0, both);
        }
        Assert.Equal(1, SharedLoad.ShareOfHeat(cools: true, runs: true, otherCools: false, otherRuns: true)); // it has coolant, the other hasn't
        Assert.Equal(1, SharedLoad.ShareOfHeat(cools: false, runs: true, otherCools: false, otherRuns: false));
    }

    /// <summary>A whole night at a gate: one station runs out of coolant, the other takes over, and it goes out only once both are empty.</summary>
    [Fact]
    public void One_core_takes_over_from_the_other_and_the_gate_lasts_as_long_as_both_together()
    {
        var core = new CoreHeat(Defaults);
        double whole = core.HoldingGate(2000), seconds = 0;
        double[] degrees = [whole * 1800, whole * 5400];                                       // coolant for half an hour, and for an hour and a half, of the whole gate
        double hours = SharedLoad.Hours(degrees[0] / whole / 3600, degrees[1] / whole / 3600);
        HeatState[] cores = [default(HeatState) with { Load = 1 }, default(HeatState) with { Load = 1 }];
        bool[] resting = [false, false];
        double firstOut = 0;
        while (true)
        {
            for (int i = 0; i < 2; i++)
            {
                double running = whole * SharedLoad.Share(!resting[i] && !cores[i].Tripped, !resting[1 - i] && !cores[1 - i].Tripped);
                double taken = Math.Min(degrees[i], core.Wanted(cores[i], 1, running));
                degrees[i] -= taken;
                cores[i] = core.Step(cores[i], taken, 1, out bool critical, running);
                Assert.False(critical, "a core blew up");
                if (cores[i].Overloading && !resting[1 - i] && !cores[1 - i].Overloading)
                    (resting[i], cores[i], firstOut) = (true, cores[i] with { Climb = 0, Tripped = true }, seconds);
            }
            if (cores.Any(core.MustShut))
                break;
            Assert.True(++seconds < 5 * 3600);
        }
        Assert.Equal(1, resting.Count(r => r));
        Assert.InRange(firstOut, 3600 - 60, 3600 + 60);                                          // at half the load, its half hour is an hour
        Assert.InRange(seconds / 3600, hours - 0.02, hours + 0.05);
        Assert.Equal(2, hours, 6);
    }

    [Fact]
    public void A_low_station_is_only_a_warning_while_the_other_can_take_over()
    {
        var ice = new CoolantPlan(CoolantKind.Ice, null);
        Assert.Equal(NeedLevel.Short, Need.Lasting(ice, (100, 350), (2, 0)).Level);
        Assert.Equal(NeedLevel.Tight, Need.Lasting(ice, (100, 350), (2, 0), together: 30).Level);
        Assert.Equal(NeedLevel.Short, Need.Lasting(ice, (100, 350), (2, 0), together: 0.1).Level);
        Assert.Equal((NeedLevel.Fine, NeedLevel.Short), (Need.LastingTogether(30).Level, Need.LastingTogether(0.05).Level));
        Need both = Need.PowerOfBoth(3000, 1000, 1500);
        Assert.Equal(NeedLevel.Short, both.Level);
        Assert.Contains("500 kWh MISSING", both.Text);
        Assert.Equal(NeedLevel.Fine, Need.PowerOfBoth(3000, 0, 5000).Level); // either may have all of it
    }
}
