using Keen.VRage.Library.Mathematics;
using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class PriceTests
{
    private static readonly WormholeConfig Defaults = new();
    private static readonly PowerPrice Price = new(Defaults);

    [Fact]
    public void The_longest_ship_jump_fits_in_a_full_drive() =>
        Assert.InRange(Price.ToOpen(Defaults.ShipMaxKm, 60), 2500, 1000 * Defaults.CapacitorMWh);

    [Fact]
    public void Far_costs_more_than_twice_near_and_big_costs_more_than_small()
    {
        Assert.True(Price.ToOpen(2000, 60) > 2 * Price.ToOpen(1000, 60) - 1000 * Defaults.OpenBaseMWh);
        Assert.Equal(Math.Pow(4, Defaults.OpenSizeExponent), Price.ToOpen(500, 240) / Price.ToOpen(500, 60), 6);
    }

    [Fact]
    public void The_costs_in_the_config_are_the_ones_the_blocks_are_made_with()
    {
        string root = AppContext.BaseDirectory.Split(Path.DirectorySeparatorChar + "tests" + Path.DirectorySeparatorChar)[0];
        using var made = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "tools", "content", "recipes.json")));
        foreach (DriveSize size in Enum.GetValues<DriveSize>())
        {
            var drive = made.RootElement.GetProperty(size.ToString());
            Dictionary<string, int> Of(string part) => drive.GetProperty(part).EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetInt32());
            Assert.Equal(new DriveRecipe { Needed = Of("critical"), Finishing = Of("optional") }, Defaults.Recipes.For(size));
        }
    }

    [Fact]
    public void An_older_file_gets_the_new_travel_times_unless_it_had_its_own()
    {
        WormholeConfig old = WormholeConfig.Parse("""{ "FileVersion": 3, "SecondsPer1000Km": 10, "DarkTimeFactor": 4 }""", out bool updated);
        Assert.True(updated);
        Assert.Equal((10, 1), (old.SecondsPer1000Km, old.DarkTimeFactor));
        WormholeConfig own = WormholeConfig.Parse("""{ "FileVersion": 3, "SecondsPer1000Km": 45, "DarkTimeFactor": 2 }""");
        Assert.Equal((45, 2), (own.SecondsPer1000Km, own.DarkTimeFactor));
        Assert.Equal(4, WormholeConfig.Parse("""{ "FileVersion": 6, "DarkTimeFactor": 4 }""").DarkTimeFactor);
    }

    [Fact]
    public void A_server_can_change_what_a_drive_costs()
    {
        WormholeConfig c = WormholeConfig.Parse("""{ "Recipes": { "Small": { "Needed": { "steel plate": 30, "Unobtainium": 5, "Motor": -2 } }, "Large": { "Needed": {} } } }""");
        Assert.Equal(30, Assert.Single(c.Recipes.Small.Needed).Value);
        Assert.Equal("Steel Plate", c.Recipes.Small.Needed.Keys.Single());
        Assert.Equal(Defaults.Recipes.Large, c.Recipes.Large);
        Assert.Equal(Defaults.Recipes.Station, c.Recipes.Station);
        Assert.Equal(c.Recipes, WormholeConfig.Parse(c.ToJson()).Recipes);
    }

    [Fact]
    public void The_longest_default_gate_takes_a_lot_to_hold_but_one_large_reactor_is_enough() =>
        Assert.InRange(Price.ToHoldGate(Defaults.StationMaxKm, Defaults.GateDefaultMetres), 25_000, 160_000);

    [Fact]
    public void A_full_drive_can_open_the_longest_default_gate() =>
        Assert.True(Price.ToOpenGate(Defaults.StationMaxKm, Defaults.GateDefaultMetres) < 1000 * Defaults.For(DriveSize.Station).CapacitorMWh);

    [Fact]
    public void A_config_survives_being_written_and_read() => Assert.Equal(Defaults, WormholeConfig.Parse(Defaults.ToJson()));

    [Fact]
    public void Missing_settings_keep_their_defaults_and_comments_are_allowed() =>
        Assert.Equal(Defaults with { ShipMaxKm = 500 }, WormholeConfig.Parse("{ /* short */ \"shipMaxKm\": 500, }"));

    [Fact]
    public void Nonsense_is_brought_back_into_range()
    {
        WormholeConfig c = WormholeConfig.Parse("""{ "ShipMaxKm": -5, "ShipMinKm": 900, "SecondsPer1000Km": 0, "MinExitSpeed": 99999, "MinMouthMetres": 900, "MaxMouthMetres": 10 }""");
        Assert.Equal((1, 1, 0.1, 300), (c.ShipMaxKm, c.ShipMinKm, c.SecondsPer1000Km, c.MinExitSpeed));
        Assert.True(c.MaxMouthMetres >= c.MinMouthMetres);
    }

    [Fact]
    public void News_arrives_as_it_was_sent()
    {
        var sent = new News { Mouth = new MouthNews(7, new Spot(1e9 + 0.125, -2, 3), new Spot(0, 0, -1), 12.5, MouthKind.Exit, 0.5, double.PositiveInfinity) };
        Assert.Equal(sent, News.Parse(sent.ToJson()));
        Assert.DoesNotContain("Ride", sent.ToJson());
    }

    [Theory]
    [InlineData("""{}""", false)]
    [InlineData("""{"Debug": true}""", true)]
    [InlineData("""{"FileVersion": 6, "InstantCharge": true}""", true)]
    [InlineData("""{"FileVersion": 6, "InstantCharge": null}""", false)]
    public void Debug_is_off_unless_the_server_says_so(string json, bool on) => Assert.Equal(on, WormholeConfig.Parse(json).Debug);

    [Fact]
    public void Every_rule_the_panel_shows_can_be_switched_both_ways()
    {
        foreach (string name in DebugRules.Names)
            foreach (bool on in new[] { true, false, true })
                Assert.Equal(on, DebugRules.Read(WormholeConfig.Parse(DebugRules.Set(Defaults, name, on).ToJson()), name));
        Assert.Same(Defaults, DebugRules.Set(Defaults, nameof(WormholeConfig.CriticalExplodes), true));
        Assert.Same(Defaults, DebugRules.Set(Defaults, "Nonsense", true));
    }

    [Fact]
    public void An_unknown_alarm_is_the_klaxon_and_every_file_is_there()
    {
        Assert.Equal("Klaxon", AlarmSounds.Find(null).Name);
        Assert.Equal("Siren", AlarmSounds.Find("siren").Name);
        string root = AppContext.BaseDirectory.Split(Path.DirectorySeparatorChar + "tests" + Path.DirectorySeparatorChar)[0];
        Assert.All(AlarmSounds.All.Where(a => !a.FromGame), a => Assert.True(File.Exists(Path.Combine(root, "Sounds", a.Source + ".ogg")), a.Source));
    }

    [Fact]
    public void What_stands_behind_an_opening_is_not_in_there()
    {
        var way = new Vector3D(0, 0, -1);
        var ship = new Vector3D(0, 0, -60);
        Assert.True(Behind.SeenThrough(new Vector3D(0, 0, 100), ship, way, 50, aboard: false));        // looking in from in front
        Assert.False(Behind.SeenThrough(new Vector3D(200, 0, 40), ship, way, 50, aboard: false));      // past the edge
        Assert.False(Behind.SeenThrough(new Vector3D(0, 0, -200), ship, way, 50, aboard: false));      // from behind, as ever
        Assert.True(Behind.SeenThrough(new Vector3D(0, 0, -20), ship, way, 50, aboard: true));         // in the tunnel already
    }

    [Fact]
    public void A_file_from_the_first_version_gets_the_new_exit_speed_but_keeps_what_was_changed()
    {
        WormholeConfig old = WormholeConfig.Parse("""{ "MinExitSpeed": 10, "ShipMaxKm": 900 }""", out bool updated);
        Assert.True(updated);
        Assert.Equal((Defaults.MinExitSpeed, 900), (old.MinExitSpeed, old.ShipMaxKm));
        Assert.Equal(25, WormholeConfig.Parse("""{ "MinExitSpeed": 25 }""").MinExitSpeed);
        // What was never changed follows the new defaults; what someone chose stays.
        WormholeConfig second = WormholeConfig.Parse("""{ "FileVersion": 2, "MetresAhead": 100, "MouthScale": 2, "MinExitSpeed": 10 }""", out updated);
        Assert.True(updated);
        Assert.Equal((100, 2.5, 10), (second.MetresAhead, second.MouthScale, second.MinExitSpeed));
        Assert.Equal((140, 3), WormholeConfig.Parse("""{ "FileVersion": 2, "MetresAhead": 140, "MouthScale": 3 }""") is var kept ? (kept.MetresAhead, kept.MouthScale) : default);
        Assert.Equal((100, 2), WormholeConfig.Parse("""{ "FileVersion": 3, "MetresAhead": 50, "MouthScale": 2 }""") is var third ? (third.MetresAhead, third.MouthScale) : default);
        WormholeConfig again = WormholeConfig.Parse((old with { MinExitSpeed = 10 }).ToJson(), out updated); // set on purpose, later
        Assert.False(updated);
        Assert.Equal(10, again.MinExitSpeed);
    }

    [Theory]
    [InlineData(500, 168), InlineData(2000, 168), InlineData(2000, 1000), InlineData(10, 20)]
    public void A_full_drive_can_always_make_the_jump_it_is_set_to(double km, double mouth)
    {
        double needs = Price.ToOpen(km, mouth);
        Assert.True(Price.Capacity(needs) >= Math.Max(needs, 1000 * Defaults.CapacitorMWh));
    }

    [Fact]
    public void With_nothing_set_a_drive_holds_what_the_rules_say() =>
        Assert.Equal((4000, 4000), (Price.Capacity(0), Price.Capacity(double.NaN)));
}
