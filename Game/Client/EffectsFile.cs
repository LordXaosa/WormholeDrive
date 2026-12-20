using System.Text.Json;
using SE2Core;
using WormholeDrive.Game.Effects;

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
            EffectSettings read = JsonSerializer.Deserialize<EffectSettings>(text, Format) ?? new EffectSettings();
            _seen = stamp; // only once read: a file caught half-saved is read again next time
            if (!text.Contains(nameof(EffectSettings.Benchmark), StringComparison.OrdinalIgnoreCase))
            {
                // From before there was as much to set: the new settings are written in beside what the player has chosen.
                File.WriteAllText(_path, JsonSerializer.Serialize(read, Format));
                _seen = File.GetLastWriteTimeUtc(_path);
            }
            if (read.Colour is not { Length: 3 } || read.Colour is [0.35f, 0.68f, 1f]) // (the last: what used to be written there, a little paler than the preview's)
                read.Colour = new EffectSettings().Colour;
            Current = read;
            return !first;
        }
        catch (Exception ex)
        {
            Log.Write($"effects.json not read, keeping the settings in use: {ex.Message}");
            return false;
        }
    }
}
