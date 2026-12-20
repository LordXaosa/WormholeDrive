using WormholeDrive.Rules;
using Xunit;

namespace RulesTests;

public class DryRunTests
{
    /// <summary>It runs in the background of a real world: it must neither fail nor leave anything behind.</summary>
    [Fact]
    public void RunsThroughATripAndLeavesNothing()
    {
        string here = Directory.GetCurrentDirectory();
        string[] before = Directory.GetFileSystemEntries(here);
        DryRun.Trip();
        DryRun.Trip();
        Assert.Equal(before, Directory.GetFileSystemEntries(here));
    }

    [Fact]
    public void CanRunWhileTheWorldDoesTheSame() => Parallel.For(0, 16, _ => DryRun.Trip());
}
