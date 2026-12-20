using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Game.Effects;

/// <summary>
/// The tunnel's material for one ride, with the sky beyond its exit in it (Rules/FarSky.cs): made once that exit is known, again
/// only if the turn changes (crossed over to a ship bound elsewhere, or into the dark tunnel), and put away with the ride. If it
/// can't be made or used, the tunnel keeps the material it has, and its exit stays light until the ship is out, as before.
/// </summary>
internal sealed class FarSkyMaterial : IDisposable
{
    private readonly Func<bool, Quaternion, FieldMaterial?> _make;
    private FieldMaterial? _made;
    private (bool Dark, Quaternion Turn) _madeFor;
    private bool _failed;

    /// <param name="make">Makes the tunnel's material, plain or dark, with that turn in it; null if it can't.</param>
    public FarSkyMaterial(Func<bool, Quaternion, FieldMaterial?> make) => _make = make;

    /// <summary>Draws the tunnel with the material it should have now.</summary>
    /// <param name="otherwise">The ride's own material, for while nothing is known of the exit.</param>
    /// <param name="turn">How the sky beyond the exit stands to the tunnel; null while the exit isn't known.</param>
    public void Dress(TunnelView tunnel, FieldMaterial otherwise, bool dark, Quaternion? turn)
    {
        if (turn is not { } wanted || _failed)
        {
            tunnel.Use(otherwise);
            return;
        }
        if (_made != null && _madeFor.Dark == dark && Same(_madeFor.Turn, wanted))
        {
            tunnel.Use(_made);
            return;
        }
        FieldMaterial? made = _make(dark, wanted);
        if (made == null || !tunnel.Use(made))
        {
            _failed = true;
            made?.Dispose();
            tunnel.Use(otherwise);
            return;
        }
        // The old one only now: the tunnel was still drawn with it until a moment ago. (The new one is noted first: should putting the
        // old one away fail, that is said once, and nothing is made again next frame.)
        FieldMaterial? old = _made;
        (_made, _madeFor) = (made, (dark, wanted));
        old?.Dispose();
    }

    /// <summary>The settings changed and the tunnel was made again without it: the next is made with the new ones.</summary>
    public void Forget()
    {
        FieldMaterial? old = _made;
        (_made, _failed) = (null, false);
        old?.Dispose();
    }

    private static bool Same(Quaternion a, Quaternion b) => Math.Abs(Quaternion.Dot(a, b)) > 0.9999999f;

    public void Dispose() => Forget();
}
