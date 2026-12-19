using Keen.VRage.Library.Mathematics;

namespace WormholeDrive.Rules;

/// <summary>Which of a ship's seats looks the way it flies.</summary>
public static class SeatRule
{
    /// <param name="seats">Which way each looks, and whether someone sits in it. Not empty.</param>
    /// <param name="thrust">Which way each thruster pushes the ship, and how hard.</param>
    /// <param name="longest">The ship's longest side: decides where the thrusters don't.</param>
    /// <returns>The seat's place in the list.</returns>
    public static int Front(IReadOnlyList<(Vector3D Look, bool Used)> seats, IReadOnlyCollection<(Vector3D Way, double Power)> thrust, Vector3D longest)
    {
        bool anyUsed = seats.Any(s => s.Used);
        double all = thrust.Sum(t => t.Power);
        double Score(Vector3D look) => thrust.Sum(t => t.Power * Math.Max(0, Vector3D.Dot(t.Way, look))) / Math.Max(all, 1e-9) + 0.05 * Math.Abs(Vector3D.Dot(longest, look));
        return Enumerable.Range(0, seats.Count).Where(i => !anyUsed || seats[i].Used).OrderByDescending(i => Math.Round(Score(seats[i].Look), 6)).First();
    }
}
