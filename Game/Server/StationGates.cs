using Keen.Game2.Simulation.GameSystems.Colonization;
using Keen.Game2.Simulation.GameSystems.FastTravel;
using Keen.Game2.Simulation.WorldObjects.SafeZones;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Mathematics;
using SE2Core;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Server;

/// <summary>
/// Stands wormhole gates between stations by the game's own fast-travel network, when the server asks for them. Each station's
/// fast-travel field (the icon on the colonisation map, present whether or not a station drive is built) becomes a gate at the
/// station's force field, facing the station, on the side the station it leads to lies. Only the links the fast-travel system
/// itself lists are stood, so a gate never skips a sector. The gates have no drive and cost nothing.
/// </summary>
internal sealed class StationGates(Session session, Func<WormholeConfig> config)
{
    private const double LookAgain = 5;       // seconds between checks that the network still matches the world
    private const double DefaultShield = 150; // metres from a station's centre when it has no force field of its own

    /// <summary>Opens one standing gate and gives back its id; null if it couldn't be placed.</summary>
    public Func<(Vector3D Centre, Vector3D Axis), (Vector3D Centre, Vector3D Axis), double, double, long?> Open { get; set; } = (_, _, _, _) => null;
    /// <summary>Closes a gate this stood.</summary>
    public Action<long> Close { get; set; } = _ => { };
    /// <summary>A line for the server's own log (the one an admin can read).</summary>
    public Action<string> Announce { get; set; } = _ => { };

    private readonly Dictionary<GateLink, long> _standing = new();
    private readonly Dictionary<GateLink, double> _waitUntil = new();
    private double _checkedAt = double.NegativeInfinity;
    private string _said = "";

    /// <summary>Once in a while: builds the network the rules call for, or clears it when the setting is off.</summary>
    public void Tick(double now)
    {
        if (now - _checkedAt < LookAgain && _checkedAt > double.NegativeInfinity)
            return;
        _checkedAt = now;
        if (!config().StationGateNetwork)
        {
            if (_standing.Count > 0 || _said.Length > 0)
                Say("Station gate network: off.");
            ClearAll();
            return;
        }
        Reconcile(Wanted());
    }

    public void ClearAll()
    {
        foreach (long id in _standing.Values)
            Close(id);
        _standing.Clear();
    }

    private readonly record struct Place(Vector3D Centre, Vector3D Axis);
    private readonly record struct Field(string Name, Vector3D At);

    /// <summary>The gates the world calls for now, with where each end stands.</summary>
    private Dictionary<GateLink, (Place A, Place B)> Wanted()
    {
        FastTravelSessionComponent? ft = session.TryGet<FastTravelServerSessionComponent>() ?? session.TryGet<FastTravelSessionComponent>();
        if (ft == null)
        {
            Say("Station gate network: the game's fast-travel system isn't available on this server.");
            return [];
        }

        var shields = new List<(Vector3D Centre, double Radius)>();
        foreach (Entity e in session.GetEntitiesOfType<SafeZoneComponent>())
            if (!e.Gone() && e.Get<SafeZoneComponent>() is { } zone && zone.WorldArea.Radius > 1)
                shields.Add((zone.WorldArea.Center, zone.WorldArea.Radius));

        SectorsSessionComponent? sectors = session.TryGet<SectorsSessionComponent>();
        var fields = new Dictionary<string, Field>(StringComparer.OrdinalIgnoreCase);
        var ids = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        var destinations = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        var sectorOf = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);        // field -> its sector
        var adjacent = new Dictionary<string, HashSet<Guid>>(StringComparer.OrdinalIgnoreCase); // field -> neighbouring sectors
        foreach (FastTravelFieldComponent field in ft.Fields)
            if (field is { Name: { Length: > 0 } name } && !field.Entity.Gone() && field.Entity.Data.TryGet<WorldTransform>(out WorldTransform at))
            {
                fields[name] = new Field(name, at.Position);
                ids[name] = Guid.NewGuid();
                destinations[name] = field.Destinations.ToList();
                SectorComponent? sc = sectors?.TryGetSectorAt(at.Position);
                sectorOf[name] = sc?.Id ?? Guid.Empty;
                adjacent[name] = sc == null ? new HashSet<Guid>() : sc.ConnectedSectors.Where(s => s != null).Select(s => s.Id).ToHashSet();
            }

