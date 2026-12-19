using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

public enum Passage
{
    None,
    /// <summary>It went through the opening, the right way.</summary>
    Entered,
    /// <summary>It crossed the right way but is too wide for the opening as it is now, or too far off its middle.</summary>
    DoesNotFit,
}

/// <summary>
/// The flat opening of a mouth. Ships pass one way only: along <see cref="Axis"/>. Flying into the far side of it does
/// nothing, which is also why an exit can't be entered.
/// </summary>
public readonly struct Doorway
{
    public Vector3D Centre { get; }
    public Vector3D Axis { get; }

    /// <summary>
    /// How deep behind the opening, in metres, the mist inside hides a ship from those who look in. Ships are taken away and put
    /// back only past this, so nobody sees one blink out or in, and those aboard see where they come out while the ring is still
    /// well ahead of them. WormholePixel.hlsl (Deep) has the same numbers.
    /// </summary>
    public static double Deep(double radius) => Math.Min(4 * radius, 240);

    /// <summary>As deep as it has to be at the very least, where something solid stands further in.</summary>
    public static double Shallow(double radius) => Math.Min(1.5 * radius, 160);

    public Doorway(Vector3D centre, Vector3D axis)
    {
        Centre = centre;
        Axis = Vector3D.Normalize(axis);
    }

    /// <summary>Signed distance past the opening: negative on the way in, positive once through.</summary>
    public double Depth(Vector3D point) => Vector3D.Dot(point - Centre, Axis);

    /// <summary>
    /// Whether the leading tip of something moved through the opening between two physics steps. Testing the swept line,
    /// not the new position alone, means nothing can be too fast to notice.
    /// </summary>
    public Passage Test(Vector3D tipBefore, Vector3D tipNow, double width, double openRadius)
    {
        double before = Depth(tipBefore), now = Depth(tipNow);
        if (before > 0 || now <= 0)
            return Passage.None;
        double t = before / (before - now);
        Vector3D at = tipBefore + (tipNow - tipBefore) * t;
        double offset = (at - Centre - Axis * Vector3D.Dot(at - Centre, Axis)).Length();
        if (offset >= openRadius)
            return offset - width / 2 >= openRadius ? Passage.None : Passage.DoesNotFit;
        return offset + width / 2 <= openRadius ? Passage.Entered : Passage.DoesNotFit;
    }
}
