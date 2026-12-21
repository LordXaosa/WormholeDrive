using Keen.VRage.Library.Mathematics;
using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

/// <summary>
/// Someone standing aboard keeps their exact place on the ship through a move. The numbers of the slides are those the physics
/// bench measured with the game's own character controller (scratchpad r14/crew/bench, case "plain": an exit that faces 90
/// degrees from the entrance, at 100 m/s).
/// </summary>
public class FootholdTests
{
    private const double Tick = 1 / 60.0;
    private static readonly Vector3D Place = new(3, -2.98, 5);

    [Fact]
    public void Standing_still_the_slide_after_a_move_is_put_back_exactly()
    {
        var hold = new Foothold(Place, 0);
        // The step after the exit: slid 1.6 m across the deck and set 0.38 m ahead.
        (Footfall what, Vector3D to) = hold.Step(Place + new Vector3D(-1.627, 0, -0.383), Tick, Tick, footed: true, walking: false, shipSpeed: 100);
        Assert.Equal(Footfall.Nudge, what);
        Assert.Equal(Place, to);
        Assert.Equal(Place, hold.Place);
        // Put back there, they stay: nothing more is done, and within a centimetre is their place.
        for (double t = 2 * Tick; t < 3; t += Tick)
            Assert.Equal(Footfall.Stay, hold.Step(Place + new Vector3D(0.002, 0, -0.003), t, Tick, footed: true, walking: false, shipSpeed: 100).What);
        Assert.True((hold.Place - Place).Length() < Foothold.Exact);
    }

    [Fact]
    public void Within_a_centimetre_is_in_place()
    {
        var hold = new Foothold(Place, 0);
        Assert.Equal(Footfall.Stay, hold.Step(Place + new Vector3D(0.009, 0, 0), Tick, Tick, footed: true, walking: false).What);
        Assert.Equal(Footfall.Nudge, hold.Step(Place + new Vector3D(0.011, 0, 0), 2 * Tick, Tick, footed: true, walking: false).What);
    }

    [Fact]
    public void Small_offsets_are_not_left_as_they_were_in_0_8_13()
    {
        // 0.8.13 took any step under the ship's own flight in a tick for a step of the person's own, and kept it.
        Assert.False(Footing.Thrown(Place, Place + new Vector3D(-1.627, 0, -0.383), Tick, Tick, shipSpeed: 100));
        // Now it is put back however small it is, as long as it is more than a centimetre.
        foreach (double slid in new[] { 0.02, 0.1, 0.4, 1.6, 2.4 })
        {
            var hold = new Foothold(Place, 0);
            (Footfall what, Vector3D to) = hold.Step(Place + new Vector3D(slid, 0, 0), Tick, Tick, footed: true, walking: false, shipSpeed: 100);
            Assert.Equal(Footfall.Nudge, what);
            Assert.Equal(Place, to);
        }
    }

    [Fact]
    public void Metres_out_is_a_teleport_and_then_their_game_is_left_to_take_it_in()
    {
        var hold = new Foothold(Place, 0);
        Assert.Equal(Footfall.Teleport, hold.Step(Place + new Vector3D(4, 0, 0), Tick, Tick, footed: true, walking: false).What);
        // Their game holds them a moment after a teleport (SE2 Online): not corrected again meanwhile, unless metres out.
        Assert.Equal(Footfall.Stay, hold.Step(Place + new Vector3D(1, 0, 0), 0.3, Tick, footed: true, walking: false).What);
        Assert.Equal(Footfall.Teleport, hold.Step(Place + new Vector3D(3, 0, 0), 0.4, Tick, footed: true, walking: false).What);
        Assert.Equal(Footfall.Nudge, hold.Step(Place + new Vector3D(0.5, 0, 0), 0.4 + Footing.Settle + Tick, Tick, footed: true, walking: false).What);
    }

    [Fact]
    public void A_walker_keeps_their_walk_but_not_a_slide()
    {
        var hold = new Foothold(Place, 0);
        Vector3D at = Place;
        for (int i = 1; i <= 30; i++)
        {
            at += new Vector3D(3 * Tick, 0, 0); // 3 m/s across the deck
            Assert.Equal(Footfall.Stay, hold.Step(at, i * Tick, Tick, footed: true, walking: true).What);
        }
        Assert.Equal(at, hold.Place);
        // The floor slips away under them as the ship is moved: that is put back to where they had walked to, not to where they began.
        (Footfall what, Vector3D to) = hold.Step(at + new Vector3D(0, 0, -100 * Tick), 31 * Tick, Tick, footed: true, walking: true);
        Assert.Equal(Footfall.Nudge, what);
        Assert.Equal(at, to);
    }

