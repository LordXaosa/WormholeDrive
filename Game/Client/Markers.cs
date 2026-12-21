using System.Diagnostics;
using Keen.Game2.Client.GameSystems.GPS;
using Keen.VRage.Library.Mathematics;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Client;

/// <summary>
/// The markers on the player's screen (places, signals, ore, blocks shown on the HUD) stand in the world they have left, so they
/// aren't drawn while the player is in a wormhole: they fade out as the player passes the entrance's horizon and back in as they
/// pass the exit's (<see cref="RideView.Inside"/>). Only the drawing changes: which of them the player shows is theirs, and is
/// never touched, so there is nothing to put back.
/// </summary>
internal static class Markers
{
    // Told from the frame's update, asked from the game's drawing, which may run on another thread: hence the lock.
    private static readonly object Gate = new();
    private static readonly MarkerFade Fade = new();

    // How much of the markers shows while the game draws those on the screen; 0 the rest of the time, so markers it draws
    // anywhere else (the map) are left alone. Its own for each thread.
    [ThreadStatic] private static float _drawing;

    private static double Now => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;

    private static volatile int _viewLane = -1;

    /// <summary>Told every frame which lane the player's view is in, or -1 (LaneSight).</summary>
    public static void ViewIn(int lane) => _viewLane = lane;

    /// <summary>
    /// Hooked before the game draws a marker, or a bunch of them (GPSMarkerHelpers.DisplayMarker): one that stands in a lane the player
    /// isn't in is never drawn, whatever it is (a place, a ship's signal, a block shown on the HUD, a name from another plugin). So nobody
    /// sees a signal go by out there. From a bunch drawn as one, those are taken out, and the rest is drawn as if they had never been in it.
    /// </summary>
    /// <returns>Whether the game goes on to draw it.</returns>
    public static bool NotInLanes(ref MarkerBunch bunch)
    {
        int mine = _viewLane, before = bunch.Markers.Count;
        for (int i = bunch.Markers.Count - 1; i >= 0; i--)
            if (TransitLanes.LaneAt(bunch.Markers[i].Marker.Position) is var lane && lane >= 0 && lane != mine)
                bunch.Markers.RemoveAt(i);
        if (bunch.Markers.Count == before)
            return true;
        if (bunch.Markers.Count == 0)
            return false;
        // Drawn with what is left, where what is left stands: neither its count nor its place gives the rest away.
        Vector3D sum = Vector3D.Zero;
        double far = 0;
        for (int i = 0; i < bunch.Markers.Count; i++)
        {
            sum += bunch.Markers[i].Marker.Position;
            far += bunch.Markers[i].Distance;
        }
        bunch.AvgWorldPosition = sum / bunch.Markers.Count;
        bunch.BunchDistance = far / bunch.Markers.Count;
        return true;
    }

    /// <summary>Told every frame whether the player is inside a wormhole.</summary>
    public static void Tell(bool inside)
    {
        lock (Gate)
            Fade.Tell(Now, inside);
    }

    /// <summary>As the game starts to draw the markers on the screen (GPSMarkerRenderSessionComponent.DrawHUDMarkers).</summary>
    /// <param name="fades">Whether each marker can be made see-through (<see cref="SeeThrough"/> is hooked in). If not, they are drawn or not.</param>
    /// <returns>Whether any of them shows.</returns>
    public static bool Begin(bool fades)
    {
        double opacity;
        bool inside;
        lock (Gate)
            (opacity, inside) = (Fade.Drawn(Now), Fade.Inside);
        _drawing = fades ? (float)opacity : inside ? 0f : 1f;
        return _drawing > 0;
    }

    /// <summary>As the game is done drawing them.</summary>
    public static void End() => _drawing = 0;

    /// <summary>
    /// Hooked before the game draws one marker, or a bunch of them, on the screen (GPSMarkerHelpers.DisplayMarker). The game's
    /// settings for it carry a see-through amount that its icon, name and distance are all drawn with (GPSMarkerHelpers.ApplyOpacity).
    /// On the screen the game always has it at 1; here it is made as much as the fade has it.
    /// </summary>
    public static void SeeThrough(ref GPSMarkerHelpers.MarkerDrawSettings settings)
    {
        if (_drawing is > 0f and < 1f)
            settings.Opacity *= _drawing;
    }
}
