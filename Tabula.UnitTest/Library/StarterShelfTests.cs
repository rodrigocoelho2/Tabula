using Tabula.Library.Games;
using Tabula.Library.Scoring;
using Tabula.Library.Sleeves;

namespace Tabula.UnitTest.Library;

/// <summary>
/// The starter shelf is consistent: unique keys, sensible ranges, known sheets and sizes, colours a tile can use.
/// </summary>
public sealed class StarterShelfTests
{
    [Fact]
    public void EveryStarterGameIsWellFormed()
    {
        Assert.Equal(StarterShelf.All.Count, StarterShelf.All.Select(static g => g.Key).Distinct().Count());
        foreach (var game in StarterShelf.All)
        {
            Assert.InRange(game.MinPlayers, 1, game.MaxPlayers);
            Assert.InRange(game.MinMinutes, 1, game.MaxMinutes);
            Assert.True(ScoreSheets.IsKnown(game.ScoreSheet), game.Name + " has an unknown sheet");
            Assert.Matches("^#[0-9A-F]{6}$", game.Color);
            Assert.All(game.Cards, c => Assert.True(SleeveSizes.IsKnown(c.SizeKey), game.Name + " has an unknown size"));
        }
    }

    [Fact]
    public void TheFourteenGamesOnRodrigosShelfAreThere()
    {
        string[] names =
        [
            "Catan", "Covenant", "Dune: Imperium – Uprising", "The Lord of the Rings: Fate of the Fellowship", "Splendor", "Splendor Marvel",
            "Splendor Duel", "Sky Team", "Duel for Cardia", "Exploding Kittens", "Trio", "Regicide", "Dune: War for Arrakis", "The Old King's Crown",
        ];
        Assert.All(names, name => Assert.Contains(StarterShelf.All, g => g.Name == name));
    }

    [Theory]
    [InlineData(348, 50, 100, 3)]
    [InlineData(100, 0, 100, 1)]
    [InlineData(101, 0, 100, 2)]
    [InlineData(40, 60, 100, 0)]
    [InlineData(84, 0, 50, 2)]
    public void PacksToBuy_RoundsUpAfterTheDrawer(int without, int onHand, int pack, int expected) =>
        Assert.Equal(expected, SleeveSizes.PacksToBuy(without, onHand, pack));
}
