using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using SE2Core;
using WormholeDrive.Rules;

namespace WormholeDrive.Game;

/// <summary>
/// Has .NET compile the mod's own code in the background as a world starts, so that the first wormhole and the first trip don't
/// stand still for it (<see cref="DryRun"/>). It only compiles: nothing of the game is run here.
/// </summary>
internal static class FirstRun
{
    private static readonly HashSet<string> Done = new();

    /// <param name="parts">Which of the mod's namespaces: a dedicated server must not be made to load the player's half.</param>
    public static void Prepare(params string[] parts)
    {
        string[] wanted;
        lock (Done)
            wanted = parts.Where(Done.Add).ToArray();
        if (wanted.Length == 0)
            return; // another world of the same game
        new Thread(() =>
        {
            long from = Stopwatch.GetTimestamp();
            try
            {
                (int ready, int left) = Compile(wanted);
                DryRun.Trip();
                Log.Write($"Compiled ahead of the first trip: {ready} methods in {Stopwatch.GetElapsedTime(from).TotalMilliseconds:0} ms, in the background{(left > 0 ? $" ({left} left for when they are needed)" : "")}.");
            }
            catch (Exception ex)
            {
                Log.Write($"Not all compiled ahead, the first trip may hitch: {ex.Message}");
            }
        }) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "WormholeDrive first run" }.Start();
    }

    internal static (int Ready, int Left) Compile(IReadOnlyCollection<string> parts)
    {
        int ready = 0, left = 0;
        foreach (Type type in typeof(FirstRun).Assembly.GetTypes())
        {
            if (type.ContainsGenericParameters || type.Namespace is not { } space || !parts.Contains(space))
                continue;
            foreach (MethodBase method in type.GetMembers(BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static).OfType<MethodBase>())
            {
                if (method.IsAbstract || method.ContainsGenericParameters || method is ConstructorInfo { IsStatic: true })
                    continue;
                try
                {
                    RuntimeHelpers.PrepareMethod(method.MethodHandle);
                    ready++;
                }
                catch (Exception)
                {
                    left++; // compiled when it is used, as ever
                }
            }
        }
        return (ready, left);
    }
}
