namespace WormholeDrive.Rules;

/// <summary>
/// How much of a mouth's mask is drawn. The mask (WormholePixel.hlsl, PASS_UNLIT) keeps what stands behind an opening out of the
/// picture, but the game lays a haze over everything that has a depth, the mask too, thicker the further off it is: so it is
/// drawn only while something solid really stands behind the opening. It comes and goes over a few tenths of a second, a quarter
/// of the pixels at a time, so that the haze never pops in or out from one frame to the next.
/// </summary>
public sealed class MaskFade
{
    /// <summary>How long it takes to come or go wholly.</summary>
    public const double Seconds = 0.3;

    private double _share; // of the pixels, 0..1

    /// <summary>Moves it on by a frame.</summary>
    /// <param name="wanted">Whether something solid stands behind the opening now.</param>
    /// <param name="seconds">Since the last frame.</param>
    public void Step(bool wanted, double seconds)
    {
        double step = double.IsFinite(seconds) ? Math.Clamp(seconds, 0, 0.5) / Seconds : 0;
        _share = Math.Clamp(_share + (wanted ? step : -step), 0, 1);
    }

    /// <summary>At once, as it is wanted: where nothing has been drawn yet to fade from.</summary>
    public void Set(bool wanted) => _share = wanted ? 1 : 0;

    /// <summary>Whether any of it is drawn.</summary>
    public bool On => _share > 0;

    /// <summary>How much of it, in quarters less one: 0 is a quarter of the pixels, 3 all of them (<see cref="MouthBits.Pack"/>).</summary>
    public int Level => Math.Clamp((int)Math.Ceiling(_share * 4 - 1e-9) - 1, 0, 3);

    /// <summary>The share of the pixels, 0..1.</summary>
    public double Share => _share;
}
