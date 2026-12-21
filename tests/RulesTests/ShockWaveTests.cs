using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class ShockWaveTests
{
    [Fact]
    public void The_wave_runs_out_after_the_mouth_is_gone_and_dies_away() =>
        Assert.Equal((null, 0.25, ShockWave.Furthest, null), (ShockWave.Front(1.99), ShockWave.Front(2.0001) is { } a ? Math.Round(a, 2) : (double?)null, ShockWave.Front(2 + ShockWave.Span) is { } b ? Math.Round(b, 6) : (double?)null, ShockWave.Front(2 + ShockWave.Span + 0.01)));

    [Fact]
    public void Someone_is_hit_once_as_the_front_goes_by()
    {
        int hits = 0;
        double last = 1.9;
        for (double stage = 1.9; stage < 2.5; stage += 0.002)
        {
            if (ShockWave.Hits(last, stage, 3.0) is { } strength)
            {
                hits++;
                Assert.InRange(strength, 0.2, 1);
            }
            last = stage;
        }
        Assert.Equal(1, hits);
        Assert.Null(ShockWave.Hits(2.0, 2 + ShockWave.Span, ShockWave.Furthest + 1)); // beyond where it reaches
    }

    [Fact]
    public void It_hits_harder_close_to_the_ring() =>
        Assert.True(ShockWave.Hits(2.0, 2.05, 1.0) > ShockWave.Hits(2.2, 2.32, 6.0));
}
