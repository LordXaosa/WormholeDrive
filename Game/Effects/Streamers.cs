using Keen.VRage.Core;
using Keen.VRage.Core.Render;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Render.Contracts;
using Keen.VRage.Render.Data;
using Keen.VRage.Render.EngineComponents;

namespace WormholeDrive.Game.Effects;

/// <summary>
/// Faint streamers of the tunnel's wind off the four rearmost corners of the player's ship while it rides: a ribbon each that
/// flutters, with a few brighter puffs running down it and starting again (the shader's streamer surface). Only to look at,
/// and only in this game: nothing is sent.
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

    public Streamers(EffectSettings settings)
    {
        _brightness = float.IsFinite(settings.Streamers) ? Math.Clamp(settings.Streamers, 0f, 3f) : 1f;
        _material = FieldMaterial.Streamer(settings);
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

    /// <param name="ship">The player's ship and its box in its own directions; null when there is none to stream from.</param>
    /// <param name="way">The way of travel.</param>
    /// <param name="wanted">How strongly they should show now, 0 to 1: deep in the tunnel 1, out of it 0.</param>
    public void Tick(double now, (WorldTransform At, BoundingBox Box)? ship, Vector3D way, Vector3D eye, double wanted)
    {
        double seconds = double.IsNaN(_at) ? 0 : Math.Clamp(now - _at, 0, 0.25);
        _at = now;
        wanted = ship == null || _brightness <= 0 ? 0 : Math.Clamp(wanted, 0, 1);
        _shown = wanted > _shown ? Math.Min(wanted, _shown + seconds / FadeIn) : Math.Max(wanted, _shown - seconds / FadeOut);
        bool show = _shown > 0.002 && ship != null;
        if (show && ship is { } s)
        {
            Quaternion back = Quaternion.Inverse(s.At.Orientation);
            Vector3D ahead = Vector3D.Normalize(way), local = Vector3D.Transform(ahead, back);
            BoundingBox box = s.Box;
            Vector3D centre = (Vector3D)box.Center;
            // The four corners furthest back along the way of travel, drawn in a touch so they hang off the hull.
            var corners = new Vector3[8];
            box.GetCorners(corners);
            var rear = corners.Select(c => (Vector3D)c).OrderBy(c => Vector3D.Dot(c, local)).Take(Count).ToArray();
            double length = Vector3D.Dot((Vector3D)box.Max - (Vector3D)box.Min, new Vector3D(Math.Abs(local.X), Math.Abs(local.Y), Math.Abs(local.Z)));
            double streams = Math.Clamp(0.9 * length, 12, 150);
            uint fade = (uint)Math.Clamp(Math.Round(_shown * _brightness / 3 * 255), 0, 255);
            for (int i = 0; i < Count; i++)
            {
                Vector3D from = s.At.Position + Vector3D.Transform(centre + (rear[i] - centre) * 0.96, s.At.Orientation);
                // Flat to the one looking: the ribbon turns about its length to face the eye.
                Vector3D toEye = eye - from, flat = toEye - ahead * Vector3D.Dot(toEye, ahead);
                Vector3D up = flat.LengthSquared() > 1e-6 ? Vector3D.Normalize(flat) : Perpendicular(ahead);
                var place = new WorldTransform(from, Quaternion.CreateFromForwardUp((Vector3)(-ahead), (Vector3)up));
                _streams[i].Root.UpdateTransform(in place);
                _streams[i].Model.SetEntityCustomData<SafeZoneMeshData>(new SafeZoneMeshData((float)streams, new ColorSRGB { PackedValue = fade | (uint)(i * 61 + 17) << 8 }));
            }
        }
        if (show == _visible)
            return;
        _visible = show;
        foreach (var st in _streams)
            st.Model.SetRenderFlagsState(RenderFlags.Visible, show);
    }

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
