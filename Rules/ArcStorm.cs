namespace WormholeDrive.Rules;

/// <summary>
/// The lightning a mouth throws: rare, at random, one bolt at a time. A few warning crackles while space warps, a burst as it
/// rips, discharges while it is torn open, now and then while it holds, more and more as it gives way. Decided here, on each
/// player's game, so the bolt drawn (WormholeField.hlsli, Bolt) and its sound start on the same frame.
/// </summary>
public sealed class ArcStorm
{
    /// <summary>Directions a bolt can leave in, round the ring.</summary>
    public const int Directions = 64;

    private readonly Random _random;
    private double _lastStage = -1;

    public ArcStorm(Random random) => _random = random;

    /// <summary>The bolt now, if any: its direction (0..63) and how far through its short life it is (0..1).</summary>
    public (int Direction, double Life)? Current => _left > 0 ? (_direction, 1 - _left / _length) : null;

    private int _direction;
    private double _left, _length;

    /// <summary>Strikes per second at a stage of the mouth's life (see <see cref="MouthCycle.Stage"/>).</summary>
    public static double Rate(double stage) =>
        stage < MouthCycle.WarpUntil ? 0.05 + 0.25 * stage / MouthCycle.WarpUntil :
        stage < 1 ? 0.6 - 0.3 * (stage - MouthCycle.WarpUntil) / (1 - MouthCycle.WarpUntil) :
        stage <= 1 ? 0.08 :
        stage < 2 ? 0.2 + 0.6 * (stage - 1) : 0;

    /// <summary>Moves on by seconds; true when a new bolt struck (play its sound).</summary>
    public bool Advance(double stage, double seconds)
    {
        bool tore = _lastStage >= 0 && _lastStage < MouthCycle.WarpUntil && stage >= MouthCycle.WarpUntil;
        _lastStage = stage;
        if (_left > 0)
        {
            _left -= seconds;
            if (!tore)
                return false;
        }
        // A random wait with this rate: each moment is as likely as the next, so strikes bunch and pause unpredictably.
        if (!tore && _random.NextDouble() >= 1 - Math.Exp(-Rate(stage) * Math.Max(0, seconds)))
            return false;
        _direction = _random.Next(Directions);
        _length = 0.22 + 0.25 * _random.NextDouble();
        _left = _length;
        return true;
    }
}
