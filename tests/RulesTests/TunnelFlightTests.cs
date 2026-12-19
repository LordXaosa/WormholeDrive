using Keen.VRage.Library.Mathematics;
using WormholeDrive.Rules;
using Xunit;
using Xunit.Abstractions;

namespace WormholeDrive.Tests;

public class TunnelFlightTests(ITestOutputHelper output)
{
    private static TunnelFlight Long(double room = 1) => new(new Flight(120, 60, 20, 0, 80, 80), 60, 60, 5, room);

    /// <summary>The shader's Steer, as it turns a line of sight (x across, y up, z ahead).</summary>
    private static Vector3D SteerRay(Vector3D r, double lean, double yaw, double pitch)
    {
        double a = -lean, x = r.X * Math.Cos(a) - r.Y * Math.Sin(a), y = r.X * Math.Sin(a) + r.Y * Math.Cos(a), z = r.Z;
        (x, z) = (x * Math.Cos(yaw) + z * Math.Sin(yaw), z * Math.Cos(yaw) - x * Math.Sin(yaw));
        (y, z) = (y * Math.Cos(pitch) + z * Math.Sin(pitch), z * Math.Cos(pitch) - y * Math.Sin(pitch));
        return new Vector3D(x, y, z);
    }

    private static Vector3D Local(Vector3D shader) => new(shader.X, shader.Y, -shader.Z);

    [Theory]
    [InlineData(0.3, 0, 0), InlineData(0, 0.2, 0), InlineData(0, 0, 0.15), InlineData(-0.35, 0.12, -0.08)]
    public void The_ship_turns_as_the_shader_turned_the_view(double lean, double yaw, double pitch)
    {
        Quaternion q = TunnelFlight.Turned(lean, yaw, pitch);
        var random = new Random(7);
        for (int i = 0; i < 20; i++)
        {
            var d = Vector3D.Normalize(new Vector3D(random.NextDouble() - 0.5, random.NextDouble() - 0.5, random.NextDouble() - 0.5));
            Vector3D want = Local(SteerRay(d, lean, yaw, pitch)), got = Vector3D.Transform(Local(d), q);
            Assert.True((want - got).Length() < 1e-5, $"{d}: {got} not {want}");
        }
    }

    [Fact]
    public void It_goes_in_and_comes_out_straight_and_in_the_middle()
    {
        TunnelFlight f = Long();
        foreach (double t in new[] { 0.0, 0.5, 119.8, 120 })
        {
            var (across, up, turn) = f.At(t);
            Assert.True(Math.Abs(across) < 0.5 && Math.Abs(up) < 0.5, $"{t}: off by {across:0.00}, {up:0.00}");
            Assert.True(Math.Abs(Quaternion.Dot(turn, Quaternion.Identity)) > 0.9999, $"{t}: turned {turn}");
        }
    }

    [Fact]
    public void In_the_middle_of_a_trip_it_flies_about_and_leans_no_more_than_some_24_degrees()
    {
        TunnelFlight f = Long();
        double furthest = 0, steepest = 0, roughest = 0, dt = 1 / 60.0;
        (double, double) Off(double t) { var p = f.At(t); return (p.Across, p.Up); }
        for (double t = 10; t < 110; t += dt)
        {
            var (across, up, turn) = f.At(t);
            furthest = Math.Max(furthest, Math.Sqrt(across * across + up * up));
            steepest = Math.Max(steepest, 2 * Math.Acos(Math.Min(1, Math.Abs(turn.W))) * 180 / Math.PI);
            var (a0, u0) = Off(t - dt); var (a2, u2) = Off(t + dt);
            roughest = Math.Max(roughest, Math.Sqrt(Math.Pow((a2 - 2 * across + a0) / (dt * dt), 2) + Math.Pow((u2 - 2 * up + u0) / (dt * dt), 2)));
        }
        output.WriteLine($"radius 60 m: strays up to {furthest:0.0} m, turns up to {steepest:0.0} deg, pushed at most {roughest:0.0} m/s2");
        Assert.InRange(furthest, 5, 0.9 * 60);
        Assert.InRange(steepest, 2, 30);
        Assert.True(roughest < 60, "pushed about harder than anyone aboard could stand");
    }

    [Fact]
    public void With_no_room_to_spare_it_keeps_to_the_middle()
    {
        TunnelFlight f = Long(room: 0);
        for (double t = 0; t < 120; t += 0.25)
        {
            var (across, up, _) = f.At(t);
            Assert.True(Math.Abs(across) < 1e-9 && Math.Abs(up) < 1e-9);
        }
        Assert.Equal(0, TunnelFlight.Room(60, 60));
        Assert.Equal(1, TunnelFlight.Room(60, 10));
    }

    [Fact]
    public void It_goes_aside_for_a_bridge_where_the_shader_draws_one()
    {
        // The first stretch always holds a bridge (TunnelRoute.WhatLies), at 1.5 stretches along.
        var (now, _) = TunnelFlight.Drift(1.5 * TunnelRoute.Stretch, 5, 10);
        Assert.InRange(Math.Sqrt(now.X * now.X + now.Y * now.Y), 0.4, 0.5);
        var (none, _) = TunnelFlight.Drift(1.5 * TunnelRoute.Stretch, 5, 1);   // a trip too short to reach it
        Assert.Equal(0, none.X);
    }

    [Fact]
    public void The_bends_meet_at_the_ship_and_settle_before_they_can_no_longer_be_told()
    {
        Assert.Equal(default, TunnelFlight.Axis(0, 37.2, 1));
        Assert.Equal(1, TunnelFlight.Lasting(100));
        Assert.Equal(0, TunnelFlight.Lasting(TunnelRoute.LongestPath));
        Assert.Equal(1, TunnelFlight.ShaderBend(200));
        Assert.Equal(0, TunnelFlight.ShaderBend(-10));
    }

    [Fact]
    public void Too_short_a_trip_isnt_flown() =>
        Assert.False(TunnelFlight.Flies(3));
}
