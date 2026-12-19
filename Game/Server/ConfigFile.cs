using SE2Core;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Server;

/// <summary>
/// config.json in the plugin's data folder, written with every setting the first time so it is easy to edit, and read again
/// when it changes, so a server can retune while running.
/// </summary>
internal sealed class ConfigFile
{
    private readonly string _path = Path.Combine(PluginPaths.Data, "config.json");
    private DateTime _seen;
    private double _checkedAt = double.NegativeInfinity;
    private bool _first = true;
    // Every look at the disk after the first is done off the game's thread: a server's disk can stall for a second, and
    // the game would stall with it. A change made in the game bumps the generation, so a look started before it is dropped.
    private int _generation;
    private Task<Reading>? _reading;
    private Task<(int Generation, DateTime Stamp)>? _writing;

    private sealed record Reading(int Generation, DateTime Stamp, WormholeConfig? Rules, List<string> Notes);

    public WormholeConfig Current { get; private set; } = new();

    /// <summary>The rules the running world uses, for the parts of the plugin that aren't handed them.</summary>
    public static WormholeConfig Live { get; private set; } = new();

    /// <summary>Changed from within the game: in force at once, and written down (off the game's thread).</summary>
    public void Change(WormholeConfig rules)
    {
        Live = Current = rules.Sane();
        int generation = ++_generation;
        string json = Current.ToJson(), path = _path;
        _writing = Task.Run(() =>
        {
            File.WriteAllText(path, json);
            return (generation, File.GetLastWriteTimeUtc(path));
        });
    }

    /// <summary>True when the rules have just been read, the first time or again.</summary>
    public bool Refresh(double now)
    {
        if (_first)
        {
            _first = false; // the first read waits: the world shouldn't start on rules it was not given
            return Apply(Read(_path, _generation, default));
        }
        if (_writing is { IsCompleted: true } wrote)
        {
            _writing = null;
            if (wrote.IsCompletedSuccessfully && wrote.Result.Generation == _generation)
                _seen = wrote.Result.Stamp;
            else if (!wrote.IsCompletedSuccessfully)
                Log.Write($"The change holds only until the world closes, it couldn't be written down: {wrote.Exception?.GetBaseException().Message}");
        }
        if (_reading is { IsCompleted: true } read)
        {
            _reading = null;
            if (read.IsCompletedSuccessfully && read.Result.Generation == _generation && _writing == null && Apply(read.Result))
                return true;
        }
        if (now - _checkedAt < 5 || _reading != null || _writing != null)
            return false;
        _checkedAt = now;
        (string path, int generation, DateTime seen) = (_path, _generation, _seen);
        _reading = Task.Run(() => Read(path, generation, seen));
        return false;
    }

    private bool Apply(Reading reading)
    {
        foreach (string note in reading.Notes)
            Log.Write(note);
        if (reading.Rules == null)
            return false;
        _seen = reading.Stamp;
        Live = Current = reading.Rules;
        return true;
    }

    /// <summary>Looks at the file (any thread): new rules if it changed since <paramref name="seen"/>, else none.</summary>
    private static Reading Read(string path, int generation, DateTime seen)
    {
        var notes = new List<string>();
        try
        {
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, new WormholeConfig().ToJson());
                notes.Add($"Wrote the default rules to {path}");
            }
            DateTime stamp = File.GetLastWriteTimeUtc(path);
            if (stamp == seen)
                return new Reading(generation, seen, null, notes);
            WormholeConfig rules = WormholeConfig.Parse(File.ReadAllText(path), out bool updated);
            notes.Add($"Rules read from {path}");
            if (updated)
            {
                File.WriteAllText(path, rules.ToJson());
                stamp = File.GetLastWriteTimeUtc(path);
                notes.Add("The rules file was from an older version: written again with the new settings, yours kept.");
            }
            return new Reading(generation, stamp, rules, notes);
        }
        catch (Exception ex)
        {
            notes.Add($"Rules not read, keeping the ones in use: {ex.Message}");
            return new Reading(generation, seen, null, notes);
        }
    }
}
