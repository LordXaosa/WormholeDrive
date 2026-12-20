namespace WormholeDrive.Game.Client;

/// <summary>
/// The markers on the player's screen (places, signals, ore) stand in the world they have left, so in the tunnel they aren't drawn.
/// Only the drawing is left out: which of them the player shows is theirs, and is never touched, so there is nothing to put back.
/// </summary>
internal static class Markers
{
    private static long _until = long.MinValue;

    /// <summary>Called every frame the player's view is in the tunnel. Not heard from for a moment, they are drawn again.</summary>
    public static void Hide() => _until = Environment.TickCount64 + 250;

    /// <summary>From the first frame outside.</summary>
    public static void Show() => _until = long.MinValue;

    public static bool Hidden => Environment.TickCount64 <= _until;
}
