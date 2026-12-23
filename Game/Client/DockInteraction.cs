using System.Reflection;
using Keen.Game2.Client.GameSystems.Interaction;
using Keen.Game2.Client.GameSystems.PlayerControl;
using Keen.Game2.Simulation.GameSystems.EntityDetection;
using Keen.Game2.Simulation.WorldObjects.CubeGrids.Physicss;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Core.Game.Definitions;
using Keen.VRage.Core.Game.GameSystems.Queries;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Accessors;
using Keen.VRage.DCS.Components;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Library.Memory;
using Keen.VRage.Physics;
using Keen.VRage.Physics.Components;
using Keen.VRage.Physics.Queries;
using SE2Core;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Client;

// Retry only local character interaction misses. Never change the tool or camera ray.
internal sealed class DockInteraction(Session client, long trip, DockedGrids grids) : IDisposable
{
    private static DockInteraction? _owner;
    private readonly Entity[] _members = grids.Members.ToArray();
    private readonly HashSet<DEntity> _ids = grids.Members.Select(g => g.DEntity).ToHashSet();
    private readonly HashSet<DEntity> _queried = [];
    public bool HasOriginal => Docking.KeepAim(_ids, _members
        .Where(g => !g.Gone() && client.IsEntityInScene(g)).Select(g => g.DEntity));
    private static readonly FieldInfo? RayDefinition = typeof(RaycastEntityDetectorComponent).GetField(
        "_definition", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo? Definition = typeof(InteractorEntityComponent).GetField(
        "_definition", BindingFlags.Instance | BindingFlags.NonPublic);
    private InteractorEntityComponent? _use;
    private long _probe;
    private bool _warned;

    public void Watch(InteractorEntityComponent use)
    {
        if (_use == use) return;
        _use = use;
        _probe = 0;
        Volatile.Write(ref _owner, this);
    }

    public void Clear()
    {
        Interlocked.CompareExchange(ref _owner, null, this);
        _use = null;
    }

    public void Dispose() => Clear();

    public static void BeforeBatch(InteractorEntityComponent __instance, ref DetectionBatch __0)
    {
        var current = Volatile.Read(ref _owner);
        if (current == null || current._use != __instance || current._warned) return;
        try { current.Inspect(__instance, ref __0); }
        catch (Exception ex)
        {
            current._warned = true;
            Log.Write($"Trip {current.Id} dock aim stopped: {ex.GetBaseException().Message}");
        }
    }

    private long Id => trip;

    private void Inspect(InteractorEntityComponent use, ref DetectionBatch batch)
    {
        long now = Environment.TickCount64;
        if (now < _probe || client.IsUnloading ||
            use.Entity.Gone() || !client.IsEntityInScene(use.Entity)) return;
        var camera = client.Get<ClientPlayersSessionComponent>()?.LocalPlayerController?.CameraSystem;
        if (camera == null || camera.ObservedEntity != use.Entity || camera.RenderCameraEntity is not { } view ||
            view.Gone() || camera.ActiveCameraController == null) return;

        var eye = view.Data.GetWorldTransform();
        var ray = batch.DetectionOrigin;
        if (!DockPlacement.Valid(eye) || !DockPlacement.Valid(ray)) return;
        double height = Vector3D.Distance(ray.Position, use.Entity.Data.GetWorldTransform().Position);
        double delta = Vector3D.Distance(ray.Position, eye.Position);
        double dot = Vector3.Dot(ray.Orientation.GetForward(), eye.Orientation.GetForward());
        if (!Docking.RetryAim(camera.ActiveCameraState.FreeLookActive == true, batch.Dummies.Length != 0,
                height, delta, dot) ||
            use.Detector is not RaycastEntityDetectorComponent { Enabled: true } detector ||
            Definition?.GetValue(use) is not InteractorEntityComponentDefinition definition) return;

        // Misses are throttled. A highlighted target has to be renewed each frame.
        _probe = TryGridRay(use, detector, definition.DetectionArgs, ray, ref batch) ? now : now + 50;
    }

    // Use the same local query convention as HavokSessionComponent's static
    // collider path. Translation is double precision, orientation stays world-relative.
    private bool TryGridRay(InteractorEntityComponent use, RaycastEntityDetectorComponent detector,
        DetectionArgs args, WorldTransform ray, ref DetectionBatch batch)
    {


        if (RayDefinition?.GetValue(detector) is not RaycastEntityDetectorDefinition definition ||
            !(definition.MaxLength > 0) || !float.IsFinite(definition.MaxLength) ||
            !args.DetectDummies || args.DetectProjections || grids.Count > 16) return false;
        var physics = client.Get<IPhysics>();
        var filter = args.LayerFilter?.Filter ?? default;
        var direction = ray.Orientation.GetForward() * definition.MaxLength;
        var query = new RayCastArgs { Position = ray.Position, Direction = direction, EntityFilter = filter };
        Buffer<SweepQueryHit> merged = default;
        DetectionResult result = default;
        double closest = double.PositiveInfinity;
        _queried.Clear();
        try
        {
            foreach (var grid in _members)
            {
                if (grid.Gone() || !client.IsEntityInScene(grid) || !_ids.Contains(grid.DEntity) || !physics.HasBody(grid.DEntity) ||
                    !grid.Data.TryGet<EntityLayerData>(out var data) || !filter.Contains(data) ||
                    !physics.TryGetEntityLayer(grid.DEntity, out var layer) || layer.ToString() is not ("Grids" or "HeavyGrids") ||
                    grid.TryGet<GridPhysicsComponent>() is not IPhysicsColliderProvider provider ||
                    provider.Collider is not { } shape) continue;
                var pose = grid.Data.GetWorldTransform();
                if (!DockPlacement.Valid(pose)) continue;
                query.Position = ray.Position - pose.Position;
                if (shape.GetBoundingBox(pose.Orientation).Distance((Vector3)query.Position) > definition.MaxLength + .01f)
                    continue;
                using Buffer<ColliderSweepQueryHit> local = default;
                shape.CastRay(local, in query, pose.Orientation, CollisionPreset.Default);
                _queried.Add(grid.DEntity);
                foreach (var h in local.Data)
                {
                    if (!(h.Fraction is >= 0 and <= 1)) return false;
                    closest = Math.Min(closest, h.Fraction);
                    merged.Add(new SweepQueryHit
                    {
                        Body = grid.DEntity, Fraction = h.Fraction, Normal = h.Normal,
                        Position = pose.Position + h.Position, SubCollider = h.SubCollider,
                        ColliderUserData = h.ColliderUserData, MaterialId = h.MaterialId
                    });
                }
            }

            if (merged.Count == 0) return false;

            // Preserve other world obstacles, including loose ships and characters.
            // Ignore the pilot explicitly even if Havok returned a self-hit.
            query.Position = ray.Position;
            query.IgnoredEntities.Add(use.DEntity);
            using Buffer<SweepQueryHit> world = default;
            physics.CastRay(world, in query, CollisionPreset.Default);
            double blocker = double.PositiveInfinity;
            foreach (var h in world.Data)
            {
                if (h.Body == use.DEntity) continue;
                if (!(h.Fraction is >= 0 and <= 1)) return false;
                if (_queried.Contains(h.Body)) continue;
                blocker = Math.Min(blocker, h.Fraction);
                merged.Add(h);
            }
            if (!Docking.VisibleHit(closest, blocker)) return false;
            merged.Data.Sort(static (a, b) => a.Fraction.CompareTo(b.Fraction));
            var line = new RayD { Position = ray.Position, Direction = direction };
            args.IgnoredEntity = use.DEntity;
            args.Occlusion = true;
            args.DummyOcclusionEpsilon = definition.DummyOcclusionEpsilon;
            result.DetectionOrigin = ray;
            detector.ProcessHits(merged.Data, in line, ref result, in args);

            if (result.Dummies.Count == 0) return false;
            foreach (var target in result.Dummies.Data)
                if (target.Entity.Gone() || target.Entity.GetTopLevelParent() is not { } parent ||
                    !_members.Contains(parent) || !_queried.Contains(parent.DEntity)) return false;
            batch = new DetectionBatch(in result);
            return true;
        }
        finally
        {
            result.Dispose();
            merged.Dispose();
            query.Dispose();
        }
    }
}
