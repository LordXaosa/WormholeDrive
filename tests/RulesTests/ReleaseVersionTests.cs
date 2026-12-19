using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class ReleaseVersionTests
{
    [Theory]
    [InlineData("v0.7.15", 0, 7, 15)]
    [InlineData("0.7.15", 0, 7, 15)]
    [InlineData("V1.2", 1, 2, 0)]
    [InlineData("v1.0.0-beta2", 1, 0, 0)]
    [InlineData(" v2.3.4 ", 2, 3, 4)]
    public void A_tag_reads_as_its_version(string tag, int major, int minor, int patch) =>
        Assert.Equal(new Version(major, minor, patch), ReleaseVersion.Parse(tag));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("latest")]
    [InlineData("vX.Y")]
    public void Anything_else_is_not_a_version(string? tag) => Assert.Null(ReleaseVersion.Parse(tag));

    [Fact]
    public void Only_a_later_release_counts_as_an_update()
    {
        var running = new Version(0, 7, 15, 0);   // the assembly's four-part version
        Assert.True(ReleaseVersion.IsNewer("v0.7.16", running));
        Assert.True(ReleaseVersion.IsNewer("v0.8.0", running));
        Assert.True(ReleaseVersion.IsNewer("v1.0.0", running));
        Assert.False(ReleaseVersion.IsNewer("v0.7.15", running));
        Assert.False(ReleaseVersion.IsNewer("v0.7.14", running));
        Assert.False(ReleaseVersion.IsNewer("garbage", running));
        Assert.False(ReleaseVersion.IsNewer("v9.9.9", null));
    }
}
