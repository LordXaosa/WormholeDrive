using System.Text.Json;
using SE2Core;
using WormholeDrive.Game.Effects;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Client;

/// <summary>effects.json: how wormholes look and sound on this PC. Read again when it changes.</summary>
internal sealed class EffectsFile
{
    private static readonly JsonSerializerOptions Format = new() { WriteIndented = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true, PropertyNameCaseInsensitive = true };
    private readonly string _path = Path.Combine(PluginPaths.Data, "effects.json");
    private DateTime _seen;
    private double _checkedAt = double.NegativeInfinity;

    public EffectSettings Current { get; private set; } = new();

    /// <summary>True when the settings changed, so what is drawn must be made again.</summary>
    private void Complain(string problem)
    {
        Problem = problem;
        Log.Write("PROBLEM: " + problem);
    }

    /// <summary>What is wrong with the file, until the player has been told.</summary>
    public string? Problem { get; set; }

    public bool Refresh(double now)
    {
        if (now - _checkedAt < 3)
            return false;
        bool first = double.IsNegativeInfinity(_checkedAt); // nothing has been made with them yet
        _checkedAt = now;
        try
        {
            if (!File.Exists(_path))
            {
                Directory.CreateDirectory(PluginPaths.Data);
                File.WriteAllText(_path, JsonSerializer.Serialize(new EffectSettings(), Format));
            }
            DateTime stamp = File.GetLastWriteTimeUtc(_path);
            if (stamp == _seen)
                return false;
            string text = File.ReadAllText(_path);
            _seen = stamp; // (a broken one isn't read again until it is saved again)
            EffectSettings read = LenientJson.Read<EffectSettings>(text, Format, out IReadOnlyList<string> wrong);
            if (wrong.Count > 0)
                Complain($"effects.json: {string.Join("; ", wrong)}. Everything else in it counts.");
            else if (!text.Contains(nameof(EffectSettings.Benchmark), StringComparison.OrdinalIgnoreCase))
            {
                // From before there was as much to set: the new settings are written in beside what the player has chosen.
                File.WriteAllText(_path, JsonSerializer.Serialize(read, Format));
                _seen = File.GetLastWriteTimeUtc(_path);
            }
            if (read.Colour is [0.35f, 0.68f, 1f]) // (what used to be written there, a little paler than the preview's)
                read.Colour = new EffectSettings().Colour;
            Current = read.Sane();
            return !first;
        }
        catch (JsonException ex)
        {
            Complain($"effects.json can't be read, {LenientJson.Where(ex)} The settings from before stay in force until it is mended and saved.");
            return false;
        }
        catch (Exception ex)
        {
            Log.Write($"effects.json not read, keeping the settings in use: {ex.Message}");
            return false;
        }
    }
}
