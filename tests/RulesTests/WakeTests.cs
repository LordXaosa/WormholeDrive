using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class WakeTests
{
    // Read back the way WormholePixel.hlsl does.
    private static (bool Runs, double X, double Y) ReadSize(float size)
    {
        uint bits = BitConverter.SingleToUInt32Bits(size);
        return ((bits & 1) != 0, (((bits >> 1) & 15) - 7.0) / 7, (((bits >> 5) & 15) - 7.0) / 7);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.6, -0.35)]
    [InlineData(-1, 1)]
    public void The_shader_reads_back_where_and_when(double x, double y)
    {
        var wake = new Wake(x, y, 2.5);
        (bool runs, double gotX, double gotY) = ReadSize(Wake.PackSize(120f, wake));
        Assert.True(runs);
        Assert.InRange(gotX - x, -0.072, 0.072);
        Assert.InRange(gotY - y, -0.072, 0.072);
        Assert.Equal(2.5, (wake.PackAge() >> 20) / 4095.0 * 7, 2);
        Assert.Equal(0u, wake.PackAge() & 0xFFFFF); // stage and seed untouched
    }

    [Theory]
    [InlineData(10f)]
    [InlineData(123.456f)]
    [InlineData(1000f)]
    public void The_size_hardly_changes(float size)
    {
        foreach (Wake? wake in new Wake?[] { null, new Wake(1, 1, 0), new Wake(-1, 0.3, 6.9) })
            Assert.InRange(Wake.PackSize(size, wake) / size, 0.999, 1.001); // a decimetre on a hundred metres
    }

    [Fact]
    public void None_runs_before_it_starts_or_once_it_is_over()
    {
        Assert.False(ReadSize(Wake.PackSize(123.456f, null)).Runs); // whatever the size's own last bits were
        Assert.False(ReadSize(Wake.PackSize(120f, new Wake(0, 0, -0.1))).Runs);
        Assert.False(ReadSize(Wake.PackSize(120f, new Wake(0, 0, Wake.Seconds))).Runs);
    }

    [Fact]
    public void Nonsense_lands_in_the_middle_or_at_the_edge() =>
        Assert.Equal((true, 0, 1), ReadSize(Wake.PackSize(120f, new Wake(double.NaN, 1e9, 1))));

    [Theory]
    [InlineData(false, false, 0u), InlineData(true, false, 1u), InlineData(true, true, 3u), InlineData(false, true, 0u)]
    public void It_says_who_passes_without_touching_the_ripple(bool passing, bool aboard, uint bits)
    {
        float size = Wake.PackSize(84.25f, new Wake(0.6, -0.35, 2), passing, aboard);
        Assert.Equal(bits, BitConverter.SingleToUInt32Bits(size) >> 9 & 3);
        Assert.Equal(ReadSize(Wake.PackSize(84.25f, new Wake(0.6, -0.35, 2))), ReadSize(size));
        Assert.InRange(size / 84.25f, 0.999, 1.001);
    }

    [Fact]
    public void It_says_where_a_shield_is()
    {
        uint Bits(bool shielded, bool masked) => BitConverter.SingleToUInt32Bits(Wake.PackSize(105f, null, shielded: shielded, masked: masked)) & 0x3FFF;
        Assert.Equal((0u, 0x1000u, 0x2000u, 0x3000u), (Bits(false, false), Bits(true, false), Bits(false, true), Bits(true, true)));
    }

    [Fact]
    public void It_says_when_one_goes_in_from_behind() =>
        Assert.Equal((5u, 1u, 0u), (BitConverter.SingleToUInt32Bits(Wake.PackSize(84f, null, true, false, true)) >> 9 & 7, BitConverter.SingleToUInt32Bits(Wake.PackSize(84f, null, true)) >> 9 & 7, BitConverter.SingleToUInt32Bits(Wake.PackSize(84f, null, false, false, true)) >> 9 & 7));
}
