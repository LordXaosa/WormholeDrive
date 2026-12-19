using System.Runtime.CompilerServices;
using HarmonyLib;
using Keen.VRage.Core.Game.Components;
using Keen.Game2.Simulation.GameSystems.FastTravel;
using Keen.Game2.Simulation.StreamedUI.Terminal.ControlPanel.BlockDetails;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.Library.Utils;
using SE2Core;
using WormholeDrive.Game.Drive;
using WormholeDrive.Game.Server;

namespace WormholeDrive.Game;

/// <summary>
/// Every place the plugin hooks into the game. Each feature checks the game members it needs before anything is patched;
/// one that doesn't match this game build stays off, and the log says what changed.
/// </summary>
[FeatureDeclarations]
internal static class Hooks
{
    public const string HarmonyId = "se2.wormholedrive";
    private const string CameraType = "Keen.Game2.Client.GameSystems.CameraSystems.CameraComponent";

    public static Feature World = null!;
    public static Feature Effects = null!;
    public static Feature Camera = null!;
    public static Feature SpeedLines = null!;
    public static Feature Seamless = null!;
    public static Feature Outline = null!;
    public static Feature Hotbar = null!;
    public static Feature Dangers = null!;
    public static Feature StationNetwork = null!;
    public static Feature SaveTrips = null!;
    public static Feature NoFastTravel = null!;
    public static Feature NoFastTravelMap = null!;

    private static readonly ConditionalWeakTable<Session, StrongBox<bool>> Simulates = new();

