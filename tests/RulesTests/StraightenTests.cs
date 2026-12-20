using Keen.VRage.Library.Mathematics;
using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class StraightenTests
{
    private static readonly Quaternion Way = Flying.Frame(Vector3D.Normalize(new Vector3D(0.4, 0.2, -1)));
    private static Vector3 Ahead => Vector3.Transform(Vector3.Forward, Way);
    private static Vector3 Above => Vector3.Transform(Vector3.Up, Way);

    /// <summary>A cockpit may look along any side of its grid: the ship goes on the way its pilot looks, the right way up.</summary>
    [Theory]
    [InlineData(0, 0, -1, 0, 1, 0), InlineData(1, 0, 0, 0, 1, 0), InlineData(0, 0, 1, 0, 1, 0), InlineData(-1, 0, 0, 0, 0, 1), InlineData(0, 1, 0, 1, 0, 0)]
    public void A_ship_keeps_facing_the_way_its_cockpit_looks(float lx, float ly, float lz, float ux, float uy, float uz)
    {
        Vector3 look = new(lx, ly, lz), up = new(ux, uy, uz);
        Quaternion level = Way * Quaternion.Inverse(Quaternion.CreateFromForwardUp(look, up));
        // Knocked 20 degrees aside and rolled 100 as it went in.
        Quaternion entered = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(Above, 0.35f) * Quaternion.CreateFromAxisAngle(Ahead, 1.75f) * level);
        Quaternion straight = Straighten.Target(entered, Way, up);
        Assert.True(Vector3.Dot(Vector3.Transform(look, straight), Ahead) > 0.9999f, "it no longer looks where it goes");
        Assert.True(Vector3.Dot(Vector3.Transform(up, straight), Above) > 0.9999f, "it isn't the right way up");
        // And nothing on the way there is further off than it was.
        for (float k = 0; k <= 1; k += 0.1f)
            Assert.True(Vector3.Dot(Vector3.Transform(look, Quaternion.Slerp(entered, straight, k)), Ahead) > 0.9f);
    }

    [Fact]
    public void Without_a_seat_it_is_turned_no_further_than_it_must_be()
    {
        var random = new Random(3);
        for (int i = 0; i < 300; i++)
        {
            var axis = Vector3.Normalize(new Vector3((float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f));
            Quaternion entered = Quaternion.CreateFromAxisAngle(axis, (float)(random.NextDouble() * 6.28));
            Assert.True(Flying.Turn(entered, Straighten.Target(entered, Way, null)).Length() < 1.2f, "more than 69 degrees");
        }
    }

    [Fact]
    public void A_ship_that_is_straight_already_isnt_turned()
    {
        Assert.True(Flying.Turn(Way, Straighten.Target(Way, Way, Vector3.Up)).Length() < 1e-3f);
        Quaternion again = Straighten.Target(Quaternion.CreateFromAxisAngle(Vector3.Up, 0.5f) * Way, Way, Vector3.Up);
        Assert.True(Flying.Turn(again, Straighten.Target(again, Way, Vector3.Up)).Length() < 1e-3f);
    }
}
