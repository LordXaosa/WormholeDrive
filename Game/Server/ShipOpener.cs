using Keen.Game2.Simulation.GameSystems.Physicss;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks.Movement;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks.Pilotable;
using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Physics.Data;
using WormholeDrive.Game.Drive;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Server;

/// <summary>A ship's wormhole being planned: the far end is loading and being checked for room.</summary>
/// <param name="Forward">The way the wormhole leads.</param>
/// <param name="Ahead">Where it opens, seen from the ship: the same way, or the opposite when it opens with its back to the ship.</param>
internal sealed record Plot(WormholeDriveComponent Drive, Travellers Group, Vector3D Forward, Vector3D Ahead, double Radius, JumpQuote Quote, Landing Landing);

/// <summary>
/// Opens wormholes for ships: checks the jump can be made, plans where it comes out, then opens its near end, 100 m in
/// front of the ship (more if it is moving, so it can't overshoot the opening while it forms).
/// </summary>
internal sealed class ShipOpener(Session session, Func<WormholeConfig> config, Planets planets)
{
    /// <summary>How long an opening takes to form before it admits ships. Same as the server's mouth cycle.</summary>
    public const double FormingSeconds = MouthCycle.ShipOpeningSeconds;

    private readonly List<Plot> _plots = new();

    /// <summary>The openings that stand (or are about to): none may open in another.</summary>
    public Func<IReadOnlyCollection<(Vector3D Centre, double Radius)>> Standing { get; set; } = () => [];
    private const double ExitGoesOn = 20_000; // metres an exit may be put further on to stand clear

    public bool Plotting(WormholeDriveComponent drive) => _plots.Any(p => p.Drive == drive);

    /// <summary>Checks a jump and starts planning it. False, with the reason for the pilot, when it can't be made.</summary>
    /// <param name="lastly">Asked when nothing else stands in the way: a reason not to after all.</param>
    /// <param name="backwards">For testing: in front of the ship as ever, but with its back to it, so flying on goes in from behind.</param>
    public bool TryPlot(WormholeDriveComponent drive, DrivePower power, double now, bool backwards, Func<string?> lastly, out string why)
    {
        WormholeConfig rules = config().For(drive.Size);
        Entity grid = drive.Grid.Entity;
        if (Travellers.IsStatic(grid))
            return Fail("This drive is on a station. Pick a station to link to instead.", out why);
        if (TransitLanes.LaneAt(grid.Data.GetWorldTransform().Position) >= 0)
            return Fail("Already inside a wormhole.", out why);
        if (session.Get<IFindConnectedEntities>().IsConnectedToStaticEntity(grid))
            return Fail("Undock from the station first.", out why);
        Travellers group = Travellers.Gather(session, grid);
        if (group.HasStatic)
            return Fail("Undock from the station first.", out why);

        Vector3D ahead = Heading(drive), forward = backwards ? -ahead : ahead;
        ShipProfile ship = group.Measure(forward);
        double width = Math.Max(ship.Width, 2);
        if (width * rules.MouthScale > rules.MaxMouthMetres)
            return Fail($"The ship is too large for this drive: it needs a wormhole {width * rules.MouthScale:0} m wide, and {rules.MaxMouthMetres:0} m is the most it can open.", out why);
        double radius = MouthRadius(ship, rules);
        double km = Kilometres(drive, rules);

        foreach (PlanetReach planet in planets.All(now))
            if ((ship.Centre - planet.Centre).Length() < planet.GravityRadius)
                return Fail($"Can't open a wormhole inside {planet.Name}'s gravity.", out why);
        var path = new JumpPath(Entrance(ship, ahead, grid, rules), forward, km * 1000);
        if (PlanetBlockade.FindBlocker(path, radius, rules.PlanetMarginKm * 1000, planets.All(now)) is { } blocker)
            return Fail($"{blocker.Name} or its gravity is in the way. Turn the ship or shorten the jump.", out why);

        if (!Apart.Clear(path.Entrance, radius, Standing()))
            return Fail("Another wormhole stands too near. Move on a little or wait until it has closed.", out why);
        JumpQuote quote = JumpQuote.For(rules, km, radius * 2, drive.OpenSeconds);
        if (power.AvailableKwh < quote.TotalKwh)
            return Fail($"Not enough charge: needs {Energy(quote.TotalKwh)}, has {Energy(power.AvailableKwh)}.", out why);

        if (lastly() is { } wait)
            return Fail(wait, out why);

        var landing = new Landing(session, path.Exit + forward * (ship.HalfLength + radius), Quaternion.CreateFromForwardUp((Vector3)forward, Up(forward)),
            new Vector3D(radius, radius, ship.HalfLength + radius), 300, now); // small search: a wide one wakes every voxel chunk it covers
        _plots.Add(new Plot(drive, group, forward, ahead, radius, quote, landing));
        why = "";
        return true;
    }

