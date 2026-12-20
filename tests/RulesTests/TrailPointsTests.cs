using Keen.VRage.Library.Mathematics;
using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class TrailPointsTests
{
    private static readonly Vector3D Ahead = new(0, 0, -1);
    private static BoundingBox Block(float x, float y, float z, float half = 0.5f) => new(new Vector3(x - half, y - half, z - half), new Vector3(x + half, y + half, z + half));

    /// <summary>A hull with four fins at its back, and wide wings amidships.</summary>
    private static List<BoundingBox> Ship()
    {
        var blocks = new List<BoundingBox>();
        for (int z = -10; z <= 10; z++)
            blocks.Add(Block(0, 0, z));
        blocks.AddRange([Block(-9, 0, 0), Block(9, 0, 0)]);
        blocks.AddRange([Block(-6, 4, 9), Block(6, 4, 9), Block(-6, -4, 9), Block(6, -4, 9)]);
        return blocks;
    }

    [Fact]
    public void They_hang_on_the_four_furthest_blocks_at_the_back()
    {
        List<BoundingBox> ship = Ship();
        var picked = TrailPoints.Pick(ship, Ahead);
        Assert.Equal([23, 24, 25, 26], picked.Select(p => p.Block).Order());
        Assert.All(picked, p => Assert.Equal(9.5, p.At.Z, 4));                                    // on the block's rear face
        Assert.All(picked, p => Assert.True(Math.Abs(Math.Abs(p.At.X) - 6) < 1e-4 && Math.Abs(Math.Abs(p.At.Y) - 4) < 1e-4));
    }

    [Fact]
    public void Leaning_in_the_tunnel_changes_nothing()
    {
        List<BoundingBox> ship = Ship();
        var straight = TrailPoints.Pick(ship, Ahead);
        for (int i = 0; i < 60; i++)
        {
            var leant = Vector3D.Normalize(Ahead + new Vector3D(0.35 * Math.Sin(i), 0.3 * Math.Cos(i * 1.7), 0));
            Assert.Equal(straight, TrailPoints.Pick(ship, leant));
        }
    }

    [Fact]
    public void Each_has_a_block_of_its_own()
    {
        Assert.Equal(4, TrailPoints.Pick(Ship(), new Vector3D(1, 0, 0)).Select(p => p.Block).Distinct().Count());
        Assert.Equal(2, TrailPoints.Pick([Block(0, 0, 0), Block(3, 0, 0)], Ahead).Count);
        Assert.Empty(TrailPoints.Pick([], Ahead));
    }
}
