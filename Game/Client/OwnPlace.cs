using System.Runtime.CompilerServices;
using Keen.Game2.Client.GameSystems.PlayerControl;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.Library.Mathematics;
using SE2Core;

namespace WormholeDrive.Game.Client;

/// <summary>
/// Where the player themself is: the seat they sit in, or their body on foot. With the camera behind the ship, that goes through a
/// wormhole's horizon well before the view does. It is the place the game measures the markers' distances from as well
/// (GPSMarkerHelpers.GetAnchorPosition: the top thing the player controls that a camera can look from).
/// </summary>
internal sealed class OwnPlace(Session session)
{
    private bool _lost, _told;

    /// <summary>Where it is now. Null while there is none (no body, between lives); and if this game can't tell, never.</summary>
    public Vector3D? Find()
    {
        if (_lost)
            return null;
        try
        {
            return Ask();
        }
        catch (Exception ex)
        {
            // A game that no longer has what is asked for: for good. Anything else costs this one frame. Either way the view alone
            // decides meanwhile, as it did before.
            _lost = ex is MissingMemberException or TypeLoadException;
            if (!_told || _lost)
                Log.Write(_lost ? $"The player's own seat can't be found in this game version, so the markers go and come back by the view alone: {ex.Message}"
                    : $"The player's own seat couldn't be found this frame, so the view alone counted for the markers: {ex.Message}");
            _told = true;
            return null;
        }
    }

    // On its own, so that a game which no longer has what it asks for fails in the call inside the try above.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private Vector3D? Ask() =>
        session.Get<ClientPlayersSessionComponent>()?.LocalPlayerController?.GetTopObservableEntity() is { } own && !own.Gone()
            ? own.Data.GetWorldTransform().Position
            : null;
}
