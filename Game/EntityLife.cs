using Keen.VRage.DCS.Builders;
using Keen.VRage.DCS.Components;

namespace WormholeDrive.Game;

/// <summary>Whether an entity we hold on to still exists: ships get ground down, merged and unloaded while we wait.</summary>
internal static class EntityLife
{
    public static bool Gone(this Entity? entity)
    {
        try
        {
            if (entity == null || EntityAllocator.IsStub(entity))
                return true;
            var scene = entity.Data.Scene;
            return scene == null || !scene.IsEntityAlive(entity.DEntity);
        }
        catch (Exception)
        {
            return true;
        }
    }
}
