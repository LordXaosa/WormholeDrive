using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace WormholeDrive.Rules;

/// <summary>Writes a settings file people are to edit: in groups, every setting with what it does in a comment above it, and a blank line between them.</summary>
public static class CommentedJson
{
    private const int Width = 110;

    /// <param name="intro">What the file is, at its top.</param>
    /// <param name="format">How the values are written.</param>
    public static string Write<T>(T settings, IReadOnlyList<SettingGroup> groups, string intro, JsonSerializerOptions format)
    {
        JsonObject all = JsonSerializer.SerializeToNode(settings, format)!.AsObject();
        var text = new StringBuilder();
        foreach (string line in intro.Split('\n'))
            text.Append("// ").Append(line.TrimEnd()).Append('\n');
        text.Append("{\n");
        var left = all.Select(p => p.Key).ToHashSet();
        foreach (SettingGroup group in groups)
        {
            text.Append($"  // ===== {group.Title} =====\n");
            Comment(text, group.About);
            text.Append('\n');
            foreach (SettingNote note in group.Notes)
                if (left.Remove(note.Name))
                {
                    Comment(text, note.Text);
                    Setting(text, note.Name, all[note.Name], format);
                }
        }
        // (Whatever has no note yet is written all the same: nothing may get lost.)
        foreach (string name in all.Select(p => p.Key).Where(left.Contains))
            Setting(text, name, all[name], format);
        int comma = text.ToString().LastIndexOf(',');
        text.Remove(comma, text.Length - comma).Append("\n}\n");
        return text.ToString();
    }

    private static void Setting(StringBuilder text, string name, JsonNode? value, JsonSerializerOptions format)
    {
        string written = value?.ToJsonString(format) ?? "null";
        if (value is JsonArray)
            written = string.Join(" ", written.Split((char[])['\r', '\n', ' '], StringSplitOptions.RemoveEmptyEntries)); // (a colour on one line)
        text.Append($"  \"{name}\": {written.Replace("\r", "").Replace("\n", "\n  ")},\n\n");
    }

    private static void Comment(StringBuilder text, string words)
    {
        var line = new StringBuilder();
        foreach (string word in words.Split(' '))
        {
            if (line.Length > 0 && line.Length + 1 + word.Length > Width)
            {
                text.Append("  // ").Append(line).Append('\n');
                line.Clear();
            }
            line.Append(line.Length > 0 ? " " : "").Append(word);
        }
        text.Append("  // ").Append(line).Append('\n');
    }
}
