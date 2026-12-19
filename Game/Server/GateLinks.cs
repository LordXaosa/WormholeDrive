using Keen.Game2.Simulation.GameSystems.Factions;
using Keen.Game2.Simulation.GameSystems.Ownership;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Mathematics;
using SE2Core;
using WormholeDrive.Game.Drive;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Server;

/// <summary>
/// Station gates: a wormhole held open between two stations' drives, for as long as both can pay for it. Each drive's mouth
/// stands in front of it, clear of its station; ships go in on the station's side and come out on the far side of the other.
/// </summary>
internal sealed class GateLinks(Session session, Func<WormholeConfig> config, Planets planets)
{
    /// <summary>The openings that stand already: none may open in another.</summary>
    public Func<IReadOnlyCollection<(Vector3D Centre, double Radius)>> Standing { get; set; } = () => [];

    /// <summary>Whether this kind of drive may hold a gate at all.</summary>
    public static bool CanGate(WormholeDriveComponent drive, WormholeConfig rules) => drive.Size == DriveSize.Station || rules.ShipDrivesMakeGates;

    public static bool OnStation(WormholeDriveComponent drive) => Travellers.IsStatic(drive.Grid.Entity);

    /// <summary>Drives another can link to: on stations, working, shared with it, near enough.</summary>
    public IEnumerable<(WormholeDriveComponent Drive, double Km)> Reachable(WormholeDriveComponent from, IEnumerable<WormholeDriveComponent> drives)
    {
        Vector3D here = from.Entity.Data.GetWorldTransform().Position;
        foreach (WormholeDriveComponent other in drives)
        {
            if (other == from || !OnStation(other) || !CanGate(other, config()) || other.GateId == from.GateId || !Shared(from, other))
                continue;
            double km = (other.Entity.Data.GetWorldTransform().Position - here).Length() / 1000;
            if (km <= config().StationMaxKm)
                yield return (other, km);
        }
    }

    /// <summary>Checks a link. The two mouths' places, or the reason it can't be made.</summary>
    public bool TryPlan(WormholeDriveComponent from, WormholeDriveComponent to, double km, double now, out (Vector3D Centre, Vector3D Axis) a, out (Vector3D Centre, Vector3D Axis) b, out string why)
    {
        WormholeConfig rules = config();
        a = Place(from);
        b = Place(to);
        why = "";
        if (!to.Working)
            why = $"{to.Name} isn't working (no power, damaged or turned off).";
        else if (to.GateOpen)
            why = $"{to.Name} is already linked to another station.";
        else if (Standing() is var standing && (!Apart.Clear(a.Centre, from.GateMetres / 2, standing) || !Apart.Clear(b.Centre, to.GateMetres / 2, standing)))
            why = "Another wormhole stands where this gate would open, here or at the other station.";
        else if (km > rules.StationMaxKm)
            why = $"Too far: {km:N0} km, and this server allows {rules.StationMaxKm:N0} km.";
        else if (PlanetBlockade.FindBlocker(JumpPath.Between(a.Centre, b.Centre), Math.Max(from.GateMetres, to.GateMetres) / 2,
                     rules.PlanetMarginKm * 1000, planets.All(now)) is { } blocker)
            why = $"{blocker.Name} or its gravity lies between the stations.";
        return why.Length == 0;
    }

    /// <summary>In front of the drive, past the edge of its station.</summary>
    public (Vector3D Centre, Vector3D Axis) Place(WormholeDriveComponent drive)
    {
        WorldTransform at = drive.Entity.Data.GetWorldTransform();
        if (!drive.GatePlace.Untouched)
            return drive.GatePlace.From(at.Position, at.Orientation);
        var forward = Vector3D.Normalize((Vector3D)at.Orientation.GetForward());
        double past = 0;
        if (drive.Grid.Entity.Data.TryGet<BoundingBoxData>(out var box) && box.BoundingBox.IsValid)
        {
            WorldTransform station = drive.Grid.Entity.Data.GetWorldTransform();
            Span<Vector3> corners = stackalloc Vector3[8];
            box.BoundingBox.GetCorners(corners);
            foreach (Vector3 corner in corners)
                past = Math.Max(past, Vector3D.Dot(station.Position + Vector3D.Transform((Vector3D)corner, station.Orientation) - at.Position, forward));
        }
        double radius = drive.GateMetres / 2;
        return (at.Position + forward * Math.Max(config().MetresAhead, past + radius + 20), forward);
    }

    /// <summary>The same owner, or owners in the same faction.</summary>
    private bool Shared(WormholeDriveComponent a, WormholeDriveComponent b) => Allied(session, a.Grid.Entity, b.Grid.Entity);

    /// <summary>Whether two grids belong to one player, or to two in the same faction.</summary>
    public static bool Allied(Session session, Entity a, Entity b)
    {
        try
        {
            if (a.TryGet<OwnershipComponent>() is not { } first || b.TryGet<OwnershipComponent>() is not { } second)
                return a == b; // someone on foot belongs to no one
            IdentityId one = first.Owner, two = second.Owner;
            return one == two || session.Get<IFactions>().InSameFaction(one, two);
        }
        catch (Exception ex)
        {
            Log.Write($"Ownership couldn't be read: {ex.Message}");
            return false;
        }
    }
}

/// <summary>
/// After a reload, opens again the gates that were open, at no cost. Done by the drive with the smaller name, once both
/// ends are loaded and still point at each other. A link whose partner points elsewhere ends at once; one whose partner
/// doesn't turn up within a minute ends then.
/// </summary>
internal sealed class GateRestore(GateLinks gates)
{
    private readonly Dictionary<string, double> _waiting = new();

    public void Tick(List<WormholeDriveComponent> drives, double now, WormholeServer server)
    {
        foreach (WormholeDriveComponent drive in drives)
        {
            if (!drive.GateOpen || server.Holding(drive) != null)
            {
                _waiting.Remove(drive.GateId);
                continue;
            }
            WormholeDriveComponent? partner = drives.FirstOrDefault(d => d.GateId == drive.PartnerId);
            if (partner == null)
            {
                if (!_waiting.TryGetValue(drive.GateId, out double since))
                    _waiting[drive.GateId] = now;
                else if (now - since > 60)
                    End(drive);
                continue;
            }
            _waiting.Remove(drive.GateId);
            if (partner.PartnerId != drive.GateId || !partner.GateOpen)
            {
                End(drive); // the other end has moved on: this end must not stay "linked" with no gate
                continue;
            }
            if (string.CompareOrdinal(drive.GateId, partner.GateId) > 0 || server.Holding(partner) != null)
                continue;
            double km = (partner.Entity.Data.GetWorldTransform().Position - drive.Entity.Data.GetWorldTransform().Position).Length() / 1000;
            if (drive.Working && partner.Working && GateLinks.OnStation(drive) && GateLinks.OnStation(partner))
                server.Link(drive, partner, km, gates.Place(drive), gates.Place(partner));
        }
    }

    private void End(WormholeDriveComponent drive)
    {
        (drive.GateOpen, drive.PartnerId) = (false, "");
        _waiting.Remove(drive.GateId);
    }
}
