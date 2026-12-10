using Tabula.WebApi.Extensions.Data;
using Tabula.WebApi.Features.Games.Models.Entities;

namespace Tabula.WebApi.Features.Games.Repositories;

/// <summary>
/// The games of an account, their cards and the sleeves in the drawer.
/// </summary>
internal interface IGameRepository
{
    Task<List<GameRow>> ListAsync(Guid userId);

    Task<GameRow?> GetAsync(Guid userId, long gameId);

    Task<long?> SaveAsync(Guid userId, GameWrite game);

    Task<bool> DeleteAsync(Guid userId, long gameId);

    Task<List<CardGroupRow>> CardsAsync(Guid userId);

    Task<bool> ReplaceCardsAsync(Guid userId, long gameId, IEnumerable<CardGroupWrite> groups);

    Task<List<SleeveStockRow>> StockAsync(Guid userId);

    Task SaveStockAsync(Guid userId, string sizeKey, int onHand, short packSize);
}

/// <inheritdoc cref="IGameRepository" />
internal sealed class GameRepository(ISqlConnectionFactory connectionFactory) : RepositoryBase(connectionFactory), IGameRepository
{
    public Task<List<GameRow>> ListAsync(Guid userId) => QueryAsync<GameRow>("[dbo].[GameList]", new { UserUniqueID = userId });

    public Task<GameRow?> GetAsync(Guid userId, long gameId) =>
        QuerySingleOrDefaultAsync<GameRow>("[dbo].[GameGet]", new { UserUniqueID = userId, GameID = gameId });

    public Task<long?> SaveAsync(Guid userId, GameWrite game) => ExecuteScalarAsync<long?>("[dbo].[GameSave]", new
    {
        UserUniqueID = userId,
        GameID = game.GameId,
        game.Name,
        game.Status,
        game.Kind,
        game.Weight,
        game.MinPlayers,
        game.MaxPlayers,
        game.MinMinutes,
        game.MaxMinutes,
        game.ReleaseYear,
        game.Designer,
        game.ScoreSheet,
        game.Color,
        BggID = game.BggId,
        game.ImageUrl,
        game.StarterKey,
        game.Notes,
    });

    public Task<bool> DeleteAsync(Guid userId, long gameId) =>
        ExecuteScalarAsync<bool>("[dbo].[GameDelete]", new { UserUniqueID = userId, GameID = gameId });

    public Task<List<CardGroupRow>> CardsAsync(Guid userId) => QueryAsync<CardGroupRow>("[dbo].[CardGroupList]", new { UserUniqueID = userId });

    public Task<bool> ReplaceCardsAsync(Guid userId, long gameId, IEnumerable<CardGroupWrite> groups) =>
        ExecuteScalarAsync<bool>("[dbo].[CardGroupReplace]", new { UserUniqueID = userId, GameID = gameId, Groups = Json(groups) });

    public Task<List<SleeveStockRow>> StockAsync(Guid userId) => QueryAsync<SleeveStockRow>("[dbo].[SleeveStockList]", new { UserUniqueID = userId });

    public Task SaveStockAsync(Guid userId, string sizeKey, int onHand, short packSize) =>
        ExecuteAsync("[dbo].[SleeveStockSave]", new { UserUniqueID = userId, SizeKey = sizeKey, OnHand = onHand, PackSize = packSize });
}
