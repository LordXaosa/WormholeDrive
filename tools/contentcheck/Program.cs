using System.Reflection; using System.Runtime.CompilerServices; using System.Runtime.InteropServices; using System.Runtime.Loader;
[assembly: System.Runtime.CompilerServices.IgnoresAccessChecksTo("VRage.Library")]
[assembly: System.Runtime.CompilerServices.IgnoresAccessChecksTo("VRage.Core")]
namespace System.Runtime.CompilerServices { [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)] class IgnoresAccessChecksToAttribute : Attribute { public IgnoresAccessChecksToAttribute(string n) { } } }
static class Entry {
  public const string G = @"C:\Program Files (x86)\Steam\steamapps\common\SpaceEngineers2\Game2";
  static int Main(string[] a) {
    Environment.SetEnvironmentVariable("PATH", G + ";" + Environment.GetEnvironmentVariable("PATH"));
    AssemblyLoadContext.Default.Resolving += (c, n) => { var p = Path.Combine(G, n.Name + ".dll"); return File.Exists(p) ? c.LoadFromAssemblyPath(p) : null; };
    AssemblyLoadContext.Default.ResolvingUnmanagedDll += (asm, n) => { foreach (var x in new[] { n, n + ".dll" }) { var p = Path.Combine(G, x); if (File.Exists(p)) return NativeLibrary.Load(p); } return IntPtr.Zero; };
    try { return Harness.Run(a); } catch (Exception e) { Console.WriteLine("FATAL " + e); return 99; }
  }
}
