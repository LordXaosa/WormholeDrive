using Keen.VRage.Library.Mathematics;
using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class PassageTests
{
    private static readonly Doorway Door = new(new Vector3D(0, 0, -100), new Vector3D(0, 0, -1));

    [Fact]
    public void Flying_through_the_middle_enters() =>
        Assert.Equal(Passage.Entered, Door.Test(new(0, 0, -99), new(0, 0, -104), 10, 20));

    [Fact]
    public void However_fast_it_is() =>
        Assert.Equal(Passage.Entered, Door.Test(new(0, 0, 5000), new(0, 0, -90_000), 10, 20));

    [Fact]
    public void Not_from_the_far_side() =>
        Assert.Equal(Passage.None, Door.Test(new(0, 0, -104), new(0, 0, -99), 10, 20));

    [Fact]
    public void Not_by_flying_past() =>
        Assert.Equal(Passage.None, Door.Test(new(60, 0, -99), new(60, 0, -104), 10, 20));

    [Fact]
    public void Too_wide_or_clipping_the_rim_does_not_fit()
    {
        Assert.Equal(Passage.DoesNotFit, Door.Test(new(0, 0, -99), new(0, 0, -104), 50, 20));
        Assert.Equal(Passage.DoesNotFit, Door.Test(new(18, 0, -99), new(18, 0, -104), 10, 20));
        Assert.Equal(Passage.DoesNotFit, Door.Test(new(23, 0, -99), new(23, 0, -104), 10, 20));
    }

    [Fact]
    public void Crossing_is_counted_once()
    {
        Assert.Equal(Passage.Entered, Door.Test(new(0, 0, -99), new(0, 0, -101), 1, 20));
        Assert.Equal(Passage.None, Door.Test(new(0, 0, -101), new(0, 0, -103), 1, 20));
        // Landing exactly on the plane waits for the next step instead of being missed or counted twice.
        Assert.Equal(Passage.None, Door.Test(new(0, 0, -99), new(0, 0, -100), 1, 20));
        Assert.Equal(Passage.Entered, Door.Test(new(0, 0, -100), new(0, 0, -101), 1, 20));
    }

    [Fact]
    public void A_mouth_warps_then_tears_open_unevenly_and_holds()
    {
        for (int seed = 0; seed < 64; seed++)
        {
            var mouth = MouthCycle.Standard(50, closesAt: 27, seed);
            Assert.Equal(0, MouthCycle.Reach(mouth.Stage(1), seed));                 // only warping space at first
            // Somewhere while it tears, one part is well ahead of another.
            double spread = 0;
            for (double age = 4.0; age < 10.0; age += 0.25)
                spread = Math.Max(spread, MouthCycle.Reach(mouth.Stage(age), seed) - MouthCycle.Inscribed(mouth.Stage(age), seed));
            Assert.True(spread > 0.3, $"seed {seed} opens evenly");
            Assert.Equal(1, mouth.Aperture(15), 9);
        }
    }

    [Fact]
    public void It_lets_through_from_the_moment_it_rips_as_far_as_it_has_torn()
    {
        for (int seed = 0; seed < 64; seed++)
        {
            var mouth = MouthCycle.Standard(50, closesAt: 27, seed);
            Assert.False(mouth.Admits(mouth.TearsAt - 0.01, 0));                     // only warping space: nothing to go through yet
            Assert.True(mouth.Admits(mouth.TearsAt + 0.01, 0));
            Assert.False(mouth.Admits(mouth.TearsAt + 0.5, 60), $"seed {seed}");     // the first tear is no way for something wide
            Assert.True(mouth.Admits(9.99, 90), $"seed {seed}");                     // all but open
            Assert.False(mouth.Formed(9.99));
            Assert.True(mouth.Formed(10));
            Assert.True(mouth.Admits(10, 100));
        }
    }

    [Fact]
    public void Closing_is_slow_enough_to_race_through()
    {
        for (int seed = 0; seed < 64; seed++)
        {
            var mouth = MouthCycle.Standard(50, closesAt: 27, seed);
            Assert.True(mouth.Admits(27.9, 99));                                     // the first second: anything that fit
            Assert.True(mouth.Admits(29.2, 50), $"seed {seed}");                     // 2.2 s in: a ship half its width
            Assert.False(mouth.Admits(36.9, 1));
            Assert.Equal(MouthPhase.Closed, mouth.PhaseAt(37));
        }
    }

    [Fact]
    public void No_point_ever_jumps()
    {
        for (int seed = 0; seed < 64; seed += 7)
            for (int knot = 0; knot < MouthCycle.Knots; knot++)
            {
                double last = 0;
                for (double s = 0.0005; s < 2.1; s += 0.0005)
                {
                    double now = MouthCycle.KnotRadius(knot, s, seed);
                    Assert.True(Math.Abs(now - last) < 0.02, $"seed {seed} point {knot} jumps at stage {s}");
                    last = now;
                }
            }
    }

    [Fact]
    public void The_hash_matches_the_shader()
    {
        // Same integer maths as KnotHash in WormholeField.hlsli; these values pin it so neither side drifts.
        Assert.Equal(0.0302, MouthCycle.KnotHash(0, 0, 0), 4);
        Assert.Equal(MouthCycle.KnotHash(5, 3, 2), MouthCycle.KnotHash(5, 3, 2));
    }

    [Fact]
    public void A_held_gate_stays_open_until_told_to_close()
    {
        var gate = MouthCycle.Standard(12.5, double.PositiveInfinity, 9);
        Assert.Equal(MouthPhase.Open, gate.PhaseAt(1e7));
        gate.CloseAt(1e7);
        Assert.Equal(MouthPhase.Closed, gate.PhaseAt(1e7 + 10));
        gate.CloseAt(2e7);
        Assert.Equal(1e7, gate.ClosesAt);
    }
}
