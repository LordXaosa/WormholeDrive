using Keen.VRage.Library.Mathematics;
using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class RockFaceTests
{
    private static readonly Vector3D Way = Vector3D.Normalize(new Vector3D(0.3, -0.5, 0.8)), Aside = Vector3D.Normalize(Vector3D.Cross(Way, new Vector3D(0, 1, 0)));

    /// <summary>An asteroid as a ball, sampled as the game's voxels are: solid or not at every so many metres.</summary>
    private static RockFace Ball(Vector3D middle, double size, double radius, double grain)
    {
        var face = new RockFace(Way, radius);
        int n = (int)(size / grain) + 1;
        for (int x = -n; x <= n; x++)
            for (int y = -n; y <= n; y++)
                for (int z = -n; z <= n; z++)
                    if ((new Vector3D(x, y, z) * grain).Length() <= size)
                        face.Add(middle + new Vector3D(x, y, z) * grain, grain);
        return face;
    }

    [Fact]
    public void Where_there_is_no_rock_nothing_changes()
    {
        Assert.Null(new RockFace(Way, 60).Clear);
        Assert.Null(new RockFace(Way, 60).Closed);
        Assert.Null(Ball(Way * 900, 200, 60, 8).Clear);                                                  // further in than any ship
        Assert.Null(Ball(Aside * 300 + Way * 100, 200, 60, 8).Clear); // beside the way
        Assert.Null(Ball(Way * -400, 200, 60, 8).Clear);                                                 // before the opening
    }

    [Theory]
    [InlineData(260, 200, 60)]  // 60 m behind the opening
    [InlineData(215, 200, 60)]  // 15 m
    [InlineData(700, 500, 120)]
    public void It_is_clear_up_to_the_rock_and_never_past_it(double far, double size, double radius)
    {
        double grain = Math.Pow(2, Math.Floor(Math.Log2(radius / 6))), begins = (far - size) / radius;
        RockFace face = Ball(Way * far, size, radius, grain);
        Assert.InRange(face.Clear!.Value, Math.Max(0, begins * 0.95 - 3 * grain / radius), begins);
        Assert.True(face.Clear * 1.03 < begins || face.Clear == 0, "the mask, a little behind that, still stands before the rock");
        Assert.InRange(face.Closed!.Value, begins - grain / radius, begins + 1);
    }

    [Fact]
    public void Rock_that_reaches_through_the_opening_leaves_nothing_clear() => Assert.Equal(0, Ball(Way * 100, 150, 60, 8).Clear);

    [Fact]
    public void A_crag_at_the_side_stops_the_view_but_not_the_shroud()
    {
        RockFace face = Ball(Aside * 75 + Way * 90, 30, 60, 4);
        Assert.True(face.Clear < 1.5);
        Assert.Null(face.Closed);
    }

    [Fact]
    public void The_rock_goes_once_the_opening_is_all_one_sees()
    {
        Assert.False(RockFace.OutOfSight(Way * -60, Way, 60));
        Assert.True(RockFace.OutOfSight(Way * -15, Way, 60));
        Assert.False(RockFace.OutOfSight(Way * -15 + Aside * 70, Way, 60)); // beside the ring
        Assert.True(RockFace.OutOfSight(Way * 2, Way, 60));                                                       // just gone through
        Assert.False(RockFace.OutOfSight(Way * -15, Way, 60, 0.5)); // still a small tear: plenty is seen round it
        Assert.True(RockFace.OutOfSight(Way * -15, Way, 60, 0.8));
        Assert.False(RockFace.OutOfSight(Way * -15, Way, 60, 1.6)); // and as it shuts
    }

    [Fact]
    public void Both_depths_are_told_in_one_number()
    {
        Assert.Equal(0, new RockFace(Way, 60).Told);
        RockFace face = Ball(Way * 260, 200, 60, 8);
        double told = face.Told; // read back as WormholePixel.hlsl does
        Assert.Equal(face.Clear!.Value, told % 16 - 1, 3);
        Assert.InRange(Math.Floor(told / 16) / 7.875, face.Closed!.Value, face.Closed.Value + 1 / 7.875);
    }
}
