using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

public class ResumeTests
{
    private static TripNote Note(double entered, double home, double behind = 0, double seconds = 20) =>
        new(entered, seconds, 100, home, behind, 105, 40, 3, -40, -24, false, new Spot(0, 0, 0), 105, 76, 2000, [], []);

    private static readonly TripNote[] Convoy = [Note(0, 0), Note(4, -153, 560), Note(5, -296, 560), Note(9, -440, 560)];

    /// <summary>A world saved at any moment, with the ships that were in there just then: each goes on exactly from where it was.</summary>
    [Theory]
    [InlineData(1), InlineData(4.5), InlineData(7), InlineData(14), InlineData(19.5), InlineData(21), InlineData(24.5), InlineData(27)]
    public void Ships_go_on_from_where_a_save_caught_them(double saved)
    {
        TripNote[] inside = Convoy.Where(n => saved >= n.Entered && saved < n.Entered + n.Seconds).ToArray();
        // (Found in any order.)
        TripNote[] found = Enumerable.Reverse(inside).ToArray();
        var match = Resume.Match(Convoy, found.Select(n => n.Along(saved)).ToList());
        Assert.NotNull(match);
        for (int i = 0; i < found.Length; i++)
        {
            Assert.Same(found[i], match[i].Note);
            Assert.Equal(saved - found[i].Entered, match[i].Elapsed, 0.1);
        }
    }

    [Fact]
    public void A_ship_alone_is_enough_and_strangers_are_not_guessed_at()
    {
        var one = Resume.Match([Note(0, 0, seconds: 80)], [4321]);
        Assert.InRange(one![0].Elapsed, 43, 44);
        Assert.Null(Resume.Match([Note(0, 0)], [1000, 900]));          // more ships than ever went in
        Assert.Null(Resume.Match([Note(0, 0)], [90_000]));             // nowhere it could have been
    }

    [Fact]
    public void The_journal_keeps_the_notes()
    {
        string file = Path.Combine(Path.GetTempPath(), $"wormhole-journal-{Guid.NewGuid():N}.json");
        try
        {
            new TripJournal(file).Record(7, new TripEnd(new Spot(1, 2, 3), new Spot(0, 0, -1), 100) { Notes = Convoy }, 8);
            TripNote[] again = TripJournal.Read(file).EndOf(7)!.Notes!;
            Assert.Equal(4, again.Length);
            Assert.Equal(Convoy[2].Along(12.3), again[2].Along(12.3), 9);
        }
        finally { File.Delete(file); }
    }
}
