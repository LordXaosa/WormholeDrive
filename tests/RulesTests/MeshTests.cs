using Keen.VRage.Library.Mathematics;
using Keen.VRage.Render.Data;
using WormholeDrive.Game.Effects;
using WormholeDrive.Rules;
using Xunit;

using Mesh = Keen.VRage.Render.Data.RuntimeMeshData<Keen.VRage.Render.Data.VertexFormat.VertexFormatPositionUV0Packed,
    Keen.VRage.Render.Data.VertexFormat.VertexFormatNormalTangentPacked, Keen.VRage.Core.Render.Data.VertexFormatNull>;

namespace WormholeDrive.Tests;

/// <summary>The surfaces the game is given, made by the plugin's own code.</summary>
public class MeshTests
{
    [Fact] public void The_opening_has_every_corner_its_triangles_name() => Check(FieldMesh.Opening(null!), 16 * 97);
    [Fact] public void So_have_the_cards() => Check(FieldMesh.Cards(null!), 8);
    [Fact] public void And_the_tunnel() => Check(FieldMesh.Tunnel(null!), 24);
    [Fact] public void And_the_lightning() => Check(FieldMesh.Bolt(null!), 8);
    [Fact] public void And_the_shroud() => Check(FieldMesh.Shroud(null!), 24);

    private static void Check(Mesh mesh, int corners)
    {
        Assert.Equal(corners, mesh.VertexStream0.Count);
        Assert.Equal(corners, mesh.VertexStream1.Count);
        Assert.True(mesh.Indices.Count > 0 && mesh.Indices.Count % 3 == 0);
        int most = -1;
        for (int i = 0; i < mesh.Indices.Count; i++)
            most = Math.Max(most, mesh.Indices[i]);
        Assert.Equal(corners - 1, most);
        Assert.True(mesh.AABB.IsValid);
        Assert.Equal(mesh.Indices.Count, mesh.SubParts[0].IndicesCount);
    }

    [Fact]
    public void The_shader_finds_the_eye_from_any_spot_on_the_tunnels_walls() => WallsReadBack(FieldMesh.Tunnel(null!), 1.5f, -32, 32);

    [Fact]
    public void And_on_the_shrouds() => WallsReadBack(FieldMesh.Shroud(null!), 1.5f, -8, 8);

    private static void WallsReadBack(Mesh mesh, float wide, float from, float to)
    {
        var random = new Random(4);
        for (int wall = 0; wall < 6; wall++)
            for (int k = 0; k < 50; k++)
            {
                // A spot on the wall, mixed from its corners as the graphics card does it.
                int c = wall * 4;
                float a = random.NextSingle(), b = random.NextSingle();
                Vector3 P(int i) => mesh.VertexStream0[c + i].Position;
                Vector2 T(int i) => mesh.VertexStream0[c + i].TexCoord.ToVector2();
                Vector3 at = P(0) + (P(1) - P(0)) * a + (P(3) - P(0)) * b;
                Vector2 uv = T(0) + (T(1) - T(0)) * a + (T(3) - T(0)) * b;
                // Read back the way WormholePixel.hlsl does; the shader's z is the way of travel, the mesh's -Z.
                float w = MathF.Floor((uv.X + 8) / 16), u = uv.X - w * 16;
                Vector3 read = w switch
                {
                    0 => new(wide, u, uv.Y), 1 => new(-wide, u, uv.Y), 2 => new(u, wide, uv.Y), 3 => new(u, -wide, uv.Y),
                    4 => new(u, uv.Y, to), _ => new(u, uv.Y, from),
                };
                Assert.True((read - new Vector3(at.X, at.Y, -at.Z)).Length() < 1e-3, $"wall {wall}: {read} is not {at}");
            }
    }
}

public class ShownStageTests
{
    [Fact]
    public void A_mouth_that_never_closes_is_whole_and_a_number()
    {
        MouthCycle exit = MouthCycle.Standard(60, double.PositiveInfinity, 5);
        for (double age = 0; age < 500; age += 0.5)
            Assert.InRange(exit.ShownStage(age), 0, 1);
        Assert.Equal(1, exit.ShownStage(100));
        exit.CloseAt(200);
        Assert.InRange(exit.ShownStage(205), 1.2, 1.8);
        Assert.InRange(exit.ShownStage(1e6), 2, 2.6);
    }
}
