using System.Text.Json;
using System.Text.Json.Serialization;

namespace WormholeDrive.Rules;

/// <summary>
/// Where a trip comes out, how fast, which of the ship's gyros were off when it went in (the rest are put back on), and
/// which of its grids had their dampeners on.
/// Written before a ship goes into its lane. <paramref name="GyrosOff"/> is null for trips noted before gyros were locked.
/// </summary>
public sealed record TripEnd(Spot Exit, Spot Axis, double ExitSpeed, string[]? GyrosOff = null, string[]? Dampened = null)
{
    /// <summary>Every trip through this lane since it was dug, so that one can go on from where a save caught it.</summary>
    public TripNote[]? Notes { get; init; }
}

/// <summary>
/// Remembers where each lane's trip ends, on disk, so a world saved or closed while ships were travelling still delivers
/// them when it is next opened, by the plugin then.
/// </summary>
public sealed class TripJournal
{
    private readonly string _file;
    private readonly bool _eager;
    private readonly Dictionary<int, TripEnd> _ends = new();
    private List<HeldOff> _held = new();

    /// <summary>
    /// A number JSON has no word for (not a number, infinity) is written as one in quotes, not refused: refused, it would lose the whole
    /// journal from the save, and every ship then in a lane with it.
    /// </summary>
    private static readonly JsonSerializerOptions Options = new() { NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals };

    public int NextLane { get; private set; }

    /// <param name="file">The side file: read once by <see cref="LoadLegacyFile"/> for a world saved before the journal lived
    /// in the save, and written on every change only when <paramref name="eager"/>.</param>
    /// <param name="eager">Write the side file whenever a trip is noted. Off when the world save holds the journal instead
    /// (then a crash rolls the world and the journal back together); on as a fallback when that in-save store is unavailable.</param>
    public TripJournal(string file, bool eager = true)
    {
        _file = file;
        _eager = eager;
    }

    public TripEnd? EndOf(int lane) => _ends.GetValueOrDefault(lane);

    /// <summary>The lanes it has notes for.</summary>
    public IReadOnlyCollection<int> Lanes => _ends.Keys.ToList();

    /// <summary>A journal that has already read its side file, if one is there. For standalone use and for the side-file tests.</summary>
    public static TripJournal Read(string file)
    {
        var journal = new TripJournal(file);
        journal.LoadLegacyFile();
        return journal;
    }

    /// <summary>The whole journal as JSON, for the world save to hold.</summary>
    /// <param name="held">Dampeners held off at this moment for ships going in or just out, outside any lane (<see cref="HeldOff"/>).</param>
    public string Dump(IReadOnlyCollection<HeldOff>? held = null) =>
        JsonSerializer.Serialize(new Stored(NextLane, _ends) { Held = held is { Count: > 0 } ? held.ToList() : null }, Options);

    /// <summary>
    /// What the save that was loaded said was held off outside the lanes, once: whoever asks first puts it right, and it is gone from
    /// here. Empty for a save that had none, or was made before saves noted it.
    /// </summary>
    public IReadOnlyList<HeldOff> TakeHeld()
    {
        List<HeldOff> held = _held;
        _held = new();
        return held;
    }

    /// <summary>Replaces the journal with what a save (or the legacy file) held. Returns false, unchanged, if it can't be read.</summary>
    public bool LoadFrom(string json)
    {
        try
        {
            if (JsonSerializer.Deserialize<Stored>(json, Options) is not { } stored)
                return false;
            _ends.Clear();
            NextLane = stored.NextLane;
            foreach ((int lane, TripEnd end) in stored.Ends ?? [])
                _ends[lane] = end;
            _held = stored.Held?.Where(h => h != null).ToList() ?? new();
            return true;
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or ArgumentException)
        {
            // A broken journal only loses rescues of trips already lost; carry on with an empty one.
            return false;
        }
    }

    /// <summary>Reads the side file once if it is there. Used only to carry trips across from a save made before the in-save journal.</summary>
    public bool LoadLegacyFile()
    {
        try
        {
            return File.Exists(_file) && LoadFrom(File.ReadAllText(_file));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Notes a trip before it starts. When writing the side file (eager) it throws if it can't: then the trip mustn't start.</summary>
    public void Record(int lane, TripEnd end, int nextLane)
    {
        _ends[lane] = end;
        NextLane = nextLane;
        Save();
    }

    /// <summary>
    /// A lane nobody is in any more: its note goes. Else every lane ever used stays in every save, and something that drifts into an
    /// old lane later would be sent out at that lane's old exit.
    /// </summary>
    public void Forget(int lane)
    {
        if (_ends.Remove(lane))
            Save();
    }

    private void Save()
    {
        if (!_eager)
            return; // the world save holds the journal now; nothing to write at trip start
        string temp = _file + ".tmp";
        Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
        File.WriteAllText(temp, JsonSerializer.Serialize(new Stored(NextLane, _ends), Options));
        File.Move(temp, _file, overwrite: true);
    }

    private sealed record Stored(int NextLane, Dictionary<int, TripEnd>? Ends)
    {
        /// <summary>Only in a world save, and left out when there is nothing, so the journal reads the same to an older version.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<HeldOff>? Held { get; init; }
    }
}
