namespace WormholeDrive.Game;

/// <summary>The server's rules a player's game needs to know. Where this game runs the world, its own config decides.</summary>
internal static class ServerRules
{
    private static bool? _told;

    /// <summary>Whether the server lets those who go through an opening pass through rock (<see cref="Rules.RulesNews.Untouched"/>).</summary>
    public static bool Untouched { get; set; }

    /// <summary>
    /// Set from the server's greeting in a joined game; read by the map's fast travel hook. Until a WormholeDrive has said so (a server
    /// without it, or one that hasn't answered yet), the game's fast travel is left alone.
    /// </summary>
    public static bool ReplaceFastTravel
    {
        get => _told ?? (Server.ConfigFile.Here && Server.ConfigFile.Live.ReplaceFastTravel);
        set => _told = value;
    }

    private static float? _web;

    /// <summary>
    /// How much of the web the tunnel is a strand of, as the server sets it (0 to 2, 0: none); where this game runs the world, as its
    /// own config does. Null where nothing says so (a server older than 0.8.27): then the player's own counts.
    /// </summary>
    public static float? Web
    {
        get => _web ?? (Server.ConfigFile.Here ? Rules.TunnelRoute.Web(Server.ConfigFile.Live.TunnelWeb, (float)Server.ConfigFile.Live.TunnelWebDensity) : null);
        set => _web = value;
    }

    private static string? _style;

    /// <summary>How the tunnel looks as the server sets it (TunnelRoute.Classic or Citizen); where this game runs the world, as its own config does.</summary>
    public static string Style
    {
        get => _style ?? (Server.ConfigFile.Here ? Rules.TunnelRoute.Style(Server.ConfigFile.Live.TunnelStyle) : Rules.TunnelRoute.Classic);
        set => _style = Rules.TunnelRoute.Style(value);
    }

    /// <summary>As a world closes: what its server said doesn't hold for the next one.</summary>
    public static void Forget()
    {
        _told = null;
        _web = null;
        _style = null;
        Untouched = false;
        Server.ConfigFile.Gone();
    }
}
