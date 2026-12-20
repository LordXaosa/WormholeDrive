using System.Text.Json;
using System.Text.Json.Nodes;
using WormholeDrive.Game.Effects;
using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

/// <summary>An update adds the settings that are new to a file, and changes none that are in it.</summary>
public class UpdateKeepsSettingsTests
{
    private static readonly JsonDocumentOptions Comments = new() { CommentHandling = JsonCommentHandling.Skip };
    private static JsonObject Object(string json) => JsonNode.Parse(json, null, Comments)!.AsObject();

    /// <summary>What a server had in its file on 0.7.25, before the balance was gone over: every one of these defaults is another now, or could be.</summary>
    private const string From0725 = """
        { "FileVersion": 12, "Debug": false, "Benchmark": true, "ShipMaxKm": 1000, "SecondsPer1000Km": 10, "MinTripSeconds": 5, "MinExitSpeed": 10, "PullSpeed": 50,
          "MetresAhead": 50, "MouthScale": 2, "DarkTimeFactor": 4, "PassThroughBystanders": true, "StationGateFromCentreMetres": 1000, "SmallMaxKm": 650, "SmallHeatFactor": 1.5,
          "Cooling": "ice", "StationCooling": false, "HeatBase": 200, "IcePerDegree": 5, "StationHoldHeatPerMW": 0.02, "OpenSizeExponent": 0.5, "GateOpenCostFactor": 0.5,
          "GateHoldBaseMW": 5, "GateHoldMWPer1000Km": 7.5,
          "Recipes": {
            "Small": { "Needed": { "Ultra-Resistant Plate": 10, "Gravity Core": 2, "Mainframe": 2, "Ion Accelerator": 1, "Advanced Compressor": 1, "Laser": 2, "Superconductor": 4 }, "Finishing": { "Ultra-Resistant Plate": 6 } },
            "Large": { "Needed": { "Steel Plate": 4 }, "Finishing": {} },
            "Station": { "Needed": { "Ultra-Resistant Plate": 50, "Gravity Core": 12 }, "Finishing": { "Ultra-Resistant Plate": 30 } } } }
        """;

    [Fact]
    public void Nothing_in_an_older_file_is_changed_whichever_version_wrote_it()
    {
        int newest = new WormholeConfig().FileVersion;
        for (int version = 0; version < newest; version++)
        {
            JsonObject before = Object(From0725);
            if (version == 0)
                before.Remove("FileVersion"); // (the first ones had none)
            else
                before["FileVersion"] = version;
            JsonObject after = Object(WormholeConfig.Parse(before.ToJsonString(), out bool updated).ToJson());
            Assert.True(updated);
            foreach ((string name, JsonNode? value) in before)
                if (name != "FileVersion")
                    Assert.True(JsonNode.DeepEquals(value, after[name]), $"version {version}, {name}: {value?.ToJsonString()} became {after[name]?.ToJsonString()}");
            Assert.Equal(newest, (int)after["FileVersion"]!);
        }
    }

    /// <summary>Each setting by itself, at something that isn't its default: that too comes through as it was.</summary>
    [Fact]
    public void Every_setting_that_was_changed_by_hand_is_kept()
    {
        JsonObject defaults = Object(JsonSerializer.Serialize(new WormholeConfig()));
        foreach ((string name, JsonNode? value) in defaults)
        {
            JsonNode? own = value?.GetValueKind() switch
            {
                JsonValueKind.True => false,
                JsonValueKind.False => true,
                JsonValueKind.Number when name != "FileVersion" => (double)value! is var number && number >= 2 ? number - 0.5 : number + 0.25,
                _ => null,
            };
            if (own == null)
                continue;
            var file = new JsonObject { ["FileVersion"] = 9, [name] = own };
            JsonObject after = Object(WormholeConfig.Parse(file.ToJsonString()).ToJson());
            Assert.True(after[name]!.ToJsonString() == file[name]!.ToJsonString(), $"{name}: {file[name]!.ToJsonString()} became {after[name]!.ToJsonString()}");
        }
    }

    [Fact]
    public void The_players_own_file_gets_what_is_new_and_keeps_the_rest()
    {
        const string old = """{ "Brightness": 1.5, "Colour": [0.35, 0.68, 1], "Volume": 0.25, "Comments": true, }""";
        Assert.True(NewSettings.MissingFrom(old, SettingNotes.Effects));
        var format = new JsonSerializerOptions { WriteIndented = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        string written = JsonSerializer.Deserialize<EffectSettings>(old, format)!.ToJson(format);
        Assert.False(NewSettings.MissingFrom(written, SettingNotes.Effects)); // and so it is written once only
        JsonObject after = Object(written);
        Assert.Equal((1.5, 0.25, 0.35, 0.9), ((double)after["Brightness"]!, (double)after["Volume"]!, (double)after["Colour"]![0]!, (double)after["ExitFade"]!));
    }

    [Fact]
    public void What_is_new_is_added_and_a_second_start_changes_nothing()
    {
        string once = WormholeConfig.Parse(From0725).ToJson();
        JsonObject after = Object(once);
        foreach ((string name, JsonNode? _) in Object(JsonSerializer.Serialize(new WormholeConfig())))
            Assert.True(after.ContainsKey(name), name);
        Assert.Equal(once, WormholeConfig.Parse(once, out bool again).ToJson());
        Assert.False(again);
    }
}
