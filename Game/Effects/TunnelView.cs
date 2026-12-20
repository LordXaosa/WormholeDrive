using Keen.VRage.Core;
using Keen.VRage.Core.Render;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Library.Utils;
using Keen.VRage.Render.Contracts;
using Keen.VRage.Render.Data;
using Keen.VRage.Render.EngineComponents;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Effects;

/// <summary>
/// The tunnel seen from inside it, with its two ends: a closed box the eye is in, on which the shader draws what lies beyond
/// (Passage in WormholeField.hlsli). It stands in the world, not on the ship, so nothing that happens to the ship can shake it
/// or take it away.
/// </summary>
internal sealed class TunnelView : IDisposable
{
    private const RenderFlags Flags = RenderFlags.SkipCulling | RenderFlags.SkipFarPlaneCulling;

    private readonly RootEntity _root;
    private readonly IRuntimeMeshData _mesh;
    private readonly RuntimeModel _model;
    private readonly ModelEntity _box;
    private bool _shown, _paused;

    public TunnelView(FieldMaterial material)
    {
        RenderContracts render = RenderEngineComponent.Instance.RenderContracts;
        _root = render.CreateRootEntity("WormholeTunnel", WorldTransform.Identity);
        _mesh = FieldMesh.Tunnel(material.Definition);
        _model = render.CreateRuntimeModel(_mesh, RenderRuntimeDataType.Unknown);
        _box = render.CreateModelEntity("WormholeTunnel", _model, RelativeTransform.Identity, _root, Flags);
    }

    public bool Shown => _shown;

    /// <summary>Left out of the picture for now (<see cref="Client.Benchmark"/>), though everything else goes on as if it were there.</summary>
    public bool Paused
    {
        set
        {
            if (value == _paused)
                return;
            _paused = value;
            if (_shown)
                _box.SetRenderFlagsState(RenderFlags.Visible, !value);
        }
    }

    /// <param name="at">What the box stands on: an end of the tunnel, or a spot by the ship.</param>
    /// <param name="axis">The way of travel.</param>
    /// <param name="size">From <see cref="TunnelRoute.PackSize"/>.</param>
    /// <param name="state">From <see cref="TunnelRoute.Pack"/> or <see cref="TunnelRoute.PackRipple"/>.</param>
    public void Show(Vector3D at, Vector3D axis, float size, uint state)
    {
        var place = new WorldTransform(at, Facing(axis));
        _root.UpdateTransform(in place);
        _box.SetEntityCustomData<SafeZoneMeshData>(new SafeZoneMeshData(size, new ColorSRGB { PackedValue = WormholeShaders.Available ? state : 0xFF7A3A12u }));
        if (!_shown)
            _box.SetRenderFlagsState(RenderFlags.Visible, !_paused);
        _shown = true;
    }

    public void Hide()
    {
        if (_shown)
            _box.SetRenderFlagsState(RenderFlags.Visible, false);
        _shown = false;
    }

    /// <summary>The same roll about the axis as a mouth's (MouthView), so what the one shows runs on into the other.</summary>
    public static Quaternion Facing(Vector3D axis)
    {
        Vector3 forward = Vector3.Normalize((Vector3)axis);
        return Quaternion.CreateFromForwardUp(forward, MathF.Abs(forward.Y) < 0.9f ? Vector3.Up : Vector3.Right);
    }

    public void Dispose()
    {
        _box.Dispose();
        _root.Dispose();
        _model.Dispose();
        (_mesh as IDisposable)?.Dispose();
    }
}
