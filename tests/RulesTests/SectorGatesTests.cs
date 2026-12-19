using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class SectorGatesTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid();

    private static SectorInfo S(Guid id, string field, string[] dests, params Guid[] connected) => new(id, field, dests, connected);

    [Fact]
    public void Adjacent_stations_get_one_gate_each_pair()
    {
        var links = SectorGates.Plan([
            S(A, "alpha", ["bravo"], B),
            S(B, "bravo", ["alpha"], A),
        ]);
        GateLink one = Assert.Single(links);
        Assert.Equal(("alpha", "bravo"), (one.FieldA, one.FieldB)); // ordered, so the far station's reverse link doesn't double it
    }

    [Fact]
    public void A_link_that_skips_a_sector_is_left_out()
    {
        // A-B and B-C are adjacent; A names C directly (fast travel may), but A and C are not neighbours.
        var links = SectorGates.Plan([
            S(A, "alpha", ["charlie", "bravo"], B),
            S(B, "bravo", ["alpha", "charlie"], A, C),
            S(C, "charlie", ["alpha", "bravo"], B),
        ]);
        Assert.DoesNotContain(new GateLink("alpha", "charlie"), links);
        Assert.Contains(new GateLink("alpha", "bravo"), links);
        Assert.Contains(new GateLink("bravo", "charlie"), links);
        Assert.Equal(2, links.Count);
    }

    [Fact]
    public void Adjacency_named_only_one_way_still_counts()
    {
        var links = SectorGates.Plan([
            S(A, "alpha", ["bravo"], B),       // A knows B is next to it
            S(B, "bravo", ["alpha"]),          // B's list doesn't say so
        ]);
        Assert.Single(links);
    }

    [Fact]
    public void A_station_never_gates_to_itself_or_to_an_unknown_field()
    {
        var links = SectorGates.Plan([
            S(A, "alpha", ["alpha", "ghost"], A),
        ]);
        Assert.Empty(links);
    }

    [Fact]
    public void A_station_with_no_field_is_skipped()
    {
        var links = SectorGates.Plan([
            S(A, null, ["bravo"], B),
            S(B, "bravo", ["alpha"], A),
        ]);
        Assert.Empty(links);
    }
}
