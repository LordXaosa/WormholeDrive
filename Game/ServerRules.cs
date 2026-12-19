namespace WormholeDrive.Game;

/// <summary>The server's rules a player's game needs to know. Where this game runs the world, its own config decides.</summary>
internal static class ServerRules
{
    private static bool? _told;

    /// <summary>Set from the server's greeting in a joined game; read by the map's fast travel hook.</summary>
    public static bool ReplaceFastTravel
    {
        get => _told ?? Server.ConfigFile.Live.ReplaceFastTravel;
        set => _told = value;
    }
}