        // A gate is allowed only to a station in a DIFFERENT, NEIGHBOURING sector, so it can't skip a sector or join a station
        // to another in its own sector. Without sector info, keep every fast-travel link.
        bool Allowed(string a, string b) => sectors == null
            || (sectorOf[a] != Guid.Empty && sectorOf[b] != Guid.Empty && sectorOf[a] != sectorOf[b] && adjacent[a].Contains(sectorOf[b]));

        // Reuse the planner: one gate per allowed pair, each pair once.
        var infos = new List<SectorInfo>();
        foreach ((string name, _) in fields)
            infos.Add(new SectorInfo(ids[name], name, destinations[name], destinations[name].Where(d => fields.ContainsKey(d) && Allowed(name, d)).Select(d => ids[d]).ToList()));

        var wanted = new Dictionary<GateLink, (Place, Place)>();
        foreach (GateLink link in SectorGates.Plan(infos))
            if (fields.TryGetValue(link.FieldA, out Field a) && fields.TryGetValue(link.FieldB, out Field b))
                wanted[link] = (Anchor(a.At, b.At, shields), Anchor(b.At, a.At, shields));

        Say($"Station gate network: {fields.Count} fast-travel fields{(sectors == null ? " (no sector info; linking all)" : "")}, {wanted.Count} gates (neighbouring sectors only).");
        return wanted;
    }

    /// <summary>A gate at the station's force field, on the side that faces <paramref name="toward"/>, its front looking back at the station.</summary>
    private Place Anchor(Vector3D station, Vector3D toward, IReadOnlyList<(Vector3D Centre, double Radius)> shields)
    {
        (Vector3D centre, double radius) = Shield(station, shields);
        Vector3D dir = toward - centre;
        dir = dir.LengthSquared() > 1e-6 ? Vector3D.Normalize(dir) : new Vector3D(1, 0, 0);
        double from = config().StationGateFromCentreMetres > 0 ? config().StationGateFromCentreMetres : radius + config().StationGateMarginMetres;
        return new Place(centre + dir * from, dir);
    }

    private static (Vector3D Centre, double Radius) Shield(Vector3D station, IReadOnlyList<(Vector3D Centre, double Radius)> shields)
    {
        double nearest = double.MaxValue;
        (Vector3D Centre, double Radius) best = (station, DefaultShield);
        foreach (var (c, r) in shields)
        {
            double d = (c - station).Length();
            if (d < r + 500 && d < nearest)   // the force field this station sits in
                (nearest, best) = (d, (c, r));
        }
        return best;
    }

    /// <summary>A warhead collapsed one of the gates: forget it and let it build again after the cooldown.</summary>
    public void Collapsed(long id, double now)
    {
        foreach (GateLink link in _standing.Where(p => p.Value == id).Select(p => p.Key).ToList())
        {
            _standing.Remove(link);
            _waitUntil[link] = now + config().RebuildSeconds + 11; // after the old one has finished shrinking away
        }
    }

    private void Reconcile(Dictionary<GateLink, (Place A, Place B)> wanted)
    {
        foreach (GateLink gone in _standing.Keys.Where(k => !wanted.ContainsKey(k)).ToList())
        {
            Close(_standing[gone]);
            _standing.Remove(gone);
        }
        foreach ((GateLink link, (Place a, Place b)) in wanted)
        {
            if (_standing.ContainsKey(link) || (_waitUntil.TryGetValue(link, out double until) && _checkedAt < until))
                continue;
            _waitUntil.Remove(link);
            double radius = Math.Max(5, config().StationGateMetres / 2);
            double km = (b.Centre - a.Centre).Length() / 1000;
            if (Open((a.Centre, a.Axis), (b.Centre, b.Axis), radius, km) is { } id)
            {
                _standing[link] = id;
                Log.Write($"Station gate stood: {link.FieldA} <-> {link.FieldB}, {km:N0} km, {radius * 2:0} m wide.");
            }
        }
    }

    private void Say(string line)
    {
        if (line == _said)
            return;
        _said = line;
        Log.Write(line);
        Announce(line);   // also to the server's own log, so an admin can see it
    }
}
