using System.Text.Json;
using System.Text.Json.Nodes;

namespace WormholeDrive.Rules;

/// <summary>Reads a settings file a person has edited: one value that makes no sense costs that setting only, not the whole file.</summary>
public static class LenientJson
{
    /// <param name="wrong">What was left out, in words for whoever wrote it.</param>
    /// <exception cref="JsonException">It isn't JSON at all: the message says where.</exception>
    public static T Read<T>(string json, JsonSerializerOptions format, out IReadOnlyList<string> wrong) where T : class, new()
    {
        var left = new List<string>();
        wrong = left;
        var reading = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        JsonNode? all = JsonNode.Parse(json, documentOptions: reading);
        if (all is not JsonObject settings)
            throw new JsonException("It has to be one object: { \"Setting\": value, ... }");
        while (true)
        {
            try
            {
                return settings.Deserialize<T>(format) ?? new T();
            }
            catch (JsonException ex) when (Culprit(settings, ex.Path) is { } name)
            {
                string value = settings[name]?.ToJsonString() ?? "null";
                left.Add($"\"{name}\": {(value.Length > 60 ? value[..60] + "..." : value)} is not what that setting takes, so it is at its default");
                settings.Remove(name);
            }
        }
    }

    /// <summary>The setting an error is about: the first name in its path ($.ShipMaxKm, $.Recipes.Large.Needed).</summary>
    private static string? Culprit(JsonObject settings, string? path)
    {
        if (path == null || !path.StartsWith('$'))
            return null;
        return settings.Select(p => p.Key).Where(k => path.StartsWith("$." + k, StringComparison.Ordinal) || path.StartsWith($"$['{k}']", StringComparison.Ordinal)).MaxBy(k => k.Length);
    }

    /// <summary>In words for a person: where the file stops making sense.</summary>
    public static string Where(JsonException ex) => ex.LineNumber is { } line ? $"line {line + 1}, place {ex.BytePositionInLine + 1}: {Bare(ex.Message)}" : Bare(ex.Message);

    private static string Bare(string message) => message.IndexOf(" LineNumber:", StringComparison.Ordinal) is > 0 and var cut ? message[..cut] : message;
}
