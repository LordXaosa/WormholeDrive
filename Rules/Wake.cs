namespace WormholeDrive.Rules;

/// <summary>
/// The ripple a ship sends over an opening as it breaks the surface: where, in the opening's own radii from its middle, and
/// how long ago. It reaches the shader in bits nothing else needs: the place in the last bits of the mesh's size (a few
/// millimetres on a hundred metres), the age where a bolt would be, so no bolt strikes while it runs.
/// </summary>
public readonly record struct Wake(double X, double Y, double Age)
{
    public const double Seconds = 7;
    private const int Steps = 7;        // -7..7 to a radius, 4 bits each way
    private const int AgeSteps = 4095;  // 12 bits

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
    /// The size to send: bit 0 says a ripple runs, bits 1-4 and 5-8 say where. Bit 9: a ship is passing through, so what is
    /// behind the opening is in the tunnel. Bit 10: the viewer is of that ship, and sees it clearly in there.
    /// Bit 11: it goes in from behind, so the tunnel is on the other side. Bit 12: a station's shield is in front of it
    /// (<see cref="ShieldCover"/>), and bit 13: it is masked, as it is while something solid stands behind it in the view through it
    /// (how much of the mask is drawn while it fades in or out is told with the stage: <see cref="MouthBits"/>).
    /// </summary>
    public static float PackSize(float size, Wake? wake, bool passing = false, bool aboard = false, bool backwards = false, bool shielded = false, bool masked = false)
    {
        int bits = BitConverter.SingleToInt32Bits(size) & ~0x3FFF | (passing ? 1 << 9 : 0) | (passing && aboard ? 1 << 10 : 0) | (passing && backwards ? 1 << 11 : 0) | (shielded ? 1 << 12 : 0) | (masked ? 1 << 13 : 0);
        if (wake is { Running: true } w)
            bits |= 1 | Place(w.X) << 1 | Place(w.Y) << 5;
        return BitConverter.Int32BitsToSingle(bits);
    }

    /// <summary>Its age as the 12 bits that otherwise carry a bolt (bits 20-31 of the per-object colour).</summary>
    public uint PackAge() => (uint)Math.Clamp(Math.Round(Age / Seconds * AgeSteps), 0, AgeSteps) << 20;

    /// <summary>The shroud has neither bolt nor ripple: those bits say how deep (20-25, an eighth of a radius) and how wide (26-31, a fiftieth) the hidden room is.</summary>
    public static uint PackRoom(double deep, double wide) =>
        (uint)Math.Clamp(Math.Ceiling(Math.Max(0, double.IsFinite(deep) ? deep : 0) * 7.875), 0, 63) << 20 | (uint)Math.Clamp(Math.Ceiling(Math.Max(0, double.IsFinite(wide) ? wide : 0) * 50), 0, 63) << 26;

    private static int Place(double at) => (int)Math.Round(Math.Clamp(double.IsFinite(at) ? at : 0, -1, 1) * Steps) + Steps;
}