    private static double Kilometres(WormholeDriveComponent drive, WormholeConfig rules) =>
        double.IsFinite(drive.JumpKm) ? Math.Clamp(drive.JumpKm, rules.ShipMinKm, rules.ShipMaxKm) : rules.ShipMinKm;

    private static double MouthRadius(ShipProfile ship, WormholeConfig rules) => Math.Max(rules.MinMouthMetres, Math.Max(ship.Width, 2) * rules.MouthScale) / 2;

    /// <summary>What the jump a ship's drive is set to costs now.</summary>
    public JumpQuote Quote(WormholeDriveComponent drive)
    {
        WormholeConfig rules = config().For(drive.Size);
        // (The ship and what is joined to it: looking for whoever floats about aboard means going through every grid in the world.)
        ShipProfile ship = Travellers.Joined(session, drive.Grid.Entity).Measure(Heading(drive));
        return JumpQuote.For(rules, Kilometres(drive, rules), Math.Min(rules.MaxMouthMetres, 2 * MouthRadius(ship, rules)), drive.OpenSeconds);
    }

    /// <summary>Plans whose far end is ready. Each is opened by the caller, or dropped if the ship can't pay any more.</summary>
    public IEnumerable<(Plot Plot, JumpPath Path)> Ready(double now)
    {
        foreach (Plot plot in _plots.ToList())
        {
            if (!plot.Group.Alive || plot.Drive.Grid?.Entity.Gone() != false)
            {
                _plots.Remove(plot);
                plot.Landing.Dispose();
                continue;
            }
            if (!plot.Landing.Poll(now))
                continue;
            _plots.Remove(plot);
            if (plot.Landing.NoRoom)
            {
                plot.Landing.Dispose();
                Refused?.Invoke(plot.Drive, "There is no room for the ship at the far end. Change the distance or the heading a little.");
                continue;
            }
            WormholeConfig rules = config();
            // The ship may have moved while the far end loaded: the opening goes in front of where it is now.
            ShipProfile ship = plot.Group.Measure(plot.Forward);
            if (!StillFine(plot, ship, now, out string why))
            {
                plot.Landing.Dispose();
                Refused?.Invoke(plot.Drive, why);
                continue;
            }
            Vector3D entrance = Entrance(ship, plot.Ahead, plot.Group.Root, rules);
            Vector3D exit = entrance + plot.Forward * plot.Quote.Kilometres * 1000 + plot.Landing.Shift;
            plot.Landing.Dispose();
            // (Looked at again: another may have opened meanwhile. The far end just goes a little further on.)
            var standing = Standing();
            if (!Apart.Clear(entrance, plot.Radius, standing))
            {
                Refused?.Invoke(plot.Drive, "Another wormhole has opened too near. Move on a little or wait until it has closed.");
                continue;
            }
            if (Apart.Further(exit, plot.Forward, plot.Radius, standing, ExitGoesOn) is not { } clear)
            {
                Refused?.Invoke(plot.Drive, "Too many wormholes come out there. Change the distance or the heading a little.");
                continue;
            }
            yield return (plot, JumpPath.Between(entrance, clear));
        }
    }

    /// <summary>A plan that turned out impossible while the far end loaded, and why.</summary>
    public event Action<WormholeDriveComponent, string>? Refused;

    /// <summary>The ship may have docked, gone into gravity or into a wormhole while the far end loaded.</summary>
    private bool StillFine(Plot plot, ShipProfile ship, double now, out string why)
    {
        why = "";
        Entity grid = plot.Group.Root;
        if (TransitLanes.LaneAt(ship.Centre) >= 0)
            why = "Already inside a wormhole.";
        else if (Travellers.IsStatic(grid) || session.Get<IFindConnectedEntities>().IsConnectedToStaticEntity(grid))
            why = "Undock from the station first.";
        else if (planets.All(now).FirstOrDefault(p => (ship.Centre - p.Centre).Length() < p.GravityRadius) is { Name: not null } planet)
            why = $"Can't open a wormhole inside {planet.Name}'s gravity.";
        return why.Length == 0;
    }

