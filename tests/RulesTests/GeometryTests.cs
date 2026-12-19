using Keen.VRage.Library.Mathematics;
using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class GeometryTests
{
    private static readonly Vector3D Ahead = new(0, 0, -1);

    private static Vector3D[] Box(Vector3D centre, double x, double y, double z) =>
        (from sx in new[] { -1, 1 } from sy in new[] { -1, 1 } from sz in new[] { -1, 1 }
         select centre + new Vector3D(sx * x / 2, sy * y / 2, sz * z / 2)).ToArray();

    [Fact]
    public void A_path_ends_its_distance_away()
    {
        var path = new JumpPath(new Vector3D(10, 0, 0), new Vector3D(5, 0, 0), 1_000_000);
        Assert.Equal(1_000_010, path.Exit.X, 6);
        Assert.Equal(new Vector3D(10, 0, 0), path.At(-5));
        Assert.Equal(path.Exit, path.At(9e9));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.PositiveInfinity)]
    public void A_path_refuses_a_meaningless_distance(double distance) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new JumpPath(default, Ahead, distance));

    [Fact]
    public void A_planet_on_the_line_blocks_the_jump()
    {
        var path = new JumpPath(default, Ahead, 2_000_000);
        var planet = new PlanetReach("Verdure", new Vector3D(0, 0, -1_000_000), 120_000);
        Assert.Equal("Verdure", PlanetBlockade.FindBlocker(path, 50, 0, [planet])?.Name);
    }

    [Fact]
    public void Grazing_gravity_blocks_but_just_outside_does_not()
    {
        var path = new JumpPath(default, Ahead, 2_000_000);
        PlanetReach At(double x) => new("P", new Vector3D(x, 0, -1_000_000), 120_000);
        Assert.NotNull(PlanetBlockade.FindBlocker(path, 50, 1000, [At(121_049)]));
        Assert.Null(PlanetBlockade.FindBlocker(path, 50, 1000, [At(121_051)]));
    }

    [Fact]
    public void Planets_behind_the_ship_or_past_the_exit_only_count_if_their_gravity_reaches_a_mouth()
    {
        var path = new JumpPath(default, Ahead, 1_000_000);
        Assert.Null(PlanetBlockade.FindBlocker(path, 50, 0, [new("behind", new Vector3D(0, 0, 200_000), 120_000)]));
        Assert.NotNull(PlanetBlockade.FindBlocker(path, 50, 0, [new("around us", new Vector3D(0, 0, 100_000), 120_000)]));
        Assert.Null(PlanetBlockade.FindBlocker(path, 50, 0, [new("past exit", new Vector3D(0, 0, -1_200_000), 120_000)]));
        Assert.NotNull(PlanetBlockade.FindBlocker(path, 50, 0, [new("at exit", new Vector3D(0, 0, -1_100_000), 120_000)]));
    }

    [Fact]
    public void The_nearest_blocker_is_the_one_named()
    {
        var path = new JumpPath(default, Ahead, 5_000_000);
        var far = new PlanetReach("far", new Vector3D(0, 0, -4_000_000), 100_000);
        var near = new PlanetReach("near", new Vector3D(0, 0, -1_000_000), 100_000);
        Assert.Equal("near", PlanetBlockade.FindBlocker(path, 50, 0, [far, near])?.Name);
    }

    [Fact]
    public void A_ship_is_measured_across_its_direction_of_flight()
    {
        // 6 x 8 across, 40 long: the circle round a 6 x 8 outline is 10 wide, and length doesn't matter.
        ShipProfile ship = ShipProfile.Measure(Ahead, Box(new Vector3D(1e9, -2e9, 3e9), 6, 8, 40));
        Assert.Equal(10, ship.Width, 5);
        Assert.Equal(20, ship.HalfLength, 5);
        Assert.Equal(3e9 - 20, ship.Nose.Z, 4);
    }

    [Fact]
    public void Docked_craft_widen_the_outline_and_move_its_middle()
    {
        var corners = Box(default, 10, 2, 10).Concat(Box(new Vector3D(15, 0, 0), 20, 2, 10));
        ShipProfile ship = ShipProfile.Measure(Ahead, corners);
        Assert.Equal(Math.Sqrt(30 * 30 + 2 * 2), ship.Width, 5);
        Assert.Equal(10, ship.Centre.X, 5);
    }
}
