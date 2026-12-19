using Keen.VRage.Library.Mathematics;
using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class ShieldCoverTests
{
    private static readonly (Vector3D, double)[] One = { (new Vector3D(0, 0, -1000), 300) };

    [Fact]
    public void BehindAShieldIsCovered() =>
        Assert.True(ShieldCover.InFront(Vector3D.Zero, new Vector3D(0, 0, -2000), 100, One));

    [Fact]
    public void InFrontOfAShieldIsNot() =>
        Assert.False(ShieldCover.InFront(Vector3D.Zero, new Vector3D(0, 0, -500), 100, One));

    [Fact]
    public void BesideAShieldIsNot() =>
        Assert.False(ShieldCover.InFront(Vector3D.Zero, new Vector3D(1000, 0, -2000), 100, One));

    [Fact]
    public void HalfBehindTheEdgeIsCovered() =>
        // The shield's edge, seen from here, runs through the opening.
        Assert.True(ShieldCover.InFront(Vector3D.Zero, new Vector3D(650, 0, -2000), 100, One));

    [Fact]
    public void FromInsideTheBubbleItsWallIsInFront() =>
        Assert.True(ShieldCover.InFront(new Vector3D(0, 0, -900), new Vector3D(0, 0, 2000), 100, One));

    [Fact]
    public void InsideTheBubbleFromOutsideIsCovered() =>
        Assert.True(ShieldCover.InFront(Vector3D.Zero, new Vector3D(0, 0, -1000), 50, One));

    [Fact]
    public void AShieldBehindTheViewerIsNot() =>
        Assert.False(ShieldCover.InFront(Vector3D.Zero, new Vector3D(0, 0, 2000), 100, One));

    [Fact]
    public void NoShieldsNoCover() =>
        Assert.False(ShieldCover.InFront(Vector3D.Zero, new Vector3D(0, 0, -2000), 100, System.Array.Empty<(Vector3D, double)>()));
}
