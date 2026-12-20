using Keen.VRage.Library.Mathematics;
using WormholeDrive.Rules;
using Xunit;

namespace RulesTests;

public class BenchmarkTests
{
    /// <summary>Plays a graphics card that reports each frame <paramref name="late"/> frames later.</summary>
    private static (BenchmarkRun Run, double Longest, int Hidden) Play(double seconds, Func<double, bool, double> gpu, Func<double, BenchmarkPlace> place, int late = 4, double fps = 60, double hitchAt = -1)
    {
        var run = new BenchmarkRun();
        var queue = new Queue<double>();
        double hiddenSince = -1, longest = 0, t = 1000;
        int hidden = 0;
        for (int i = 0; i < seconds * fps; i++, t += 1 / fps)
        {
            if (hitchAt >= 0 && Math.Abs(i / fps - hitchAt) < 0.5 / fps)
                t += 5;
            if (queue.Count > late)
                run.Sample(t, new FrameCost(queue.Dequeue(), 1, 16));
            bool hide = run.Step(t, place(i / fps));
            hidden += hide ? 1 : 0;
            hiddenSince = hide ? hiddenSince < 0 ? t : hiddenSince : -1;
            longest = Math.Max(longest, hide ? t - hiddenSince : 0);
            queue.Enqueue(gpu(i / fps, !hide));
        }
        return (run, longest, hidden);
    }

    [Theory]
    [InlineData(60)]
    [InlineData(25)]
    [InlineData(144)]
    public void FindsWhatTheWormholeAdds(double fps)
    {
        var random = new Random(5);
        // 10 ms of other work that slowly grows, with noise and now and then a spike; the wormhole adds 2.
        var (run, longest, _) = Play(60, (t, shown) => 10 + 0.05 * t + random.NextDouble() + (random.Next(40) == 0 ? 25 : 0) + (shown ? 2 : 0), _ => BenchmarkPlace.Near, fps: fps);
        BenchmarkResult r = Assert.NotNull(run.Result(BenchmarkPlace.Near));
        Assert.True(run.Done(BenchmarkPlace.Near));
        Assert.Equal(BenchmarkRun.Enough, r.Pairs);
        Assert.InRange(r.Extra.Gpu, 1.8, 2.2);
        Assert.True(r.GpuFrom <= r.Extra.Gpu && r.Extra.Gpu <= r.GpuTo);
        Assert.InRange(longest, 1.8, 2.2);      // hidden for two halves on end, never longer
        Assert.Null(run.Result(BenchmarkPlace.Tunnel));
    }

    [Fact]
    public void NothingToFindIsNothing() =>
        Assert.Equal(0, Play(40, (_, _) => 8, _ => BenchmarkPlace.Far).Run.Result(BenchmarkPlace.Far)!.Value.Extra.Gpu, 6);

    [Fact]
    public void StopsBlinkingWhenItHasEnough()
    {
        var run = new BenchmarkRun();
        double t = 0;
        bool hidAfter = false;
        for (; t < 120; t += 1 / 60.0)
        {
            run.Sample(t, new FrameCost(5, 1, 16));
            bool hide = run.Step(t, BenchmarkPlace.Tunnel);
            hidAfter |= hide && t > 2 * BenchmarkRun.Half * BenchmarkRun.Enough + 1;
        }
        Assert.True(run.Done(BenchmarkPlace.Tunnel));
        Assert.False(hidAfter);
    }

    [Fact]
    public void NeverHidesWhereThereIsNothingToMeasure()
    {
        Assert.Equal(0, Play(30, (_, _) => 8, _ => BenchmarkPlace.None).Hidden);
        // One that moves on before a pair is full never gives a result, but a hitch only costs the pair it was in.
        Assert.Null(Play(30, (_, _) => 8, t => (int)(t / 1.5) % 2 == 0 ? BenchmarkPlace.Far : BenchmarkPlace.Near).Run.Result(BenchmarkPlace.Far));
        Assert.InRange(Play(21, (_, shown) => shown ? 9 : 8, _ => BenchmarkPlace.Far, hitchAt: 7.4).Run.Result(BenchmarkPlace.Far)!.Value.Extra.Gpu, 0.99, 1.01);
    }

    [Fact]
    public void ACardWithoutTimesGivesNoResult() =>
        Assert.Null(Play(40, (_, _) => 0, _ => BenchmarkPlace.Near).Run.Result(BenchmarkPlace.Near));

    [Fact]
    public void KnowsHowTallAnOpeningLooks()
    {
        double fov = Math.PI / 2; // the view is as high as it is far
        Quaternion level = Quaternion.Identity;
        Assert.Equal(0.5, BenchmarkRun.Tall(new Vector3D(0, 0, -100), level, 50, fov, 1.78), 6);
        Assert.Equal(0, BenchmarkRun.Tall(new Vector3D(0, 0, 100), level, 50, fov, 1.78));         // behind
        Assert.Equal(0, BenchmarkRun.Tall(new Vector3D(400, 0, -100), level, 50, fov, 1.78));      // beside
        Quaternion left = Quaternion.CreateFromForwardUp(new Vector3(-1, 0, 0), Vector3.Up);
        Assert.Equal(0.5, BenchmarkRun.Tall(new Vector3D(-100, 0, 0), left, 50, fov, 1.78), 4);
        Assert.Equal(BenchmarkPlace.AtOpening, BenchmarkRun.PlaceFor(1));
        Assert.Equal(BenchmarkPlace.Near, BenchmarkRun.PlaceFor(0.5));
        Assert.Equal(BenchmarkPlace.Far, BenchmarkRun.PlaceFor(0.1));
        Assert.Equal(BenchmarkPlace.None, BenchmarkRun.PlaceFor(0));
    }

    [Fact]
    public void TheServerTellsOnceAMinute()
    {
        var meter = new TickMeter();
        var told = new List<string>();
        for (int i = 0; i <= 60 * 125; i++)
            if (meter.Add(i / 60.0, i < 3600 ? 0.1 : 0.4, i < 3600 ? 0 : 2) is { } line)
                told.Add(line);
        Assert.Equal(2, told.Count);
        Assert.Contains("no trip under way: 0.100 ms on average", told[0]);
        Assert.Contains("trips under way (up to 2): 0.400 ms on average", told[1]);
        Assert.DoesNotContain("no trip", told[1]);
    }

    [Fact]
    public void IsOffUnlessAskedFor()
    {
        Assert.False(new WormholeConfig().Benchmark);
        Assert.False(WormholeConfig.Parse("""{ "FileVersion": 11, "TunnelFlight": true }""", out bool updated).Benchmark);
        Assert.True(updated);
        Assert.True(WormholeConfig.Parse("""{ "FileVersion": 11, "TunnelFlight": true }""").TunnelFlight);
    }
}
