using Keen.VRage.Library.Mathematics;
using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class ClosingRingTests
{
    private static readonly ClosingRing Ring = new(50, 17);

    [Fact]
    public void It_is_whole_as_it_starts_to_close_and_shut_when_it_cuts()
    {
        for (double a = -3.1; a < 3.1; a += 0.1)
        {
            Assert.Equal(50, Ring.Edge(1.0001, a), 1);
            Assert.InRange(Ring.Edge(ClosingRing.CutsAt, a), 0, 4);
        }
    }

    [Fact]
    public void The_edge_never_stands_inside_what_the_server_lets_through()
    {
        for (double s = 1; s < 2; s += 0.01)
            for (double a = -3.1; a < 3.1; a += 0.2)
                Assert.True(Ring.Edge(s, a) >= 50 * MouthCycle.Inscribed(s, 17) - 1e-6);
    }

    [Fact]
    public void It_passes_over_every_block_in_its_way_on_the_way_in()
    {
        foreach (double at in new[] { 3.0, 12, 25, 44 })
        {
            int met = 0;
            for (double s = 1; s < ClosingRing.CutsAt; s += 0.03)
                if (Ring.Meets(s, s + 0.03, 1.2, at, 1.5))
                    met++;
            Assert.InRange(met, 1, 33);
        }
    }

    [Fact]
    public void It_leaves_alone_what_is_outside_it()
    {
        for (double s = 1; s < 2; s += 0.03)
            Assert.False(Ring.Meets(s, s + 0.03, 1.2, 60, 1.5));
    }

    [Fact]
    public void Sectors_go_all_the_way_round()
    {
        var seen = new HashSet<int>();
        for (double a = -Math.PI; a <= Math.PI; a += 0.01)
            seen.Add(ClosingRing.Sector(a));
        Assert.Equal(ClosingRing.Sectors, seen.Count);
        Assert.All(seen, s => Assert.InRange(s, 0, ClosingRing.Sectors - 1));
    }

    [Fact]
    public void A_cut_leaves_no_two_blocks_touching_across_it()
    {
        // Rows of small blocks along every kind of slanted plane: whatever stays on one side is more than a cell from the other.
        var half = new Vector3D(0.125);
        foreach (Vector3D raw in new[] { new Vector3D(0, 0, 1), new Vector3D(1, 1, 0), new Vector3D(1, 1, 1), new Vector3D(0.2, 0.9, 0.3) })
        {
            Vector3D axis = Vector3D.Normalize(raw);
            var ahead = new HashSet<Vector3I>();
            var behind = new HashSet<Vector3I>();
            for (int x = -6; x <= 6; x++)
                for (int y = -6; y <= 6; y++)
                    for (int z = -6; z <= 6; z++)
                    {
                        double depth = Vector3D.Dot(new Vector3D(x, y, z) * 0.25 + half, axis);
                        if (ClosingRing.Gap(depth, axis, half) > ClosingRing.Kerf)
                            (depth > 0 ? ahead : behind).Add(new Vector3I(x, y, z));
                    }
            Assert.NotEmpty(ahead);
            Assert.NotEmpty(behind);
            foreach (Vector3I a in ahead)
                foreach (Vector3I step in new[] { new Vector3I(1, 0, 0), new Vector3I(-1, 0, 0), new Vector3I(0, 1, 0), new Vector3I(0, -1, 0), new Vector3I(0, 0, 1), new Vector3I(0, 0, -1) })
                    Assert.DoesNotContain(a + step, behind);
        }
    }
}
