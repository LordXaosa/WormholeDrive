using Keen.VRage.Library.Mathematics;
using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

/// <summary>A ship is moved across the world, and the game does to the view what it may: the player must not see it jump.</summary>
public class ViewLockTests
{
    private const double Dt = 1 / 60.0;
    private static readonly Vector3D Lane = new(2.5e5, 5e10, 0);

    private static Quaternion Yaw(double degrees) => Quaternion.CreateFromAxisAngle(Vector3.Up, (float)(degrees * Math.PI / 180));

    /// <summary>A camera round the ship, looking at it.</summary>
    private static Pose Orbit(Pose ship, double yaw, double distance)
    {
        Quaternion turn = Quaternion.Normalize(ship.Turn * Yaw(yaw));
        return new Pose(ship.At + Vector3D.Transform(new Vector3D(0, 0, distance), turn), turn);
    }

    private static (double Metres, double Degrees) Seen(Pose ship, Pose eyeNow, Pose shipBefore, Pose eyeBefore)
    {
        Vector3D Local(Pose s, Pose e) => Vector3D.Transform(e.At - s.At, Quaternion.Inverse(s.Turn));
        Quaternion a = Quaternion.Inverse(shipBefore.Turn) * eyeBefore.Turn, b = Quaternion.Inverse(ship.Turn) * eyeNow.Turn;
        return ((Local(ship, eyeNow) - Local(shipBefore, eyeBefore)).Length(), 2 * Math.Acos(Math.Min(1, Math.Abs(Quaternion.Dot(a, b)))) * 180 / Math.PI);
    }

    /// <param name="after">Yaw and distance the game gives its camera once the ship has been moved.</param>
    /// <param name="late">How many frames the camera stays behind when the ship is moved; below 0: goes ahead of it.</param>
    private static (double WorstMetres, double WorstDegrees, double NearestToShip, ViewLock Lock) Run((double Yaw, double Distance) before, (double Yaw, double Distance) after, int late = 0, int resetLater = 0)
    {
        var view = new ViewLock();
        var ship = new Pose(new Vector3D(1e6, 2e5, -3e5), Quaternion.Normalize(Yaw(37) * Quaternion.CreateFromAxisAngle(Vector3.Right, 0.3f)));
        Pose old = ship, lastShip = ship, last = default;
        double worst = 0, turned = 0, nearest = 1e9;
        for (int i = 0; i < 240; i++)
        {
            double now = 100 + i * Dt;
            Vector3D speed = Vector3D.Transform(new Vector3D(0, 0, -70), ship.Turn) * Dt;
            if (i < 60) ship = ship with { At = ship.At + speed };
            if (i == 60) { old = ship; ship = ship with { At = Lane }; }
            bool behind = late > 0 && i >= 60 && i < 60 + late, ahead = late < 0 && i >= 60 + late && i < 60;
            Pose followed = behind ? old : ahead ? ship with { At = Lane } : ship;
            (double yaw, double distance) = i < 60 + resetLater ? before : after;
            Pose shown = view.Step(now, ship, Orbit(followed, yaw, distance), watched: true);
            if (i > 0)
            {
                (double m, double d) = Seen(ship, shown, lastShip, last);
                if (Math.Abs(i - 60) < 110) { worst = Math.Max(worst, m); turned = Math.Max(turned, d); }
                nearest = Math.Min(nearest, (shown.At - ship.At).Length());
            }
            (last, lastShip) = (shown, ship);
        }
        (double endM, double endD) = Seen(ship, last, ship, Orbit(ship, after.Yaw, after.Distance));
        Assert.True(endM < 0.01 && endD < 0.1, "in the end the view is the game's own again");
        return (worst, turned, nearest, view);
    }

    [Fact]
    public void A_clean_move_is_left_alone()
    {
        var r = Run((25, 120), (25, 120));
        Assert.True(r.WorstMetres < 0.01 && r.WorstDegrees < 0.1);
        Assert.Equal((0, 0), (r.Lock.Caught.Times, r.Lock.Caught.FramesApart));
    }

    [Theory]
    [InlineData(0), InlineData(1), InlineData(20)] // at once, a frame later, a third of a second later
    public void The_game_putting_its_camera_back_to_the_default_is_eased_in(int later)
    {
        var r = Run((140, 260), (0, 90), resetLater: later);
        Assert.True(r.WorstDegrees < 5, $"turned {r.WorstDegrees:0.0} degrees in a frame");
        Assert.True(r.WorstMetres < 25, $"moved {r.WorstMetres:0.0} m in a frame"); // of 440 m round it
        Assert.True(r.NearestToShip > 85, $"came within {r.NearestToShip:0} m: it must go round the ship, not through it");
        Assert.True(r.Lock.Caught.Times >= 1);
    }

    [Theory]
    [InlineData(1), InlineData(3), InlineData(-1)]
    public void A_view_that_is_moved_before_or_after_the_ship_never_loses_it(int late)
    {
        var r = Run((25, 120), (25, 120), late);
        Assert.True(r.WorstMetres < 0.1 && r.WorstDegrees < 0.1, $"{r.WorstMetres:0.00} m, {r.WorstDegrees:0.00} degrees");
    }

    [Fact]
    public void Straight_round_to_the_other_side_works_too()
    {
        var r = Run((180, 100), (0, 100));
        Assert.True(r.NearestToShip > 95 && r.WorstDegrees < 6, $"{r.NearestToShip:0} m, {r.WorstDegrees:0.0} degrees");
    }

    [Fact]
    public void It_never_touches_the_view_when_nothing_was_moved()
    {
        var view = new ViewLock();
        var ship = new Pose(new Vector3D(5, 6, 7), Quaternion.Identity);
        for (int i = 0; i < 100; i++)
        {
            Pose eye = Orbit(ship, i * 30, 50 + i * 10); // whirled about by hand
            Assert.Equal(eye, view.Step(i * Dt, ship, eye, watched: true));
        }
    }
}
