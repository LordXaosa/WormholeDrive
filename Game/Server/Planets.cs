using Keen.VRage.Core.Game.Systems;
using Keen.VRage.Voxels.Components;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Server;

/// <summary>Every planet in the world and how far its gravity reaches. Planets don't move, so this is read once a minute.</summary>
internal sealed class Planets(Session session)
{
    private List<PlanetReach> _known = [];
    private double _readAt = double.NegativeInfinity;

    public IReadOnlyList<PlanetReach> All(double now)
    {
        if (now - _readAt > 60 || _known.Count == 0 && now - _readAt > 5)
        {
            _readAt = now;
            _known = session.GetEntitiesOfType<VoxelPlanetComponent>()
                .Select(e => e.Get<VoxelPlanetComponent>())
                .Select(p => (Planet: p, Sphere: p.GetSphereOfInfluence(VoxelPlanetComponent.SphereOfInfluenceKind.Gravity)))
                .Select(p => new PlanetReach(p.Planet.Name, p.Sphere.Center, p.Sphere.Radius))
                .ToList();
        }
        return _known;
    }
}
