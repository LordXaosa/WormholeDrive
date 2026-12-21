namespace WormholeDrive.Rules;

/// <summary>
/// The ripples ships send over an opening as they break the surface: where, in the opening's own radii from its middle, and how
/// long ago. Two may run at once (#88: a second ship's wave cut the first one off): the one running longest is told exactly, and
/// one sent since runs on with it from the same spot (<see cref="Younger"/>), so neither ever jumps. They reach the shader in bits
/// nothing else needs: the place in the last bits of the mesh's size (a few millimetres on a hundred metres), the ages where a bolt
/// would be, so no bolt strikes while they run.
/// </summary>
/// <param name="Younger">How old the second, newer ripple is, if one runs: younger than <paramref name="Age"/>.</param>
public readonly record struct Wake(double X, double Y, double Age, double? Younger = null)
{
    public const double Seconds = 7;
    private const int Steps = 3;          // -3..3 to a radius, 3 bits each way; 7 across = none
    private const int AgeSteps = 511;     // 9 bits: 14 ms, finer than a frame shows
    private const int GapSteps = 63;      // 6 bits: how much younger the second is, in 63ths of its life; 0 = none
    private const int None = 7;

    public bool Running => Age >= 0 && Age < Seconds;

    /// <summary>A ripple the viewer is yet to fly through is there at least this long before, so it is seen running.</summary>
    public const double Before = 2.5;
    private const double Oldest = 3.5;

    /// <summary>
    /// How old a ripple is shown that must last until the viewer is through, however long their ship is: it runs out as any other
    /// at first, then slower and slower, and never dies away.
    /// </summary>
    public static double Lasting(double age) => Oldest * (1 - Math.Exp(-Math.Max(0, age) / Oldest));

    /// <summary>
    /// The size to send: bits 0-2 and 3-5 say where the ripples start (7 in bits 0-2: none runs), bits 6-8 the low end of how much
    /// younger the second one is. Bit 9: a ship is passing through, so what is behind the opening is in the tunnel. Bit 10: the
    /// viewer is of that ship, and sees it clearly in there. Bit 11: it goes in from behind, so the tunnel is on the other side.
    /// Bit 12: a station's shield is in front of it (<see cref="ShieldCover"/>), and bit 13: it is masked, as it is while something
    /// solid stands behind it in the view through it (how much of the mask is drawn while it fades in or out is told with the
    /// stage: <see cref="MouthBits"/>).
    /// </summary>
    public static float PackSize(float size, Wake? wake, bool passing = false, bool aboard = false, bool backwards = false, bool shielded = false, bool masked = false)
    {
        int bits = BitConverter.SingleToInt32Bits(size) & ~0x3FFF | (passing ? 1 << 9 : 0) | (passing && aboard ? 1 << 10 : 0) | (passing && backwards ? 1 << 11 : 0) | (shielded ? 1 << 12 : 0) | (masked ? 1 << 13 : 0);
        if (wake is { Running: true } w)
            bits |= Place(w.X) | Place(w.Y) << 3 | (w.Gap() & 7) << 6;
        else
            bits |= None;
        return BitConverter.Int32BitsToSingle(bits);
    }

    /// <summary>The ages as the 12 bits that otherwise carry a bolt (bits 20-31 of the per-object colour): bits 20-22 the high end of how much younger the second is, 23-31 how old the first is.</summary>
    public uint PackAge() => (uint)(Gap() >> 3) << 20 | (uint)Math.Clamp(Math.Round(Age / Seconds * AgeSteps), 0, AgeSteps) << 23;

    /// <summary>How much younger the second ripple is, in steps (at least 1); 0 when there is none.</summary>
    private int Gap() => Younger is { } young && young >= 0 && young < Age
        ? (int)Math.Clamp(Math.Round((Age - young) / Seconds * GapSteps), 1, GapSteps)
        : 0;

    /// <summary>How much younger the second ripple reads back, as the shader has it (seconds).</summary>
    public static double GapSeconds(int steps) => steps * Seconds / GapSteps;

    /// <summary>The shroud has neither bolt nor ripple: those bits say how deep (20-25, an eighth of a radius) and how wide (26-31, a fiftieth) the hidden room is.</summary>
    public static uint PackRoom(double deep, double wide) =>
        (uint)Math.Clamp(Math.Ceiling(Math.Max(0, double.IsFinite(deep) ? deep : 0) * 7.875), 0, 63) << 20 | (uint)Math.Clamp(Math.Ceiling(Math.Max(0, double.IsFinite(wide) ? wide : 0) * 50), 0, 63) << 26;

    private static int Place(double at) => (int)Math.Round(Math.Clamp(double.IsFinite(at) ? at : 0, -1, 1) * Steps) + Steps;

    /// <summary>The two that run together: the one running longest, and the newest one sent since (<see cref="Younger"/>). Null when none runs.</summary>
    public static Wake? Of(IReadOnlyList<(double At, double X, double Y)> touches, double age)
    {
        var running = touches.Where(t => age - t.At is >= 0 and < Seconds).OrderBy(t => t.At).ToList();
        if (running.Count == 0)
            return null;
        var first = running[0];
        return new Wake(first.X, first.Y, age - first.At, running.Count > 1 ? age - running[^1].At : null);
    }
}
