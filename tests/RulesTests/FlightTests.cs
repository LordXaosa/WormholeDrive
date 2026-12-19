using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class FlightTests
{
    private const double R = 60, Dt = 1 / 60.0;

    public static IEnumerable<object[]> Trips() =>
        from seconds in new[] { 6.0, 10, 20, 40, 300 }
        from speed in new[] { 10.0, 100, 300 }
        from crossed in new[] { 0, 0.4, 1.5 }
        select new object[] { seconds, speed, crossed };

    [Theory, MemberData(nameof(Trips))]
    public void It_starts_and_ends_where_the_ship_really_is(double seconds, double speed, double crossed)
    {
        var flight = new Flight(seconds, R, 40, 38, speed, speed);
        Assert.Equal(-40, flight.Entrance(0), 6);
        Assert.Equal(38, flight.Exit(seconds), 6);
        Assert.Equal(38, flight.Exit(seconds + 5), 6); // the server may keep it a little longer
        // and at the speed it flies
        Assert.Equal(speed, (flight.Entrance(0) - flight.Entrance(0.001)) / 0.001, 1);
        Assert.Equal(speed, (flight.Exit(seconds - 0.001) - flight.Exit(seconds)) / 0.001, 1);
        TunnelShape end = flight.At(seconds, crossed, R);
        Assert.Equal(TunnelAnchor.Exit, end.Anchor);
        Assert.Equal(0, end.Held, 6); // the gas stands still against the exit, as it does once the ship is out
    }

    [Theory, MemberData(nameof(Trips))]
    public void The_gas_never_jumps_past_the_eye(double seconds, double speed, double crossed)
    {
        var flight = new Flight(seconds, R, 40, 38, speed, speed);
        // Where the eye (at the middle of the ship) is in the gas: from what the mesh stands on, as the shader works it out.
        double Place(double t)
        {
            TunnelShape s = flight.At(t, crossed, R);
            double eye = -s.Along / R;
            return s.Anchor is TunnelAnchor.Entrance or TunnelAnchor.Exit ? s.Held + eye : eye;
        }
        Assert.Equal(0, flight.At(crossed, crossed, R).Held, 6); // still against the entrance as the eye goes through
        double last = Place(crossed);
        for (double t = crossed; t <= seconds; t += Dt)
        {
            double now = Place(t);
            Assert.True(Math.Abs(now - last) < 0.2, $"jumped {now - last:0.000} radii at {t:0.00} of {seconds} s");
            last = now;
        }
    }

    [Theory, MemberData(nameof(Trips))]
    public void Only_one_end_is_near_at_a_time_and_each_is_on_its_side(double seconds, double speed, double crossed)
    {
        var flight = new Flight(seconds, R, 40, 38, speed, speed);
        Assert.True(-flight.Entrance(seconds / 2) / R >= Flight.Sight);
        Assert.True(flight.Exit(seconds / 2) / R >= Flight.Sight);
        for (double t = crossed; t <= seconds; t += Dt)
        {
            TunnelShape s = flight.At(t, crossed, R);
            if (s.Anchor is TunnelAnchor.Entrance or TunnelAnchor.ShipEntranceBehind)
                Assert.True(s.Held <= 1e-6, $"entrance ahead at {t}");
            else
                Assert.True(s.Held >= -1e-6, $"exit behind at {t}");
        }
    }

    [Fact]
    public void Nonsense_is_survived()
    {
        var flight = new Flight(double.NaN, double.NaN, double.NaN, double.PositiveInfinity, double.NaN, -5);
        Assert.True(double.IsFinite(flight.At(1, 0, 30).Along));
    }
}