    [Fact]
    public void Someone_in_the_air_or_flying_is_not_held()
    {
        // In the air (a jump, a fall, a jetpack) nobody is held in place: as ever, only a throw is undone.
        var hold = new Foothold(Place, 0);
        Vector3D at = Place + new Vector3D(0, -2 * Tick, 0);
        Assert.Equal(Footfall.Stay, hold.Step(at, Tick, Tick, footed: false, walking: false, shipSpeed: 100).What);
        Assert.Equal(at, hold.Place);
        // A jetpack away from the ship at 40 m/s a second after it came out: nothing pulls them back to it.
        var flier = new Foothold(Place, 0);
        Vector3D away = Place;
        for (double t = Tick; t < 3; t += Tick)
        {
            away += new Vector3D(40 * Tick, 0, 0);
            Assert.Equal(Footfall.Stay, flier.Step(away, t, Tick, footed: false, walking: false, shipSpeed: 100).What);
        }
        // Standing and walking, the same speed across the deck is no walk.
        var other = new Foothold(Place, 0);
        Assert.Equal(Footfall.Nudge, other.Step(Place + new Vector3D(30 * Tick, 0, 0), Tick, Tick, footed: true, walking: true).What);
    }

    [Fact]
    public void Held_for_a_few_seconds_after_a_move_then_free()
    {
        var hold = new Foothold(Place, 10);
        Assert.True(hold.Watching(10 + Foothold.Holding - Tick));
        Assert.False(hold.Watching(10 + Foothold.Holding));
        // A slow creep over the deck while the ship still flies fast: put back each time it reaches a centimetre.
        int nudges = 0;
        Vector3D at = Place;
        for (double t = 10 + Tick; t < 10 + Foothold.Holding; t += Tick)
        {
            at += new Vector3D(0.01 * Tick, 0, 0); // 1 cm a second
            (Footfall what, Vector3D to) = hold.Step(at, t, Tick, footed: true, walking: false, shipSpeed: 100);
            if (what == Footfall.Nudge)
            {
                nudges++;
                at = to;
            }
        }
        Assert.InRange(nudges, 3, 4);
        Assert.True((at - Place).Length() <= Foothold.Exact);
    }

    [Fact]
    public void Free_after_the_watch_only_a_throw_is_undone()
    {
        var hold = new Foothold(Place, 0);
        Vector3D at = Place + new Vector3D(0.05, 0, 0);
        Assert.Equal(Footfall.Stay, hold.Step(at, 5, Tick, footed: true, walking: false).What); // drifted a little, by themselves: theirs
        Assert.Equal(at, hold.Place);
        (Footfall what, Vector3D to) = hold.Step(at + new Vector3D(0, 0, 2), 5 + Tick, Tick, footed: true, walking: false, shipSpeed: 50);
        Assert.Equal(Footfall.Nudge, what);
        Assert.Equal(at, to);
    }

    /// <summary>#30: the bench's walker through an exit where the ship went 100 m/s in the lane and comes out at 84: the game's walking
    /// slides them 0.21, 0.16, 0.10 and 0.05 m on the first four steps, each less than a running step. All of it was kept (0.5 m).</summary>
    [Fact]
    public void A_walker_does_not_keep_the_slide_of_the_first_steps()
    {
        var hold = new Foothold(Place, 0);
        Vector3D walk = new(3 * Tick, 0, 0), at = Place;
        double[] slide = [0.212, 0.158, 0.103, 0.048];
        for (int i = 0; i < slide.Length; i++)
        {
            (Footfall what, Vector3D to) = hold.Step(at + walk + new Vector3D(0, 0, slide[i]), (i + 1) * Tick, Tick, footed: true, walking: true, shipSpeed: 84);
            at = what == Footfall.Stay ? at + walk + new Vector3D(0, 0, slide[i]) : to;
        }
        Assert.True(Math.Abs(at.Z - Place.Z) < 0.05, $"left {at.Z - Place.Z:0.000} m along the way");
        // Once the first steps are over, a walk is a walk again, as fast as anyone runs.
        Vector3D run = new(8 * Tick, 0, 0);
        for (double t = 10 * Tick; t < 40 * Tick; t += Tick)
        {
            at += run;
            Assert.Equal(Footfall.Stay, hold.Step(at, t, Tick, footed: true, walking: true, shipSpeed: 84).What);
        }
    }

