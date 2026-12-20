namespace WormholeDrive.Rules;

/// <summary>
/// What a station gate takes is one gate's worth, and its two drives carry it together: half each, and where one can't, the other takes
/// over as much as that one leaves. It is too much only when the two together can't.
/// </summary>
public static class SharedLoad
{
    /// <summary>What each gives of <paramref name="need"/>, and what neither can.</summary>
    /// <param name="a">What one of them has to give; nothing while it doesn't work.</param>
    public static (double A, double B, double Missing) Draw(double need, double a, double b)
    {
        (need, a, b) = (Math.Max(0, need), Math.Max(0, a), Math.Max(0, b));
        double half = need / 2, fromA = Math.Min(half, a), fromB = Math.Min(half, b);
        fromA += Math.Min(a - fromA, need - fromA - fromB);
        fromB += Math.Min(b - fromB, need - fromA - fromB);
        return (fromA, fromB, Math.Max(0, need - fromA - fromB));
    }

    /// <summary>The share of one of them: half while both can, all of it while only this one can.</summary>
    public static double Share(bool can, bool otherCan) => !can ? 0 : otherCan ? 0.5 : 1;

    /// <summary>The same for the heat of a gate. Where neither has coolant, whoever's core still runs takes it all the same, and shuts the gate down when it gets too hot: a gate never stands without.</summary>
    /// <param name="cools">Its core runs and has coolant.</param>
    /// <param name="runs">Its core runs at all.</param>
    public static double ShareOfHeat(bool cools, bool runs, bool otherCools, bool otherRuns) => cools || otherCools ? Share(cools, otherCools) : Share(runs, otherRuns);

    /// <summary>How long the two last together, when each by itself would carry the whole gate for so long.</summary>
    public static double Hours(double alone, double otherAlone) => Math.Max(0, alone) + Math.Max(0, otherAlone);
}
