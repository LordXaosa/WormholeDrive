using Keen.VRage.Core.Render.Data;
using Keen.VRage.Core.Render.Materials;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Library.Utils;
using Keen.VRage.Render.Data;
using Keen.VRage.Render.Data.VertexFormat;

using Mesh = Keen.VRage.Render.Data.RuntimeMeshData<Keen.VRage.Render.Data.VertexFormat.VertexFormatPositionUV0Packed,
    Keen.VRage.Render.Data.VertexFormat.VertexFormatNormalTangentPacked, Keen.VRage.Core.Render.Data.VertexFormatNull>;

namespace WormholeDrive.Game.Effects;

/// <summary>
/// The surfaces the wormhole is drawn on. They carry almost no shape of their own: WormholePixel.hlsl looks through them into
/// a volume. Local Z is the axis, pointing at the one who looks in; the radius is 1.
/// </summary>
internal static class FieldMesh
{
    private const int Around = 96;
    /// <summary>How far past the tear the opening's surface reaches: the glow and filaments need 1.9, the shock wave it sends
    /// out as it shuts (in a tilted plane of its own) and side views of the cloud ring need far more: 14, faded at the edge. The shader leaves everything past 2 at once while there is no shock.</summary>
    private const float Outer = 14f;   // WormholeField.hlsli SURFACE_OUTER

    /// <summary>The opening: a flat ring of triangles out to <see cref="Outer"/>. Its texture coordinates are its own x and y.</summary>
    /// <param name="plain">Only the disc inside the ring: the game's own material would fill all of it.</param>
    public static Mesh Opening(MaterialDefinition material, bool plain = false)
    {
        Mesh mesh = Begin("WormholeOpening");
        ReadOnlySpan<float> rings = [0.001f, 0.5f, 0.9f, 1.05f, 1.2f, 1.45f, 1.8f, 2.3f, 3.0f, 4.0f, 5.2f, 6.6f, 8.2f, 10f, 12f, Outer];
        if (plain)
            rings = [0.001f, 0.5f, 1f];
        foreach (float radius in rings)
            AddRing(ref mesh, (cos, sin) => (new Vector3(radius * cos, radius * sin, 0f), Vector3.Backward), (p, _) => new Vector2(p.X, p.Y));
        return Finish(mesh, rings.Length, material);
    }

    /// <summary>How far the cards reach: across the axis (the shock wave runs out to about 7 radii) and along it.</summary>
    private const float CardHalfWidth = 10f, CardHalfHeight = 4f;
    /// <summary>The second card's texture x is offset by this, so the shader can tell the two apart (WormholePixel.hlsl).</summary>
    private const float CardOffset = 32f;
    /// <summary>The same for the six walls of the tunnel's box, which are narrower.</summary>
    private const float WallOffset = 16f;

    /// <summary>
    /// Two upright cards crossing on the axis (the planes x = 0 and y = 0). Seen near edge on, where the flat opening can't
    /// reach both halves of the cloud and the shock wave, the shader draws them from here instead, so nothing pops in or out
    /// as the eye passes the opening's plane. Texture x is the position across the axis (plus <see cref="CardOffset"/> on
    /// the second card), y the height along the shader's axis (the mesh's -Z). Corners only, all exact in half precision.
    /// </summary>
    public static Mesh Cards(MaterialDefinition material)
    {
        Mesh mesh = Begin("WormholeCards");
        const float w = CardHalfWidth, h = CardHalfHeight;
        for (int card = 0; card < 2; card++)
        {
            int first = mesh.VertexStream0.Count;
            foreach ((float u, float z) in new[] { (-w, -h), (w, -h), (w, h), (-w, h) })
            {
                Vector3 position = card == 0 ? new Vector3(0f, u, z) : new Vector3(u, 0f, z);
                mesh.VertexStream0.Add(new VertexFormatPositionUV0Packed(position, new Vector2(u + card * CardOffset, -z)));
                mesh.VertexStream1.Add(new VertexFormatNormalTangentPacked(Vector3.Backward, new Vector4(1f, 0f, 0f, 1f)));
            }
            foreach (int i in new[] { 0, 1, 2, 0, 2, 3 })
                mesh.Indices.Add(first + i);
        }
        return Finish(mesh, 0, material);
    }

    /// <summary>The tunnel's box: half as wide as this and reaching this far either way, in radii (WormholePixel.hlsl has the same numbers).</summary>
    private const float BoxHalfWidth = 1.5f, BoxHalfLength = 32f;

    /// <summary>
    /// The tunnel: a closed box the eye is inside of, so nothing outside shows but through the tunnel's own ends. Its walls
    /// are flat so that the shader knows exactly where on them it is: texture x is the place across a wall plus 16 for each
    /// wall, y the place along the axis (on the two end walls: across them). Corners only, all exact in half precision.
    /// </summary>
    public static Mesh Tunnel(MaterialDefinition material) => Box("WormholeTunnel", BoxHalfWidth, -BoxHalfLength, BoxHalfLength, material);

    /// <summary>The space behind an opening, in which a ship passing through is hidden from outside: half as wide as this and this long, in radii (WormholePixel.hlsl has the same numbers).</summary>
    private const float ShroudHalfWidth = 1.5f, ShroudLength = 8f;

