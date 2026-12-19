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
}
