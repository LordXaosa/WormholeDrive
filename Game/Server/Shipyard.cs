using System.Reflection;
using System.Runtime.CompilerServices;
using Keen.Game2.Simulation.RuntimeSystems.Serialization;
using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.Game2.Simulation.WorldObjects.CubeGrids.Physicss;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.Definitions;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.ObjectBuilders;
using Keen.VRage.Library.Definitions;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Library.Utils;
using Keen.VRage.Physics;
using Keen.VRage.Physics.Data;
using BlueprintMetadata = Keen.Game2.Client.GameSystems.Blueprints.BlueprintMetadata;
using Waiting = Keen.VRage.Library.Threading;

namespace WormholeDrive.Game.Server;

/// <summary>
/// Reads a ship out of a blueprint installed on this PC (one the player has subscribed to on the workshop, or made), for the
/// test escorts. It stays where it is: nothing of it is copied or shipped with the plugin.
/// </summary>
internal static class Shipyard
{
    private const string Ships = "grid.json", WorkshopOfGame = "1133870";
    /// <summary>Small ships of the workshop that fly and have a cockpit. The first one installed is used.</summary>
    private static readonly (string Id, string Name)[] Known =
    [
        // (In one piece first: nothing on a rotor to swing about while it is flown from outside.)
        ("3664853177", "UNSC Pelican"), ("3837457715", "Atmo Scout"), ("3826894160", "EXON | MFA-1"), ("3649990662", "TLC Hermes Class Raider"), ("3759515974", "VTOL Shuttle by Diggrok (CS-2)"),
    ];

    /// <param name="wanted">A workshop number, the name of a blueprint of one's own, or a folder. Empty: one of the known ones.</param>
    /// <returns>Its folder and what to call it, or null if there is none.</returns>
    public static (string Folder, string Name)? Find(string wanted)
    {
        string workshop = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "workshop", "content", WorkshopOfGame));
        string own = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SpaceEngineers2", "AppData", "Blueprints");
        wanted = wanted.Trim();
        if (wanted.Length > 0)
            foreach (string folder in new[] { wanted, Path.Combine(own, wanted), Path.Combine(workshop, wanted) })
                if (Holds(folder))
                    return (folder, Known.FirstOrDefault(k => k.Id == wanted).Name ?? Path.GetFileName(folder.TrimEnd('/', '\\')));
        foreach ((string id, string name) in Known)
            if (Holds(Path.Combine(workshop, id)))
                return (Path.Combine(workshop, id), name);
        return null;
    }

    private static bool Holds(string folder) => File.Exists(Path.Combine(folder, Ships + ".vrb"));

    /// <summary>Reads it on another thread: it may take a moment.</summary>
    public static Task<EntityBundle> Load(string folder) => Task.Run(() => Read(folder));

    // (On its own, so that a dedicated server, which has none of the game's client code, never looks for it.)
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static EntityBundle Read(string folder)
    {
        // The game's reader needs what its own threads are given as they start; an ordinary one has to ask.
        using var services = Waiting.ThreadStaticServices.EnsureServices();
        var prefabs = Singleton<DefinitionManager>.Instance.GetPostProcessor<DefaultPrefabsPostProcessor>();
        using var reader = new EntityContainerDeserializer<BlueprintMetadata>(new Folder(folder), prefabs);
        // Blocking on purpose: Read only ever runs on a pool thread (Load wraps it in Task.Run), never on the game's thread.
#pragma warning disable CS0618 // WaitBlocking is marked "use sparingly"; this is one of the few places it is meant for
        return Waiting.TaskExtensions.WaitBlocking(reader.Deserialize(), TimeSpan.FromSeconds(60), out EntityBundle? ship) ? ship : throw new TimeoutException("it took more than a minute");
#pragma warning restore CS0618
    }

    /// <summary>A copy of a ship to put into the world: where, how fast, free to move, under a name it is known by again.</summary>
    internal static EntityBundle Ready(EntityBundle ship, Vector3D at, Vector3 velocity, string name)
    {
        EntityBundle copy = ship.CloneBundle(); // (with entities of its own: a plain copy could be spawned only once)
        copy.TransformInvBundle(copy.RootBuilders[0].OB<WorldTransformComponent, WorldTransformComponentObjectBuilder>().Transform);
        copy.TransformBundle(new WorldTransform(at, Quaternion.Identity));
        for (int i = 0; i < copy.RootBuilders.Length; i++)
        {
            var physics = copy.RootBuilders[i].OB<GridPhysicsComponent, GridPhysicsObjectBuilder>();
            (physics.LinearVelocity, physics.AngularVelocity, physics.MotionType) = (velocity, Vector3.Zero, BodyArgs.Motion.Dynamic);
            var grid = copy.RootBuilders[i].OB<CubeGridComponent, CubeGridObjectBuilder>();
            (grid.DisplayName, grid.IsDampening) = (name, false);
        }
        return copy;
    }

    /// <summary>A blueprint's folder as the game's loader wants to see it.</summary>
    private sealed class Folder(string path) : IEntityContainerAdapter<BlueprintMetadata>
    {
        public string Id => path;
        public BlueprintMetadata Meta { get; } = ThisGame();

        /// <summary>Workshop items don't say on disk which game they were made with: taken for this one.</summary>
        private static BlueprintMetadata ThisGame()
        {
            Version game = SE2Core.GameVersion.Running ?? new Version(4, 1, 1, 0);
            object meta = new BlueprintMetadata();
            typeof(BlueprintMetadata).GetProperty("GameVersion", BindingFlags.Instance | BindingFlags.Public)!.SetValue(meta, game.Major * 1_000_000 + game.Minor * 1_000 + game.Build);
            typeof(BlueprintMetadata).GetProperty("GameBuildNumber", BindingFlags.Instance | BindingFlags.Public)!.SetValue(meta, game.Revision);
            return (BlueprintMetadata)meta;
        }

        public Waiting.Task<Stream?> TryOpenReadStream(string fileName)
        {
            foreach (string name in new[] { fileName + ".vrb", fileName })
                if (File.Exists(Path.Combine(path, name)))
                    return new Waiting.Task<Stream?>(File.OpenRead(Path.Combine(path, name)));
            return new Waiting.Task<Stream?>((Stream?)null);
        }

        // Only ever read from.
        public Waiting.Task<Stream> OpenWriteStream(string fileName) => throw new NotSupportedException();
        public Waiting.Task StoreBlobs(BlobSetIndexer blobsIndex, IDataOffloadingSnapshot blobsData) => throw new NotSupportedException();
        public Waiting.Task ExportBlobs(BlobSetIndexer blobsIndex, IStreamedOutBlobs blobsData) => throw new NotSupportedException();
        public Waiting.Task DeleteUnrelatedBlobs(BlobSetIndexer blobsIndex, IStreamedOutBlobs? blobsData = null) => throw new NotSupportedException();
        public Waiting.Task DeleteFileIfPresent(string fileName) => throw new NotSupportedException();
        public void Dispose() { }
    }
}
