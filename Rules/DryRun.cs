using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>
/// Everything a trip works out, done once with made-up numbers and thrown away. .NET compiles a piece of code when it is first
/// used: left to the first ship through a wormhole, that took the server's world some 40 ms in the moment it went in. Nothing
/// here touches the world, so it can run on any thread.
/// </summary>
public static class DryRun
{
    public static void Trip()
    {
        var ahead = new Vector3D(0, 0, -1);
        var blocks = new List<(Vector3D At, double Half)>();
        for (int i = 0; i < 60; i++)
            blocks.Add((new Vector3D(i % 5 - 2, i / 5 % 3 - 1, i / 15 * 2 - 4), 0.5));
        ShipProfile ship = ShipProfile.Measure(ahead, blocks.Select(b => b.At).ToList());
        Bubble bubble = Bubble.Round(blocks);
        JumpPath path = JumpPath.Between(new Vector3D(0, 0, 0), ahead * 4e6);
        var voyage = new Voyage(path, 0, 1e5, 5, 2, 1.5);
        Course first = Course.Join(new List<(Course, Bubble)>(), bubble, voyage.Seconds, 50, ship.HalfLength, 1, -40, -40);
        Course second = Course.Join(new List<(Course, Bubble)> { (first, bubble) }, bubble, voyage.Seconds, 50, ship.HalfLength, 2, -40, -40);
        var plan = new TunnelFlight(new Flight(voyage.Seconds, 50, 50, 50, 60, 60), 50, 50, 3, ship.Width / 2, ship.HalfLength);
        Quaternion way = Flying.Frame(ahead);
        var still = new Pose(default, way);
        foreach (double t in new[] { 0, 0.5 * voyage.Seconds, voyage.Seconds })
        {
            voyage.Step(t, pilotSteers: false);
            Pose a = Flying.At(second, t, second.Along(t, false), way, still), b = Flying.At(second, t, second.Along(t, true), way, still, plan.At(t));
            Flying.Turn(a.Turn, b.Turn);
        }
        Flying.Out(ahead, new Vector3D(1, 0, 0), way);

        var spot = new Vector3D(1, 2, 3);
        var note = new TripNote(0, 40, 100, 0, 350, 50, 10, 1, -40, -40, false, spot, 50, 50, 4000, ["gyro"], ["ship"]);
        var journal = new TripJournal("", eager: false);
        journal.Record(0, new TripEnd(spot, ahead, 50, ["gyro"], ["ship"]) { Notes = [note] }, 1);
        new TripJournal("", eager: false).LoadFrom(journal.Dump());
        foreach (News news in new[]
                 {
                     new News { Ride = new RideNews(1, 0, ahead, 1, 2, spot, 10, 50, 50, 50, 50, 4000, 40, 0) { Middle = spot } },
                     new News { Boarding = new BoardingNews(1, 10, On: true, null) },
                     new News { Passing = new MouthPassing(1, On: true, false) },
                     new News { Touched = new MouthTouched(1, spot) },
                     new News { Notice = new Notice("", "", Tone.Refused) },
                 })
            News.Parse(news.ToJson());
    }
}
