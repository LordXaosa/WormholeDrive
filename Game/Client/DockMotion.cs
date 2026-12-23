using System.Reflection;
using Keen.VRage.Core;
using Keen.VRage.DCS.Accessors;
using Keen.VRage.DCS.Components;
using Keen.VRage.Physics;

namespace WormholeDrive.Game.Client;

// Client only. A world-space SetBodyInfo can translate the entire shared
// group. Use Havok's body-to-motion offset setter with an aligned HkQTransform
// as in MotionSharedBodyPartProvider.UpdatePartTransform.
internal static class DockMotion
{
    private unsafe delegate TBody* GetBody<TWorld, TId, TBody>(ref TWorld world, TId id) where TBody : unmanaged;
    private delegate RelativeTransform GetLocal<TBody>(ref TBody body);
    private delegate void Pack<TQ>(ref TQ pose, RelativeTransform local);
    private unsafe delegate void SetLocal<TWorld, TId, TQ, TMode>(TWorld* world, TId body, TQ* offset, TMode activation)
        where TWorld : unmanaged where TQ : unmanaged;
    private unsafe delegate TMotion GetMotion<TWorld, TId, TMotion>(TWorld* world, TId id)
        where TWorld : unmanaged;
    private static readonly Lazy<Action<IPhysics, Entity[], WorldTransform[], WorldTransform[]>> Writer = new(Bind);

    internal static void Apply(IPhysics physics, Entity[] members, WorldTransform[] before, WorldTransform[] goals)
    {
        if (members.Length != before.Length || members.Distinct().Count() != members.Length)
            throw new InvalidOperationException("Incomplete or duplicate client bodies");
        Writer.Value(physics, members, before, goals);
    }

    private static Action<IPhysics, Entity[], WorldTransform[], WorldTransform[]> Bind()
    {
        Type Havok(string name) => typeof(IPhysics).Assembly.GetType("Keen.VRage.Physics.Havok." + name, true)!;
        var factory = typeof(DockMotion).GetMethod(nameof(Create), BindingFlags.NonPublic | BindingFlags.Static)!;
        return (Action<IPhysics, Entity[], WorldTransform[], WorldTransform[]>)factory.MakeGenericMethod(
            Havok("BodyProxy"), Havok("Core.HknpWorld"), Havok("Core.HknpBodyId"), Havok("Core.HknpMotionId"),
            Havok("Core.HknpBody"), Havok("Core.HkQTransform"), Havok("Core.HknpWorldWriter+ActivationMode"))
            .Invoke(null, [Havok("HavokSessionComponent"), Havok("HkWorld")])!;
    }

    private static unsafe Action<IPhysics, Entity[], WorldTransform[], WorldTransform[]> Create<TProxy, TWorld, TId, TMotion, TBody, TQ, TMode>(
        Type session, Type hkWorld)
        where TProxy : unmanaged where TWorld : unmanaged where TId : unmanaged where TMotion : unmanaged
        where TBody : unmanaged where TQ : unmanaged where TMode : unmanaged, Enum
    {
        Type ptr = typeof(TWorld).MakePointerType();
        var world = typeof(TProxy).GetField("World")!;
        if (world.FieldType != ptr) throw new MissingFieldException("BodyProxy.World");
        var idOf = typeof(TId).GetMethod("op_Implicit", [typeof(DEntity)])!.CreateDelegate<Func<DEntity, TId>>();
        var shared = session.GetMethod("AreBodiesSharingMotion", [typeof(DEntity), typeof(DEntity)])!;
        var getMotion = hkWorld.GetMethod("GetBodyMotionId", [ptr, typeof(TId)])!
            .CreateDelegate<GetMotion<TWorld, TId, TMotion>>();
        var invalid = (TMotion)typeof(TMotion).GetField("Invalid")!.GetValue(null)!;
        var bodyOf = typeof(TWorld).GetMethod("getBody", [typeof(TId)])!.CreateDelegate<GetBody<TWorld, TId, TBody>>();
        var localOf = typeof(TBody).GetMethod("GetMotionToWorldTransform", Type.EmptyTypes)!.CreateDelegate<GetLocal<TBody>>();
        var pack = typeof(TQ).GetMethod("Set", [typeof(RelativeTransform)])!.CreateDelegate<Pack<TQ>>();
        var activate = Enum.Parse<TMode>("ACTIVATE");
        var setLocal = hkWorld.GetMethod("SetBodyToMotionTransform",
            [ptr, typeof(TId), typeof(TQ).MakePointerType(), typeof(TMode)])!.CreateDelegate<SetLocal<TWorld, TId, TQ, TMode>>();

        return (physics, bodies, before, goals) =>
        {
            var share = shared.CreateDelegate<Func<DEntity, DEntity, bool>>(physics);
            TWorld* World(Entity body)
            {
                if (!body.Data.TryGet<TProxy>(out var proxy))
                    throw new InvalidOperationException("Missing body proxy");
                var current = (TWorld*)Pointer.Unbox(world.GetValue(proxy)!);
                if (current == null) throw new InvalidOperationException("Missing Havok world");
                return current;
            }

            // The client can move bodies between clusters during streaming.
            // Check both the managed group and the native world/motion identity.
            WorldTransform Read(int i)
            {
                var body = bodies[i];
                if (DockHavok.Read(physics, body, out var pose) is { } error)
                    throw new InvalidOperationException($"Havok grid {i}: {error}");
                var current = World(body);
                if (current != World(bodies[0]) || !share(bodies[0].DEntity, body.DEntity))
                    throw new InvalidOperationException($"No common Havok group at grid {i}");
                var motion = getMotion(current, idOf(body.DEntity));
                if (motion.Equals(default(TMotion)) || motion.Equals(invalid) ||
                    !motion.Equals(getMotion(current, idOf(bodies[0].DEntity))))
                    throw new InvalidOperationException($"Static, invalid or different Havok motion at grid {i}");
                return pose;
            }

            RelativeTransform Offset(int i)
            {
                Read(i);
                var body = bodyOf(ref *World(bodies[i]), idOf(bodies[i].DEntity));
                if (body == null) throw new InvalidOperationException($"Havok missing body at grid {i}");
                return localOf(ref *body);
            }

            var original = new RelativeTransform[bodies.Length];
            for (int i = 0; i < bodies.Length; ++i) original[i] = Offset(i);
            var offsets = DockPlacement.MotionOffsets(before, goals, original);

            void Write(int i, WorldTransform target)
            {
                Read(i);
                // On rollback restore the precise original local pose, never
                // recompute it from a group that may have shifted.
                var offset = target.Equals(before[i]) ? original[i] : offsets[i];
                byte* buffer = stackalloc byte[sizeof(TQ) + 15];
                TQ* packed = (TQ*)(((nuint)buffer + 15) & ~(nuint)15);
                *packed = default;
                pack(ref *packed, offset);
                setLocal(World(bodies[i]), idOf(bodies[i].DEntity), packed, activate);
                var actual = Offset(i);
                var delta = (actual.Position - offset.Position).Length();
                if (!WormholeDrive.Rules.Docking.Aligned(delta, actual.Orientation, offset.Orientation))
                    throw new InvalidOperationException($"Local offset mismatch at grid {i}, delta={delta:F4}m");
            }

            DockPlacement.Commit(before, goals, Read, Write);
        };
    }
}
