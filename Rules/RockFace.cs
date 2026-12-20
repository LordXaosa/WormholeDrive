using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>
/// The rock behind an opening, on one side of it, as it is found: one solid spot after another. The shader can't tell rock from
/// ship. But the rock never moves, so from where it begins on nothing is taken for a ship at all: the opening shows its tunnel
/// there, and a ship is lost in the light as it gets that far. Everything here is in radii of the opening.
/// </summary>
/// <param name="way">From the opening to the side ships are on once they are in.</param>
public sealed class RockFace(Vector3D way, double radius)
{
    /// <summary>Further from the axis than this nothing is ever taken for a ship, and none is longer than that (WormholePixel.hlsl has the same numbers).</summary>
    public const double Wide = 1.2, Long = 8;

    /// <summary>
    /// Those aboard see the ship whole again, and the rock not at all, once their eyes are this close before the opening: it is all
    /// they see then (WormholePixel.hlsl, ROCK_GONE).
    /// </summary>
    public const double AllTheySee = 0.35;

    /// <summary>And only between these stages of the opening: a tear still small, or small again, leaves plenty to be seen round it (the shader has the same numbers).</summary>
    private const double WideFrom = 0.7, WideTo = 1.5;

    private const int Cells = 12; // the opening, looked at through so many by so many
    private readonly double[] _first = Enumerable.Repeat(Long, Cells * Cells).ToArray();
    private readonly Vector3D _way = Vector3D.Normalize(way), _across = Vector3D.Normalize(Vector3D.Cross(way, Math.Abs(way.Y) < 0.9 * way.Length() ? new Vector3D(0, 1, 0) : new Vector3D(1, 0, 0)));
    private double _nearest = Long, _grain;

    /// <param name="spot">A solid spot, from the middle of the opening, in metres.</param>
    /// <param name="grain">How far apart the spots are that were looked at: the rock may begin that much nearer.</param>
    public void Add(Vector3D spot, double grain)
    {
        double deep = Vector3D.Dot(spot, _way) / radius, coarse = grain / radius;
        Vector3D aside = (spot - _way * deep * radius) / radius;
        if (deep < -coarse || deep > Long || aside.Length() > Wide + coarse)
            return;
        (_nearest, _grain) = (Math.Min(_nearest, deep), Math.Max(_grain, coarse));
        ref double first = ref _first[Cell(Vector3D.Dot(aside, _across)) * Cells + Cell(Vector3D.Dot(aside, Vector3D.Cross(_way, _across)))];
        first = Math.Min(first, Math.Max(0, deep));
    }

    private static int Cell(double at) => Math.Clamp((int)((at / Wide + 1) / 2 * Cells), 0, Cells - 1);

    /// <summary>How far in there is surely no rock, with room for the mask that stands before it; null if there is none at all.</summary>
    public double? Clear => _nearest < Long ? Math.Max(0, _nearest * 0.95 - 1.5 * _grain) : null;

    /// <summary>
    /// How far in the rock has closed half of the way: to there a ship is hidden from those beside the opening, and behind that it is
    /// the rock itself that hides it. Null if it never does.
    /// </summary>
    public double? Closed
    {
        get
        {
            double[] within = Enumerable.Range(0, Cells * Cells).Where(i => Math.Max(Off(i / Cells), Off(i % Cells)) <= 0.75).Select(i => _first[i]).Order().ToArray();
            return within[within.Length / 2] is var half && half < Long ? half : null;
            static double Off(int cell) => Math.Abs((cell + 0.5) / Cells * 2 - 1) * Wide;
        }
    }

    /// <summary>
    /// Both in one number for the shader: 1 and <see cref="Clear"/>, and 16 for every step of <see cref="Closed"/>, in the steps the hidden room
    /// is told in (<see cref="Wake.PackRoom"/>); 0 if there is no rock.
    /// </summary>
    public float Told => Clear is { } clear ? (float)(1 + clear + 16 * Math.Clamp(Math.Ceiling((Closed ?? Long) * 7.875), 0, 63)) : 0;

    /// <summary>Whether someone is so close before an opening that it is all they see (or has only just gone through it).</summary>
    /// <param name="eye">From the middle of the opening, in metres.</param>
    /// <param name="stage">Of the opening (<see cref="MouthCycle.Stage"/>).</param>
    public static bool OutOfSight(Vector3D eye, Vector3D way, double radius, double stage = 1)
    {
        double deep = Vector3D.Dot(eye, way) / radius;
        return stage is > WideFrom and < WideTo && Math.Abs(deep) < AllTheySee && (eye / radius - way * deep).Length() < 0.8;
    }
}