    public void Cancel(WormholeDriveComponent drive)
    {
        foreach (Plot plot in _plots.Where(p => p.Drive == drive).ToList())
        {
            _plots.Remove(plot);
            plot.Landing.Dispose();
        }
    }

    /// <summary>The way the pilot looks, else the way the ship is built to fly.</summary>
    internal static Vector3D Heading(WormholeDriveComponent drive) =>
        Vector3D.Normalize((Vector3D)Facing(drive.Grid, drive.Entity.Data.GetWorldTransform().Orientation).GetForward());

    /// <summary>
    /// Which way a ship faces. Passengers' seats are cockpits to the game too, and may look anywhere: of the seats in use, or
    /// of all if none is, the one its thrusters push along the hardest.
    /// </summary>
    internal static Quaternion Facing(CubeGridComponent ship, Quaternion otherwise) => Seat(ship, otherwise) ?? otherwise;

    /// <summary>Which way is up aboard a ship, as whoever flies it sits, in its grid's own directions. Null without a seat.</summary>
    internal static Vector3? UpAboard(CubeGridComponent ship)
    {
        Quaternion grid = ship.Entity.Data.GetWorldTransform().Orientation;
        return Seat(ship, grid) is { } seat ? Vector3.Transform(Vector3.Transform(Vector3.Up, seat), Quaternion.Inverse(grid)) : null;
    }

    /// <summary>How the seat a ship is flown from is turned; null if it has none.</summary>
    private static Quaternion? Seat(CubeGridComponent ship, Quaternion otherwise)
    {
        var seats = new List<(Quaternion Turn, bool Used)>();
        var thrust = new List<(Vector3D Way, double Power)>();
        foreach (CubeBlockComponent? block in ship.CubeBlockStorage.GetAllCubeBlocks())
        {
            if (block?.Entity is not { } entity)
                continue;
            if (entity.TryGet<CockpitComponent>() != null)
                seats.Add((entity.Data.GetWorldTransform().Orientation, entity.AsInterface<ISeat>()?.Pilot != null));
            else if (entity.TryGet<ThrusterComponent>() is { } thruster)
                thrust.Add(((Vector3D)entity.Data.GetWorldTransform().Orientation.GetForward(), thruster.Definition.ThrustPower));
        }
        if (seats.Count == 0)
            return null;
        Vector3D along = Longest(ship, otherwise);
        return SeatRule.Front(seats.Select(s => ((Vector3D)s.Turn.GetForward(), s.Used)).ToList(), thrust, along) is var best and >= 0 ? seats[best].Turn : null;
    }

    private static Vector3D Longest(CubeGridComponent ship, Quaternion otherwise)
    {
        if (!ship.Entity.Data.TryGet<BoundingBoxData>(out var box) || !box.BoundingBox.IsValid)
            return (Vector3D)otherwise.GetForward();
        Vector3 size = box.BoundingBox.Max - box.BoundingBox.Min;
        Vector3 local = size.X > size.Y && size.X > size.Z ? Vector3.Right : size.Y > size.Z ? Vector3.Up : Vector3.Backward;
        return (Vector3D)Vector3.Transform(local, ship.Entity.Data.GetWorldTransform().Orientation);
    }

    private static Vector3D Entrance(ShipProfile ship, Vector3D forward, Entity root, WormholeConfig rules)
    {
        double speed = root.Data.TryGet<RigidBodyData>(out RigidBodyData body) ? Math.Max(0, Vector3D.Dot((Vector3D)body.LinearVelocity, forward)) : 0;
        // A moving ship keeps going while the opening forms (10 s until it admits ships): open it far enough ahead.
        return ship.Centre + forward * (ship.HalfLength + rules.MetresAhead + speed * (FormingSeconds + 1));
    }

    public static string Energy(double kwh) => kwh >= 1000 ? $"{kwh / 1000:0.00} MWh" : $"{kwh:0} kWh";
    private static Vector3 Up(Vector3D forward) => Math.Abs(forward.Y) < 0.9 ? Vector3.Up : Vector3.Right;

    private static bool Fail(string reason, out string why)
    {
        why = reason;
        return false;
    }
}
