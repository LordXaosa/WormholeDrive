namespace WormholeDrive.Rules;

/// <summary>A ship has one wormhole drive that works, however many are built into it.</summary>
public static class OneDrive
{
    /// <param name="Busy">It has a wormhole open or on the way, or its core is hot or recharging: whatever else there is has to wait.</param>
    /// <param name="Stored">Its charge.</param>
    public readonly record struct Candidate(string Id, bool Working, bool Busy, double Stored);

    /// <summary>The one that counts: a busy one first, then the one that has charged the most, so no second one ever starts to.</summary>
    public static string? Active(IReadOnlyCollection<Candidate> drives) =>
        drives.Where(d => d.Working || d.Busy).OrderByDescending(d => d.Busy).ThenByDescending(d => d.Stored).ThenBy(d => d.Id, StringComparer.Ordinal).Select(d => d.Id).FirstOrDefault();
}
