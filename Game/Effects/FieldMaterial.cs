using Keen.VRage.Core.Render;
using Keen.VRage.Core.Render.Data;
using Keen.VRage.Core.Render.Materials;
using Keen.VRage.Core.Render.Materials.Templates;
using Keen.VRage.Library.Definitions;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Library.Utils;
using Keen.VRage.Render.Data;
using Keen.VRage.Render.Data.VertexFormat;
using Keen.VRage.Render.EngineComponents;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Effects;

/// <summary>
/// The material of an opening, its edge-on cards or a tunnel, made while the game runs. Lives from when a world is shown until
/// just before it unloads.
/// </summary>
internal sealed class FieldMaterial : IDisposable
{
    private static readonly Guid SafeZoneState = new("6566e25c-7571-4f2b-b74b-3298226a80e6");
    private static readonly Guid StreakTexture = new("6ce42f1a-636e-4224-8535-4f95c02257ca");

    public SafeZoneFieldMaterialDefinition Definition { get; }

    private FieldMaterial(SafeZoneFieldMaterialDefinition definition)
    {
        Definition = definition;
        RenderEngineComponent.Instance.CommandBuffer.MaterialSystem_AddRuntimeMaterial(definition);
    }

    /// <param name="rock">Where rock begins on the side its tunnel runs to and on the other (<see cref="RockFace.Told"/>).</param>
    public static FieldMaterial Opening(EffectSettings settings, MouthKind kind, bool dark = false, (float Ahead, float Back) rock = default) =>
        Create(settings, Surface.Mouth, Way(kind, dark), settings.Steps, rock);
    public static FieldMaterial Cards(EffectSettings settings, MouthKind kind, bool dark = false, (float Ahead, float Back) rock = default) =>
        Create(settings, Surface.Cards, Way(kind, dark), settings.Steps, rock);
    // The tunnel fills the whole screen, so it marches fewer steps than a mouth.
    /// <param name="farSky">How the sky beyond its exit stands to it (<see cref="FarSky.Turn"/>), for one ride's tunnel; null while that isn't known.</param>
    public static FieldMaterial Tunnel(EffectSettings settings, bool dark = false, Quaternion? farSky = null) =>
        Create(settings, Surface.Tunnel, dark ? 3f : 1f, (int)(settings.Steps * 0.65f), farSky: farSky);
    public static FieldMaterial Bolt(EffectSettings settings) => Create(settings, Surface.Bolt, 1f, 8);
    public static FieldMaterial Streamer(EffectSettings settings, bool dark = false) => Create(settings, Surface.Streamer, dark ? 3f : 1f, 8);

    public static FieldMaterial Shroud(EffectSettings settings, MouthKind kind, bool dark = false) =>
        Create(settings, Surface.Shroud, Way(kind, dark), 8);

    /// <summary>Whether wormholes have to do with the game's own shield material: a plain disc in their colour, and no more.</summary>
    public static bool Plain(EffectSettings settings) => settings.SimpleMaterial || !WormholeShaders.Available;

    /// <summary>How much of the web the tunnel shows, 0 to 2: as the server sets it, or as the player does (EffectSettings.WebFromServer).</summary>
    public static float WebNow(EffectSettings settings) =>
        settings.WebFromServer && ServerRules.Web is { } server ? server : TunnelRoute.Web(settings.TunnelBranches, settings.TunnelWeb);

    /// <summary>
    /// Whether the tunnel is drawn in the Citizen style. Held back while it is being finished (0.8.30): always Classic, whatever the
    /// settings say. (Was: as the player chose, or as the server sets it.)
    /// </summary>
    public static bool CitizenNow(EffectSettings settings) => false;

    private static float Sane(float value) => float.IsFinite(value) ? Math.Clamp(value, 0f, 10f) : 1f;

    /// <summary>
    /// How hard space bends as it tears and how much dark dust an entrance draws in, each 0 to 2, in one number: hundredths of the
    /// first times 1024 and hundredths of the second, whole numbers the shader takes apart exactly (WormholePixel.hlsl).
    /// </summary>
    private static float Strengths(float tearBend, float dust)
    {
        static float Hundredths(float value) => MathF.Round((float.IsFinite(value) ? Math.Clamp(value, 0f, 2f) : 1f) * 100f);
        return Hundredths(tearBend) * 1024f + Hundredths(dust);
    }

    // A station gate draws as a way in from its station's side, so from behind (its far face) it shows what every back does:
    // the ember-orange rim and the burning dark beyond, where going in leads.
    private static float Way(MouthKind kind, bool dark) => kind switch { MouthKind.Exit => dark ? -2f : -1f, _ => 1f };

    private enum Surface { Mouth, Cards, Tunnel, Shroud, Bolt, Streamer }

