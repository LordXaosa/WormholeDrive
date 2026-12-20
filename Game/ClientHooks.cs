using Keen.VRage.Core.Game.Systems;

namespace WormholeDrive.Game;

/// <summary>The only way into the client code, kept in its own class so a dedicated server never compiles a call into it.</summary>
internal static class ClientHooks
{
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    public static void Frame(object camera) => Client.WormholeClient.Frame((Keen.Game2.Client.GameSystems.CameraSystems.CameraComponent)camera);

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    public static void Before(object camera) => Client.WormholeClient.Before((Keen.Game2.Client.GameSystems.CameraSystems.CameraComponent)camera);

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    public static void Lines(object lines) => Client.GateOutline.Draw((Keen.Game2.Client.GameSystems.UI3D.UI3DSessionComponent)lines);

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    public static void SpeedLines(object? effect) => Client.WormholeClient.SpeedLines(effect);

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    public static void Unload(Session session) => Client.WormholeClient.Unload(session);
}
