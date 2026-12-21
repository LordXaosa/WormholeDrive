using System.Text.Json;
using WormholeDrive.Game.Effects;
using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class SettingsFileTests
{
    [Fact]
    public void One_wrong_value_costs_only_itself()
    {
        var rules = WormholeConfig.Parse("""{ "FileVersion": 13, "ShipMaxKm": "lots", "TunnelFlight": true, "OpenSeconds": 33, "DarkPassage": 7, /* so */ "Recipes": { "Small": 3 }, }""", out _, out var wrong);
        Assert.Equal((new WormholeConfig().ShipMaxKm, true, 33.0, true), (rules.ShipMaxKm, rules.TunnelFlight, rules.OpenSeconds, rules.DarkPassage));
        Assert.Equal(new Recipes(), rules.Recipes);
        Assert.Equal(3, wrong.Count);
        Assert.Contains("ShipMaxKm", wrong[0]);
        Assert.Contains("lots", wrong[0]);
    }

    [Fact]
    public void A_missing_comma_says_where_it_is()
    {
        var ex = Assert.ThrowsAny<JsonException>(() => WormholeConfig.Parse("{\n  \"Debug\": true\n  \"OpenSeconds\": 30\n}"));
        Assert.StartsWith("line 3", LenientJson.Where(ex));
        Assert.DoesNotContain("LineNumber", LenientJson.Where(ex));
        Assert.ThrowsAny<JsonException>(() => WormholeConfig.Parse("[1]"));
    }

    [Fact]
    public void Names_are_found_however_they_are_written()
    {
        var rules = WormholeConfig.Parse("""{ "openseconds": 44, "shipmaxkm": [] }""", out _, out var wrong);
        Assert.Equal(44, rules.OpenSeconds);
        Assert.Contains("shipmaxkm", Assert.Single(wrong), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Exit_speeds_are_set_apart_for_ships_and_gates()
    {
        var rules = WormholeConfig.Parse("""{ "FileVersion": 13, "StationExitSpeed": 30, "ShipExitSpeed": 900 }""");
        Assert.Equal(30, rules.ExitSpeedFor(200, gate: true));
        Assert.Equal(300, rules.ExitSpeedFor(80, gate: false));
        Assert.Equal(80, new WormholeConfig().ExitSpeedFor(80, gate: true)); // as it went in, unless told otherwise
    }

    [Fact]
    public void Whatever_is_typed_into_effects_json_the_picture_can_take_it()
    {
        EffectSettings s = new EffectSettings { ViewStretch = 100, Colour = [9, -1, float.NaN], Flash = float.PositiveInfinity, LightStrength = -3, Steps = 9000, Volume = 50 }.Sane();
        Assert.Equal((2f, 1f, 0f, 64, 2f), (s.ViewStretch, s.Flash, s.LightStrength, s.Steps, s.Volume));
        Assert.Equal([1f, 0f, 1f], s.Colour);
        EffectSettings d = new(), same = new EffectSettings().Sane();
        Assert.Equal(JsonSerializer.Serialize(d), JsonSerializer.Serialize(same)); // what it starts with is all sane
        Assert.Equal(d.Colour, new EffectSettings { Colour = [1, 1] }.Sane().Colour);
    }

    [Fact]
    public void Space_bends_as_it_tears_and_entrances_draw_in_dust_unless_turned_off()
    {
        EffectSettings d = new();
        Assert.Equal((1f, 0f), (d.TearBend, d.Dust)); // (dust off unless asked for)
        // The shader takes each 0 to 2 in hundredths (FieldMaterial.Strengths): more is held at 2, less at 0, nonsense is the default.
        EffectSettings s = new EffectSettings { TearBend = 7, Dust = -1 }.Sane();
        Assert.Equal((2f, 0f), (s.TearBend, s.Dust));
        Assert.Equal((1f, 0f), (new EffectSettings { TearBend = float.NaN, Dust = float.PositiveInfinity }.Sane().TearBend, new EffectSettings { Dust = float.NaN }.Sane().Dust));
    }
}
