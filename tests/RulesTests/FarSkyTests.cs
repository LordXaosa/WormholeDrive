using Keen.VRage.Library.Mathematics;
using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

/// <summary>
/// The sky the exit shows before the ship is out (Rules/FarSky.cs, drawn by WormholePixel.hlsl): it must be the very sky the same
/// line of sight finds once the server has moved the ship and the view with it, or the picture would jump as the ship comes out.
/// </summary>
public class FarSkyTests
{
    // WormholePixel.hlsl's own sums, line for line (Turned and FarSkyWay, short of the skybox's own orientation, which is the game's).
    private static Vector3D Turned(Vector3D v, Vector3D q, double w)
    {
        Vector3D t = Vector3D.Cross(q, v) * 2;
        return v + t * w + Vector3D.Cross(q, t);
    }

    private static Vector3D FarSkyWay(Vector3D sight, Vector3D across, Vector3D upward, Vector3D normal, (float X, float Y, float Z) turn)
    {
        var q = new Vector3D(turn.X, turn.Y, turn.Z);
        Vector3D local = Turned(new Vector3D(Vector3D.Dot(sight, across), Vector3D.Dot(sight, upward), Vector3D.Dot(sight, normal)), q, Math.Sqrt(Math.Clamp(1 - q.LengthSquared(), 0, 1)));
        return Vector3D.Normalize(across * local.X + upward * local.Y + normal * local.Z);
    }

    private static Vector3D Unit(Random random) => Vector3D.Normalize(new Vector3D(random.NextDouble() - 0.5, random.NextDouble() - 0.5, random.NextDouble() - 0.5));

    [Fact]
    public void The_shader_turns_as_the_game_does()
    {
        var random = new Random(7);
        for (int i = 0; i < 300; i++)
        {
            Vector3D axis = Unit(random), v = Unit(random);
            var q = Quaternion.CreateFromAxisAngle((Vector3)axis, (float)(random.NextDouble() * 6.2));
            Vector3D shader = Turned(v, new Vector3D(q.X, q.Y, q.Z), q.W), game = Vector3D.Transform(v, q);
            Assert.True((shader - game).Length() < 1e-5, $"{shader} not {game}");
        }
    }

    public static IEnumerable<object[]> Ways() =>
        WayOutTests.Ways().Concat(new[]
        {
            new object[] { new Vector3D(0, 0, -1), Vector3D.Normalize(new Vector3D(0.01, 0, -1)) },   // all but straight on: no turn
            new object[] { new Vector3D(0, 0, -1), new Vector3D(0, 0, -1) },
        });

    /// <summary>
    /// A line of sight in the lane, seen in the tunnel's own directions (its box faces as Flying.Frame has it: TunnelView.Facing), finds
    /// the sky that the same line of sight finds once the server has moved the ship and the view with it (TripRunner.Arrive: the move
    /// turns everything by the trip's frame to the one it comes out with, Travellers.Move).
    /// </summary>
    [Theory, MemberData(nameof(Ways))]
    public void The_exit_shows_the_sky_that_is_there_once_the_ship_is_out(Vector3D entered, Vector3D leaves)
    {
        Quaternion box = Flying.Frame(entered);
        Vector3D across = Vector3D.Transform(new Vector3D(1, 0, 0), box), upward = Vector3D.Transform(new Vector3D(0, 1, 0), box), normal = Vector3D.Transform(new Vector3D(0, 0, 1), box);
        (float X, float Y, float Z) turn = FarSky.Packed(FarSky.Turn(entered, leaves));
        var random = new Random(11);
        // The trip's frame faces the way the ship went in, upright as the ship was (TripRunner.Frame): any up will do.
        foreach (Vector3 shipUp in new[] { Vector3.Up, Vector3.Normalize(new Vector3(0.7f, 0.2f, 0.5f)), Vector3.Normalize(new Vector3(-0.3f, -0.9f, 0.1f)) })
        {
            Vector3 forward = Vector3.Normalize((Vector3)entered);
            if (MathF.Abs(Vector3.Dot(forward, shipUp)) > 0.95f)
                continue;
            Quaternion frame = Quaternion.CreateFromForwardUp(forward, Vector3.Normalize(shipUp - forward * Vector3.Dot(shipUp, forward)));
            Vector3D way = Vector3D.Transform(new Vector3D(0, 0, -1), frame);
            Quaternion outFrame = Flying.Turns(way, leaves) ? Flying.Out(way, leaves, frame) : frame;
            Quaternion moved = Quaternion.Normalize(outFrame * Quaternion.Inverse(frame));
            for (int i = 0; i < 40; i++)
            {
                Vector3D sight = Unit(random);
                Vector3D drawn = FarSkyWay(sight, across, upward, normal, turn), seen = Vector3D.Normalize(Vector3D.Transform(sight, moved));
                Assert.True((drawn - seen).Length() < 1e-4, $"drawn {drawn}, seen {seen} once out");
            }
        }
    }

    [Fact]
    public void Looking_straight_ahead_it_shows_the_sky_straight_out_of_the_exit()
    {
        Vector3D entered = new(0, 0, -1), leaves = Vector3D.Normalize(new Vector3D(1, 0.3, 0.2));
        Quaternion box = Flying.Frame(entered);
        Vector3D across = Vector3D.Transform(new Vector3D(1, 0, 0), box), upward = Vector3D.Transform(new Vector3D(0, 1, 0), box), normal = Vector3D.Transform(new Vector3D(0, 0, 1), box);
        Vector3D drawn = FarSkyWay(entered, across, upward, normal, FarSky.Packed(FarSky.Turn(entered, leaves)));
        Assert.True((drawn - leaves).Length() < 1e-5, $"{drawn} not {leaves}");
    }

    /// <summary>The players' games and the server turn by the same rule: where the server turns nothing, the sky isn't turned either.</summary>
    [Theory]
    [InlineData(0.0), InlineData(0.5), InlineData(0.8), InlineData(0.82), InlineData(1.0), InlineData(45.0), InlineData(179.0)]
    public void Turned_where_the_server_turns_and_only_there(double degrees)
    {
        Vector3D entered = new(0, 0, -1);
        double a = degrees * Math.PI / 180;
        Vector3D leaves = new(Math.Sin(a), 0, -Math.Cos(a));
        Assert.Equal(Vector3D.Dot(leaves, entered) < 0.9999, Flying.Turns(entered, leaves));   // the rule TripRunner.Arrive had written out
        Quaternion turn = FarSky.Turn(entered, leaves);
        Assert.Equal(Flying.Turns(entered, leaves), Math.Abs(turn.W) < 0.9999999f);
    }

    /// <summary>Three numbers carry the turn, none past 1, so the shader tells them from the 2e6 the tunnel's material has otherwise.</summary>
    [Fact]
    public void The_packed_turn_is_the_same_turn()
    {
        var random = new Random(3);
        for (int i = 0; i < 300; i++)
        {
            var q = Quaternion.CreateFromAxisAngle((Vector3)Unit(random), (float)(random.NextDouble() * 12.5 - 6.25));
            (float x, float y, float z) = FarSky.Packed(q);
            Assert.True(Math.Max(Math.Abs(x), Math.Max(Math.Abs(y), Math.Abs(z))) <= 1f);
            var back = new Quaternion(x, y, z, MathF.Sqrt(Math.Clamp(1 - (x * x + y * y + z * z), 0, 1)));
            Assert.True(Math.Abs(Quaternion.Dot(back, Quaternion.Normalize(q))) > 0.99999f, $"{q} came back as {back}");
        }
    }
}
