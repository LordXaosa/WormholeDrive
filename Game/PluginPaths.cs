namespace WormholeDrive.Game;

/// <summary>Where the plugin's files are: what ships with it, and what it writes.</summary>
internal static class PluginPaths
{
    /// <summary>The folder of the DLL. Content, Shaders and Sounds sit next to it.</summary>
    public static string Home { get; private set; } = AppContext.BaseDirectory;

    /// <summary>config.json, effects.json, the trip journal and the logs.</summary>
    public static string Data { get; private set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SpaceEngineers2", "WormholeDrive");

    /// <summary>
    /// The game's own data folder if it was started with one (a dedicated server's profile), else the usual one, else next to
    /// the plugin: whichever can be written to, because no trip starts before its way back is written down.
    /// </summary>
    public static void FindData(IEnumerable<string> gameArgs)
    {
        const string option = "-appData:";
        string? own = gameArgs.FirstOrDefault(a => a.StartsWith(option, StringComparison.OrdinalIgnoreCase))?[option.Length..].Trim('"');
        string usual = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        foreach (string folder in new[]
                 {
                     string.IsNullOrWhiteSpace(own) ? "" : Path.Combine(own, "WormholeDrive"),
                     usual.Length == 0 ? "" : Path.Combine(usual, "SpaceEngineers2", "WormholeDrive"),
                     Path.Combine(Home, "Data"),
                 })
        {
            if (folder.Length == 0)
                continue;
            try
            {
                Directory.CreateDirectory(folder);
                string probe = Path.Combine(folder, ".writable");
                File.WriteAllText(probe, "");
                File.Delete(probe);
                Data = folder;
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
            {
                // try the next
            }
        }
    }

    public static void FindHome(string? dllPath)
    {
        if (!string.IsNullOrEmpty(dllPath) && Path.GetDirectoryName(dllPath) is { Length: > 0 } folder)
            Home = folder;
    }

    public static string Project => Path.Combine(Home, "WormholeContent", "WormholeDrive.vrgproj");
    public static string Sounds => Path.Combine(Home, "Sounds");

    /// <summary>Whether this game runs as a dedicated server.</summary>
    public static bool DedicatedServer { get; set; }

    /// <summary>Whether the block's content was found and added at start.</summary>
    public static bool ContentAdded { get; set; }
}
