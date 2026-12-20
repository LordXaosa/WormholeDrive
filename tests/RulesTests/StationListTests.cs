using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

/// <summary>The panel knows the picked station by its place in the list: whatever comes and goes, that place must stay its own.</summary>
public class StationListTests
{
    [Fact]
    public void With_nothing_picked_the_list_is_the_stations_there_are()
        => Assert.Equal(["Alpha", "Beta"], StationList.Next(["Beta", "Gone"], null, ["Alpha", "Beta"]));

    [Theory]
    [InlineData("a nearer one appears", "Beta", "Alpha Beta Gamma", "Aaron Alpha Beta Gamma", "Alpha Beta Aaron Gamma")]
    [InlineData("a nearer one goes", "Gamma", "Alpha Beta Gamma", "Beta Gamma", "Alpha Beta Gamma")]
    [InlineData("a farther one goes", "Alpha", "Alpha Beta Gamma", "Alpha Beta", "Alpha Beta")]
    [InlineData("the picked one goes", "Beta", "Alpha Beta Gamma", "Alpha Gamma", "Alpha Beta Gamma")]
    [InlineData("the panel is opened again", "Beta", "", "Alpha Beta Gamma", "Alpha Beta Gamma")]
    [InlineData("the panel is opened again, and it is gone", "Beta", "", "Alpha Gamma", "Alpha Gamma Beta")]
    public void The_picked_one_keeps_its_place(string what, string picked, string listed, string reachable, string expected)
    {
        static string[] Names(string all) => all.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Assert.True(Names(expected).SequenceEqual(StationList.Next(Names(listed), picked, Names(reachable))), what);
    }
}
