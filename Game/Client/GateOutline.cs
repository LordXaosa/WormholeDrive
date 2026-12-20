using System.Collections.Concurrent;
using Keen.Game2.Client.GameSystems.UI3D;
using Keen.VRage.Library.Mathematics;
using WormholeDrive.Rules;

namespace WormholeDrive.Game.Client;

/// <summary>
/// Shows where a station's gate will open while its sliders are moved: the ring, the box it takes up, an arrow for the way
/// ships go in, and a line to its drive. Drawn with the lines the game itself shows a block's place with.
/// </summary>
internal static class GateOutline
{
    private sealed record Shown(GateShown Gate, double Until);

    private const int Segments = 48;
    private const double FadesFor = 2, BoxDepth = 10;
    private static readonly ConcurrentDictionary<string, Shown> All = new(); // (told of in one part of the game's frame, drawn in another)

    private static double Now => Environment.TickCount64 / 1000.0;

    /// <summary>The server says where one is now. The newest word on each drive counts.</summary>
    public static void Show(GateShown gate) => All[gate.Drive] = new Shown(gate, Now + gate.Seconds);

    public static void Clear() => All.Clear();

    /// <summary>In the moment the game lets lines be drawn, each frame.</summary>
    public static void Draw(UI3DSessionComponent lines)
    {
        if (All.Count == 0)
            return;
        double now = Now;
        foreach (string over in All.Where(g => g.Value.Until <= now).Select(g => g.Key).ToList())
            All.TryRemove(over, out _);
        foreach (Shown shown in All.Values)
            Draw(lines, shown.Gate, (float)Math.Clamp((shown.Until - now) / FadesFor, 0, 1));
    }

    private static void Draw(UI3DSessionComponent lines, GateShown gate, float strength)
    {
        Vector3D centre = gate.Centre, axis = gate.Axis;
        Quaternion turn = Flying.Frame(axis);
        Vector3D right = Vector3D.Transform(Vector3D.Right, turn), up = Vector3D.Transform(Vector3D.Up, turn);
        float thick = (float)Math.Clamp(gate.Radius / 250, 0.05, 0.3);
        var blue = new ColorSRGB(0.35f, 0.75f, 1f, 0.9f * strength);
        var faint = new ColorSRGB(0.35f, 0.75f, 1f, 0.35f * strength);

        Vector3D last = centre + right * gate.Radius;
        for (int i = 1; i <= Segments; i++)
        {
            double a = 2 * Math.PI * i / Segments;
            Vector3D next = centre + (right * Math.Cos(a) + up * Math.Sin(a)) * gate.Radius;
            lines.DrawLine(last, blue, next, blue, thick, UI3DSessionComponent.DepthBehavior.Both);
            last = next;
        }
        lines.DrawSensorField(new OrientedBoundingBoxD(centre, new Vector3D(gate.Radius, gate.Radius, BoxDepth / 2), turn), faint, thick, 0.25f, 0.02f, 0.06f * strength);

        // The way in: an arrow through the middle.
        double length = Math.Max(10, gate.Radius * 0.8), head = length * 0.25;
        Vector3D tip = centre + axis * length / 2;
        lines.DrawLine(centre - axis * length / 2, blue, tip, blue, thick, UI3DSessionComponent.DepthBehavior.Both);
        foreach (Vector3D side in new[] { right, -right, up, -up })
            lines.DrawLine(tip, blue, tip - axis * head + side * head * 0.5, blue, thick, UI3DSessionComponent.DepthBehavior.Both);
        lines.DrawLine(gate.From, faint, centre, faint, thick * 0.6f, UI3DSessionComponent.DepthBehavior.Both);
    }
}
