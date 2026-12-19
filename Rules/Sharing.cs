namespace WormholeDrive.Rules;

/// <summary>Who flies in the same tunnel when they take the same wormhole. Anyone may take it, and all come out at the same exit.</summary>
public static class Sharing
{
    public const string Everyone = "everyone", Faction = "faction", Private = "private";

    public static string Known(string? wanted) => wanted?.Trim().ToLowerInvariant() is Faction or Private ? wanted.Trim().ToLowerInvariant() : Everyone;

    /// <param name="allied">Whether the two ships belong to one player or to one faction.</param>
    public static bool Together(string rule, bool allied) => Known(rule) switch { Private => false, Faction => allied, _ => true };
}
