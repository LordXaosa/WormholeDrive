using HarmonyLib;
using Keen.VRage.Core.Project;
using Keen.VRage.Library.Filesystem;
using SE2Core;

namespace WormholeDrive.Game.Effects;

/// <summary>
/// Lets the renderer read our HLSL from the plugin's Shaders folder, under a project id of our own. The renderer compiles it
/// in the background the first time and keeps the result; a shader that fails to compile shows as the game's error material,
/// never as a crash. Must be installed from the plugin's constructor: the renderer builds its list once, at start.
/// </summary>
internal static class WormholeShaders
{
    public static readonly Guid Project = new("5b0f1c52-7d7e-4a55-9b0b-6a9a3f5d1e01");
    public const string Pixel = @"wormhole\wormholepixel.hlsl";

    private static IFileReader? _reader;

    public static bool Available { get; private set; }

    public static void Install(Harmony harmony, string projectFile)
    {
        Type? readers = Type.GetType("Keen.VRage.Render12.Resources.Shaders.ShaderFileReaderManager, VRage.Render12");
        if (readers == null || LocalProjectLocator.GetProject(new FileInfo(projectFile)).Shaders is not { } shaders || !shaders.FileExists(Pixel))
        {
            Log.Write("Cloud shader not installed (renderer changed or Shaders folder missing): using the game's own material.");
            return;
        }
        _reader = shaders;
        harmony.Patch(AccessTools.GetDeclaredConstructors(readers).Single(),
            postfix: new HarmonyMethod(typeof(WormholeShaders), nameof(AddReader)));
    }

    private static void AddReader(Dictionary<Guid, IFileReader> ____fileReadersByGuid)
    {
        ____fileReadersByGuid[Project] = _reader!;
        Available = true;
    }
}
