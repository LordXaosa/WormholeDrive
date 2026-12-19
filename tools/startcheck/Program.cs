// Offline check of the dedicated server's start command, no game started. Like SE2 Online's runner, this starts itself once
// more as the game's process; only the first start gets DOTNET_STARTUP_HOOKS. The game's own plugin loader must then load us.
//   DOTNET_STARTUP_HOOKS=<WormholeDrive.dll> startcheck <Game2 folder> <scratch folder>
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;

if (args[0] != "host")
{
    var start = new ProcessStartInfo(Environment.ProcessPath) { UseShellExecute = false };
    foreach (string a in args.Prepend("host")) start.ArgumentList.Add(a);
    using Process child = Process.Start(start);
    child.WaitForExit();
    return child.ExitCode;
}
string game = args[1];
Console.WriteLine("DEV_PLUGINS=" + (AppContext.GetData("DEV_PLUGINS") ?? "(none)"));
AssemblyLoadContext.Default.Resolving += (ctx, name) =>
    File.Exists(Path.Combine(game, name.Name + ".dll")) ? ctx.LoadFromAssemblyPath(Path.Combine(game, name.Name + ".dll")) : null;
// The game indexes its own types before it looks for plugins.
Type manager = Assembly.Load("VRage.Library").GetType("Keen.VRage.Library.Reflection.MetadataManager", true);
object metadata = Assembly.Load("VRage.Library").GetType("Keen.VRage.Library.Utils.Singleton`1", true).MakeGenericType(manager).GetProperty("Instance").GetValue(null);
manager.GetMethod("PushContext", new[] { typeof(Assembly[]) }).Invoke(metadata, new object[] { new[] { Assembly.Load("SpaceEngineers2") } });
object host = Activator.CreateInstance(Assembly.Load("VRage.Core").GetType("Keen.VRage.Core.Plugins.PluginHost", true),
    new object[] { new[] { "-localDedicatedServer", "-appData:" + args[2] } });
var plugins = ((System.Collections.IEnumerable)host.GetType().GetField("Plugins").GetValue(host)).Cast<object>().ToList();
foreach (object p in plugins) Console.WriteLine($"PLUGIN|{p.GetType().FullName}|{p.GetType().Assembly.Location}");
int copies = AppDomain.CurrentDomain.GetAssemblies().Count(a => a.GetName().Name == "WormholeDrive");
bool good = plugins.Count == 1 && copies == 1;
Console.WriteLine(good ? "LOADED FROM THE START COMMAND" : $"FAIL|{plugins.Count} plugins, {copies} copies of the DLL");
Console.Out.Flush();
Environment.Exit(good ? 0 : 1);
return 0;
