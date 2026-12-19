using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>
/// What the dark passage does to a ship that goes into a wormhole from behind: how many blasts, how strong, and how much of it
/// may be gone by when. The bigger the ship the more and the stronger. Whatever its blocks can take, it comes out about as
/// damaged as the server's rules say: while it is ahead of that the blasts go off round it, not on it.
/// </summary>
/// <param name="Length">Of the ship, in metres.</param>
/// <param name="Seconds">How long it is in there.</param>
/// <param name="Share">How much of the ship is to be lost, 0 to 1.</param>
public readonly record struct Ordeal(double Length, double Seconds, double Share)
{
    /// <summary>Nothing happens in the first and the last moments.</summary>
    private const double Quiet = 2.5, Last = 2;

    public int Blasts => (int)Math.Clamp(Math.Round((5 + 0.4 * Length) * Math.Sqrt(Math.Max(1, Seconds) / 40)), 6, 90);
    /// <summary>Against a small warhead's: how far a blast reaches, and how hard it hits.</summary>
    public double Reach => Math.Clamp(Length / 90, 0.22, 1);
    public double Force => Math.Clamp(Length / 110, 0.15, 1);

    /// <summary>When a blast goes off: spread over the time, never evenly. <paramref name="chance"/> 0 to 1.</summary>
    public double When(int blast, double chance)
    {
        double room = Math.Max(0.5, Seconds - Quiet - Last);
        return Quiet + room * Math.Clamp((blast + 0.1 + 0.8 * chance) / Blasts, 0, 1);
    }

    /// <summary>How much of it may be gone by a moment.</summary>
    public double MayBeLost(double t)
    {
        double k = Math.Clamp((t - Quiet) / Math.Max(0.5, Seconds - Quiet - Last), 0, 1);
        return Share * (0.10 + 0.90 * k) * (t < Quiet ? 0 : 1);
    }

    /// <summary>
    /// Somewhere at random within so many kilometres, any spot as likely as any other, clear of every planet's gravity. Null if
    /// there seems to be none.
    /// </summary>
    public static Vector3D? Somewhere(Vector3D from, double withinKm, double clear, IReadOnlyCollection<PlanetReach> planets, Random chance)
    {
        for (int i = 0; i < 200; i++)
        {
            double z = 2 * chance.NextDouble() - 1, a = 2 * Math.PI * chance.NextDouble(), r = Math.Sqrt(1 - z * z);
            double far = Math.Max(0.05, Math.Cbrt(chance.NextDouble())) * withinKm * 1000;
            Vector3D spot = from + new Vector3D(r * Math.Cos(a), r * Math.Sin(a), z) * far;
            if (planets.All(p => (spot - p.Centre).Length() > p.GravityRadius + clear))
                return spot;
        }
        return null;
    }
}
