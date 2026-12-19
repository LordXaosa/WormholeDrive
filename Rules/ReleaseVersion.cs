namespace WormholeDrive.Rules;

/// <summary>Reads a release tag ("v0.7.15", "0.7.15", "v1.0.0-beta2") and says whether it is newer than what is running.</summary>
public static class ReleaseVersion
{
    /// <summary>Major, minor and patch of a tag, or null if it isn't one.</summary>
    public static Version? Parse(string? tag)
    {
        if (string.IsNullOrWhiteSpace(tag))
            return null;
        string text = tag.Trim().TrimStart('v', 'V');
        int cut = text.IndexOfAny(['-', '+', ' ']);
        if (cut >= 0)
            text = text[..cut];
        return Version.TryParse(text, out Version? v) ? new Version(v.Major, v.Minor, Math.Max(0, v.Build)) : null;
    }

    /// <summary>Whether the tag names a later release than <paramref name="running"/> (its fourth number is ignored).</summary>
    public static bool IsNewer(string? latestTag, Version? running) =>
        Parse(latestTag) is { } latest && running != null && latest > new Version(running.Major, running.Minor, Math.Max(0, running.Build));
}
