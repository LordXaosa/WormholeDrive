using WormholeDrive.Rules;

namespace WormholeDrive.Game.Effects;

/// <summary>The materials every mouth shares.</summary>
internal sealed class MouthMaterials : IDisposable
{
    private readonly Dictionary<(MouthKind, bool), (FieldMaterial Opening, FieldMaterial Cards, FieldMaterial Shroud)> _all = new();

    public static MouthMaterials Create(EffectSettings settings)
    {
        var made = new MouthMaterials();
        foreach ((MouthKind kind, bool dark) in new[] { (MouthKind.Entrance, false), (MouthKind.Exit, false), (MouthKind.Gate, false), (MouthKind.Exit, true) })
            made._all[(kind, dark)] = (FieldMaterial.Opening(settings, kind, dark), FieldMaterial.Cards(settings, kind, dark), FieldMaterial.Shroud(settings, kind, dark));
        return made;
    }

    /// <param name="dark">The way out of the dark passage.</param>
    public (FieldMaterial Opening, FieldMaterial Cards, FieldMaterial Shroud) For(MouthKind kind, bool dark) => _all.TryGetValue((kind, dark), out var m) ? m : _all[(kind, false)];

    public void Dispose()
    {
        foreach (var m in _all.Values)
        {
            m.Opening.Dispose();
            m.Cards.Dispose();
            m.Shroud.Dispose();
        }
        _all.Clear();
    }
}
