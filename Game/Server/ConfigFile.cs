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

    public WormholeConfig Current { get; private set; } = new();

    /// <summary>The rules the running world uses, for the parts of the plugin that aren't handed them.</summary>
    public static WormholeConfig Live { get; private set; } = new();

    /// <summary>Changed from within the game: in force at once, and written down.</summary>
    public void Change(WormholeConfig rules)
    {
        Live = Current = rules.Sane();
        try
        {
            File.WriteAllText(_path, Current.ToJson());
            _seen = File.GetLastWriteTimeUtc(_path);
        }
        catch (Exception ex)
        {
            Log.Write($"The change holds only until the world closes, it couldn't be written down: {ex.Message}");
        }
    }

    /// <summary>True when the rules have just been read, the first time or again.</summary>
    public bool Refresh(double now)
    {
        if (now - _checkedAt < 5)
            return false;
        _checkedAt = now;
        try
        {
            if (!File.Exists(_path))
            {
                Directory.CreateDirectory(PluginPaths.Data);
                File.WriteAllText(_path, new WormholeConfig().ToJson());
                Log.Write($"Wrote the default rules to {_path}");
            }
            DateTime stamp = File.GetLastWriteTimeUtc(_path);
            if (stamp == _seen)
                return false;
            _seen = stamp;
            Current = WormholeConfig.Parse(File.ReadAllText(_path), out bool updated);
            Live = Current;
            Log.Write($"Rules read from {_path}");
            if (updated)
            {
                File.WriteAllText(_path, Current.ToJson());
                _seen = File.GetLastWriteTimeUtc(_path);
                Log.Write("The rules file was from an older version: written again with the new settings, yours kept.");
            }
            return true;
        }
        catch (Exception ex)
        {
            Log.Write($"Rules not read, keeping the ones in use: {ex.Message}");
            return false;
        }
    }
}
