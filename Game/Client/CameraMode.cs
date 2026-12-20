using WormholeDrive.Rules;

namespace WormholeDrive.Game.Client;

/// <summary>
/// A cockpit whose ship follows the mouse has a camera mode of its own, which the game drops while no gyro works, putting the
/// camera back to its default angle and distance each time it goes or comes. Ours go off for the length of a trip, so for that
/// long the mode stays what it was before.
/// </summary>
internal static class CameraMode
{
    private static readonly ModeHold Seat = new(usually: true); // most ships have gyros
    private static readonly ModeHold View = new(usually: null); // whether a seat steers by the mouse at all is its own to say
    private static long _until = long.MinValue;

    /// <summary>Called every frame of a trip. Lasts a little longer than the trip: the gyros take a moment to come back.</summary>
    public static void Hold() => _until = Environment.TickCount64 + 3000;

    private static bool Held => Environment.TickCount64 <= _until;

    /// <summary>Whether a cockpit can steer by the mouse.</summary>
    public static bool SeatSteers(object seat, bool now) => Seat.Steady(seat, now, Held);

    /// <summary>Whether its camera goes by that.</summary>
    public static bool ViewFollows(object view, bool now) => View.Steady(view, now, Held);
}
