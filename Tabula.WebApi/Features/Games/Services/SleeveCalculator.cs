using Tabula.Library.Enums;
using Tabula.Library.Sleeves;
using Tabula.WebApi.Features.Games.Models.DTOs;
using Tabula.WebApi.Features.Games.Models.Entities;

namespace Tabula.WebApi.Features.Games.Services;

/// <summary>
/// The sleeves page: the cards of every game on the shelf added up per size, what the drawer already covers and the
/// packs left to buy. Wishlisted games don't count (nothing to sleeve yet).
/// </summary>
internal static class SleeveCalculator
{
    /// <summary>
    /// Builds the page.
    /// </summary>
    /// <param name="games">Every game of the account.</param>
    /// <param name="cards">Every group of cards.</param>
    /// <param name="stock">The sleeves in the drawer.</param>
    /// <returns>The sizes and the games.</returns>
    public static SleevesDTO Build(IReadOnlyList<GameRow> games, IReadOnlyList<CardGroupRow> cards, IReadOnlyList<SleeveStockRow> stock)
    {
        var owned = games.Where(static g => g.Status == (byte)GameStatus.Owned).ToDictionary(static g => g.GameID);
        var ownedCards = cards.Where(c => owned.ContainsKey(c.GameID)).ToList();
        var drawer = stock.ToDictionary(static s => s.SizeKey, StringComparer.Ordinal);

        var sizes = SleeveSizes.All
            .Where(size => size.Key != SleeveSizes.Unknown
                           && (ownedCards.Any(c => c.SizeKey == size.Key) || (drawer.TryGetValue(size.Key, out var s) && s.OnHand > 0)))
            .Select(size =>
            {
                var group = ownedCards.Where(c => c.SizeKey == size.Key).ToList();
                var total = group.Sum(static c => (int)c.CardCount);
                var sleeved = group.Sum(static c => Math.Min((int)c.Sleeved, c.CardCount));
                var onHand = drawer.TryGetValue(size.Key, out var row) ? row.OnHand : 0;
                var packSize = drawer.TryGetValue(size.Key, out var rowPack) && rowPack.PackSize > 0 ? rowPack.PackSize : 100;
                return new SleeveSizeRowDTO
                {
                    SizeKey = size.Key,
                    Name = size.Name,
                    CardText = size.CardText,
                    SleeveText = size.SleeveText,
                    Cards = total,
                    Sleeved = sleeved,
                    Without = total - sleeved,
                    OnHand = onHand,
                    PackSize = packSize,
                    PacksToBuy = SleeveSizes.PacksToBuy(total - sleeved, onHand, packSize),
                };
            })
            .OrderByDescending(static s => s.PacksToBuy)
            .ThenByDescending(static s => s.Without)
            .ToList();

        var perGame = ownedCards
            .GroupBy(static c => c.GameID)
            .Select(group =>
            {
                var game = owned[group.Key];
                var measured = group.Where(static c => c.SizeKey != SleeveSizes.Unknown).ToList();
                return new GameSleevesDTO
                {
                    GameId = game.GameID,
                    Name = game.Name,
                    Color = game.Color,
                    ImageUrl = game.ImageUrl,
                    Status = (GameStatus)game.Status,
                    Cards = group.Sum(static c => (int)c.CardCount),
                    Sleeved = group.Sum(static c => Math.Min((int)c.Sleeved, c.CardCount)),
                    Unmeasured = group.Where(static c => c.SizeKey == SleeveSizes.Unknown).Sum(static c => (int)c.CardCount),
                    Sizes = measured.Count == 0
                        ? SleeveSizes.Get(SleeveSizes.Unknown).Name
                        : string.Join(" + ", measured.Select(static c => SleeveSizes.Get(c.SizeKey).Name).Distinct()),
                };
            })
            // Not started first, then half done, then done; bigger games first within each.
            .OrderBy(static g => g.Sleeved == 0 ? 0 : g.Sleeved < g.Cards ? 1 : 2)
            .ThenByDescending(static g => g.Cards)
            .ToList();

        return new SleevesDTO
        {
            Sizes = sizes,
            Games = perGame,
            PacksToBuy = sizes.Sum(static s => s.PacksToBuy),
            Unmeasured = ownedCards.Where(static c => c.SizeKey == SleeveSizes.Unknown).Sum(static c => (int)c.CardCount),
            GamesDone = perGame.Count(static g => g.Cards > 0 && g.Sleeved >= g.Cards),
            GamesWithCards = perGame.Count,
        };
    }
}
