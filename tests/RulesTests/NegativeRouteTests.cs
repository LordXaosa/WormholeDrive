using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class NegativeRouteTests
{
    [Theory]
    [InlineData(0.0)]
    [InlineData(0.49)]
    [InlineData(0.99)]
    public void A_station_gate_back_always_tries_another_gate_then_a_sector_then_space(double roll) =>
        Assert.Equal([NegativePlace.BesideGate, NegativePlace.InSector, NegativePlace.InSpace], NegativeRoute.Order(fromStationGate: true, roll));

    [Fact]
    public void A_ship_back_is_an_even_chance_of_a_station_gate_or_open_space()
    {
        Assert.Equal([NegativePlace.BesideGate, NegativePlace.InSpace], NegativeRoute.Order(false, 0.0));
        Assert.Equal([NegativePlace.BesideGate, NegativePlace.InSpace], NegativeRoute.Order(false, 0.4999));
        Assert.Equal([NegativePlace.InSpace], NegativeRoute.Order(false, 0.5));
        Assert.Equal([NegativePlace.InSpace], NegativeRoute.Order(false, 0.99));
    }

    [Fact]
    public void Every_order_ends_in_open_space_so_a_back_always_leads_somewhere()
    {
        foreach (bool gate in new[] { true, false })
            foreach (double roll in new[] { 0.0, 0.25, 0.5, 0.75 })
                Assert.Equal(NegativePlace.InSpace, NegativeRoute.Order(gate, roll)[^1]);
    }

    [Fact]
    public void Half_the_rolls_from_a_ship_try_a_gate()
    {
        var chance = new Random(7);
        int gates = Enumerable.Range(0, 10_000).Count(_ => NegativeRoute.Order(false, chance.NextDouble())[0] == NegativePlace.BesideGate);
        Assert.InRange(gates, 4_700, 5_300);
    }
}
