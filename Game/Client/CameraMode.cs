using System.Runtime.CompilerServices;

namespace WormholeDrive.Game.Client;

/// <summary>
/// A cockpit whose ship follows the mouse has a camera mode of its own, which the game drops while no gyro works, putting the
/// camera back to its default angle and distance each time it goes or comes. Ours go off for the length of a trip, so for that
/// long the mode stays what it was before.
/// </summary>
internal static class CameraMode
{
    private static readonly ConditionalWeakTable<object, StrongBox<bool>> Before = new();
    private static long _until = long.MinValue;

    /// <summary>Called every frame of a trip. Lasts a little longer than the trip: the gyros take a moment to come back.</summary>
    public static void Hold() => _until = Environment.TickCount64 + 3000;

    /// <summary>What a cockpit or its camera says about the mode now, or said before the trip.</summary>
    public static bool Steady(object who, bool now)
    {
        StrongBox<bool> before = Before.GetValue(who, _ => new StrongBox<bool>(now));
        if (Environment.TickCount64 > _until)
            before.Value = now;
        return before.Value;
    }
}
