using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class DarkeningTests
{
    [Fact]
    public void Darker_the_nearer_the_horizon_and_not_at_all_far_off()
    {
        Assert.Equal(0, Darkening.Share(600, 100, 6, 0.6, 1));
        Assert.Equal(0.6, Darkening.Share(0, 100, 6, 0.6, 1), 6);
        double far = Darkening.Share(450, 100, 6, 0.6, 1), near = Darkening.Share(150, 100, 6, 0.6, 1);
        Assert.True(0 < far && far < near && near < 0.6);
    }

    [Fact]
    public void Only_as_much_as_the_mouth_stands_open() =>
        Assert.Equal(0.3, Darkening.Share(0, 100, 6, 0.6, 0.5), 6);

    [Fact]
    public void A_share_of_light_gone_is_so_many_stops() =>
        Assert.Equal((0.0, 1.0, 2.0), (Darkening.Stops(0), Math.Round(Darkening.Stops(0.5), 6), Math.Round(Darkening.Stops(0.75), 6)));
}
