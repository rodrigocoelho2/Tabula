using Tabula.WebApi.Extensions.Data;
using Tabula.WebApi.Features.Rules.Models.Entities;

namespace Tabula.WebApi.Features.Rules.Repositories;

/// <summary>
/// The rulebooks and the questions asked about them.
/// </summary>
internal interface IRuleRepository
{
    Task<RulebookRow?> RulebookAsync(Guid userId, long gameId);

    Task<bool> SaveRulebookAsync(Guid userId, long gameId, string fileName, byte[] content);

    Task DeleteRulebookAsync(Guid userId, long gameId);

    Task<List<RuleQuestionRow>> QuestionsAsync(Guid userId, long gameId, int take);

    Task<long?> SaveQuestionAsync(Guid userId, long gameId, string question, string answer, string? sources);
}

/// <inheritdoc cref="IRuleRepository" />
internal sealed class RuleRepository(ISqlConnectionFactory connectionFactory) : RepositoryBase(connectionFactory), IRuleRepository
{
    public Task<RulebookRow?> RulebookAsync(Guid userId, long gameId) =>
        QuerySingleOrDefaultAsync<RulebookRow>("[dbo].[RulebookGet]", new { UserUniqueID = userId, GameID = gameId });

    public Task<bool> SaveRulebookAsync(Guid userId, long gameId, string fileName, byte[] content) =>
        ExecuteScalarAsync<bool>("[dbo].[RulebookSave]", new { UserUniqueID = userId, GameID = gameId, FileName = fileName, Content = content });

    public Task DeleteRulebookAsync(Guid userId, long gameId) =>
        ExecuteAsync("[dbo].[RulebookDelete]", new { UserUniqueID = userId, GameID = gameId });

    public Task<List<RuleQuestionRow>> QuestionsAsync(Guid userId, long gameId, int take) =>
        QueryAsync<RuleQuestionRow>("[dbo].[RuleQuestionList]", new { UserUniqueID = userId, GameID = gameId, Take = take });

    public Task<long?> SaveQuestionAsync(Guid userId, long gameId, string question, string answer, string? sources) =>
        ExecuteScalarAsync<long?>("[dbo].[RuleQuestionSave]", new { UserUniqueID = userId, GameID = gameId, Question = question, Answer = answer, Sources = sources });
}
