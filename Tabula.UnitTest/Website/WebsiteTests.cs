using Tabula.Library.Enums;
using Tabula.Website.Helpers;

namespace Tabula.UnitTest.Website;

/// <summary>
/// The Website's own rules: the letters on a game's tile and how durations and players are written.
/// </summary>
public sealed class WebsiteTests
{
    [Theory]
    [InlineData("Dune: Imperium – Uprising", "DI")]
    [InlineData("Sky Team", "ST")]
    [InlineData("Splendor Duel", "SD")]
    [InlineData("Catan", "CA")]
    [InlineData("Trio", "TR")]
    [InlineData("Duel for Cardia", "DC")]
    [InlineData("The Lord of the Rings: Fate of the Fellowship", "LR")]
    [InlineData("The Old King's Crown", "OK")]
    [InlineData("", "?")]
    public void Abbr_TwoLettersPerGame(string name, string expected) => Assert.Equal(expected, Fmt.Abbr(name));

    [Theory]
    [InlineData(45, "45 min")]
    [InlineData(60, "1 h")]
    [InlineData(110, "1h50")]
    [InlineData(725, "12 h")]
    public void Duration_ReadsLikeATable(int minutes, string expected) => Assert.Equal(expected, Fmt.Duration(minutes));

    [Fact]
    public void Players_AndMinutes()
    {
        Assert.Equal("2 jogadores", Fmt.Players(2, 2));
        Assert.Equal("1–4 jogadores", Fmt.Players(1, 4));
        Assert.Equal("30 min", Fmt.Minutes(30, 30));
        Assert.Equal("60–120 min", Fmt.Minutes(60, 120));
        Assert.Equal("Pesado", Fmt.Weight(GameWeight.Heavy));
        Assert.Equal("−3", Fmt.Score(-3));
    }
}
