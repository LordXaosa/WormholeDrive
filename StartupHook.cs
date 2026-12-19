/// <summary>
/// The way onto a dedicated server from its start command. SE2 Online's runner takes one plugin only and refuses options it
/// doesn't know, so the server is started with DOTNET_STARTUP_HOOKS=/path/to/WormholeDrive.dll in front: .NET then runs this
/// before anything else, and it adds this DLL to the game's second plugin list (DEV_PLUGINS, see PluginHost.LoadDevPlugins).
///
/// .NET wants exactly this name, outside any namespace. Nothing of the game is loaded yet: use only .NET itself here.
/// </summary>
internal static class StartupHook
{
    private const string PluginList = "DEV_PLUGINS";

    public static void Initialize()
    {
        string ours = typeof(StartupHook).Assembly.Location;
        string listed = AppContext.GetData(PluginList) as string ?? "";
        // The server's runtimeconfig.json may name it already.
        if (!listed.Split(';').Any(p => Path.GetFileName(p).Equals(Path.GetFileName(ours), StringComparison.OrdinalIgnoreCase)))
            AppContext.SetData(PluginList, listed.Length == 0 ? ours : listed + ";" + ours);
    }
}
