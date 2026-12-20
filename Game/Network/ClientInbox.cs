using System.Collections.Concurrent;
using Keen.VRage.Core.Game.Systems;

namespace WormholeDrive.Game.Network;

/// <summary>
/// News waiting for the player's game to show it. Kept apart from the client code so a dedicated server, which never shows
/// anything, never loads that code.
/// </summary>
public static class ClientInbox
{
    private static readonly ConcurrentQueue<(Session Session, string News)> Waiting = new();

    internal static void Post(Session session, string news) => Waiting.Enqueue((session, news));

    internal static bool TryTake(out (Session Session, string News) item) => Waiting.TryDequeue(out item);

    internal static void Clear() => Waiting.Clear();
}
