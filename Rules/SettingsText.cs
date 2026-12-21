using System.Text.Json;
using System.Text.Json.Nodes;

namespace WormholeDrive.Rules;

/// <summary>
/// Writing a settings file again without changing what the player put in it (the operator's rule: an update only adds the settings
/// that are new). The values are written as they were typed, not as the mod holds them in range (that is only for use); and what
/// the mod doesn't know (a misspelt name, a setting of a newer version) is carried over as it was, not dropped.
/// </summary>
public static class SettingsText
{
    private static readonly JsonDocumentOptions Lenient = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    /// <summary>
    /// <paramref name="written"/> (the file as the mod writes it) with every setting of <paramref name="original"/> it doesn't know put
    /// back in, as it was, under a note. The original as it is if it can't be read.
    /// </summary>
    public static string Keep(string original, string written, IEnumerable<string> known)
    {
        var names = known.ToHashSet(StringComparer.OrdinalIgnoreCase);
        List<(string Key, string Value)> others;
        try
        {
            // (A document, not a node: it takes a setting written twice, as reading the file does; the last one counts.)
            using JsonDocument before = JsonDocument.Parse(original, Lenient);
            if (before.RootElement.ValueKind != JsonValueKind.Object)
                return written;
            others = before.RootElement.EnumerateObject().Where(p => !names.Contains(p.Name)).GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
                .Select(g => (g.Key, g.Last().Value.GetRawText())).ToList();
        }
        catch (Exception)
        {
            return written; // (whatever is wrong with it, the file is written with the settings the mod knows)
        }
        int end = written.LastIndexOf('}');
        if (others.Count == 0 || end < 0)
            return written;
        var lines = new System.Text.StringBuilder();
        lines.Append(",\n\n  // Not a WormholeDrive setting (misspelt, or from another version): kept as it was.\n");
        lines.Append(string.Join(",\n", others.Select(p => $"  {JsonSerializer.Serialize(p.Key)}: {p.Value}")));
        lines.Append('\n');
        string head = written[..end].TrimEnd();
        return head + lines + written[end..];
    }

    /// <summary>The names of the settings a type has, as they are written.</summary>
    public static IEnumerable<string> Names<T>(T sample, JsonSerializerOptions format) =>
        (JsonSerializer.SerializeToNode(sample, format) as JsonObject)?.Select(p => p.Key) ?? [];

    /// <summary>
    /// The settings as the file had them (<paramref name="asWritten"/>), with only what was changed in the game since
    /// (<paramref name="changed"/> against <paramref name="inUse"/>) changed: a switch in the game rewrites none of the others.
    /// </summary>
    public static T Apply<T>(T asWritten, T inUse, T changed, JsonSerializerOptions format)
    {
        var file = (JsonObject)JsonSerializer.SerializeToNode(asWritten, format)!;
        var now = (JsonObject)JsonSerializer.SerializeToNode(inUse, format)!;
        var next = (JsonObject)JsonSerializer.SerializeToNode(changed, format)!;
        foreach ((string name, JsonNode? value) in next.ToList())
            if (!JsonNode.DeepEquals(value, now[name]))
                file[name] = value?.DeepClone();
        return file.Deserialize<T>(format)!;
    }
}
