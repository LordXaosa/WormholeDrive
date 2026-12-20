using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>From where a wormhole is looked at while it is measured: what it costs depends on how much of the screen it fills.</summary>
public enum BenchmarkPlace { None, Far, Near, AtOpening, Tunnel }

/// <summary>What one frame cost, in milliseconds.</summary>
public readonly record struct FrameCost(double Gpu, double RenderThread, double Frame);

/// <summary>What wormholes cost from one place: the middle of all pairs, and of the differences the half of them in the middle.</summary>
public readonly record struct BenchmarkResult(int Pairs, FrameCost With, FrameCost Without, FrameCost Extra, double GpuFrom, double GpuTo);

/// <summary>
/// Measures what wormholes cost on a player's PC: for a second they are drawn, for a second they are not, at the same spot, and
/// the two are compared. One pair is drawn first and the next one last, so that what changes slowly (the view, the card's clock
/// speed) evens out. When there are enough pairs from a place it is done there, and wormholes stay shown.
/// </summary>
public sealed class BenchmarkRun
{
    /// <summary>Seconds each half lasts. (Not shorter: in the tunnel the whole screen changes, and that must never be a flicker.)</summary>
    public const double Half = 1.0;
    /// <summary>The first part of a half doesn't count: the card's times come some frames late.</summary>
    public const double Settle = 0.3;
    /// <summary>How many pairs a place needs.</summary>
    public const int Enough = 15;
    private const int FewestFrames = 8;

    private readonly Dictionary<BenchmarkPlace, List<(FrameCost With, FrameCost Without)>> _pairs = new();
    private readonly List<FrameCost> _frames = new();
    private FrameCost? _first;
    private BenchmarkPlace _place;
    private double _start;
    private int _half;

    public bool Done(BenchmarkPlace place) => _pairs.TryGetValue(place, out var pairs) && pairs.Count >= Enough;

    /// <summary>Once a frame, before anything is drawn.</summary>
    /// <param name="time">Seconds on a clock that runs on while the game is paused.</param>
    /// <returns>Whether wormholes are left out of this frame.</returns>
    public bool Step(double time, BenchmarkPlace place)
    {
        if (place == BenchmarkPlace.None || Done(place))
        {
            _place = BenchmarkPlace.None;
            return false;
        }
        int half = (int)Math.Floor((time - _start) / Half);
        if (place != _place || half > _half + 1 || half < _half)
        {
            // Somewhere else, or the game stood still for a while: from the beginning.
            (_place, _start, _half, _first) = (place, time, 0, null);
            _frames.Clear();
            return false;
        }
        if (half > _half)
        {
            Close();
            _half = half;
            if (Done(place))
            {
                _place = BenchmarkPlace.None;
                return false;
            }
        }
        return Hides(_half);
    }

    /// <summary>A frame's cost, as it becomes known.</summary>
    public void Sample(double time, FrameCost cost)
    {
        if (_place != BenchmarkPlace.None && time - _start - _half * Half >= Settle && cost.Gpu > 0 && double.IsFinite(cost.Gpu))
            _frames.Add(cost);
    }

    // With, without; without, with; and so on.
    private static bool Hides(int half) => half % 4 is 1 or 2;

    private void Close()
    {
        FrameCost? cost = _frames.Count >= FewestFrames ? Middle(_frames) : null;
        _frames.Clear();
        if (_half % 2 == 0)
            _first = cost;
        else
        {
            if (_first is { } first && cost is { } second)
            {
                if (!_pairs.TryGetValue(_place, out var pairs))
                    _pairs[_place] = pairs = new();
                pairs.Add(Hides(_half) ? (first, second) : (second, first));
            }
            _first = null;
        }
    }

    public BenchmarkResult? Result(BenchmarkPlace place)
    {
        if (!_pairs.TryGetValue(place, out var pairs) || pairs.Count == 0)
            return null;
        var extra = pairs.Select(p => new FrameCost(p.With.Gpu - p.Without.Gpu, p.With.RenderThread - p.Without.RenderThread, p.With.Frame - p.Without.Frame)).ToList();
        return new BenchmarkResult(pairs.Count, Middle(pairs.Select(p => p.With).ToList()), Middle(pairs.Select(p => p.Without).ToList()), Middle(extra),
            Share(extra.Select(e => e.Gpu), 0.25), Share(extra.Select(e => e.Gpu), 0.75));
    }

    private static FrameCost Middle(List<FrameCost> costs) =>
        new(Share(costs.Select(c => c.Gpu), 0.5), Share(costs.Select(c => c.RenderThread), 0.5), Share(costs.Select(c => c.Frame), 0.5));

    /// <summary>The value that this share of them stays under; 0 if there are none.</summary>
    public static double Share(IEnumerable<double> values, double share)
    {
        double[] sorted = values.Order().ToArray();
        if (sorted.Length == 0)
            return 0;
        double at = Math.Clamp(share, 0, 1) * (sorted.Length - 1);
        int below = (int)at;
        return below + 1 < sorted.Length ? sorted[below] + (sorted[below + 1] - sorted[below]) * (at - below) : sorted[below];
    }

    /// <summary>How tall an opening looks, as a share of the screen's height; 0 when it isn't on the screen.</summary>
    /// <param name="to">From the eye to the opening's middle.</param>
    /// <param name="fov">The height of the view, in radians.</param>
    public static double Tall(Vector3D to, Quaternion eye, double radius, double fov, double aspect)
    {
        Vector3D seen = Vector3D.Transform(to, Quaternion.Inverse(eye)); // (the eye looks along -Z)
        double ahead = -seen.Z, high = Math.Tan(Math.Clamp(fov, 0.1, 3) / 2);
        if (ahead <= 0 || Math.Abs(seen.X) > ahead * high * aspect + radius || Math.Abs(seen.Y) > ahead * high + radius)
            return 0;
        return radius / (ahead * high);
    }

    public static BenchmarkPlace PlaceFor(double tall) => tall switch
    {
        >= 0.9 => BenchmarkPlace.AtOpening,
        >= 0.3 => BenchmarkPlace.Near,
        >= 0.02 => BenchmarkPlace.Far,
        _ => BenchmarkPlace.None,
    };
}
