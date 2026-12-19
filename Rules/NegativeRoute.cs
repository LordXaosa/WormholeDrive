namespace WormholeDrive.Rules;

/// <summary>The kinds of place the back of a mouth can lead to.</summary>
public enum NegativePlace
{
    /// <summary>Out beside a random station gate (never the one gone in by).</summary>
    BesideGate,
    /// <summary>A random place in a random sector of the map.</summary>
    InSector,
    /// <summary>A random place within reach of where it was gone in.</summary>
    InSpace,
}

/// <summary>
/// Where the back of a mouth leads, as an order of places to try until one has room. A station gate's back goes beside another
/// station gate, else into a random sector, else out into space. A ship wormhole's back goes, by an even chance, beside a station
/// gate or out into space within its drive's reach; if the gate it rolled has no room or there is none, out into space.
/// </summary>
public static class NegativeRoute
{
    /// <param name="fromStationGate">Gone in by the back of a station gate (prebuilt or player-built).</param>
    /// <param name="roll">A random number in [0, 1): one roll for each party that goes in.</param>
    public static IReadOnlyList<NegativePlace> Order(bool fromStationGate, double roll) =>
        fromStationGate ? [NegativePlace.BesideGate, NegativePlace.InSector, NegativePlace.InSpace]
        : roll < 0.5 ? [NegativePlace.BesideGate, NegativePlace.InSpace]
        : [NegativePlace.InSpace];
}
