namespace WormholeDrive.Rules;

/// <summary>Enough with some to spare; only just, or only with the backup; not enough.</summary>
public enum NeedLevel { Fine, Tight, Short }

/// <summary>One line of what a drive needs and what it has, for the details beside its panel.</summary>
public readonly record struct Need(string Text, NeedLevel Level = NeedLevel.Fine)
{
    private const double Spare = 1.1;

    public static NeedLevel Of(double has, double needs) => needs <= 0 || has >= Spare * needs ? NeedLevel.Fine : has >= needs ? NeedLevel.Tight : NeedLevel.Short;

    public static string Energy(double kwh) => kwh >= 1000 ? $"{kwh / 1000:0.00} MWh" : $"{kwh:0} kWh";

    /// <param name="own">In the drive itself.</param>
    /// <param name="batteries">What the batteries may add.</param>
    public static Need Power(double needs, double own, double batteries)
    {
        double has = own + batteries;
        string there = batteries > 0.5 ? $"{Energy(own)} charged + {Energy(batteries)} in batteries" : $"{Energy(own)} charged";
        return new Need($"Power: {Energy(needs)} needed, {there}{(has < needs ? $". {Energy(needs - has)} MISSING" : "")}", Of(has, needs));
    }

    /// <summary>What a gate takes from its two stations together.</summary>
    public static Need PowerOfBoth(double needs, double here, double there) =>
        new($"Power: {Energy(needs)} to open, {Energy(here)} here + {Energy(there)} at the other station{(here + there < needs ? $". {Energy(needs - here - there)} MISSING" : "")}", Of(here + there, needs));

    /// <summary>How long a gate's coolant lasts with both stations', one taking over as the other runs out.</summary>
    public static Need LastingTogether(double hours) => new($"Both stations' coolant together keeps it for {Time(hours)}", Runway(hours));

    /// <summary>The lines about coolant: the one that is used first and, if there is one, its backup.</summary>
    /// <param name="wanted">What it would take of either one alone.</param>
    /// <param name="aboard">What there is of each.</param>
    public static IEnumerable<Need> Coolant(CoolantPlan plan, (double Ice, double Hydrogen) wanted, (double Ice, double Hydrogen) aboard, string purpose)
    {
        (double needs, double has) = plan.First == CoolantKind.Ice ? (wanted.Ice, aboard.Ice) : (wanted.Hydrogen, aboard.Hydrogen);
        if (plan.Backup is not { } backup)
        {
            yield return new Need($"{Amounts(plan.First, needs, has)} {purpose}{Missing(plan.First, needs - has)}", Of(has, needs));
            yield break;
        }
        (double others, double other) = backup == CoolantKind.Ice ? (wanted.Ice, aboard.Ice) : (wanted.Hydrogen, aboard.Hydrogen);
        // What the first one can't do is left to the backup.
        double left = needs <= 0 ? 0 : Math.Clamp(1 - has / needs, 0, 1) * others;
        bool alone = left <= 0, together = other >= left;
        yield return new Need($"{Amounts(plan.First, needs, has)} {purpose}{(alone ? "" : together ? ", the backup does the rest" : Missing(plan.First, needs - has))}", alone ? Of(has, needs) : together ? NeedLevel.Tight : NeedLevel.Short);
        yield return new Need(alone ? $"Backup: {Unit(backup, other)} of {Word(backup)} aboard" : $"Backup: {Unit(backup, left)} of {Word(backup)} needed, {Unit(backup, other)} aboard{(together ? "" : Missing(backup, left - other))}",
            alone ? NeedLevel.Fine : Of(other, left));
    }

    private static string Amounts(CoolantKind kind, double needs, double has) => $"{CoolantPlan.Name(kind)}: {Unit(kind, has)} aboard, {Unit(kind, needs)} needed";
    private static string Missing(CoolantKind kind, double by) => by > 0 ? $". {Unit(kind, Math.Ceiling(by))} MISSING" : "";
    private static string Word(CoolantKind kind) => CoolantPlan.Name(kind).ToLowerInvariant();
    private static string Unit(CoolantKind kind, double amount) => kind == CoolantKind.Ice ? $"{amount:N0} kg" : $"{amount:N0} L";

    /// <summary>For how many hours what there is lasts.</summary>
    /// <param name="perHour">What an hour takes of either one alone.</param>
    public static double Hours(CoolantPlan plan, (double Ice, double Hydrogen) perHour, (double Ice, double Hydrogen) aboard)
    {
        double Of(CoolantKind kind) => kind == CoolantKind.Ice ? aboard.Ice / Math.Max(1e-9, perHour.Ice) : aboard.Hydrogen / Math.Max(1e-9, perHour.Hydrogen);
        return Of(plan.First) + (plan.Backup is { } backup ? Of(backup) : 0);
    }

    private static string Time(double hours) => hours >= 48 ? $"{hours / 24:0} days" : hours >= 2 ? $"{hours:0.0} hours" : $"{hours * 60:0} minutes";
    private static NeedLevel Runway(double hours) => hours < 1 / 6.0 ? NeedLevel.Short : hours < 1 ? NeedLevel.Tight : NeedLevel.Fine;

    /// <summary>For a gate, which goes on and on: how much an hour, and how long what there is will last.</summary>
    /// <param name="perHour">What an hour takes of either one alone.</param>
    /// <param name="together">How long it lasts with the other station's; null if there is no other to take over.</param>
    public static Need Lasting(CoolantPlan plan, (double Ice, double Hydrogen) perHour, (double Ice, double Hydrogen) aboard, double? together = null)
    {
        double hours = Hours(plan, perHour, aboard);
        string rate = plan.First == CoolantKind.Ice ? $"{Unit(plan.First, perHour.Ice)} of ice" : $"{Unit(plan.First, perHour.Hydrogen)} of hydrogen";
        // (Short here is only a warning while the other station can take over.)
        NeedLevel level = Runway(hours);
        if (level == NeedLevel.Short && together is { } both && Runway(both) == NeedLevel.Fine)
            level = NeedLevel.Tight;
        return new Need($"Keeping it cool: {rate} an hour here. What is here lasts {Time(hours)}", level);
    }
}
