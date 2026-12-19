using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>Where a station's gate stands against its drive: how far to the right, up and ahead, in metres, and how far turned about the drive's up, in degrees.</summary>
public readonly record struct GatePlace(float Right, float Up, float Ahead, float Turn)
{
    public const float Farthest = 100, Around = 180;

    /// <summary>Nobody has moved it: it stands where the plugin thinks best, ahead of the station.</summary>
    public bool Untouched => Right == 0 && Up == 0 && Ahead == 0 && Turn == 0;

    public GatePlace Sane() => new(In(Right, Farthest), In(Up, Farthest), In(Ahead, Farthest), In(Turn, Around));

    /// <param name="drive">How the drive is turned.</param>
    public (Vector3D Centre, Vector3D Axis) From(Vector3D at, Quaternion drive)
    {
        var offset = new Vector3D(Right, Up, -Ahead);
        double turn = Turn * Math.PI / 180;
        var axis = new Vector3D(-Math.Sin(turn), 0, -Math.Cos(turn));
        return (at + Vector3D.Transform(offset, drive), Vector3D.Normalize(Vector3D.Transform(axis, drive)));
    }

    private static float In(float value, float most) => float.IsFinite(value) ? Math.Clamp(value, -most, most) : 0;
}
