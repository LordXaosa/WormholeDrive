using Keen.VRage.Library.Mathematics;
using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

/// <summary>Coming out where the exit faces another way than the entrance, as station gates do.</summary>
public class WayOutTests
{
    public static IEnumerable<object[]> Ways() =>
        from a in new[] { new Vector3D(0, 0, -1), new Vector3D(0.4, 0.2, 0.9), new Vector3D(0.1, 0.99, 0.05) }
        from b in new[] { new Vector3D(0, 0, 1), new Vector3D(-0.8, -0.4, -0.5), new Vector3D(0.95, 0.1, -0.3), new Vector3D(0, -1, 0.02) }
        select new object[] { Vector3D.Normalize(a), Vector3D.Normalize(b) };

    [Theory, MemberData(nameof(Ways))]
    public void Against_the_tunnel_the_ship_stands_as_it_did(Vector3D entered, Vector3D leaves)
    {
        Quaternion ship = Quaternion.Normalize(Flying.Frame(entered) * Quaternion.CreateFromYawPitchRoll(0.1f, -0.05f, 0.3f));
        Quaternion outside = Flying.Out(entered, leaves, ship);
        Quaternion before = Quaternion.Inverse(Flying.Frame(entered)) * ship, after = Quaternion.Inverse(Flying.Frame(leaves)) * outside;
        Assert.True(Math.Abs(Quaternion.Dot(Quaternion.Normalize(before), Quaternion.Normalize(after))) > 0.99999f, $"{before} became {after}");
    }

    [Theory, MemberData(nameof(Ways))]
    public void A_ship_that_went_straight_comes_out_straight(Vector3D entered, Vector3D leaves)
    {
        Vector3D nose = Vector3D.Transform(new Vector3D(0, 0, -1), Flying.Out(entered, leaves, Flying.Frame(entered)));
        Assert.True((nose - leaves).Length() < 1e-4, $"{nose} not {leaves}");
    }

    [Fact]
    public void The_same_way_out_turns_nothing()
    {
        var way = Vector3D.Normalize(new Vector3D(0.3, -0.5, 0.6));
        Quaternion ship = Quaternion.Normalize(Quaternion.CreateFromYawPitchRoll(1, 0.4f, -0.2f));
        Assert.True(Math.Abs(Quaternion.Dot(ship, Flying.Out(way, way, ship))) > 0.99999f);
    }

    [Theory]
    [InlineData(10), InlineData(50), InlineData(60), InlineData(84), InlineData(500)]
    public void Ships_are_put_back_well_behind_the_ring(double radius)
    {
        Assert.InRange(Doorway.Deep(radius), 1.5 * radius < 160 ? 1.5 * radius : 160, 240);
        Assert.True(Doorway.Deep(radius) >= Math.Min(4 * radius, 240) - 1e-9);
    }

    [Theory, MemberData(nameof(Ways))]
    public void Facing_forward_it_has_nothing_to_turn_or_roll_to(Vector3D entered, Vector3D leaves)
    {
        // Went in tilted by 40 degrees and aiming straight ahead; the tunnel has levelled the ship since, but not the aim.
        Quaternion level = Flying.Frame(entered), aim = Quaternion.Normalize(level * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 0.7f));
        Quaternion outside = Flying.Out(entered, leaves, level), turn = Quaternion.Normalize(outside * Quaternion.Inverse(level));
        Quaternion after = Flying.Aim(aim, turn, outside);
        Assert.True(Math.Abs(Quaternion.Dot(after, outside)) > 0.9999f, $"it would turn from {outside} to {after}");
    }

    [Theory, MemberData(nameof(Ways))]
    public void Looking_aside_stays_looking_as_far_aside(Vector3D entered, Vector3D leaves)
    {
        Quaternion ship = Flying.Frame(entered), aim = Quaternion.Normalize(ship * Quaternion.CreateFromAxisAngle(Vector3.UnitY, 0.5f));
        Quaternion outside = Flying.Out(entered, leaves, ship);
        Quaternion after = Flying.Aim(aim, Quaternion.Normalize(outside * Quaternion.Inverse(ship)), outside);
        double off = Vector3D.Dot(Vector3D.Transform(new Vector3D(0, 0, -1), after), leaves);
        Assert.Equal(Math.Cos(0.5), off, 3);
        Assert.True(Vector3.Dot(Vector3.Transform(Vector3.Up, after), Vector3.Transform(Vector3.Up, outside)) > 0.999f);
    }
}
