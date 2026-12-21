using WormholeDrive.Game.Effects;
using WormholeDrive.Rules;
using Xunit;

namespace WormholeDrive.Tests;

/// <summary>
/// The tunnel's web: as the server sets it unless a player sets their own (0.8.27). An update that brings the choice in keeps the web a
/// player had chosen; a server older than that says nothing and the player's own counts.
/// </summary>
public class WebChoiceTests
{
    [Theory]
    [InlineData("""{ "TunnelBranches": true, "TunnelWeb": 1 }""", false)]          // as they come: the server's from now on
    [InlineData("""{ "TunnelBranches": true, "TunnelWeb": 2 }""", true)]           // their own density stays theirs
    [InlineData("""{ "TunnelBranches": false, "TunnelWeb": 1 }""", true)]          // and their own "off"
    [InlineData("""{ "TunnelBranches": true, "TunnelWeb": 0.5, "WebFromServer": true }""", false)]   // already chosen: left alone
    [InlineData("""{ "Brightness": 2 }""", false)]                                 // from before the web
    [InlineData("""// a note\n{ "TunnelWeb": 2, }""", true)]                       // comments and a trailing comma, as players write it
    [InlineData("not json", false)]
    public void An_update_keeps_a_web_of_the_players_own(string file, bool own) => Assert.Equal(own, EffectSettings.OwnWebIn(file.Replace("\\n", "\n")));

    [Fact]
    public void The_server_says_how_much_web_and_an_older_one_says_nothing()
    {
        var sent = new News { Rules = new RulesNews(true) { Untouched = true, Web = TunnelRoute.Web(true, 1.5f) } };
        Assert.Equal(1.5f, News.Parse(sent.ToJson())!.Rules!.Web);
        Assert.Equal(0f, new News { Rules = new RulesNews(true) { Web = TunnelRoute.Web(false, 2f) } }.Rules!.Web);
        // A greeting from 0.8.26 or older, as it travels: no web in it.
        Assert.Null(News.Parse("""{"V":11,"Rules":{"ReplaceFastTravel":true,"Untouched":true}}""")!.Rules!.Web);
    }

    [Fact]
    public void The_servers_web_is_on_and_as_made_and_held_in_range()
    {
        var made = new WormholeConfig();
        Assert.True(made.TunnelWeb);
        Assert.Equal(1, made.TunnelWebDensity);
        Assert.Equal(5, (made with { TunnelWebDensity = 9 }).Sane().TunnelWebDensity);
        Assert.Equal("Classic", made.TunnelStyle);
        Assert.Equal("Citizen", (made with { TunnelStyle = "citizen" }).Sane().TunnelStyle);
        Assert.Equal("Classic", (made with { TunnelStyle = "nonsense" }).Sane().TunnelStyle);
        Assert.Equal(1, (made with { TunnelWebDensity = double.NaN }).Sane().TunnelWebDensity);
    }

    [Fact]
    public void A_players_web_follows_the_server_as_it_comes() => Assert.True(new EffectSettings().WebFromServer);
}