    /// <summary>Whether a world session simulates (single player, host, dedicated server), from the session's own services.</summary>
    private static bool IsServer(Session session)
    {
        try
        {
            return session.Get<Keen.Game2.Simulation.GameSystems.EntityConfigurators.ServerInfoProvider>()?.IsServer == true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static void Declare()
    {
        World = Feature.Define("Wormholes (server)", f =>
        {
            f.Postfix(typeof(Session), "Update", typeof(Hooks), nameof(AfterSessionUpdate));
            f.NeedMethod("Keen.Game2.Simulation.GameSystems.Physicss.IFindConnectedEntities", "FindConnectedEntities");
            f.NeedMethod("Keen.Game2.Simulation.GameSystems.Physicss.IFindFreeSpace", "TryProbeLargeScaleFreeSpace");
            f.NeedMethod("Keen.VRage.Core.Game.GameSystems.SpaceProbe.ISpaceProbeSystem", "PreloadAsync", pick: m => m.GetParameters() is [{ ParameterType.Name: "BoundingBoxD" }, _]);
            f.NeedMethod("Keen.VRage.Core.Game.Data.EntityTransformFunctions", "Teleport");
            f.NeedProperty("Keen.Game2.Simulation.WorldObjects.CubeBlocks.PowerableBlockComponent", "Enabled");
            f.NeedType("Keen.Game2.Simulation.WorldObjects.CubeBlocks.Movement.GyroscopeComponent");
            // Without its content the block isn't in the game: the game then says so on screen ("features unavailable").
            if (!Feature.Offline)
                f.Need("the block's WormholeContent folder next to the plugin (reinstall the whole WormholeDrive folder)", () => PluginPaths.ContentAdded);
        });
        // The client half is looked up by name: a dedicated server never loads the game's client code.
        Effects = Feature.Define("Wormhole effects (players)", f =>
        {
            f.Postfix(CameraType, "Update", typeof(Hooks), nameof(AfterCameraUpdate));
            f.Prefix(CameraType, "Update", typeof(Hooks), nameof(BeforeCameraUpdate));
            f.NeedMethod(CameraType, "SetNextTransitionNonSmooth");
            f.NeedType("Keen.Game2.Simulation.WorldObjects.Movement.TargetControlData");
            // Not Session.Dispose itself: it has an exception filter Harmony can't rewrite. Dispose calls this on every
            // session component first; those that don't override it run this empty base, so it runs as each world closes.
            f.Postfix(typeof(SessionComponent), "OnBeforeSessionUnloaded", typeof(Hooks), nameof(AfterComponentUnloaded));
            f.NeedMethod("Keen.VRage.Core.Game.Components.SessionComponent", "get_Session");
        });
        Camera = Feature.Define("Steady camera in wormholes (players)", f =>
        {
            f.Postfix("Keen.Game2.Client.GameSystems.PlayerControl.PlayerInput.InputHandlers.CockpitInputHandlerComponent", "CheckVisibility", typeof(Hooks), nameof(SteadyMode));
            f.Postfix("Keen.Game2.Client.GameSystems.CameraSystems.Adapters.CubeGridThirdPersonAdapterComponent", "get_EnableTargetBased", typeof(Hooks), nameof(SteadyMode));
        });
        Seamless = Feature.Define("Unbroken picture through wormholes (players)", f =>
        {
            RenderCarryOn.Load();
            f.Prefix(RenderCarryOn.Owner, "SetCameraParameters", typeof(RenderCarryOn), nameof(RenderCarryOn.Before), pick: m => m.GetParameters().Length == 8);
            f.Need("the renderer's view (RenderView)", RenderCarryOn.Found);
        });
        SpeedLines = Feature.Define("Speed lines in wormholes (players)", f =>
        {
            f.Postfix("Keen.Game2.Client.GameSystems.CameraSystems.CameraMovementEffectsComponent", "OnUpdateCameraMovementEffect", typeof(Hooks), nameof(AfterSpeedLines));
        });
        Outline = Feature.Define("Outline of where a station gate opens (players)", f =>
        {
            const string Lines = "Keen.Game2.Client.GameSystems.UI3D.UI3DSessionComponent";
            f.Postfix(Lines, "UpdateTransform", typeof(Hooks), nameof(AfterLinesReady));
            f.NeedMethod("Keen.Game2.Client.GameSystems.UI3D.UI3DDefaultRendering", "DrawSensorField");
        });
        // Nothing is patched for these: they only say in the log if the game no longer has what they need.
        StationNetwork = Feature.Define("Prebuilt station gates (server)", f =>
        {
            f.NeedType("Keen.Game2.Simulation.GameSystems.FastTravel.FastTravelSessionComponent");
            f.NeedType("Keen.Game2.Simulation.GameSystems.FastTravel.FastTravelFieldComponent");
            f.NeedType("Keen.Game2.Simulation.WorldObjects.SafeZones.SafeZoneComponent");
            f.NeedProperty("Keen.Game2.Simulation.GameSystems.FastTravel.FastTravelSessionComponent", "Fields");
            f.NeedProperty("Keen.Game2.Simulation.GameSystems.FastTravel.FastTravelFieldComponent", "Destinations");
            f.NeedProperty("Keen.Game2.Simulation.GameSystems.FastTravel.FastTravelFieldComponent", "Name");
            f.NeedProperty("Keen.Game2.Simulation.WorldObjects.SafeZones.SafeZoneComponent", "WorldArea");
        });
        SaveTrips = Feature.Define("Trips kept in the world save (server)", f =>
        {
            f.Postfix("Keen.Game2.Game.GameComponents.GameWorldBuilder", "CreateBaseGame", typeof(WormholeDrive.Game.Server.TripSave), nameof(WormholeDrive.Game.Server.TripSave.AfterBaseGame));
            f.NeedType("Keen.Game2.Simulation.RuntimeSystems.Saves.IWorldSessionSaveGameListener");
            f.NeedProperty("Keen.Game2.Game.SessionComponents.WorldSessionComponent", "OwnedSession");
        });
        Dangers = Feature.Define("Cut ships, warheads and passing through (server)", f =>
        {
            f.NeedMethod("Keen.Game2.Simulation.WorldObjects.Weapons.ExplosiveBlockComponent", "DestroyAndExplode");
            f.NeedMethod("Keen.Game2.Simulation.WorldObjects.CubeGrids.CubeGridComponent", "RemoveBlock");
            f.NeedMethod("Keen.VRage.Physics.IPhysics", "AllocateCollisionSystemGroupId");
        });
        Hotbar = Feature.Define("Wormhole drive hotbar actions", f =>
            f.Postfix("Keen.Game2.Simulation.WorldObjects.CubeBlocks.Toolbar.BlockToolbarServerComponent", "TryGetDetailModelType", typeof(Hooks), nameof(FindPanel)));
        NoFastTravel = Feature.Define("Station fast travel off (server)", f =>
            f.Postfix(typeof(FastTravelServerSessionComponent), "ValidateOperation", typeof(Hooks), nameof(RefuseFastTravel)));
        NoFastTravelMap = Feature.Define("Station fast travel off (map)", f =>
            f.Prefix("Keen.Game2.Client.GameSystems.FastTravel.FastTravelClientSessionComponent", "IsValidDestination", typeof(Hooks), nameof(NoDestination)));
    }

    /// <summary>After each world session's update. Only the one that simulates (single player, host, dedicated) runs wormholes.</summary>
    private static void AfterSessionUpdate(Session __instance) => World.Run(() =>
    {
        if (Simulates.GetValue(__instance, s => new StrongBox<bool>(IsServer(s))).Value)
            WormholeServer.Update(__instance);
    });

    private static void AfterCameraUpdate(object __instance) => Effects.Run(() => ClientHooks.Frame(__instance));

    private static void BeforeCameraUpdate(object __instance) => Effects.Run(() => ClientHooks.Before(__instance));

    private static void AfterLinesReady(object __instance) => Outline.Run(() => ClientHooks.Lines(__instance));

    private static void SteadyMode(object __instance, ref bool __result) => __result = Client.CameraMode.Steady(__instance, __result);

    private static void AfterSpeedLines(object? ____movementEffectHandle) => SpeedLines.Run(() => ClientHooks.SpeedLines(____movementEffectHandle));

    private static readonly Func<SessionComponent, Session?>? SessionOf =
        AccessTools.PropertyGetter(typeof(SessionComponent), "Session")?.CreateDelegate<Func<SessionComponent, Session?>>();

    /// <summary>As a world session starts closing, so what was drawn for it is let go while the renderer still knows it.</summary>
    private static void AfterComponentUnloaded(SessionComponent __instance)
    {
        try
        {
            if (Effects?.On == true && SessionOf?.Invoke(__instance) is { } session)
                ClientHooks.Unload(session);
        }
        catch (Exception ex)
        {
            Log.Write($"Wormhole effects not cleaned up: {ex.Message}");
        }
    }

    /// <summary>
    /// Finds the panel behind a hotbar action, for every block in the game and not only ours. The game asks
    /// Type.GetType(name), which looks in the assembly of the method that asks. Hooked, that method runs from Harmony's
    /// own code, so the question finds nothing any more: the game's panels have to be looked up here in its place.
    /// </summary>
    private static void FindPanel(string detailModel, ref Type? __result)
    {
        if (__result != null || string.IsNullOrEmpty(detailModel))
            return;
        Type? found = typeof(BlockDetailModel).Assembly.GetType(detailModel) ?? typeof(WormholeDriveDetailModel).Assembly.GetType(detailModel);
        if (found?.IsAssignableTo(typeof(BlockDetailModel)) == true)
            __result = found;
    }

    private static void RefuseFastTravel(FastTravelOperation operation)
    {
        if (ConfigFile.Live.ReplaceFastTravel && operation.Result == FastTravelResult.Validated)
            operation.Result = FastTravelResult.InvalidDestination;
    }

    private static bool NoDestination(ref bool __result)
    {
        if (!ServerRules.ReplaceFastTravel)
            return true;
        __result = false;
        return false;
    }
}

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