    private static FieldMaterial Create(EffectSettings settings, Surface surface, float flow, int steps, (float Ahead, float Back) rock = default, Quaternion? farSky = null)
    {
        var b = DefinitionHelper.CreateObjectBuilder<SafeZoneFieldMaterialDefinitionObjectBuilder>();
        b.AnimationSpeedFar = Vector2.Zero;
        b.UVScaleFar = Vector2.One;
        b.TransitionCloseDistance = 1e6f;
        b.TransitionFarDistance = 2e6f;
        if (!Plain(settings))
        {
            // What each number means here is at the top of WormholePixel.hlsl.
            b.DefaultState = CloudState(behindThings: surface is not (Surface.Bolt or Surface.Streamer),
                masks: settings.HideOutside && surface is (Surface.Mouth or Surface.Tunnel));
            b.AnimationSpeed = new Vector2(3f * Sane(settings.TunnelGlow), Sane(settings.HullLight)); // (it only moves texture coordinates the shader doesn't use)
            // The rim's tint rides in fields the shader doesn't otherwise use (see the top of WormholePixel.hlsl).
            float[] tint = settings.Colour;
            b.UVScale = new Vector2(tint[0] * tint[0], tint[1] * tint[1]);
            b.HighlightStrength = tint[2] * tint[2];
            b.RefractiveIndex = (float)surface;
            b.HighlightFalloffPower = flow;
            b.CollisionHighlightDistance = Math.Clamp(steps, 8, 64);
            // The tunnel marches as many steps whatever it is told: there the same number carries how much of the web it is one strand of.
            if (surface == Surface.Tunnel)
                b.CollisionHighlightDistance = TunnelRoute.Told(WebNow(settings), CitizenNow(settings));
            b.EmissivityStrength = float.IsFinite(settings.Brightness) ? Math.Clamp(settings.Brightness, 0.01f, 20f) : 1f;
            (b.EdgeSmoothness, b.TransitionCloseDistance) = rock; // where rock begins on either side
            // A tunnel has no rock: there the same numbers, and one more, say how the sky beyond its exit stands to it. Left as they
            // are (the last 2e6), nothing is known of that sky.
            if (farSky is { } turn)
                (b.EdgeSmoothness, b.TransitionCloseDistance, b.TransitionFarDistance) = FarSky.Packed(turn);
            // A mouth and its cards have no use for the last of them: there it carries two more of the player's settings.
            if (surface is Surface.Mouth or Surface.Cards)
                b.TransitionFarDistance = Strengths(settings.TearBend, settings.Dust) + (CitizenNow(settings) ? 262144f : 0f);   // (what is seen of the tunnel through it: WormholePixel.hlsl)
        }
        else
        {
            if (!Singleton<DefinitionManager>.Instance.TryGetDefinition<MaterialStateDefinition>(SafeZoneState, out MaterialStateDefinition? stock))
                throw new InvalidOperationException("The game's safe-zone material is missing.");
            b.DefaultState = stock;
            b.OpacityTexture = new ResourceHandle<TextureAsset>(StreakTexture);
            b.AnimationSpeed = new Vector2(0.05f * flow, 0.2f * flow);
            b.UVScale = new Vector2(2f, 2f);
            float brightness = float.IsFinite(settings.Brightness) ? Math.Clamp(settings.Brightness, 0.01f, 20f) : 1f;
            b.EmissivityStrength = 2f * brightness;
            b.HighlightStrength = 8f * brightness;
            b.HighlightFalloffPower = 4f;
            b.EdgeSmoothness = 0.05f;
            b.RefractiveIndex = 1.05f;
        }
        return new FieldMaterial(RuntimeDefinitionHelper.Create<SafeZoneFieldMaterialDefinition>(b, null, keepBuilderGuid: true));
    }

    /// <summary>Always the same id, so every wormhole material shares one shader state instead of each adding its own.</summary>
    private static readonly Guid CloudStateId = new("9a3c6f1e-2b4d-4e8a-a1c7-5d0e9f3b7a62"), DepthlessStateId = new("9a3c6f1e-2b4d-4e8a-a1c7-5d0e9f3b7a63"), MaskStateId = new("9a3c6f1e-2b4d-4e8a-a1c7-5d0e9f3b7a64");

    /// <summary>Our pixel shader on the safe zone's vertex shader, parameter block and per-object data.</summary>
    /// <param name="behindThings">Drawn behind solid things too: the shader itself then looks how far off they are, and which of them it must cover.</param>
    /// <param name="masks">Drawn into the scene itself first, before anything see-through, so that nothing behind it is left in the picture.</param>
    private static MaterialStateDefinition CloudState(bool behindThings, bool masks)
    {
        var s = DefinitionHelper.CreateObjectBuilder<MaterialStateDefinitionObjectBuilder>();
        s.Guid = masks ? MaskStateId : behindThings ? DepthlessStateId : CloudStateId;
        s.Name = masks ? "WormholeFieldMask" : behindThings ? "WormholeFieldOver" : "WormholeField";
        s.VertexShader = new ShaderFileHandle(@"geometry\materials\safezonevertex.hlsl");
        s.PixelShader = new ShaderFileHandle(WormholeShaders.Project, WormholeShaders.Pixel);
        s.Macros.Add("FLAT_SHADING");
        s.Macros.Add("FSR_MASKS");
        s.Macros.Add("WRITE_MOTION_VECTOR");
        if (masks)
            s.Macros.Add("PIXEL_SHADER_DEPTH_OFFSET");
        s.EntityDataType = typeof(SafeZoneMeshData);
        s.InstanceDataType = typeof(InstanceCustomData);
        s.GlobalDataType = typeof(GlobalCustomData);
        s.MaterialDataType = typeof(SafeZoneFieldMaterialDefinition);
        s.TopologyType = TopologyTypeEnum.Triangles;
        s.VertexStream0Type = typeof(VertexFormatPositionUV0Packed);
        s.VertexStream1Type = typeof(VertexFormatNormalTangentPacked);
        s.VertexStream2Type = typeof(VertexFormatNull);
        s.Flags = RenderSetupFlags.PassTransparent | (behindThings ? 0 : RenderSetupFlags.StateZReadEnabled) | (masks ? RenderSetupFlags.PassUnlit | RenderSetupFlags.StateZWriteEnabled : 0);
        return RuntimeDefinitionHelper.Create<MaterialStateDefinition>(s, null, keepBuilderGuid: true);
    }

    public void Dispose() => RenderEngineComponent.Instance.CommandBuffer.MaterialSystem_RemoveMaterial(Definition);
}
