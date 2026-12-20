using System.Text.Json;

namespace WormholeDrive.Rules;

/// <summary>Whether a settings file is from before there was as much to set.</summary>
public static class NewSettings
{
    /// <summary>True when the file lacks any of the settings there are: it should be written again with them, and all that is in it as it is.</summary>
    public static bool MissingFrom(string json, IReadOnlyList<SettingGroup> all)
    {
        using JsonDocument text = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        if (text.RootElement.ValueKind != JsonValueKind.Object)
            return false;
        var there = text.RootElement.EnumerateObject().Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return all.SelectMany(g => g.Notes).Any(n => !there.Contains(n.Name));
    }
}
