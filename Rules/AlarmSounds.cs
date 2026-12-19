namespace WormholeDrive.Rules;

/// <summary>One alarm a drive can sound: a file of ours (Sounds), or one of those the game's own sound block has.</summary>
public sealed record AlarmSound(string Name, string Source)
{
    public bool FromGame => Source.StartsWith("event:", StringComparison.Ordinal);
}

/// <summary>The alarms to choose from in a drive's panel.</summary>
public static class AlarmSounds
{
    public static readonly IReadOnlyList<AlarmSound> All =
    [
        new("Klaxon", "alarm"),
        new("Siren", "alarm_siren"),
        new("Red alert", "alarm_red"),
        new("Fast beeps", "alarm_beeps"),
        new("Buzzer", "alarm_buzzer"),
        new("Evacuation", "alarm_evacuation"),
        new("Core warning", "alarm_core"),
        new("Sound block: alert 1", "event:/UI/SoundBlock/SoundBlockAlert_0505_3"),
        new("Sound block: alert 2", "event:/UI/SoundBlock/SoundBlockAlert_0505_4"),
        new("Sound block: alert 3", "event:/UI/SoundBlock/SoundBlockAlert_0505_6"),
        new("Sound block: alert 4", "event:/UI/SoundBlock/SoundBlockAlert_0505_7"),
        new("Sound block: alert 5", "event:/UI/SoundBlock/SoundBlockAlert_0505_8"),
        new("Sound block: warning", "event:/UI/SoundBlock/Warning"),
    ];

    /// <summary>The one of that name, or the first if there is none.</summary>
    public static AlarmSound Find(string? name) => All.FirstOrDefault(a => a.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) ?? All[0];
}
