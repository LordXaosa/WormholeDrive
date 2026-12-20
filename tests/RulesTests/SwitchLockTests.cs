using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class SwitchLockTests
{
    private sealed class Gyro(string spot, bool on)
    {
        public string Spot { get; } = spot;
        public bool On { get; set; } = on;
        public bool Gone { get; set; }
        public int Flips { get; private set; }
        public void Flip(bool to) { if (Gone) throw new InvalidOperationException("gone"); On = to; Flips++; }
    }

    private static SwitchLock<Gyro> Lock(IEnumerable<Gyro> gyros, Func<Gyro, bool>? wasOn = null) =>
        new(gyros.Select(g => (g, g.Spot, wasOn?.Invoke(g) ?? g.On)), g => !g.Gone, g => g.On, (g, on) => g.Flip(on));

    [Fact]
    public void Each_gyro_comes_back_as_it_was()
    {
        Gyro on = new("ship|1", true), off = new("ship|2", false), hinged = new("arm|1", true);
        var held = Lock([on, off, hinged]);
        Assert.Equal((true, false, true), (on.On, off.On, hinged.On)); // logging alone changes nothing
        held.Hold();
        Assert.Equal((false, false, false), (on.On, off.On, hinged.On));
        held.Release();
        Assert.Equal((true, false, true), (on.On, off.On, hinged.On));
        Assert.Equal(0, off.Flips);
    }

    [Fact]
    public void Switching_one_on_inside_does_not_last_or_change_what_it_goes_back_to()
    {
        var off = new Gyro("ship|2", false);
        var held = Lock([off]);
        held.Hold();
        off.On = true;
        held.Hold();
        Assert.False(off.On);
        held.Release();
        Assert.False(off.On);
    }

    [Fact]
    public void After_the_trip_it_lets_go()
    {
        var gyro = new Gyro("ship|1", true);
        var held = Lock([gyro]);
        held.Hold();
        held.Release();
        held.Hold();
        Assert.True(gyro.On);
        gyro.On = false; // the pilot's own choice, later
        held.Release();
        Assert.False(gyro.On);
    }

    [Fact]
    public void A_gyro_lost_on_the_way_does_not_keep_the_others_off()
    {
        Gyro lost = new("ship|1", true), kept = new("ship|2", true);
        var held = Lock([lost, kept]);
        held.Hold();
        lost.Gone = true;
        held.Release();
        Assert.True(kept.On);

        // Nor does one that fails as it is switched.
        Gyro bad = new("ship|3", true), good = new("ship|4", true);
        var both = new SwitchLock<Gyro>([(bad, "a", true), (good, "b", true)], _ => true, g => g.On, (g, on) => { if (g == bad) throw new InvalidOperationException(); g.Flip(on); });
        good.On = false;
        bad.On = false;
        Assert.Throws<AggregateException>(both.Release);
        Assert.True(good.On);
    }

    [Fact]
    public void A_ship_saved_in_the_tunnel_gets_its_gyros_back_after_loading()
    {
        Gyro[] ship = [new("ship|1", true), new("ship|2", false), new("arm|1", true)];
        string file = Path.Combine(Path.GetTempPath(), $"wormhole-gyros-{Guid.NewGuid():N}.json");
        try
        {
            var held = Lock(ship);
            new TripJournal(file).Record(3, new TripEnd(new Spot(0, 0, 0), new Spot(0, 0, -1), 42, held.OffSpots), 4);
            held.Hold();

            // Loaded again: every gyro is off in the save, and only the journal knows which were on.
            TripEnd end = TripJournal.Read(file).EndOf(3)!;
            Assert.Equal(42, end.ExitSpeed);
            Lock(ship, g => !end.GyrosOff!.Contains(g.Spot)).Release();
            Assert.Equal([true, false, true], ship.Select(g => g.On));
        }
        finally { File.Delete(file); }
    }

    [Fact]
    public void A_journal_from_before_gyros_were_locked_says_nothing_of_them()
    {
        string file = Path.Combine(Path.GetTempPath(), $"wormhole-old-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(file, """{"NextLane":5,"Ends":{"2":{"Exit":{"X":1,"Y":2,"Z":3},"Axis":{"X":0,"Y":0,"Z":-1},"ExitSpeed":100}}}""");
            TripEnd end = TripJournal.Read(file).EndOf(2)!;
            Assert.Equal(100, end.ExitSpeed);
            Assert.Null(end.GyrosOff);
        }
        finally { File.Delete(file); }
    }

    [Fact]
    public void A_ship_comes_out_as_fast_as_it_went_in()
    {
        var rules = new WormholeConfig();
        Assert.Equal(187.5, rules.ExitSpeedFor(187.5, gate: false));
        Assert.Equal(rules.MinExitSpeed, rules.ExitSpeedFor(0.5, gate: false)); // a crawl still clears the exit
        Assert.Equal(rules.MinExitSpeed, rules.ExitSpeedFor(double.NaN, gate: false));
        Assert.Equal(0.5, (rules with { MinExitSpeed = 0 }).ExitSpeedFor(0.5, gate: false));
    }
}
