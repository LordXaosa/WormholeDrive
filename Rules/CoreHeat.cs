namespace WormholeDrive.Rules;

/// <summary>How hot a drive's core is, in degrees over normal, and what it is doing about it.</summary>
/// <param name="Degrees">0: cold, ready for the next wormhole.</param>
/// <param name="Climb">Degrees a second it climbs at while nothing cools it; 0 while something does.</param>
/// <param name="Tripped">It reached critical where nothing blows up: shut down until it has cooled off by itself.</param>
public readonly record struct HeatState(double Degrees, double Climb = 0, bool Tripped = false)
{
    public bool Hot => Degrees > 0;
    /// <summary>It is running away: the alarm sounds.</summary>
    public bool Overloading => Climb > 0 && !Tripped;
}

/// <summary>
/// A ship's drive heats up with the length of the wormhole it opens. Hydrogen or ice takes the heat away at a steady rate, and
/// is used up by it. Without either the core runs away: the hotter it was, the sooner it is critical, but never in less than
/// the rules' time.
/// </summary>
public sealed class CoreHeat(WormholeConfig rules)
{
    /// <summary>What opening a wormhole this long adds, in degrees. One alone never brings a cold core to critical.</summary>
    public double ToOpen(double kilometres) =>
        Math.Clamp(rules.HeatBase + rules.HeatPer1000Km * Math.Max(0, kilometres) / 1000, 0, 0.9 * rules.CriticalHeat);

    /// <summary>How long a core this hot has, left to itself, in seconds.</summary>
    public double Patience(double degrees) => rules.OverloadSeconds * (2 - Math.Clamp(degrees / rules.CriticalHeat, 0, 1));

    /// <summary>How many degrees there are to take away in this step.</summary>
    public double Wanted(HeatState now, double seconds) => now.Tripped ? 0 : Math.Min(now.Degrees, rules.CoolingPerSecond * seconds);

    /// <param name="taken">What the coolant at hand took away, up to <see cref="Wanted"/>.</param>
    /// <param name="critical">It has just reached critical.</param>
    public HeatState Step(HeatState now, double taken, double seconds, out bool critical)
    {
        critical = false;
        if (now.Degrees <= 0 || seconds <= 0)
            return now.Degrees <= 0 ? default : now;
        if (now.Tripped)
            return Cooler(now, rules.CoolingPerSecond / 4 * seconds);
        double wanted = Wanted(now, seconds), missing = wanted <= 0 ? 0 : Math.Clamp(1 - taken / wanted, 0, 1);
        if (missing < 0.02)
            return Cooler(now with { Climb = 0 }, taken);
        double climb = now.Climb > 0 ? now.Climb : (rules.CriticalHeat - now.Degrees) / Patience(now.Degrees);
        HeatState next = now with { Degrees = now.Degrees + climb * missing * seconds - taken, Climb = climb };
        if (next.Degrees <= 0)
            return default;
        if (next.Degrees < rules.CriticalHeat)
            return next;
        critical = true;
        return new HeatState(rules.CriticalHeat, 0, Tripped: true);
    }

    /// <summary>Seconds until it is critical; null while it isn't running away.</summary>
    public double? Left(HeatState now) => now.Overloading ? Math.Max(0, (rules.CriticalHeat - now.Degrees) / now.Climb) : null;

    private static HeatState Cooler(HeatState now, double by) => now.Degrees - by <= 0 ? default : now with { Degrees = now.Degrees - by };
}