    /// <summary>#86: someone moved over the deck by something the keeper doesn't see (in the log of 0.8.14: put back 240 times in the
    /// 4 s after an exit, once a frame), is let go after a few put-backs instead of being snapped back every step.</summary>
    [Fact]
    public void Someone_moved_step_after_step_is_let_go_not_fought()
    {
        var hold = new Foothold(Place, 0);
        Vector3D at = Place;
        int backs = 0;
        for (double t = Tick; t < Foothold.Holding; t += Tick)
        {
            at += new Vector3D(0, 0, -5 * Tick); // 5 m/s that aren't taken for a walk
            (Footfall what, Vector3D to) = hold.Step(at, t, Tick, footed: true, walking: false, shipSpeed: 73);
            if (what == Footfall.Stay)
                continue;
            backs++;
            at = to;
        }
        Assert.InRange(backs, Foothold.MostInARow, (int)(Footing.FirstSteps / Tick) + Foothold.MostInARow + 1);
        Assert.False(hold.Watching(1));
        // A throw is still undone once they are let go.
        (Footfall thrown, _) = hold.Step(at + new Vector3D(0, 0, 3), 2, Tick, footed: true, walking: false, shipSpeed: 73);
        Assert.NotEqual(Footfall.Stay, thrown);
    }

    /// <summary>In the first steps after the move the slide may need a put-back on every step: nobody is let go then.</summary>
    [Fact]
    public void Nobody_is_let_go_in_the_first_steps()
    {
        var hold = new Foothold(Place, 0);
        for (int i = 1; (i + 1) * Tick < Footing.FirstSteps; i++)
            Assert.Equal(Footfall.Nudge, hold.Step(Place + new Vector3D(0, 0, 0.2), i * Tick, Tick, footed: true, walking: false, shipSpeed: 84).What);
        Assert.True(hold.Watching(Footing.FirstSteps));
    }

    [Fact]
    public void The_floor_goes_round_the_ships_centre_of_mass()
    {
        Vector3D centre = new(10, 0, 0), turning = new(0, 0.5, 0);
        Assert.Equal(new Vector3D(0, 0, -100), Footing.FloorSpeed(new Vector3D(0, 0, -100), turning, centre, centre));
        Vector3D v = Footing.FloorSpeed(new Vector3D(0, 0, -100), turning, centre, centre + new Vector3D(4, 0, 0));
        Assert.Equal(-102, v.Z, 9); // 0.5 rad/s, 4 m out: 2 m/s more
        // Not round the grid's origin: 8 m from it the old reckoning was 4 m/s out.
        Assert.NotEqual(v.Z, Footing.FloorSpeed(new Vector3D(0, 0, -100), turning, Vector3D.Zero, centre + new Vector3D(4, 0, 0)).Z, 3);
    }

    /// <summary>Someone afloat in a ship that sways and leans keeps their place in it, with nothing but the pushes.</summary>
    [Fact]
    public void Someone_afloat_keeps_their_place_in_a_swaying_ship()
    {
        var course = new Course(0, 0, 20, 60, 20, 3);
        Quaternion way = Flying.Frame(new Vector3D(0, 0, -1));
        var start = new Pose(Vector3D.Zero, Quaternion.Identity);
        (Vector3D At, Quaternion Turn) Ship(double t)
        {
            Pose p = Flying.At(course, t, 100 * t, way, start);
            return (p.At, p.Turn);
        }
        Vector3D aboard = new(6, 1, -9); // where they float, seen from the ship
        foreach (bool round in new[] { false, true })
        {
            (Vector3D at, Quaternion turn) = Ship(0);
            Vector3D person = at + Vector3D.Transform(aboard, turn), moves = Footing.FloorSpeed(new Vector3D(0, 0, -100), Vector3D.Zero, at, person);
            Vector3D shipSpeed = new(0, 0, -100), shipTurning = Vector3D.Zero;
            double worst = 0;
            for (double t = 0; t < 20 - Tick; t += Tick)
            {
                (Vector3D next, Quaternion turnNext) = Ship(t + Tick);
                Vector3D newSpeed = (next - at) / Tick, newTurning = (Vector3D)(Flying.Turn(turn, turnNext) / (float)Tick);
                Vector3D push = Footing.Carry(Footing.FloorSpeed(shipSpeed, shipTurning, at, person), newSpeed, newTurning, at, person, Tick);
                if (!round)
                    push -= Vector3D.Cross(newTurning, Vector3D.Cross(newTurning, person - at)) * Tick;
                moves += push;
                person += moves * Tick;          // someone loose goes straight on
                (at, turn, shipSpeed, shipTurning) = (next, turnNext, newSpeed, newTurning);
                worst = Math.Max(worst, (Vector3D.Transform(person - at, Quaternion.Inverse(turn)) - aboard).Length());
            }
            if (round)
                Assert.True(worst < 0.01, $"afloat aboard, off their place by {worst:0.000} m");
            else
                Assert.True(worst > 0.03, $"(to see that it matters) without the pull towards the middle of the turn, {worst:0.000} m");
        }
    }
}
