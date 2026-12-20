using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Multiplayer;
using Keen.VRage.Physics.Data;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Server;

/// <summary>
/// Ships on their way in. Once a ship's nose is through the opening the wormhole draws it in, so it can't stall there, and it
/// is taken into its lane only when its stern is out of sight in the mist inside: whoever watches sees it go in from nose to
/// tail. From a moment before its nose arrives everyone aboard is told, and their own
/// games show them the tunnel as their eyes pass into it.
/// </summary>
internal sealed class Boarding(Session session, Func<WormholeConfig> config, ServerNews news)
{
    private sealed record Boarder(Mouth Mouth, Travellers Group, double HalfLength, double Since)
    {
        /// <summary>How fast the wormhole has it going by now. Null until its nose is through.</summary>
        public double? Drawn { get; set; }
        public Dampeners? Dampers { get; set; }
        /// <summary>When it was cut in two. A few frames later the game has made two ships of it.</summary>
        public double? CutAt { get; set; }
        /// <summary>How deep behind the opening its stern has to be before it is taken.</summary>
        public double? Deep { get; set; }
        /// <summary>Who was told that they are about to go in, and has to be told if they don't: their character may be dead by then, or off the ship.</summary>
        public IReadOnlyList<ClientId> Told { get; init; } = [];
        /// <summary>Every grid there was that isn't its own, just before.</summary>
        public HashSet<Entity> Others { get; set; } = [];
    }

    private const double PullHarder = 15; // m/s gained each second
    private const double Straighten = 1.5; // how soon, per second, it stops drifting sideways

    private const double Notice = 1.0, NoticeMetres = 25; // told this long, and at least this far, before the nose arrives
    private readonly List<Boarder> _going = new();
    private readonly Dictionary<(long, Entity), double> _askAgain = new();
    private readonly Clearway _clearway = new(session, config);
    private const double FallsApart = 0.1; // seconds until the game has made two ships of one that was cut

    /// <summary>Says whether a ship is coming out of a mouth now, so that nobody can go in there meanwhile.</summary>
    public Func<Mouth, bool> ComingOut { get; set; } = _ => false;

    /// <summary>A ship is about to go in.</summary>
    public event Action<Mouth>? Begins;
    /// <summary>Its stern is through: take it in, with its dampeners, held since its nose was.</summary>
    public event Action<Mouth, Travellers, Dampeners?>? Through;
    /// <summary>The opening shut on it: this much of it is inside and goes on as a wreck.</summary>
    public event Action<Mouth, Travellers>? Torn;
    /// <summary>It can't go in, and why, told once for each approach.</summary>
    public event Action<Travellers, string>? Refused;

    /// <summary>A ship (or a person) is close to an opening it could go into. Called every frame for each.</summary>
    /// <param name="crossed">Its middle has just gone through: last call, however it came there.</param>
    public void Near(Mouth mouth, Entity body, double now, bool crossed)
    {
        if (_going.Any(b => b.Mouth == mouth && b.Group.Members.Contains(body)))
            return;
        if (!crossed && (_askAgain.TryGetValue((mouth.Key, body), out double wait) && now < wait || !Heading(mouth, body, out double towards)
            || mouth.Door.Depth(body.Data.GetWorldTransform().Position) < -(towards * Notice + NoticeMetres + Extent(body))))
            return;
        _askAgain[(mouth.Key, body)] = now + 0.5;
        if (Travellers.IsCarried(session, body, mouth.Door.Axis))
            return; // the ship it is in decides, and takes it along
        Travellers group = Travellers.Gather(session, body);
        if (group.HasStatic || group.Root != body)
            return; // part of a station, a person aboard, or a docked craft: the leading ship decides
        // Two can't go through one opening against each other: whoever comes second is pushed aside.
        if (_going.Any(b => b.Mouth.Id == mouth.Id && b.Mouth != mouth) || (mouth.Dark || mouth.Kind == MouthKind.Gate) && ComingOut(mouth))
            return;
        ShipProfile ship = group.Measure(mouth.Door.Axis);
        double depth = mouth.Door.Depth(ship.Centre), off = Off(mouth, ship.Centre), open = Open(mouth, now);
        if (!crossed && (depth > 0 || off > mouth.Cycle.Radius))
            return; // already past it, or going by outside
        if (ship.Width / 2 + off > open * 1.1)
        {
            _askAgain[(mouth.Key, body)] = now + 4;
            if (crossed || depth + ship.HalfLength > -NoticeMetres)
                Refused?.Invoke(group, "Too wide to fit through, or too far off the middle.");
            return;
        }
        var boarder = new Boarder(mouth, group, ship.HalfLength, now) { Told = news.Players(group.People) };
        _going.Add(boarder);
        Begins?.Invoke(mouth);
        news.ToPlayers(boarder.Told, new News { Boarding = new BoardingNews(mouth.Id, ship.HalfLength, On: true, mouth.Dark ? mouth.Door.Axis : null) });
        news.ToAll(new News { Passing = new MouthPassing(mouth.Id, On: true, mouth.Dark) });
        if (mouth.Dark)
            news.ToPeople(group.People, new News { Notice = new Notice("Wormhole", "This is the wrong side of it. Turn away while you can.", Tone.Refused) });
    }

