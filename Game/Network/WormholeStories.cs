using Keen.VRage.Core.Game.Systems;
using Keen.VRage.Multiplayer;
using Keen.VRage.Multiplayer.NetworkStories;

namespace WormholeDrive.Game.Network;

/// <summary>
/// The plugin's messages, carried by the game's own networking (and so by SE2 Online's). News is one JSON string of
/// <see cref="Rules.News"/>, which keeps the network contract to strings and numbers: nothing that has to exist first on
/// the other side.
/// </summary>
public static class WormholeStories
{
    /// <summary>Server to one player.</summary>
    public static async NetworkStory Tell(Session session, ClientId client, string news)
    {
        await MoveTo.Client(client);
        ClientInbox.Post(session, news);
    }

    /// <summary>A player's game, when its world starts: asks for every mouth already open.</summary>
    public static async NetworkStory Hello(Session session, int newsVersion)
    {
        ReplicationEventContext context = await MoveTo.Server(null);
        Server.WormholeServer.For(session)?.Greet(context.ClientId, newsVersion);
    }

    /// <summary>A player's game whose view is in a lane, but which wasn't there when the trip began: asks what trip it is.</summary>
    public static async NetworkStory AskRide(Session session, int lane)
    {
        ReplicationEventContext context = await MoveTo.Server(null);
        Server.WormholeServer.For(session)?.TellRide(context.ClientId, lane);
    }
}
