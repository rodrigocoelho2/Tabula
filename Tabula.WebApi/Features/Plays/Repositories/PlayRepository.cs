using Tabula.WebApi.Extensions.Data;
using Tabula.WebApi.Features.Plays.Models.Entities;

namespace Tabula.WebApi.Features.Plays.Repositories;

/// <summary>
/// The people an account plays with and every play.
/// </summary>
internal interface IPlayRepository
{
    Task<List<PlayerRow>> PlayersAsync(Guid userId);

    Task<long?> SavePlayerAsync(Guid userId, long? playerId, string name, string color, bool isMe);

    Task<bool> DeletePlayerAsync(Guid userId, long playerId);

    Task<List<PlayRow>> PlaysAsync(Guid userId);

    Task<List<PlaySeatRow>> SeatsAsync(Guid userId);

    Task<long?> SavePlayAsync(Guid userId, PlayWrite play);

    Task<bool> DeletePlayAsync(Guid userId, long playId);
}

/// <inheritdoc cref="IPlayRepository" />
internal sealed class PlayRepository(ISqlConnectionFactory connectionFactory) : RepositoryBase(connectionFactory), IPlayRepository
{
    public Task<List<PlayerRow>> PlayersAsync(Guid userId) => QueryAsync<PlayerRow>("[dbo].[PlayerList]", new { UserUniqueID = userId });

    public Task<long?> SavePlayerAsync(Guid userId, long? playerId, string name, string color, bool isMe) =>
        ExecuteScalarAsync<long?>("[dbo].[PlayerSave]", new { UserUniqueID = userId, PlayerID = playerId, Name = name, Color = color, IsMe = isMe });

    public Task<bool> DeletePlayerAsync(Guid userId, long playerId) =>
        ExecuteScalarAsync<bool>("[dbo].[PlayerDelete]", new { UserUniqueID = userId, PlayerID = playerId });

    public Task<List<PlayRow>> PlaysAsync(Guid userId) => QueryAsync<PlayRow>("[dbo].[PlayList]", new { UserUniqueID = userId });

    public Task<List<PlaySeatRow>> SeatsAsync(Guid userId) => QueryAsync<PlaySeatRow>("[dbo].[PlaySeatList]", new { UserUniqueID = userId });

    public Task<long?> SavePlayAsync(Guid userId, PlayWrite play) => ExecuteScalarAsync<long?>("[dbo].[PlaySave]", new
    {
        UserUniqueID = userId,
        PlayID = play.PlayId,
        GameID = play.GameId,
        PlayedOn = Date(play.PlayedOn),
        play.Minutes,
        play.CoopWon,
        play.Metric,
        play.Notes,
        Seats = Json(play.Seats),
    });

    public Task<bool> DeletePlayAsync(Guid userId, long playId) =>
        ExecuteScalarAsync<bool>("[dbo].[PlayDelete]", new { UserUniqueID = userId, PlayID = playId });
}