    private void Remove(Boarder b)
    {
        _going.Remove(b);
        if (!_going.Any(o => o.Mouth == b.Mouth))
            news.ToAll(new News { Passing = new MouthPassing(b.Mouth.Id, On: false, b.Mouth.Dark) });
    }

    /// <summary>The wormhole takes hold: faster and faster along its axis until it goes as fast as the rules say, and straight.</summary>
    private static void Draw(Boarder b, double target, double seconds)
    {
        Vector3D axis = b.Mouth.Door.Axis, moves = b.Group.Velocity;
        double along = Vector3D.Dot(moves, axis);
        b.Dampers ??= Dampeners.Log(b.Group);
        b.Dampers.Hold(); // they would fight it
        double drawn = Math.Max(Math.Max(b.Drawn ?? 0, along), 0);
        b.Drawn = drawn >= target ? drawn : Math.Min(target, drawn + PullHarder * seconds);
        Vector3D more = axis * Math.Max(0, Math.Min(b.Drawn.Value, Math.Max(target, along)) - along) - (moves - axis * along) * Math.Min(1, Straighten * seconds);
        if (more.LengthSquared() > 1e-8)
            b.Group.Push((Vector3)more);
    }

    public void Tick(double now, double seconds)
    {
        double pull = config().PullSpeed;
        _clearway.Tick(now);
        foreach (Boarder b in _going.ToList())
        {
            if (b.CutAt is { } cut)
            {
                if (now - cut >= FallsApart)
                    Part(b);
                continue;
            }
            bool gone = !b.Group.Alive;
            ShipProfile ship = gone ? default : b.Group.Measure(b.Mouth.Door.Axis);
            double depth = gone ? 0 : b.Mouth.Door.Depth(ship.Centre);
            // If the rules say so it waits for whoever is on their way through it, unless its drive or its power is gone.
            double left1 = b.Mouth.Cycle.ClosesAt - b.Mouth.Age(now);
            if (config().WaitsForShips && !gone && b.Drawn != null && !b.Mouth.Hole.Closing && left1 is < 1 and > 0)
            {
                b.Mouth.Cycle.ClosesNowAt(b.Mouth.Age(now) + 2.5);
                news.ToAll(new News { Closing = new MouthClosing(b.Mouth.Id, b.Mouth.Cycle.ClosesAt) });
            }
            bool shut = !b.Mouth.Cycle.Admits(b.Mouth.Age(now), 0);
            // In once the stern is well through. One that has gone more than half way is never left sticking out of a closing hole.
            if (!gone && depth + b.HalfLength > 0)
                b.Deep ??= Reach(b.Mouth, b.HalfLength, ship.Width);
            if (!gone && depth > 0 && (depth >= b.HalfLength + (b.Deep ?? Doorway.Deep(b.Mouth.Cycle.Radius)) || shut))
            {
                Remove(b);
                Through?.Invoke(b.Mouth, b.Group, b.Dampers);
                continue;
            }
            if (!gone && !shut)
            {
                double reach = Math.Clamp(depth + b.HalfLength + 20 + 1.5 * Math.Max(b.Group.Speed, pull), 20, 2 * b.HalfLength + Doorway.Deep(b.Mouth.Cycle.Radius) + 20);
                _clearway.Clear(b.Mouth.Key, b.Mouth.Door.Centre, b.Mouth.Door.Axis, b.Mouth.Cycle.Radius, reach, _going.Where(o => o.Mouth == b.Mouth).SelectMany(o => o.Group.Members).ToHashSet(), now, seconds);
            }
            if (!gone && !shut && pull > 0 && depth + b.HalfLength > 0)
                Draw(b, pull, seconds);
            bool left = depth < -(b.HalfLength + 2 * NoticeMetres + b.Group.Speed * Notice * 2) || Off(b.Mouth, gone ? b.Mouth.Door.Centre : ship.Centre) > b.Mouth.Cycle.Radius * 1.5
                || depth <= -b.HalfLength && now - b.Since > 20;
            if (gone || left || shut)
            {
                Remove(b);
                b.Dampers?.Release();
                news.ToPlayers(b.Told, new News { Boarding = new BoardingNews(b.Mouth.Id, b.HalfLength, On: false) });
            }
        }
        foreach (var key in _askAgain.Where(p => p.Value < now - 10).Select(p => p.Key).ToList())
            _askAgain.Remove(key);
    }

