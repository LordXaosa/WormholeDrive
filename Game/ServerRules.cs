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

    /// <summary>As a world closes: what its server said doesn't hold for the next one.</summary>
    public static void Forget()
    {
        _told = null;
        Untouched = false;
        Server.ConfigFile.Gone();
    }
}
