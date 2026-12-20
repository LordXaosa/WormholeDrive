using Keen.VRage.Core;
using Keen.VRage.Core.Plugins;
using Keen.VRage.Core.Project;
using Keen.VRage.Library.Utils;
using SE2Core;
using WormholeDrive.Game;
using WormholeDrive.Game.Effects;

namespace WormholeDrive;

/// <summary>
/// WormholeDrive: a jump drive block that opens wormholes. A ship's drive opens one 100 m ahead that it can fly through to
/// a point up to the server's limit away; a station's drive holds a gate open to another station.
///
/// Load: SpaceEngineers2.exe "-plugins:C:\path\to\WormholeDrive.dll" (several plugins: separate with ;). Every player and
/// the server need the same version. Rules: %APPDATA%\SpaceEngineers2\WormholeDrive\config.json (the server's counts).
/// Look and sound on this PC: effects.json in the same folder. Log: WormholeDrive_*.log there.
/// </summary>
public sealed class WormholePlugin : IPlugin, IDisposable
{
    private readonly Timer _timer;
    private readonly HarmonyLib.Harmony _harmony = new(Hooks.HarmonyId);
    private bool _installed;
    private int _tickQueued;
    private volatile bool _disposed;

    private const string LoadedKey = "WormholeDrive.LoadedFrom";

    public WormholePlugin(PluginHost host)
    {
        // The game starts once more as its own launcher: keep this short and patch nothing of the world here.
        PluginPaths.FindHome(typeof(WormholePlugin).Assembly.Location);
        PluginPaths.FindData(host.Args ?? []);
        PluginPaths.DedicatedServer = host.Args?.Contains("-localDedicatedServer") == true;
        Log.Init("WormholeDrive");
        if (AppDomain.CurrentDomain.GetData(LoadedKey) is string first)
        {
            // A plugin loader and the launch option can both load it; a second copy would patch the game twice.
            Say($"already loaded from {first}; this copy from {PluginPaths.Home} stays inactive. Remove one of the two.");
            Log.Flush();
            _disposed = true;
            _timer = new Timer(_ => { });
            return;
        }
        AppDomain.CurrentDomain.SetData(LoadedKey, PluginPaths.Home);
        Say($"{typeof(WormholePlugin).Assembly.GetName().Version} loaded from {PluginPaths.Home}; settings and trips in {PluginPaths.Data}.");
        RegisterTypes();
        AddContent(host);
        try
        {
            // Must be in place before the renderer starts, which reads its shader folders once.
            WormholeShaders.Install(_harmony);
        }
        catch (Exception ex)
        {
            Log.Write($"The wormhole shader wasn't installed at start, it is tried again when a wormhole shows: {ex.Message}");
        }
        _timer = new Timer(_ => Pump(), null, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(1));
    }

    /// <summary>To our own log and the game's, which is the one a server shows.</summary>
    internal static void Say(string message)
    {
        Log.Write(message);
        try
        {
            Keen.VRage.Library.Diagnostics.Log.Default.WriteLine("[WormholeDrive] " + message);
        }
        catch (Exception)
        {
            // only a courtesy copy
        }
    }

    /// <summary>
    /// The game's own plugin loader adds a plugin's types to the game's index before it starts it; other loaders don't. Without
    /// it the block's component and our messages don't exist to the game.
    /// </summary>
    private static void RegisterTypes()
    {
        try
        {
            var assembly = typeof(WormholePlugin).Assembly;
            var metadata = Singleton<Keen.VRage.Library.Reflection.MetadataManager>.Instance;
            if (metadata.ActiveContext?.Assemblies.Contains(assembly) == true)
                return;
            metadata.PushContext(assembly);
            Say("registered with the game's type index (the plugin loader had not).");
        }
        catch (Exception ex)
        {
            Say($"could not register with the game's type index: {ex.Message}");
        }
    }

    /// <summary>The block lives in a small content project next to the DLL, added to every world like the game's own content.</summary>
    private static void AddContent(PluginHost host)
    {
        string project = PluginPaths.Project;
        string content = Path.Combine(Path.GetDirectoryName(project)!, "Content");
        string[] needed = [project, Path.Combine(content, "contentcache.vrb"), Path.Combine(content, "definitionsets.vrb")];
        if (needed.FirstOrDefault(f => !File.Exists(f)) is { } missing)
        {
            Log.Write($"The wormhole drive block is not available: {missing} is missing. Reinstall the plugin with its WormholeContent folder.");
            return;
        }
        host.OnBeforeProjectsLoaded += projects =>
        {
            try
            {
                VRageProject ours = LocalProjectLocator.GetProject(new FileInfo(project));
                if (ours.Exception != null)
                    Log.Write($"The wormhole drive block could not be added, its project file is broken: {ours.Exception.Message}");
                else if (projects.Any(p => p.Data.ProjectID.Guid == ours.Data.ProjectID.Guid))
                {
                    PluginPaths.ContentAdded = true;
                    Log.Write("The wormhole drive block is already loaded (the plugin is listed twice?).");
                }
                else
                {
                    projects.Add(ours);
                    PluginPaths.ContentAdded = true;
                    Say("wormhole drive block added.");
                }
            }
            catch (Exception ex)
            {
                Log.Write($"The wormhole drive block could not be added: {ex}");
            }
        };
    }

    /// <summary>Timer thread, once a second: hands the real work to the engine thread.</summary>
    private void Pump()
    {
        try
        {
            if (_disposed || !VRageCore.HasValue)
                return;
            if (Interlocked.CompareExchange(ref _tickQueued, 1, 0) == 0)
                Singleton<VRageCore>.Instance.UpdateQueue.Enqueue(EngineTick);
        }
        catch (Exception ex)
        {
            Log.Write($"Pump error: {ex.Message}");
        }
        Log.Flush();
    }

    private void EngineTick()
    {
        try
        {
            if (_disposed || _installed)
                return;
            _installed = true; // once, even if it fails: a failed install leaves the game as it was
            Feature.InstallAll(_harmony);
            foreach (Feature feature in Feature.All)
                Say($"{feature.Name}: {(feature.On ? "ON" : "OFF, " + feature.OffReason)}");
        }
        catch (Exception ex)
        {
            Say($"install failed, the game plays without wormholes: {ex}");
        }
        finally
        {
            Interlocked.Exchange(ref _tickQueued, 0);
        }
    }

    public void Dispose()
    {
        bool idle = _disposed; // the second copy of two: what is patched is the first one's
        _disposed = true;
        _timer.Dispose();
        if (idle)
            return;
        try
        {
            _harmony.UnpatchAll(Hooks.HarmonyId);
        }
        catch (Exception ex)
        {
            Log.Write($"Unload error: {ex.Message}");
        }
        Log.Close();
    }
}
