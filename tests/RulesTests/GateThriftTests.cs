using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class GateThriftTests
{
    private static readonly WormholeConfig Defaults = new();

    [Fact]
    public void A_server_can_let_players_gates_off_a_share()
    {
        WormholeConfig half = Defaults with { GatePowerReduction = 50, GateCoolantReduction = 100 };
        Assert.Equal(0.5 * new PowerPrice(Defaults).ToHoldGate(1000, 50), new PowerPrice(half).ToHoldGate(1000, 50), 6);
        Assert.Equal(0.5 * new PowerPrice(Defaults).ToOpenGate(1000, 50), new PowerPrice(half).ToOpenGate(1000, 50), 6);
        Assert.Equal(new PowerPrice(Defaults).ToOpen(1000, 50), new PowerPrice(half).ToOpen(1000, 50)); // a ship's wormhole is none of it
        Assert.Equal((1, 1), (new GateThrift(Defaults).Power, new GateThrift(Defaults).Coolant));
        Assert.Equal(0, new GateThrift(half).Coolant);
        WormholeConfig odd = WormholeConfig.Parse("""{ "FileVersion": 15, "GatePowerReduction": 400, "GateIdleReduction": -3, "PanelCheckSeconds": 0 }""");
        Assert.Equal((100, 0, 0.5), (odd.GatePowerReduction, odd.GateIdleReduction, odd.PanelCheckSeconds));
    }

    [Fact]
    public void An_idle_gate_takes_less_only_where_the_server_has_it_so()
    {
        Assert.False(new GateThrift(Defaults).Idle(1e9));
        var thrift = new GateThrift(Defaults with { GateIdleSaving = true });
        Assert.False(thrift.Idle(Defaults.GateIdleSeconds - 1));
        Assert.True(thrift.Idle(Defaults.GateIdleSeconds));
        Assert.Equal((0.25, 1), (thrift.Resting(true), thrift.Resting(false)));
    }

    /// <summary>Its owners may be away for days: a gate that runs out of coolant goes out long before its core would blow up.</summary>
    [Theory]
    [InlineData(0), InlineData(900), InlineData(1800)]
    public void A_gate_without_coolant_shuts_itself_down_in_time(double degrees)
    {
        var core = new CoreHeat(Defaults);
        HeatState state = new(degrees);
        double seconds = 0;
        for (; !core.MustShut(state); seconds += 0.1)
        {
            state = core.Step(state, 0, 0.1, out bool critical, core.HoldingGate(4000));
            Assert.False(critical);
        }
        Assert.True(seconds > 10, "before its alarm could be heard");
        state = state with { Climb = 0, Tripped = true };
        for (int i = 0; i < 2000 && state.Hot; i++)
            state = core.Step(state, 0, 1, out _);
        Assert.False(state.Hot); // and cools off by itself
        Assert.False(new CoreHeat(Defaults with { GateFailsafe = false }).MustShut(new HeatState(1990, 20)));
    }

    [Fact]
    public void Gates_that_stand_already_need_no_coolant_until_their_admin_says_so()
    {
        Assert.True(Defaults.StationCooling);
        Assert.True(WormholeConfig.Parse("{}").StationCooling);
        Assert.False(WormholeConfig.Parse("""{ "FileVersion": 14, "StationCooling": false, "StationHoldHeatPerMW": 0.02 }""") is var old && old.StationCooling);
        Assert.Equal(Defaults.StationHoldHeatPerMW, old.StationHoldHeatPerMW);
        Assert.False(WormholeConfig.Parse("""{ "FileVersion": 4 }""").StationCooling);
        Assert.True(WormholeConfig.Parse("""{ "FileVersion": 15, "StationCooling": true }""").StationCooling);
    }
}
