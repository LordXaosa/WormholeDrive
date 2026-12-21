using Keen.VRage.Library.Mathematics;
using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class OrdealTests
{
    [Fact]
    public void The_bigger_the_ship_the_more_and_the_stronger()
    {
        Ordeal small = new(8, 40, 0.5), middling = new(40, 40, 0.5), large = new(200, 40, 0.5);
        Assert.True(small.Blasts < middling.Blasts && middling.Blasts < large.Blasts);
        Assert.True(small.Reach < middling.Reach && small.Force < middling.Force && middling.Force < large.Force);
        Assert.True(8 * small.Reach < 2, "a small ship isn't gone in one");
        Assert.True(new Ordeal(40, 80, 0.5).Blasts > middling.Blasts);
    }

    [Theory]
    [InlineData(24), InlineData(80), InlineData(320)]
    public void Blasts_come_one_after_another_inside_the_quiet_ends(double seconds)
    {
        var o = new Ordeal(60, seconds, 0.5);
        var chance = new Random(3);
        double last = 0;
        for (int i = 0; i < o.Blasts; i++)
        {
            double at = o.When(i, chance.NextDouble());
            Assert.True(at > last && at >= 2.5 && at <= seconds - 2);
            last = at;
        }
    }

    /// <summary>Ships of glass and ships of steel: every blast on the hull takes its share, and they come out about half gone.</summary>
    [Theory]
    [InlineData(0.015), InlineData(0.04), InlineData(0.12)]
    public void It_comes_out_about_as_damaged_as_the_rules_say(double lostByOne)
    {
        var o = new Ordeal(80, 80, 0.5);
        double lost = 0;
        for (int i = 0; i < o.Blasts; i++)
            if (lost < o.MayBeLost(o.When(i, 0.5)))
                lost += lostByOne;
        Assert.InRange(lost, 0.4, 0.5 + lostByOne);
        Assert.Equal(0, o.MayBeLost(1));
    }

    [Fact]
    public void It_ends_somewhere_clear_within_reach_and_anywhere()
    {
        var chance = new Random(8);
        var from = new Vector3D(1e6, -2e6, 3e6);
        PlanetReach[] planets = [new("Verdure", from + new Vector3D(3e6, 0, 0), 1.5e6), new("Kemik", from + new Vector3D(0, -5e6, 1e6), 1e6)];
        var mean = Vector3D.Zero;
        double most = 0;
        for (int i = 0; i < 2000; i++)
        {
            Vector3D spot = Ordeal.Somewhere(from, 10_000, 5_000, planets, chance)!.Value;
            double far = (spot - from).Length();
            Assert.InRange(far, 0.04 * 1e7, 1.0001e7);
            Assert.All(planets, p => Assert.True((spot - p.Centre).Length() > p.GravityRadius + 5_000));
            (mean, most) = (mean + (spot - from) / 2000, Math.Max(most, far));
        }
        Assert.True(mean.Length() < 7e5 && most > 9.8e6); // every way alike, and all the way out
        Assert.Null(Ordeal.Somewhere(from, 100, 0, [new("Round us", from, 1e9)], chance));
    }
    /// <summary>The operator, 21 Dec: each trip picks how much it costs between two settings, and its strikes come at random, not on a beat.</summary>
    [Fact]
    public void Each_trip_picks_its_own_share_between_the_least_and_the_most()
    {
        var rules = new WormholeConfig { DarkDamageLeast = 0.1, DarkDamageMost = 0.6 }.Sane();
        var chance = new Random(4);
        var shares = Enumerable.Range(0, 500).Select(_ => rules.DarkShare(chance)).ToList();
        Assert.All(shares, s => Assert.InRange(s, 0.1, 0.6));
        Assert.True(shares.Max() - shares.Min() > 0.4, "they should spread over the range");
        Assert.Equal(0, (rules with { DarkDamage = 0 }).DarkShare(chance));
        var swapped = new WormholeConfig { DarkDamageLeast = 0.7, DarkDamageMost = 0.2 }.Sane();
        Assert.Equal((0.2, 0.7), (swapped.DarkDamageLeast, swapped.DarkDamageMost));
    }

    [Fact]
    public void The_strikes_are_scattered_over_the_trip_in_order_and_never_together()
    {
        var ordeal = new Ordeal(120, 40, 0.4).Scatter(new Random(9));
        double[] times = ordeal.Times!;
        Assert.Equal(ordeal.Blasts, times.Length);
        for (int i = 0; i < times.Length; i++)
        {
            Assert.Equal(times[i], ordeal.When(i, 0.5));
            Assert.InRange(times[i], 2.5, 40);
            if (i > 0)
                Assert.True(times[i] - times[i - 1] >= 0.12 - 1e-9);
        }
        // Not on a beat: the gaps differ a lot from one to the next.
        var gaps = times.Zip(times.Skip(1), (a, b) => b - a).ToList();
        Assert.True(gaps.Max() > 3 * gaps.Min());
    }
}
