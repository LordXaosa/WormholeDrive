using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class HeatTests
{
    private static readonly WormholeConfig Rules = new();
    private static readonly CoreHeat Core = new(Rules);
    private const double Dt = 1 / 60.0;

    [Fact]
    public void Cooled_it_takes_as_long_as_the_jump_was_far()
    {
        Assert.Equal(1150, Core.ToOpen(2000));
        var state = new HeatState(Core.ToOpen(2000));
        double t = 0, used = 0;
        while (state.Hot)
        {
            double wanted = Core.Wanted(state, Dt);
            used += wanted;
            state = Core.Step(state, wanted, Dt, out bool critical);
            Assert.False(critical || state.Overloading);
            t += Dt;
        }
        Assert.InRange(t, 114, 116);
        Assert.Equal(1150, used, 1);
    }

    [Theory]
    [InlineData(10), InlineData(500), InlineData(2000), InlineData(100_000)]
    public void Left_alone_it_runs_away_but_never_in_under_a_minute(double km)
    {
        var state = new HeatState(Core.ToOpen(km));
        Assert.True(state.Degrees < Rules.CriticalHeat);
        double t = 0, first = 0;
        bool critical = false;
        while (!critical && t < 1000)
        {
            state = Core.Step(state, 0, Dt, out critical);
            if (t == 0)
                first = Core.Left(state)!.Value;
            t += Dt;
        }
        Assert.InRange(t, 60, 120);
        Assert.Equal(t, first, 0.2);
        Assert.True(state.Tripped && !state.Overloading);
        // Where nothing blows up it cools by itself, slowly, and is then ready again.
        for (t = 0; state.Hot && t < 2000; t++)
            state = Core.Step(state, 0, 1, out critical);
        Assert.InRange(t, 700, 900);
        Assert.Equal(default, state);
    }

    [Fact]
    public void Coolant_that_comes_late_still_saves_it_and_too_little_only_slows_it()
    {
        var state = new HeatState(1200);
        for (double t = 0; t < 50; t += Dt)
            state = Core.Step(state, 0, Dt, out _);
        Assert.True(state.Overloading && state.Degrees > 1500);
        HeatState half = state, full = state;
        for (double t = 0; t < 10; t += Dt)
        {
            half = Core.Step(half, Core.Wanted(half, Dt) / 2, Dt, out _);
            full = Core.Step(full, Core.Wanted(full, Dt), Dt, out _);
        }
        Assert.True(half.Overloading && full.Degrees < half.Degrees);
        Assert.False(full.Overloading);
    }

    [Fact]
    public void One_drive_works_on_a_ship()
    {
        Assert.Equal("b", OneDrive.Active([new("a", true, false, 10), new("b", false, true, 0)]));   // hot, though switched off
        Assert.Equal("b", OneDrive.Active([new("a", true, false, 10), new("b", true, false, 20)]));  // has charged the most
        Assert.Equal("a", OneDrive.Active([new("b", true, false, 0), new("a", true, false, 0)]));    // both new: always the same one
        Assert.Equal("a", OneDrive.Active([new("a", true, false, 0), new("b", false, false, 500)])); // the other is off
        Assert.Null(OneDrive.Active([new("a", false, false, 0)]));
    }

    [Theory]
    [InlineData("everyone", false, true), InlineData("Faction ", false, false), InlineData("faction", true, true), InlineData("private", true, false), InlineData("nonsense", false, true), InlineData(null, false, true)]
    public void Who_shares_a_tunnel(string? rule, bool allied, bool together) => Assert.Equal(together, Sharing.Together(rule!, allied));
}

public class DriveSizeTests
{
    [Fact]
    public void The_small_drive_has_limits_of_its_own()
    {
        WormholeConfig rules = new WormholeConfig().Sane(), small = rules.For(DriveSize.Small);
        Assert.Same(rules, rules.For(DriveSize.Large));
        Assert.Equal((500, 5, 100), (small.ShipMaxKm, small.ChargeMW, small.MaxMouthMetres));
        Assert.True(new PowerPrice(small).ToOpen(500, 50) < new PowerPrice(rules).ToOpen(500, 50));
        Assert.True(new PowerPrice(small).Capacity(new PowerPrice(small).ToOpen(500, 100)) >= new PowerPrice(small).ToOpen(500, 100));
        Assert.Equal(440, new CoreHeat(small).ToOpen(500), 6);
        Assert.Equal((80, 12), rules.For(DriveSize.Station) is var station ? (station.ChargeMW, station.CapacitorMWh) : default);
    }
}

public class GatePlaceTests
{
    [Fact]
    public void A_gate_stands_where_its_sliders_put_it()
    {
        var at = new Keen.VRage.Library.Mathematics.Vector3D(1000, 0, 0);
        (var centre, var axis) = new GatePlace(10, 20, 30, 0).From(at, Keen.VRage.Library.Mathematics.Quaternion.Identity);
        Assert.True((centre - new Keen.VRage.Library.Mathematics.Vector3D(1010, 20, -30)).Length() < 1e-4 && (axis - new Keen.VRage.Library.Mathematics.Vector3D(0, 0, -1)).Length() < 1e-6);
        (_, axis) = new GatePlace(0, 0, 0, 90).From(at, Keen.VRage.Library.Mathematics.Quaternion.Identity);
        Assert.True((axis - new Keen.VRage.Library.Mathematics.Vector3D(-1, 0, 0)).Length() < 1e-6, "turned to the left, as the angle grows");
        Assert.Equal(new GatePlace(100, -100, 0, 180), new GatePlace(1e9f, -500, float.NaN, 360).Sane());
        Assert.True(default(GatePlace).Untouched);
    }
}