    /// <summary>A box like the tunnel's, on both sides of the opening as far as the longest ship reaches: one can go in from behind too.</summary>
    public static Mesh Shroud(MaterialDefinition material) => Box("WormholeShroud", ShroudHalfWidth, -ShroudLength, ShroudLength, material);

    /// <summary>A bolt's room: 1 long, along the way of travel (the mesh's -Z), and this far to either side, on two crossing cards.</summary>
    private const float BoltHalfWidth = 0.25f;

    /// <summary>Lightning: the shader draws the bolt on it. Texture x is the place along it, plus 2 on the second card; y the place across, -1 to 1.</summary>
    public static Mesh Bolt(MaterialDefinition material)
    {
        Mesh mesh = Begin("WormholeBolt");
        for (int card = 0; card < 2; card++)
        {
            int first = mesh.VertexStream0.Count;
            foreach ((float along, float side) in new[] { (0f, -1f), (1f, -1f), (1f, 1f), (0f, 1f) })
            {
                float off = side * BoltHalfWidth;
                mesh.VertexStream0.Add(new VertexFormatPositionUV0Packed(card == 0 ? new Vector3(off, 0f, -along) : new Vector3(0f, off, -along), new Vector2(along + 2f * card, side)));
                mesh.VertexStream1.Add(new VertexFormatNormalTangentPacked(Vector3.Backward, new Vector4(1f, 0f, 0f, 1f)));
            }
            foreach (int i in new[] { 0, 1, 2, 0, 2, 3 })
                mesh.Indices.Add(first + i);
        }
        return Finish(mesh, 0, material);
    }

    private static Mesh Box(string name, float w, float from, float to, MaterialDefinition material)
    {
        Mesh mesh = Begin(name);
        // Each wall's corners as the shader sees them: x across, y up, z the way of travel (the mesh's -Z).
        Func<float, float, Vector3>[] walls =
        [
            (u, v) => new Vector3(w, u, v), (u, v) => new Vector3(-w, u, v),
            (u, v) => new Vector3(u, w, v), (u, v) => new Vector3(u, -w, v),
            (u, v) => new Vector3(u, v, to), (u, v) => new Vector3(u, v, from),
        ];
        for (int wall = 0; wall < walls.Length; wall++)
        {
            int first = mesh.VertexStream0.Count;
            (float low, float high) = wall < 4 ? (from, to) : (-w, w);
            foreach ((float u, float v) in new[] { (-w, low), (w, low), (w, high), (-w, high) })
            {
                Vector3 at = walls[wall](u, v);
                mesh.VertexStream0.Add(new VertexFormatPositionUV0Packed(new Vector3(at.X, at.Y, -at.Z), new Vector2(u + wall * WallOffset, v)));
                mesh.VertexStream1.Add(new VertexFormatNormalTangentPacked(Vector3.Backward, new Vector4(1f, 0f, 0f, 1f)));
            }
            foreach (int i in new[] { 0, 1, 2, 0, 2, 3 })
                mesh.Indices.Add(first + i);
        }
        return Finish(mesh, 0, material);
    }

    /// <summary>The one part each of these has, to give it another material by.</summary>
    public static readonly StringId Part = StringId.Get("Field");

    private static Mesh Begin(string name)
    {
        var mesh = new Mesh(name, 0, 0);
        mesh.VertexStream0.Clear();
        mesh.VertexStream1.Clear();
        mesh.Indices.Clear();
        mesh.SubParts.Clear();
        return mesh;
    }

    // By reference: the mesh is a struct, and what is added to a copy of it is lost.
    private static void AddRing(ref Mesh mesh, Func<float, float, (Vector3 Position, Vector3 Normal)> point, Func<Vector3, float, Vector2> texture)
    {
        for (int j = 0; j <= Around; j++)
        {
            float turn = j / (float)Around;
            (float sin, float cos) = MathF.SinCos(turn * 2f * MathF.PI);
            (Vector3 position, Vector3 normal) = point(cos, sin);
            mesh.VertexStream0.Add(new VertexFormatPositionUV0Packed(position, texture(position, turn)));
            mesh.VertexStream1.Add(new VertexFormatNormalTangentPacked(normal, new Vector4(1f, 0f, 0f, 1f)));
        }
    }

    private static Mesh Finish(Mesh mesh, int rings, MaterialDefinition material)
    {
        for (int i = 0; i < rings - 1; i++)
            for (int j = 0; j < Around; j++)
            {
                int a = i * (Around + 1) + j, b = a + Around + 1;
                mesh.Indices.Add(a); mesh.Indices.Add(b); mesh.Indices.Add(a + 1);
                mesh.Indices.Add(a + 1); mesh.Indices.Add(b); mesh.Indices.Add(b + 1);
            }
        var box = BoundingBox.CreateInvalid();
        foreach (VertexFormatPositionUV0Packed vertex in mesh.VertexStream0)
            box.Include(vertex.Position);
        mesh.AABB = box;
        mesh.SubParts.Add(new IRuntimeMeshData.SubPart
        {
            Name = Part, IndexStart = 0, IndicesCount = mesh.Indices.Count, Material = material, CullingCone = BackfaceCullingCone.CullNone,
        });
        return mesh;
    }
}
