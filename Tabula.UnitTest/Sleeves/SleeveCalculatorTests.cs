using Tabula.Library.Enums;
using Tabula.WebApi.Features.Games.Models.Entities;
using Tabula.WebApi.Features.Games.Services;

namespace Tabula.UnitTest.Sleeves;

/// <summary>
/// The shopping list adds up the shelf per size (not the wishlist), takes the drawer off, and leaves unmeasured cards
/// out of the packs.
/// </summary>
public sealed class SleeveCalculatorTests
{
    [Fact]
    public void ShoppingList()
    {
        List<GameRow> games =
        [
            new() { GameID = 1, Name = "Dune", Status = (byte)GameStatus.Owned, Color = "#9C6B2F" },
            new() { GameID = 2, Name = "Splendor", Status = (byte)GameStatus.Owned, Color = "#2F6B8F" },
            new() { GameID = 3, Name = "Wish", Status = (byte)GameStatus.Wishlist, Color = "#2F6B8F" },
            new() { GameID = 4, Name = "Fellowship", Status = (byte)GameStatus.Owned, Color = "#7C6A2A" },
        ];
        List<CardGroupRow> cards =
        [
            new() { GameID = 1, SizeKey = "standard", CardCount = 194, Sleeved = 0 },
            new() { GameID = 1, SizeKey = "mini-euro", CardCount = 65, Sleeved = 0 },
            new() { GameID = 2, SizeKey = "standard", CardCount = 90, Sleeved = 90 },
            new() { GameID = 3, SizeKey = "standard", CardCount = 500, Sleeved = 0 },
            new() { GameID = 4, SizeKey = "unknown", CardCount = 72, Sleeved = 0 },
        ];
        List<SleeveStockRow> stock = [new() { SizeKey = "standard", OnHand = 50, PackSize = 100 }, new() { SizeKey = "mini-euro", OnHand = 0, PackSize = 50 }];

        var result = SleeveCalculator.Build(games, cards, stock);

        var standard = result.Sizes.Single(s => s.SizeKey == "standard");
        Assert.Equal((284, 90, 194, 2), (standard.Cards, standard.Sleeved, standard.Without, standard.PacksToBuy));
        Assert.Equal(2, result.Sizes.Single(s => s.SizeKey == "mini-euro").PacksToBuy);
        Assert.Equal(4, result.PacksToBuy);
        Assert.Equal(72, result.Unmeasured);
        Assert.Equal(1, result.GamesDone);
        Assert.Equal(3, result.GamesWithCards);
        Assert.Equal("Splendor", result.Games[^1].Name);
        Assert.DoesNotContain(result.Games, g => g.Name == "Wish");
    }
}
