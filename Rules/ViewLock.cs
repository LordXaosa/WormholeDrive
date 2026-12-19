using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>A place and the way it faces.</summary>
public readonly record struct Pose(Vector3D At, Quaternion Turn);

/// <summary>
/// Keeps a player's view where it was against their ship as the ship is moved across the world. The game moves the ship and
/// then works the view out again, and may put it somewhere else on the way: zoomed back, turned back, or a frame behind.
/// Whatever it does in the moments after a move is taken off again here at once, and let in slowly.
/// </summary>
public sealed class ViewLock
{
    /// <summary>Further than any ship flies in a frame: it was moved.</summary>
    public const double Moved = 10_000;
    private const double Watch = 1.5, Ease = 0.9;       // seconds: how long after a move jumps are caught, and let in over
    private const double Apart = 5_000;                 // the view and the ship aren't in the same place at all
    private const int Longest = 60;                     // frames; after that the game means it
    private const double Degrees = 8;                   // more in a frame than a hand turns the view

    private Vector3D _anchor, _raw, _shown;
    private Quaternion _rawTurn = Quaternion.Identity, _shownTurn = Quaternion.Identity, _swing = Quaternion.Identity, _twist = Quaternion.Identity;
    private double _movedAt = double.NegativeInfinity, _caughtAt = double.NegativeInfinity, _stretch = 1;
    private bool _has;
    private int _apartFor;

    /// <summary>What was taken off after the last move: for the log.</summary>
    public (double Metres, double Degrees, int FramesApart, int Times) Caught { get; private set; }
    public double MovedAt => _movedAt;

    public void Forget() => _has = false;

    /// <param name="ship">Where what the view follows is: the ship, or the person on foot.</param>
    /// <param name="eye">Where the game has put the view.</param>
    /// <param name="watched">Whether a move of this ship now is one through a wormhole.</param>
    /// <returns>Where the view should be; <paramref name="eye"/> itself when there is nothing to put right.</returns>
    public Pose Step(double now, in Pose ship, in Pose eye, bool watched)
    {
        Quaternion back = Quaternion.Inverse(ship.Turn);
        Vector3D raw = Vector3D.Transform(eye.At - ship.At, back);
        Quaternion turn = back * eye.Turn;
        if (_has && watched && (ship.At - _anchor).LengthSquared() > Moved * Moved)
            (_movedAt, Caught) = (now, (0, 0, _apartFor, 0));
        _anchor = ship.At;
        bool watching = now - _movedAt < Watch;
        if (_has && watched && raw.LengthSquared() > Apart * Apart && _apartFor < Longest)
        {
            // One of the two was moved and the other not yet: the view stays with the ship.
            _apartFor++;
            Caught = Caught with { FramesApart = Caught.FramesApart + 1 };
            return At(ship, _shown, _shownTurn);
        }
        _apartFor = raw.LengthSquared() > Apart * Apart ? _apartFor : 0;
        if (_has && watching)
        {
            double off = (raw - _raw).Length(), angle = Angle(_rawTurn, turn);
            if (off > Math.Max(0.5, 0.05 * _raw.Length()) || angle > Degrees)
            {
                // Round the ship, not through it: the way to the view is swung and stretched, the view itself turned.
                _swing = Between(raw, _shown);
                _stretch = raw.Length() > 1e-3 ? _shown.Length() / raw.Length() : 1;
                _twist = Quaternion.Normalize(_shownTurn * Quaternion.Inverse(turn));
                _caughtAt = now;
                Caught = (Math.Max(Caught.Metres, off), Math.Max(Caught.Degrees, angle), Caught.FramesApart, Caught.Times + 1);
            }
        }
        (_raw, _rawTurn, _has) = (raw, turn, true);
        double t = Math.Clamp((now - _caughtAt) / Ease, 0, 1), held = 1 - t * t * (3 - 2 * t);
        if (held <= 0)
        {
            (_shown, _shownTurn) = (raw, turn);
            return eye;
        }
        _shown = Vector3D.Transform(raw, Quaternion.Slerp(Quaternion.Identity, _swing, (float)held)) * (1 + (_stretch - 1) * held);
        _shownTurn = Quaternion.Normalize(Quaternion.Slerp(Quaternion.Identity, _twist, (float)held) * turn);
        return At(ship, _shown, _shownTurn);
    }

    private static Pose At(in Pose ship, Vector3D offset, Quaternion turn) =>
        new(ship.At + Vector3D.Transform(offset, ship.Turn), Quaternion.Normalize(ship.Turn * turn));

    /// <summary>The shortest turn from one direction to another.</summary>
    private static Quaternion Between(Vector3D from, Vector3D to)
    {
        if (from.Length() < 1e-3 || to.Length() < 1e-3)
            return Quaternion.Identity;
        Vector3D a = Vector3D.Normalize(from), b = Vector3D.Normalize(to), axis = Vector3D.Cross(a, b);
        double sin = axis.Length(), cos = Vector3D.Dot(a, b);
        if (sin < 1e-9)
            return cos > 0 ? Quaternion.Identity : Quaternion.CreateFromAxisAngle(Math.Abs(a.Y) < 0.9 ? Vector3.Up : Vector3.Right, MathF.PI);
        return Quaternion.CreateFromAxisAngle((Vector3)(axis / sin), (float)Math.Atan2(sin, cos));
    }

    private static double Angle(Quaternion a, Quaternion b) => 2 * Math.Acos(Math.Min(1, Math.Abs(Quaternion.Dot(Quaternion.Normalize(a), Quaternion.Normalize(b))))) * 180 / Math.PI;
}