    /// <summary>How deep in it can be flown before it is taken: as far as the mist hides it, unless there is rock in the way.</summary>
    private double Reach(Mouth mouth, double halfLength, double width)
    {
        double deep = Doorway.Deep(mouth.Cycle.Radius), least = Doorway.Shallow(mouth.Cycle.Radius), end = deep + 2 * halfLength;
        double half = Math.Max(end / 2, width / 2 + 5);
        return deep > least && _clearway.Rock(mouth.Door.Centre + mouth.Door.Axis * (half + 1), half) ? least : deep;
    }

    /// <summary>Whether someone is on their way in through an opening now.</summary>
    public bool GoingIn(long mouth) => _going.Any(b => b.Mouth.Id == mouth);

    /// <summary>Whether someone is on their way into a wormhole now.</summary>
    public bool Any(Wormhole hole) => _going.Any(b => b.Mouth.Hole == hole);

    /// <summary>A closing mouth is cutting through these grids: whose they are falls into two.</summary>
    public void Severing(Mouth mouth, IReadOnlyList<Entity> cut, double now)
    {
        foreach (Boarder b in _going.Where(b => b.Mouth.Id == mouth.Id && b.CutAt == null && b.Group.Members.Any(cut.Contains)))
        {
            b.CutAt = now;
            b.Others = session.GetEntitiesOfType<CubeGridComponent>().Where(g => !b.Group.Members.Contains(g)).ToHashSet();
        }
    }

    /// <summary>What is inside goes on into the tunnel; what is outside stays there, thrown back a little.</summary>
    private void Part(Boarder b)
    {
        Remove(b);
        b.Dampers?.Release();
        Doorway door = b.Mouth.Door;
        double reach = 2 * b.HalfLength + Doorway.Deep(b.Mouth.Cycle.Radius) + 50;
        (double Depth, double Off, double Size) Seen(Entity e)
        {
            WorldTransform at = e.Data.GetWorldTransform();
            bool boxed = e.Data.TryGet<BoundingBoxData>(out var box) && box.BoundingBox.IsValid;
            Vector3D middle = boxed ? at.Position + Vector3D.Transform((Vector3D)box.BoundingBox.Center, at.Orientation) : at.Position;
            return (door.Depth(middle), Off(b.Mouth, middle), boxed ? box.BoundingBox.Volume() : 0);
        }
        var theirs = session.GetEntitiesOfType<CubeGridComponent>().Concat(b.Group.People)
            .Where(e => !e.Gone() && !b.Others.Contains(e) && !Travellers.IsStatic(e) && e.Data.TryGet<WorldTransform>(out _)).Distinct()
            .Select(e => (Entity: e, At: Seen(e))).Where(e => Math.Abs(e.At.Depth) < reach && e.At.Off < b.Mouth.Cycle.Radius * 1.5).ToList();
        // (The largest grid leads, people last.)
        var inside = theirs.Where(e => e.At.Depth > 0).OrderByDescending(e => e.Entity.TryGet<CubeGridComponent>() != null).ThenByDescending(e => e.At.Size).Select(e => e.Entity).ToList();
        var outside = theirs.Where(e => e.At.Depth <= 0).Select(e => e.Entity).ToList();
        Vector3D moves = b.Group.Velocity;
        foreach (Entity e in outside)
            if (!e.Data.Has<EntityParentData>() && e.Data.TryGet<RigidBodyData>(out RigidBodyData body))
                e.Data.TryWrite(new RigidBodyData((Vector3)(moves * 0.15 - door.Axis * 3), body.AngularVelocity + new Vector3(0.04f, 0.07f, 0.03f)));
        news.ToPeople(outside, new News { Boarding = new BoardingNews(b.Mouth.Id, b.HalfLength, On: false) });
        news.ToPeople(outside.Concat(inside), new News { Notice = new Notice("Wormhole", "The wormhole has shut on the ship.", Tone.Refused) });
        if (inside.Count > 0 && inside[0].TryGet<CubeGridComponent>() != null)
            Torn?.Invoke(b.Mouth, Travellers.Of(inside));
        else
            news.ToPeople(inside, new News { Boarding = new BoardingNews(b.Mouth.Id, b.HalfLength, On: false) });
    }

    private static bool Heading(Mouth mouth, Entity body, out double towards)
    {
        towards = body.Data.TryGet<RigidBodyData>(out RigidBodyData moves) ? Vector3D.Dot((Vector3D)moves.LinearVelocity, mouth.Door.Axis) : 0;
        return towards > 0.2;
    }

    private static double Extent(Entity body) => body.Data.TryGet<BoundingBoxData>(out var box) && box.BoundingBox.IsValid ? (box.BoundingBox.Max - box.BoundingBox.Min).Length() : 2;
    private static double Off(Mouth mouth, Vector3D at) => (at - mouth.Door.Centre - mouth.Door.Axis * mouth.Door.Depth(at)).Length();
    private static double Open(Mouth mouth, double now) => mouth.Cycle.Radius * mouth.Cycle.Aperture(mouth.Age(now));
}
