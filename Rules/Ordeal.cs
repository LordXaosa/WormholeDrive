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

    /// <summary>When each blast goes off, picked once for the trip (<see cref="Scatter"/>); null: spread evenly, each a little off its beat.</summary>
    public double[]? Times { get; init; }

    /// <summary>When a blast goes off. <paramref name="chance"/> 0 to 1, used only without <see cref="Times"/>.</summary>
    public double When(int blast, double chance)
    {
        if (Times is { Length: > 0 } times)
            return times[Math.Clamp(blast, 0, times.Length - 1)];
        double room = Math.Max(0.5, Seconds - Quiet - Last);
        return Quiet + room * Math.Clamp((blast + 0.1 + 0.8 * chance) / Blasts, 0, 1);
    }

    /// <summary>
    /// The same ordeal with its blasts placed at random over the trip, as lightning comes: in bursts and lulls, never on a beat
    /// (the gaps between them as random as the gaps between raindrops), and never two in the same moment.
    /// </summary>
    public Ordeal Scatter(Random chance)
    {
        double room = Math.Max(0.5, Seconds - Quiet - Last);
        var gaps = new double[Blasts + 1];
        for (int i = 0; i < gaps.Length; i++)
            gaps[i] = -Math.Log(1 - 0.999 * chance.NextDouble());
        double total = gaps.Sum(), at = 0;
        var times = new double[Blasts];
        for (int i = 0; i < Blasts; i++)
        {
            at += gaps[i] / total * room;
            times[i] = Quiet + at;
            if (i > 0)
                times[i] = Math.Max(times[i], times[i - 1] + MinGap);
        }
        return this with { Times = times };
    }

    /// <summary>The least time between two blasts, in seconds.</summary>
    private const double MinGap = 0.12;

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
