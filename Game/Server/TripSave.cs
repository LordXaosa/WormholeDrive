using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using Keen.Game2.Game.SessionComponents;                   // WorldSessionComponent
using Keen.Game2.Simulation.RuntimeSystems.Saves;          // IWorldSessionSaveGameListener
using Keen.Game2.Simulation.RuntimeSystems.Serialization;  // EntityContainerSerializer/Deserializer, FileContainerAdapter
using Keen.VRage.Core.Game.Systems;                        // Session
using Keen.VRage.Core.Worlds;                               // WorldSessionSaveGameMetaData
using Keen.VRage.DCS.Builders;                              // EntityBuilder
using Keen.VRage.DCS.Components;                            // Component
using Keen.VRage.Library.Filesystem;                        // FileHandleWritable
using Keen.VRage.Library.Filesystem.StorageManagers;        // Container<T>
using SE2Core;
using VTask = Keen.VRage.Library.Threading.Task;

namespace WormholeDrive.Game.Server;

/// <summary>
/// Keeps the trip journal inside the world save, so restoring a world to an earlier save brings the matching journal back with
/// it and a ship caught mid-trip stays in sync with the world it belongs to. A component on the world entity does the saving and
/// loading; the live <see cref="WormholeDrive.Rules.TripJournal"/> registers how to read its state and learns what a load found.
/// Server worlds only. If this feature can't attach (a game build without the save interface), the journal falls back to its own
/// side file.
/// </summary>
internal static class TripSave
{
    internal const string File = "wormholedrive-trips.json";

    private sealed class Slot
    {
        public bool Loaded;      // a world was loaded from a save this session (false for a brand-new world)
        public string? Json;     // what that save's journal file held, null when the save had none
        public Func<string>? Dump;
    }

    // Keyed by the game session, so one process loading several worlds never crosses their journals. The loose slot is a fallback
    // for the rare case a load or save can't yet name its world's session; a server runs one world, so that is safe enough.
    private static readonly ConditionalWeakTable<Session, Slot> Slots = new();
    private static readonly Slot Loose = new();
    private static Slot Of(Session? session) => session == null ? Loose : Slots.GetValue(session, _ => new Slot());

    /// <summary>
    /// The live journal registers how to dump its state (so a save can hold it) and learns what a load found:
    /// <c>Loaded</c> is whether a save was loaded at all, <c>Json</c> the journal it carried (null if the save had none).
    /// </summary>
    public static (bool Loaded, string? Json) Register(Session session, Func<string> dump)
    {
        Slot slot = Of(session);
        slot.Dump = dump;
        if (slot.Loaded)
            return (true, slot.Json);
        if (!Loose.Loaded)
            return (false, null);
        string? json = Loose.Json;
        (Loose.Loaded, Loose.Json) = (false, null); // for this world only, never for the next one
        return (true, json);
    }

    /// <summary>Harmony postfix on GameWorldBuilder.CreateBaseGame: puts the save listener on a server world as it is built.</summary>
    public static void AfterBaseGame(ref EntityBuilder builder, bool isServer)
    {
        if (isServer)
            builder.WithComponent<Listener>();
    }

    public sealed class Listener : Component, IWorldSessionSaveGameListener
    {
        public async VTask OnGameSaving(EntityContainerSerializer<WorldSessionSaveGameMetaData> serializer)
        {
            Session? session = Entity.Get<WorldSessionComponent>()?.OwnedSession;
            // Dump to bytes BEFORE the first await: the game has just captured the world, so both describe the same moment.
            string dump = "";
            try
            {
                dump = Of(session).Dump?.Invoke() ?? "";
            }
            catch (Exception ex)
            {
                Log.Write($"The trips under way couldn't be written into this save; the world itself is saved: {ex.Message}");
            }
            byte[] data = Encoding.UTF8.GetBytes(dump);
            Container<WorldSessionSaveGameMetaData> container = ((FileContainerAdapter<WorldSessionSaveGameMetaData>)serializer.Container).Container;
            FileHandleWritable file = await container.GetWritableFileHandleAsync(File);
            file.CreateDirectories();
            using Stream stream = file.Open(FileMode.Create, FileAccess.Write, FileShare.None);
            stream.Write(data);   // written on every save, even with no trips, so a stale journal can't outlive a save that has none
        }

        public async VTask OnGameLoading(EntityContainerDeserializer<WorldSessionSaveGameMetaData> deserializer)
        {
            Session? session = Entity.Get<WorldSessionComponent>()?.OwnedSession;
            string? json = null;
            using (Stream? stream = await deserializer.Container.TryOpenReadStream(File))
                if (stream != null)
                {
                    using var mem = new MemoryStream();
                    stream.CopyTo(mem);
                    json = Encoding.UTF8.GetString(mem.ToArray());
                }
            // The journal is built later (first tick), so stash the find for its Register to pick up; reset so a reload replaces it.
            Slot slot = Of(session);
            slot.Loaded = true;
            slot.Json = json;
        }
    }
}
