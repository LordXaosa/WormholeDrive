using Keen.Game2.Simulation.WorldObjects.CubeBlocks;
using Keen.Game2.Simulation.WorldObjects.CubeGrids;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Render;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Render.Contracts;
using Keen.VRage.Render.Data;
using Keen.VRage.Render.EngineComponents;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Effects;

/// <summary>
/// Faint streamers off the four furthest blocks at the back of the player's ship while it rides, blue (embers in the dark
/// passage): a breath of haze each that flutters, and a swarm of thousands of tiny points of light running back along it in
/// threads, a pixel or two each at any distance (the shader's streamer surface). Only to look at, and only in this game:
/// nothing is sent.
/// </summary>
internal sealed class Streamers : IDisposable
{
    private const RenderFlags Flags = RenderFlags.SkipCulling | RenderFlags.SkipFarPlaneCulling;
    private const int Count = 4;
    private const double FadeIn = 2.5, FadeOut = 0.6;   // seconds

    private readonly FieldMaterial _material;
    private readonly IRuntimeMeshData _mesh;
    private readonly RuntimeModel _model;
    private readonly (RootEntity Root, ModelEntity Model)[] _streams;
    private readonly float _brightness;
    private double _shown, _at = double.NaN;
    private bool _visible;

    /// <summary>Whether they are the dark passage's: embers, not blue.</summary>
    public bool Dark { get; }

    public Streamers(EffectSettings settings, bool dark)
    {
        _brightness = float.IsFinite(settings.Streamers) ? Math.Clamp(settings.Streamers, 0f, 3f) : 1f;
        (Dark, _material) = (dark, FieldMaterial.Streamer(settings, dark));
        RenderContracts render = RenderEngineComponent.Instance.RenderContracts;
        _mesh = FieldMesh.Bolt(_material.Definition);   // (the shader draws on its first card only)
        _model = render.CreateRuntimeModel(_mesh, RenderRuntimeDataType.Unknown);
        _streams = Enumerable.Range(0, Count).Select(_ =>
        {
            RootEntity root = render.CreateRootEntity("WormholeStreamer", WorldTransform.Identity);
            return (root, render.CreateModelEntity("WormholeStreamer", _model, RelativeTransform.Identity, root, Flags));
        }).ToArray();
        foreach (var s in _streams)
            s.Model.SetRenderFlagsState(RenderFlags.Visible, false);
    }

    /// <param name="ship">The player's ship; null when there is none to stream from.</param>
    /// <param name="way">The way of travel.</param>
    /// <param name="wanted">How strongly they should show now, 0 to 1: deep in the tunnel 1, out of it 0.</param>
    /// <param name="paused">Left out of this frame, but not gone.</param>
    public void Tick(double now, Entity? ship, Vector3D way, Vector3D eye, double wanted, bool paused = false)
    {
        double seconds = double.IsNaN(_at) ? 0 : Math.Clamp(now - _at, 0, 0.25);
        _at = now;
        WorldTransform at = WorldTransform.Identity;
        if (ship == null || ship.Gone() || !ship.Data.TryGet<WorldTransform>(out at))
            ship = null;
        Vector3D ahead = Vector3D.Normalize(way);
        if (ship != null)
            Hang(now, ship, Vector3D.Transform(ahead, Quaternion.Inverse(at.Orientation)));
        wanted = ship == null || _points.Count == 0 || _brightness <= 0 ? 0 : Math.Clamp(wanted, 0, 1);
        _shown = wanted > _shown ? Math.Min(wanted, _shown + seconds / FadeIn) : Math.Max(wanted, _shown - seconds / FadeOut);
        bool show = _shown > 0.002 && ship != null && _points.Count > 0 && !paused;
        if (show)
        {
            uint fade = (uint)Math.Clamp(Math.Round(_shown * _brightness / 3 * 255), 0, 255);
            for (int i = 0; i < Count; i++)
            {
                Vector3D from = at.Position + Vector3D.Transform(_points[i % _points.Count], at.Orientation);
                // Flat to the one looking: the ribbon turns about its length to face the eye.
                Vector3D toEye = eye - from, flat = toEye - ahead * Vector3D.Dot(toEye, ahead);
                Vector3D up = flat.LengthSquared() > 1e-6 ? Vector3D.Normalize(flat) : Perpendicular(ahead);
                var place = new WorldTransform(from, Quaternion.CreateFromForwardUp((Vector3)(-ahead), (Vector3)up));
                _streams[i].Root.UpdateTransform(in place);
                _streams[i].Model.SetEntityCustomData<SafeZoneMeshData>(new SafeZoneMeshData(_length, new ColorSRGB { PackedValue = fade | (uint)(i * 61 + 17) << 8 }));
            }
        }
        if (show == _visible)
            return;
        _visible = show;
        for (int i = 0; i < Count; i++)
            _streams[i].Model.SetRenderFlagsState(RenderFlags.Visible, show && i < _points.Count);
    }

    /// <summary>
    /// Chooses the blocks they hang on, once for each ship, and again only when one of them is gone. (Chosen anew every frame
    /// they changed places as the ship leant, and the streamers jumped from corner to corner.)
    /// </summary>
    private void Hang(double now, Entity ship, Vector3D ahead)
    {
        if (ship == _ship && now < _lookAgain)
            return;
        bool same = ship == _ship;
        _wait = same ? _wait : 1;
        _lookAgain = now + _wait;
        if (ship.TryGet<CubeGridComponent>() is not { } grid)
        {
            (_ship, _points) = (ship, []);
            return;
        }
        if (ship == _ship && _points.Count > 0 && _blocks.All(b => grid.GetBlock(b) != null))
            return;
        // Looked over from bow to stern only when a block one hung on is gone, and less and less often: in the dark passage they go all the time.
        if (same)
            _lookAgain = now + (_wait = Math.Min(16, 2 * _wait));
        var boxes = new List<BoundingBox>();
        var cells = new List<Vector3I>();
        grid.VisitAllBlocksWithComponent<CubeBlockComponent>(block =>
        {
            boxes.Add(CubeGridCoords.GridToLocal(block.AABB));
            cells.Add(block.AABB.Min);
        }, includeSubgrids: false);
        var picked = TrailPoints.Pick(boxes, ahead);
        _ship = ship;
        _points = picked.Select(p => p.At).ToList();
        _blocks = picked.Select(p => cells[p.Block]).ToList();
        double length = boxes.Count == 0 ? 0 : boxes.Max(b => Vector3D.Dot((Vector3D)(b.Min + b.Max) / 2, ahead)) - boxes.Min(b => Vector3D.Dot((Vector3D)(b.Min + b.Max) / 2, ahead));
        _length = (float)Math.Clamp(0.9 * length, 12, 150);
    }

    private Entity? _ship;
    private IReadOnlyList<Vector3D> _points = [];
    private IReadOnlyList<Vector3I> _blocks = [];
    private double _lookAgain = double.NegativeInfinity, _wait = 1;
    private float _length = 12;

    private static Vector3D Perpendicular(Vector3D v) => Vector3D.Normalize(Vector3D.Cross(v, Math.Abs(v.Y) < 0.9 ? new Vector3D(0, 1, 0) : new Vector3D(1, 0, 0)));

    public void Dispose()
    {
        foreach (var s in _streams)
        {
            s.Model.Dispose();
            s.Root.Dispose();
        }
        _model.Dispose();
        (_mesh as IDisposable)?.Dispose();
        _material.Dispose();
    }
}
