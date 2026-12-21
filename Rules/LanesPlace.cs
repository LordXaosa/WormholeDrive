using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>
/// Where the block of wormhole lanes stands (TransitLanes). The game's sectors lie flat round the world's centre and reach no
/// further than 746 km out on the +Z side (the rest of the system lies towards -Z, out to 15,976 km; read from the sectors of the
/// game's own worlds, which are all laid out alike). So the block stands 10,000 km out on +Z, level with the system: some 9,000 km
/// from its edge and 10,000 km from anything in it. Everything in it is 10,000 to 14,000 km from the centre, where the TeleportTest
/// found a person's body drawn right (it came apart at 50 million km, where the lanes were until 0.8.17).
/// </summary>
public static class LanesPlace
{
    private const double Out = 10_000_000; // m from the centre along +Z to the near face of the block's lane middles
    private const double HalfWide = (TransitLanes.Side - 1) * TransitLanes.Spacing / 2;

    /// <summary>The middle of lane 0, the block's lowest corner: the block is centred on the Z axis, level with the system.</summary>
    public static readonly Vector3D Corner = new(-HalfWide, -HalfWide, Out);
}
