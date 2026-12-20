namespace WormholeDrive.Rules;

/// <summary>Settings that belong together.</summary>
public sealed record SettingGroup(string Title, string About, IReadOnlyList<SettingNote> Notes);
