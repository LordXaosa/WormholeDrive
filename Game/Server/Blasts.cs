using Keen.Game2.Simulation.GameSystems.Explosions;
using Keen.Game2.Simulation.GameSystems.ProjectileSystems;
using Keen.VRage.Core.Game.Components;
using Keen.VRage.Core.Game.Systems;
using Keen.VRage.DCS.Definitions;
using Keen.VRage.Library.Definitions;
using Keen.VRage.Library.Mathematics;
using Keen.VRage.Library.Threading;
using Keen.VRage.Library.Utils;
using SE2Core;

namespace WormholeDrive.Game.Server;

/// <summary>Sets off the game's own warhead blasts, looks and all, with no warhead there.</summary>
internal sealed class Blasts(Session session)
{
    /// <summary>The explosion itself, and the block whose explosion it looks like.</summary>
    private static readonly (Guid Blast, Guid Look) SmallWarhead = (new("613fb81e-fe8d-40a7-9058-61c93c7cca4a"), new("84bbadcf-c97b-4a26-81b2-941d35e4dd3b")),
        LargeWarhead = (new("e17de747-821c-419d-913f-d396302c2a12"), new("369adcdc-cae9-4910-9deb-db895f7c550c"));

    private readonly Dictionary<Guid, (ExplosionDefinition? Blast, EntityCompositeDefinition? Look)> _found = new();

    public void Small(Vector3D at, double size = 1) => Off(SmallWarhead, at, size);
    public void Large(Vector3D at, double size = 1)
    {
        Great.Add(at);
        Off(LargeWarhead, at, size);
    }

    /// <summary>Where great ones went off since anyone looked: no wormhole stands that.</summary>
    public List<Vector3D> Great { get; } = new();

    private void Off((Guid Blast, Guid Look) which, Vector3D at, double size)
    {
        if (!_found.TryGetValue(which.Blast, out var found))
        {
            var all = Singleton<DefinitionManager>.Instance;
            ExplosionDefinition? blast = all.TryGetDefinition<ExplosionDefinition>(which.Blast, out ExplosionDefinition? one) ? one : null;
            EntityCompositeDefinition? look = all.TryGetDefinition<EntityCompositeDefinition>(which.Look, out EntityCompositeDefinition? seen) ? seen : null;
            _found[which.Blast] = found = (blast, look);
            if (blast == null)
                Log.Write("A warhead of the game isn't known by that name any more: its blast is left out.");
        }
        if (found.Blast == null)
            return;
        var hit = new ExplosionHit(found.Blast, at, damageScalar: (float)size, radiusScalar: (float)size);
        session.Get<IExplosions>().CreateExplosionAsync(hit, (Keen.VRage.Physics.Definitions.PhysicsMaterialDefinition)null!, applyDamage: true).SkipWait();
        if (found.Look != null)
            session.Get<IExplosionEffects>().CreateExplosionEffect(at, Vector3.Up, (float)(found.Blast.ExplosionRadius * size), found.Look, null, false);
    }
}
