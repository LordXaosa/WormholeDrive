namespace WormholeDrive.Rules;

/// <summary>
/// What a gate between two stations players have built is let off, by the server's rules: a share of its power and coolant at any time, and
/// more while nobody uses it. The gates a server stands between its own stations aren't held by any drive, and never pay anything.
/// </summary>
public sealed class GateThrift(WormholeConfig rules)
{
    private static double Left(double percentOff) => 1 - Math.Clamp(percentOff, 0, 100) / 100;

    /// <summary>The share of the full power that opening and holding it takes.</summary>
    public double Power => Left(rules.GatePowerReduction);
    public double Coolant => Left(rules.GateCoolantReduction);

    /// <summary>Whether nobody has been in it, or on the way in or out, for long enough.</summary>
    /// <param name="quietSeconds">How long nobody has.</param>
    public bool Idle(double quietSeconds) => rules.GateIdleSaving && quietSeconds >= rules.GateIdleSeconds;

    /// <summary>What is left of its power, and of the heat that comes with it, while it stands idle.</summary>
    public double Resting(bool idle) => idle ? Left(rules.GateIdleReduction) : 1;
}
